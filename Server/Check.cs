using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Common.Models.Logging;
namespace Nocturne;

[Injectable(TypePriority = OnLoadOrder.PostLoad + 9901)]
public class Check(SPTarkov.Server.Core.Services.Locales.LocaleService languages, TemplateTable db, TradersTable traders, ISptLogger<Check> log) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken token)
    {
        try
        {
            int count = 0;
            void Require(bool b, string msg)
            {
                if (!b)
                    log.Warning("[NOCTURNE] Unexpected setting " + msg);
                else
                    count++;
            }
            var items = db.Items;
            var a = traders.GetTrader("5935c25fb3acc3127c3d8cd9")!.Assort!;
            var keys = new HashSet<MongoId>();
            foreach (int n in new[] { 1, 2 })
            {
                var slots = items[Kit.Id(n)].Properties!.Slots!.Where(s => s.Properties!.Filters!.First().Plate != null).ToList();
                Require(slots.Count == (n == 1 ? 5 : 30), "count");
                Require(slots.Select(s => s.Name).Distinct().Count() == slots.Count, "names");
                foreach (var slot in slots)
                {
                    var filter = slot.Properties!.Filters!.First();
                    var id = filter.Plate!.Value;
                    var part = items[id].Properties!;
                    var head = n == 1;
                    int pos = slots.IndexOf(slot), zone = head ? Array.IndexOf(Protection.Head, slot.Name) : pos / 2;
                    bool liner = !head && pos % 2 == 1;
                    bool rigid = !head && !liner && zone < 4;
                    var expected = (head ? Protection.HeadHits[zone] : rigid ? Protection.PlateHits[zone] : Protection.BodyHits[zone]).Split(' ').ToHashSet();
                    bool Same(IEnumerable<string>? body, IEnumerable<string>? plate) => expected.SetEquals((rigid ? plate : body) ?? []) && !((rigid ? body : plate)?.Any() ?? false);
                    Require(slot.Name == Protection.Socket(head, zone, liner) && id == new MongoId(Kit.Id(Protection.Number(head, zone, liner))), "zone " + slot.Name);
                    Require(filter.Filter!.Count() == 1 && Same(filter.ArmorColliders, filter.ArmorPlateColliders), "socket coverage " + slot.Name);
                    Require(Same(part.ArmorColliders, part.ArmorPlateColliders), "insert coverage " + slot.Name);
                    Require(traders.GetTrader("6617beeaa9cfa777ca915b7c")!.Assort!.Items!.Any(i => i.Template == id && i.ParentId == Kit.Id(768 + n) && i.SlotId == slot.Name), "Ref installed " + slot.Name);
                    Require(keys.Add(id) && slot.Parent == new MongoId(Kit.Id(n)), $"identity {slot.Name}");
                    Require(slot.Required == false && filter.Locked == false && filter.Filter!.Contains(id), "not replaceable");
                    Require(part.Durability == 2500 && part.MaxDurability == 2500, "health");
                    Require(part.ArmorClass == (n == 1 || slots.IndexOf(slot) % 2 == 0 ? 6 : 4), "class");
                    Require(a.Items!.Any(i => i.Template == id && i.ParentId == Kit.Id(512 + n) && i.SlotId == slot.Name), "installed");
                    Require(a.Items!.Any(i => i.Template == id && i.ParentId == "hideout"), "spares");
                }
            }
            var original = Mount.Socket(items["5b4329f05acfc47a86086aa1"].Properties)!.Filter!;
            var socket = Mount.Socket(items[Kit.Id(1)].Properties)!.Filter!;
            Require(!original.Contains(Kit.Thermal) && socket.SetEquals([Mount.Tatm, Mount.Gpnvg, Kit.Thermal]) && items[Kit.Id(1)].Properties!.Slots!.Count()==6, "socket isolation");
            var q4=items[Kit.Thermal];
            Require(q4.Parent==items[Mount.ThermalBase].Parent && q4.Properties?.RampPalette=="WhiteHot" &&
                q4.Properties.IsPixelated==false && q4.Properties.IsNoisy==false, "Q4 WhiteHot thermal template");
            Require(items[Kit.Id(1)].Properties!.BlocksFaceCover == false, "face");
            Require(items[Kit.Id(3)].Properties!.BlocksArmorVest == false, "vest");
            var pack = items[Kit.Id(4)].Properties!.Grids!.Single().Properties!;
            Require(pack.CellsH * pack.CellsV == 120, "volume");
            var rig = items[Kit.Id(3)].Properties!.Grids!.Sum(g => g.Properties!.CellsH * g.Properties!.CellsV);
            Require(rig == 25, "rig volume");
            foreach (var tid in new[] { "5935c25fb3acc3127c3d8cd9", "6617beeaa9cfa777ca915b7c" })
            {
                var tr = traders.GetTrader(tid)!;
                var shop = tr.Assort!;
                var expectedGrams = new[] { 500, 1550, 350, 450, 150 };
                double grams = 0;
                int pieces = 0;
                for (int index = 1; index <= 5; index++)
                {
                    var root = shop.Items.Single(x => x.ParentId == "hideout" && x.Template == new MongoId(Kit.Id(index)));
                    var gear = shop.Items.Where(x => x.Id == root.Id || x.ParentId == root.Id.ToString()).ToList();
                    var g = gear.Sum(x => items[x.Template].Properties!.Weight ?? 0) * 1000;
                    Require(Math.Abs(g - expectedGrams[index - 1]) < .001, "assembled weight " + index);
                    grams += g;
                    pieces += gear.Count;
                }
                Require(pieces == 40, "40 components");
                Require(Math.Abs(grams - 3000) < .001, "3000 g");
                log.Info($"[NOCTURNE] {(tid.StartsWith("59") ? "PK" : "Ref")}  {pieces} pieces = {grams:F3} g inc. 15 plates, 15 liners, 5 helmet inserts and Q4.");
                var offers = shop.Items.Where(x => x.ParentId == "hideout" && x.Template.ToString().StartsWith(Kit.Prefix)).ToList();
                Require(offers.Count == 42, "offer count");
                Require(offers.All(x => shop.LoyalLevelItems[x.Id] == tr.Base!.LoyaltyLevels!.Count()), "loyalty");
                Require(offers.All(x => x.Upd!.BuyRestrictionMax == (x.Template == new MongoId(Kit.Id(6)) || x.Template == new MongoId(Kit.Id(7)) ? 1 : 2)), "limit");
                Require(offers.All(x => shop.BarterScheme[x.Id].Single().Single().Template == new MongoId(tid.StartsWith("59") ? "5449016a4bdc2d6f028b456f" : "5d235b4d86f7742e017bc88a")), "currency");
            }
            Require(traders.GetTrader("5ac3b934156ae10c4430e83c")!.Assort!.Items.All(x => !x.Template.ToString().StartsWith(Kit.Prefix)), "Ragman");
            foreach (var (n, gun, mag, penetration) in new[]{
                (60,"606587252535c57a13424cfd","59d625f086f774661516605d",63),
                (61,"674fe9a75e51f1c47c04ec23","674fe8f6f34d761ab8020cc8",49),
                (62,"64637076203536ad5600c990","646372518610c40fc20204e8",74)})
            {
                var id = new MongoId(Kit.Id(n));
                var p = items[id].Properties!;
                Require(p.PenetrationPower == penetration && p.HeavyBleedingDelta == .50 && p.LightBleedingDelta == .65, "NOC ammunition");
                Require(items[gun].Properties!.Chambers!.First().Properties!.Filters!.First().Filter!.Contains(id), "chamber");
                Require(items[mag].Properties!.Cartridges!.First().Properties!.Filters!.First().Filter!.Contains(id), "magazine");
            }
            Require(items[Kit.Id(3)].Properties!.Grids!.Count(x => x.Properties!.CellsH == 2 && x.Properties.CellsV == 2) >= 2, "drum pockets");
            Require(db.Customization[Kit.Id(80)].Properties.Body == new MongoId(Kit.Id(82)), "jacket");
            Require(db.Customization[Kit.Id(81)].Properties.Feet == new MongoId(Kit.Id(83)), "trousers");
            var badge = items[Kit.Tag].Properties!;
            Require(badge.Width == 1 && badge.Height == 1 && badge.StackMaxSize == 1, "NOC tag 1x1");
            Require(badge.CanSellOnRagfair == false, "NOC tag banned on flea");
            foreach (var who in new[] { "5935c25fb3acc3127c3d8cd9", "6617beeaa9cfa777ca915b7c", "5ac3b934156ae10c4430e83c" })
                Require(!traders.GetTrader(who)!.Assort!.Items.Any(x => x.Template == new MongoId(Kit.Tag)), "Loot-only tag");
            if (Environment.GetEnvironmentVariable("NOCTURNE_QA") == "1")
            {
                int passed = 0;
                foreach (var language in new[] { "ru", "en" })
                {
                    var locale = languages.GetLocaleDb(language);
                    foreach (var id in Enumerable.Range(1, 8).Concat(Enumerable.Range(10, 5)).Concat(Enumerable.Range(20, 30)).Concat(Enumerable.Range(60, 3)).Concat(Enumerable.Range(80, 4)))
                    {
                        string key = Kit.Id(id) + " Description";
                        if (locale.TryGetValue(key, out var desc) && desc == Archive.Description(id, language == "ru"))
                            passed++;
                        else
                            log.Warning("[NOCTURNE] text mismatch " + language + " " + id);
                    }
                }
                log.Info($"[NOCTURNE] RU/EN descriptions {passed}/100.");
            }
            log.Info($"[NOCTURNE] {count} of 400 database assertions OK. Rig {rig}, pack 120, separate Q4.");
        }
        catch (Exception e) { log.Warning("[NOCTURNE] Verify inventory: " + e.Message); }
        return Task.CompletedTask;
    }
}
