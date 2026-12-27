using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Common.Models.Logging;
namespace Nocturne;

// Integration test for the stock SPT database. Only used when NOCTURNE_QA=1.
internal static class SlotAudit
{
    static int Part(string? key) => key?.ToLowerInvariant() switch
    {
        "helmet_top" => 10,
        "helmet_back" => 11,
        "helmet_eyes" => 12,
        "helmet_jaw" => 13,
        "helmet_ears" => 14,
        "front_plate" => 20,
        "soft_armor_front" => 21,
        "back_plate" => 22,
        "soft_armor_back" => 23,
        "left_side_plate" => 24,
        "soft_armor_left" => 25,
        "right_side_plate" => 26,
        "soft_armor_right" => 27,
        "collar" => 29,
        "shoulder_l" => 31,
        "shoulder_r" => 33,
        "groin" => 35,
        "groin_back" => 49,
        _ => 0
    };
    public static Action Snapshot(TemplateTable db, ISptLogger<Registration> log)
    {
        if (Environment.GetEnvironmentVariable("NOCTURNE_QA") != "1")
            return () => { };
        var rows = new List<Func<bool>>();
        int essential = 0, unrelated = 0;
        foreach (var t in db.Items.Values.Where(t => !t.Id.ToString().StartsWith(Kit.Prefix)))
        {
            if (t.Properties?.Slots == null)
                continue;
            var known = t.Properties.Slots.Select(s => Part(s.Name)).ToHashSet();
            foreach (var slot in t.Properties.Slots)
                foreach (var f in slot.Properties?.Filters ?? [])
                {
                    if (f.Filter == null)
                        continue;
                    int id = Part(slot.Name);
                    bool? flag = slot.Required;
                    bool? locked = f.Locked;
                    var stock = f.Plate;
                    var expected = f.Filter.ToHashSet();
                    if (id > 0)
                    {
                        if (flag == true)
                            essential++;
                        expected.Add(Kit.Id(id));
                        if (id >= 20 && !known.Contains(id ^ 1))
                            expected.Add(Kit.Id(id ^ 1));
                    }
                    else
                        unrelated++;
                    rows.Add(() => f.Plate == stock && flag == slot.Required && f.Locked == (id == 0 ? locked : false) && f.Filter != null && expected.SetEquals(f.Filter));
                }
        }
        return () =>
        {
            int ok = rows.Count(check => check());
            log.Info($"[NOCTURNE] Socket audit {ok}/{rows.Count}. Original defaults and {essential} mandatory flags preserved. Checked {unrelated} unrelated filters.");
        };
    }
}
