using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Common.Models.Logging;
namespace Nocturne;

internal static class Universal
{
    // Match the socket, not the carrier name. Keep the donor's own protection geometry.
    static int Match(Slot slot, SlotFilter f, bool helmet)
    {
        var key = slot.Name ?? "";
        var hits = (f.ArmorColliders ?? []).Concat(f.ArmorPlateColliders ?? []).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (hits.Count == 0 || f.Filter == null)
            return -1;
        bool Is(string name) => string.Equals(name, key, StringComparison.OrdinalIgnoreCase);
        var names = helmet ? Protection.Head : Protection.Soft;
        for (int i = 0; i < names.Length; i++)
        {
            if (Is(names[i]))
                return Protection.Number(helmet, i, !helmet);
            if (!helmet && Is(Protection.Socket(false, i, false)))
                return Protection.Number(false, i, false);
        }
        if (!helmet && Is("Groin_back"))
            return 49;
        // A modded name is safe when all the coverage fields point to exactly one anatomical zone.
        if (helmet || !f.Plate.HasValue)
            return -1;
        for (int i = 0; i < Protection.BodyHits.Length; i++)
        {
            if (hits.IsSubsetOf(Protection.BodyHits[i].Split(' ')))
                return 21 + 2 * i;
            if (i < 4 && hits.IsSubsetOf(Protection.PlateHits[i].Split(' ')))
                return 20 + 2 * i;
        }
        return -1;
    }
    public static void Register(TemplateTable db, ISptLogger<Registration> log)
    {
        int count = 0, heads = 0, armor = 0, rigs = 0, headSlots = 0, opened = 0, checks = 0;
        var items = db.Items;
        if (!items.ContainsKey(Kit.Id(1)) || !items.ContainsKey(Kit.Id(2)) || !items.ContainsKey(Kit.Id(3)))
            return;
        foreach (var t in items.Values)
        {
            if (t.Id.ToString().StartsWith(Kit.Prefix, StringComparison.Ordinal) || t.Properties?.Slots == null)
                continue;
            bool head = t.Parent == items[Kit.Id(1)].Parent, vest = t.Parent == items[Kit.Id(3)].Parent;
            if (!head && !vest && t.Parent != items[Kit.Id(2)].Parent)
                continue;
            var rows = new List<(Slot slot, SlotFilter filter, int part)>();
            foreach (var slot in t.Properties.Slots)
                foreach (var filter in slot.Properties?.Filters ?? [])
                {
                    var index = Match(slot, filter, head);
                    if (index >= 0 && items.ContainsKey(Kit.Id(index)))
                        rows.Add((slot, filter, index));
                }
            if (rows.Count == 0)
                continue;
            if (head)
                heads++;
            else if (vest)
                rigs++;
            else
                armor++;
            var valid = rows.Select(x => x.part).ToHashSet();
            foreach (var (slot, filter, part) in rows)
            {
                var old = filter.Filter!;
                var oldPlate = filter.Plate;
                var required = slot.Required;
                var all = new HashSet<MongoId>(old) { new MongoId(Kit.Id(part)) };
                // With a single pocket the replacement can be either protection class, never both at once.
                if (!head && !valid.Contains(part ^ 1))
                    all.Add(new MongoId(Kit.Id(part ^ 1)));
                filter.Filter = all;
                if (filter.Locked == true)
                    opened++;
                filter.Locked = false;
                // Required controls the bot generator's fallback. Keep its original value on every donor.
                // Locked and MergeSlotWithChildren control the insert's inventory interaction.
                slot.MergeSlotWithChildren = false;
                if (head)
                    headSlots++;
                else
                    count++;
                if (filter.Plate == oldPlate && old.IsSubsetOf(all) && filter.Filter.Contains(new MongoId(Kit.Id(part))) &&
                   (head || valid.Contains(part ^ 1) || filter.Filter.Contains(new MongoId(Kit.Id(part ^ 1)))) &&
                   filter.Locked == false && slot.Required == required && slot.MergeSlotWithChildren == false)
                    checks++;
            }
        }
        log.Info($"[NOCTURNE] Universal fit: {armor} armor + {rigs} rigs / {count} sockets, {heads} helmets / {headSlots} sockets. {opened} unlocked. Verified {checks}/{count + headSlots} filters.");
        if (checks != count + headSlots || armor == 0 || rigs == 0 || heads == 0)
            log.Warning("[NOCTURNE] Verify third-party armor templates");
    }
}
