using HarmonyLib;
using System.Runtime.CompilerServices;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Generators.Ragfair;
using SPTarkov.Server.Core.Helpers.Profile;
using SPTarkov.Server.Core.Helpers.Commerce;
using SPTarkov.Server.Core.Helpers.Items;
using SPTarkov.Server.Core.Helpers.Traders;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Inventory;
using SPTarkov.Server.Core.Models.Eft.ItemEvent;
using SPTarkov.Server.Core.Models.Eft.Trade;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Ragfair;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Commerce;
using SPTarkov.Server.Core.Services.Modding.Custom;
using SPTarkov.Server.Core.Services.Ragfair;
using SPTarkov.Server.Core.Utils;
using SPTarkov.Server.Core.Utils.Cloners;
using SPTarkov.Common.Models.Logging;

using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Extensions;
using System.Text.Json;
namespace Nocturne;

public record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "nork.nocturne";
    public string Name { get; init; } = "NOCTURNE";
    public string Author { get; init; } = "Nork";
    public List<string>? Contributors
    {
        get; init;
    }
    public SemanticVersioning.Version Version { get; init; } = new("1.0.0");
    public SemanticVersioning.Range SptVersion { get; init; } = new(">=4.1.0 <4.2.0");
    public List<string>? Incompatibilities
    {
        get; init;
    }
    public Dictionary<string, SemanticVersioning.Range>? ModDependencies
    {
        get; init;
    }
    public string? Url
    {
        get; init;
    }
    public string License { get; init; } = "All rights reserved";
    public bool HasPrepatcher { get; init; } = false;
}

internal static class Mount
{
    internal const string Gpnvg = "5c0558060db834001b735271", Tatm = "5a16b8a9fcdbcb00165aa6ca";
    internal static MongoId ThermalBase=>ItemTpl.THERMALVISION_T7_THERMAL_GOGGLES_WITH_A_NIGHT_VISION_MOUNT;
    internal static void TuneThermal(TemplateItemProperties q,TemplateItemProperties previous)
    {
        q.Width=previous.Width;
        q.Height=previous.Height;
        q.RampPalette="WhiteHot";
        q.MaskSize=5;
        q.NoiseIntensity=0;
        q.IsNoisy=q.IsFpsStuck=q.IsGlitch=q.IsMotionBlurred=q.IsPixelated=false;
        if(q.DepthFade is >0.00015)q.DepthFade=0.00015;
        q.RaidModdable=true;
    }
    internal static SlotFilter? Socket(TemplateItemProperties? p) => p?.Slots?.FirstOrDefault(s => s.Name == "mod_nvg")?.Properties?.Filters?.FirstOrDefault();
    // Restrict only the N-01 clone. Other helmets can have side rails and
    // mixed accessory filters, even on a slot named mod_nvg.
    internal static void HelmetSockets(TemplateItemProperties p)
    {
        var slots = p.Slots ?? throw new InvalidDataException("N-01 missing slots");
        var mount = slots.First(s=>s.Name=="mod_nvg");
        var properties = mount.Properties ?? throw new InvalidDataException("N-01 missing shroud");
        var filter = properties.Filters!.First();
        properties.Filters = [filter with { Filter = [Gpnvg, Tatm, Kit.Thermal] }];
        p.Slots = [.. Protection.Head.Select(id=>slots.Single(s=>s.Name==id)), mount];
    }
    internal static void Refresh(TemplateTable db, ISptLogger<Registration> log)
    {
        if (!db.Items.TryGetValue(Kit.Id(1), out var helm))return;
        HelmetSockets(helm.Properties!);
        log.Info("[NOCTURNE] N-01 / 5 inserts + shroud (GPNVG, TATM, Q4)");
    }
}
[Injectable(TypePriority = OnLoadOrder.PostLoad + 9900)]
public class Finish(TemplateTable db, ISptLogger<Registration> log) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken token)
    {
        Mount.Refresh(db, log);
        var audit = SlotAudit.Snapshot(db, log);
        Universal.Register(db, log);
        audit();
        return Task.CompletedTask;
    }
}
[Injectable(TypePriority = OnLoadOrder.Preload + 30)]
public class Registration(TraderConfig tradeConfig, RagfairConfig flea, SaveServer saveServer, RagfairOfferService marketOffers, HttpResponseUtil http, CustomItemService custom, TemplateTable db, TradersTable traders, LocaleTable locales, ICloner cloner, ISptLogger<Registration> log) : IOnLoad
{
    const string Rub = "5449016a4bdc2d6f028b456f", Coin = "5d235b4d86f7742e017bc88a";
    Dictionary<string, int[]> prices = Market.Defaults;
    int[] Price(int n) => prices[Market.Code(n)];
    const string HelmetBase = "5b4329f05acfc47a86086aa1", Thor = "60a283193cb70855c43a381d";
    Trader Dealer => traders.GetTrader(Traders.PEACEKEEPER)!;
    static MongoId Id(int n) => new(Kit.Id(n));
    int serial = 1024;
    double mass;
    TemplateItemProperties Add(int n, string tpl, string category, double kg, string code, string ru, string en, int level = 0)
    {
        var root = Id(n);
        bool listed = Flea.Catalog.ContainsKey(root);
        var text = level == 0 ? "" : $" / {level} · {Kit.Strength}";
        var result = custom.CreateItemFromClone(new NewItemFromCloneDetails
        {
            NewId = root,
            NewItemName = "nocturne_" + n,
            ItemTplToClone = tpl,
            ParentId = db.Items[tpl].Parent,
            HandbookParentId = category,
            HandbookPriceRoubles = n == Kit.Clearance ? 60000 : Price(n)[0],
            AddToHandbook = true,
            AddToFleaPriceDb = false, // Preserve SPT’s PMC loot blacklist. Set the market price below.
            Locales = new Dictionary<string, LocaleDetails>
            {
                ["en"] = new() { Name = "NOCTURNE " + en + text, ShortName = code, Description = Archive.Description(n, false) },
                ["ru"] = new() { Name = "NOCTURNE " + ru + text, ShortName = code, Description = Archive.Description(n, true) }
            },
            OverrideProperties = new TemplateItemProperties { Weight = kg, ExaminedByDefault = true, CanSellOnRagfair = listed, BackgroundColor = "black" }
        });
        if (!result.Success)
            throw new InvalidOperationException(string.Join(", ", result.Errors));
        var p = db.Items[root].Properties!;
        p.Weight = kg;
        tradeConfig.Fence.Blacklist.Add(root);
        p.CanSellOnRagfair = listed;
        if(listed) db.Prices[root]=Flea.Reference(Price(n)[0]);
        else flea.Dynamic.Blacklist.Custom.Add(root);
        mass += kg;
        p.ConflictingItems = [];
        p.SpeedPenaltyPercent = p.WeaponErgonomicPenalty = p.MousePenalty = 0;
        if (level > 0)
        {
            p.ArmorClass = level;
            p.Durability = p.MaxDurability = Kit.Strength;
            p.BluntThroughput = .001;
            p.NotShownInSlot = false;
            p.RaidModdable = true;
            p.ToolModdable = false;
        }
        foreach (var s in p.Slots ?? [])
        {
            s.Id = Id(serial++);
            s.Parent = root;
        }
        return p;
    }
    void Sell(int n, List<(string slot, int part)>? children = null)
    {
        foreach (var tid in new[] { Traders.PEACEKEEPER, Traders.REF })
        {
            var owner=traders.GetTrader(tid);
            if(owner?.Base?.LoyaltyLevels==null || owner.Assort?.Items==null || owner.Assort.BarterScheme==null || owner.Assort.LoyalLevelItems==null){
                log.Warning("[NOCTURNE] Missing trader data "+tid);
                continue;
            }
            try { Offers.Add(owner,tid==Traders.REF,n,Price(n),children,ref serial); }
            catch(InvalidDataException e){log.Warning("[NOCTURNE] "+e.Message);}
        }
    }
    void Insert(Slot s, int n, int level, string ru, string en, bool nativePlate = false)
    {
        var f = s.Properties!.Filters!.First();
        var p = Add(n, f.Plate!.Value.ToString(), "5b5f704686f77447ec5d76d7",
            n < 20 ? .02 : level == 4 ? .01 : .04, $"N{n} · {level}", ru, en, level);
        if (nativePlate)
        {
            p.ArmorPlateColliders = f.ArmorPlateColliders;
            p.ArmorColliders = [];
        }
        else
        {
            p.ArmorColliders = f.ArmorColliders;
            p.ArmorPlateColliders = [];
        }
        f.Filter = [Id(n)];
        f.Plate = Id(n);
        f.Locked = false;
        s.Required = false;
        s.MergeSlotWithChildren = false;
        Sell(n);
    }
    void Head()
    {
        // A thermal parent creates an EFT ThermalVisionComponent, not an NV
        // overlay. Keep the existing Q4 identity, direct socket and stash footprint.
        var v = Add(5, Mount.ThermalBase.ToString(), "5b5f749986f774094242f199", .15, "Q4", "Квадровизор Q4 «Полночь»", "Q4 Midnight thermal goggles");
        Mount.TuneThermal(v,db.Items[Mount.Gpnvg].Properties!);
        Sell(5);
        var p = Add(1, HelmetBase, "5b47574386f77428ca22b330", .40, "N-01", "Закрытый шлем N-01 с площадкой ПНВ", "N-01 sealed helmet with shroud");
        p.BlocksFaceCover = false;
        p.BlocksEarpiece = false;
        p.BlocksEyewear = false;
        var kit = new List<(string, int)>();
        for (int zone = 0; zone < Protection.Head.Length; zone++)
        {
            var s = p.Slots!.Single(t => t.Name == Protection.Head[zone]);
            int id = Protection.Number(true, zone, false);
            Insert(s, id, 6, Protection.Part(true, zone, true), Protection.Part(true, zone, false));
            kit.Add((s.Name!, id));
        }
        Mount.Refresh(db, log);
        Sell(1, kit);
    }
    void Armor()
    {
        var p = Add(2, Thor, "5b5f701386f774093f2ecf0f", .80, "N-02", "Броня N-02 БР4 + БР6", "N-02 dual layer armor");
        var old = p.Slots!.ToList();
        var slots = new List<Slot>();
        var kit = new List<(string, int)>();
        for (int i = 0; i < Protection.Soft.Length; i++)
        {
            var soft = cloner.Clone(old.Single(x => x.Name == Protection.Soft[i < 8 ? i : 7]))!;
            soft.Name = Protection.Soft[i];
            soft.Properties!.Filters!.First().ArmorColliders = Protection.BodyHits[i].Split(' ');
            var hard = cloner.Clone(i < 4 ? old.Single(x => x.Name == Protection.Hard[i]) : soft)!;
            hard.Name = Protection.Socket(false, i, false);
            if (i < 4)
                hard.Properties!.Filters!.First().ArmorPlateColliders = Protection.PlateHits[i].Split(' ');
            foreach (var s in new[] { hard, soft })
            {
                bool outer = ReferenceEquals(hard, s);
                int n = Protection.Number(false, i, !outer);
                s.Id = Id(serial++);
                s.Parent = Id(2);
                Insert(s, n, outer ? 6 : 4, (outer ? "Плита · " : "Пакет · ") + Protection.Part(false, i, true), (outer ? "Plate · " : "Liner · ") + Protection.Part(false, i, false), outer && i < 4);
                slots.Add(s);
                kit.Add((s.Name!, n));
            }
        }
        p.Slots = slots;
        Sell(2, kit);
    }
    void Bags()
    {
        var p = Add(3, "603648ff5a45383c122086ac", "5b5f6f8786f77447ed563642", .35, "N-03", "Разгрузка N-03", "N-03 chest rig");
        p.BlocksArmorVest = false;
        var layout = db.Items["628d0618d1ba6e4fa07ce5a4"].Properties!;
        p.RigLayoutName = layout.RigLayoutName;
        p.Grids = cloner.Clone(layout)!.Grids;
        foreach (var g in p.Grids!)
        {
            g.Id = Kit.Id(serial++);
            g.Parent = Kit.Id(3);
        }
        Sell(3);
        var b = Add(4, "60a2828e8689911a226117f9", "5b5f6f6c86f774093f2ecf0b", .45, "N-04", "Рюкзак N-04 120 л", "N-04 compact 120L pack");
        var main = b.Grids!.First();
        main.Id = Kit.Id(serial++);
        main.Parent = Kit.Id(4);
        b.Grids = [main];
        main.Properties!.CellsH = 8;
        main.Properties.CellsV = 15;
        foreach (var f in main.Properties.Filters ?? [])
        {
            f.ExcludedFilter ??= [];
            f.ExcludedFilter.Add(Id(4));
        }
        Sell(4);
    }
    void Clothes(int n, string tpl, string ru, string en)
    {
        var suit = cloner.Clone(db.Customization[tpl])!;
        void Register(CustomizationItem c, int key)
        {
            c.Id = Id(key);
            c.Name = "nocturne_" + key;
            c.Properties.Side = ["Bear", "Usec"];
            c.Properties.IsNotRandom = true;
            c.Properties.ProfileVersions = [];
            db.Customization.Add(c.Id, c);
            foreach (var (lang, table) in locales.Global)
            {
                var title = "NOCTURNE " + (lang == "ru" ? ru : en);
                table.AddTransformer(data => { foreach (var part in new[] { "Name", "ShortName", "Description" }) data![$"{c.Id} {part}"] = part == "Description" ? Archive.Description(key, lang == "ru") : title; return data; });
            }
        }
        var body = cloner.Clone(db.Customization[(suit.Properties.Body ?? suit.Properties.Feet)!.Value])!;
        Register(body, n + 2);
        if (n == 80)
            suit.Properties.Body = body.Id;
        else
            suit.Properties.Feet = body.Id;
        Register(suit, n);
        int token = n == 80 ? 6 : 7;
        var voucher = Add(token, "590c621186f774138d11ea29", "5b47574386f77428ca22b341", 0, n == 80 ? "N-TOP" : "N-LEG",
            ru + " БР2+ · навсегда", "" + en + " II+ · permanent unlock");
        voucher.Width = 1;
        voucher.Height = 1;
        voucher.StackMaxSize = 1;
        Sell(token);
    }
    void Rounds()
    {
        string[] from = { "601aa3d2b2bcb34913271e6d", "5d6e68a8a4b9360b6c0d54e2", "5e023d48186a883be655e551" };
        string[] names = { "7.62×39 NOC AP", "12/70 NOC AP", "7.62×54R NOC AP" };
        int[] power = { 63, 49, 74 };
        for (int i = 0; i < 3; i++)
        {
            int n = 60 + i;
            var src = db.Items[from[i]].Properties!;
            var p = Add(n, from[i], "5b47574386f77428ca22b33b", src.Weight ?? 0, names[i], names[i], names[i]);
            mass -= src.Weight ?? 0;
            p.PenetrationPower = power[i];
            p.HeavyBleedingDelta = .50;
            p.LightBleedingDelta = .65;
            foreach (var record in db.Items.Values)
            {
                var slots = (record.Properties?.Chambers ?? []).Concat(record.Properties?.Cartridges ?? []);
                foreach (var filter in slots.SelectMany(x => x.Properties?.Filters ?? []))
                    if (filter.Filter?.Contains(from[i]) == true)
                        filter.Filter.Add(Id(n));
            }
        }
    }
    public Task OnLoadAsync(CancellationToken token)
    {
        prices = Market.Read(log);
        Wardrobe.Install(saveServer, http, log, marketOffers);
        Head();
        Armor();
        Bags();
        Clothes(80, "66043dc4c8949a435906e436", "Куртка", "Windshirt");
        Clothes(81, "6756997970afee6336051976", "Брюки", "Combat trousers");
        Rounds();
        var tokenItem = Add(Kit.Clearance, "5bc9bdb8d4351e003562b8a1", "5b47574386f77428ca22b2f1", .018, "N.O.C.", "Жетон командира N.O.C. — BLACK CLEARANCE", "N.O.C. Commander's tag — BLACK CLEARANCE");
        tokenItem.Width = tokenItem.Height = 1;
        tokenItem.StackMaxSize = 1;
        mass -= .018;
        foreach (var (lang, table) in locales.Global)
        {
            bool ru = lang == "ru";
            table.AddTransformer(dict =>
            {
                dict![Kit.Tag + " Name"] = ru ? "Жетон N.O.C. — BLACK CLEARANCE" : "N.O.C. — BLACK CLEARANCE";
                dict[Kit.Tag + " Description"] = Archive.Description(Kit.Clearance, ru);
                return dict;
            });
        }
        Flea.Install(marketOffers);
        log.Info($"[NOCTURNE] Flea / {Flea.Catalog.Count} templates including N-TOP and N-LEG / RUB x1.4322–1.8659");
        var a = Dealer.Assort!.Items!.Where(x => x.Template.ToString().StartsWith(Kit.Prefix)).ToList();
        var full = a.Where(x => x.ParentId != "hideout" || Enumerable.Range(1, 5).Any(i => x.Template == Id(i))).ToList();
        var total = full.Sum(x => db.Items[x.Template].Properties!.Weight ?? 0);
        if (full.Count != 40 || Math.Abs(total - 3) > .00001 || Math.Abs(mass - 3) > .00001)
            log.Warning($"NOCTURNE kit count {full.Count} weight {total}");
        log.Info($"[NOCTURNE] {full.Count} components · {total:F3} kg · 15 zones + helmet · {a.Count} trader rows · 2 outfits · PK + Ref LL4");
        return Task.CompletedTask;
    }
}
