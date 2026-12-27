using Path = System.IO.Path;
using System.Text.Json;
using System.Reflection;
using HarmonyLib;
using SPTarkov.Server.Core.Extensions;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.ItemEvent;
using SPTarkov.Server.Core.Models.Eft.Trade;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Helpers.Commerce;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Utils;
using SPTarkov.Common.Models.Logging;
namespace Nocturne;

internal static class Market
{
    internal static string Root => Path.Combine(AppContext.BaseDirectory, "user", "mods", "Nocturne");
    internal static Dictionary<string, int[]> Defaults => new()
    {
        ["Liner"] = [1500000, 300],
        ["Plate"] = [2300000, 400],
        ["Helmet"] = [2500000, 500],
        ["Armor"] = [9000000, 1800],
        ["Rig"] = [2900000, 560],
        ["Pack"] = [3600000, 700],
        ["Quad"] = [6000000, 1200],
        ["Jacket"] = [3200000, 650],
        ["Pants"] = [3000000, 600],
        ["Ammo"] = [3000, 1]
    };
    internal static Dictionary<string,int[]> Current {get; private set;}=Defaults;
    internal static string Code(int n) => n switch { 1 => "Helmet", 2 => "Armor", 3 => "Rig", 4 => "Pack", 5 => "Quad", 6 => "Jacket", 7 => "Pants", >= 60 => "Ammo", >= 20 when n % 2 == 1 => "Liner", _ => "Plate" };
    internal static void ApplyPrices(string text,Dictionary<string,int[]> prices,Action<string> warn)
    {
        var input=JsonSerializer.Deserialize<Dictionary<string,int[]>>(text)??throw new InvalidDataException("Expected an object");
        foreach(var (name,pair) in input){
            if(!prices.ContainsKey(name)){warn("unknown price category");continue;}
            if(pair?.Length!=2||pair.Any(x=>x<=0||x>int.MaxValue/2)){
                warn(name+" invalid price pair, keeping defaults");continue;
            }
            prices[name]=pair;
        }
    }
    internal static Dictionary<string, int[]> Read(ISptLogger<Registration> log)
    {
        var prices = Defaults;
        try
        {
            Directory.CreateDirectory(Root);
            var file = Path.Combine(Root, "prices.json");
            if (!File.Exists(file))
                File.WriteAllText(file, JsonSerializer.Serialize(prices, new JsonSerializerOptions { WriteIndented = true }));
            else
                ApplyPrices(File.ReadAllText(file),prices,message=>log.Warning("[NOCTURNE] "+message));
        }
        catch (Exception e) { log.Warning("[NOCTURNE] Prices " + e.Message); }
        Current=prices;
        return prices;
    }
}
internal static class Wardrobe
{
    static SaveServer profiles = null!;
    static HttpResponseUtil http = null!;
    static ISptLogger<Registration> log = null!;
    public static void Install(SaveServer saves, HttpResponseUtil util, ISptLogger<Registration> logger)
    {
        profiles = saves;
        http = util;
        log = logger;
        new Harmony("nork.nocturne.wardrobe").Patch(AccessTools.Method(typeof(TradeHelper), nameof(TradeHelper.BuyItem)), prefix: new HarmonyMethod(typeof(Wardrobe), nameof(Before)), postfix: new HarmonyMethod(typeof(Wardrobe), nameof(After)));
    }
    static bool Before(ProcessBuyTradeRequestData __1, MongoId __2, ItemEventRouterResponse __4, out int __state)
    {
        __state = 0;
        var tid = __1.TransactionId;
        if (tid != Traders.REF && tid != Traders.PEACEKEEPER)
            return true;
        var offset = tid == Traders.REF ? 768 : 512;
        foreach (int n in new[] { 6, 7 })
        {
            if (__1.ItemId != new MongoId(Kit.Id(offset + n)))
                continue;
            var suit = new MongoId(Kit.Id(n + 74));
            if (__1.Count != 1 || profiles.GetProfile(__2).CustomisationUnlocks?.Any(c => c.Id == suit) == true)
            {
                http.AppendErrorToOutput(__4, "NOCTURNE · одежда уже открыта или неверное количество", BackendErrorCodes.UnknownTradingError);
                return false;
            }
            __state = n;
            break;
        }
        return true;
    }
    static void After(PmcData __0, MongoId __2, ItemEventRouterResponse __4, int __state)
    {
        if (__state == 0 || __4.Warnings?.Count > 0 || !__4.ProfileChanges.TryGetValue(__2, out var change))
            return;
        var profile = profiles.GetProfile(__2);
        if (!Redeem.Apply(profile, __state, __0.Inventory?.Items, change.Items?.NewItems))
            return;
        // Notify the local client. The profile remains the source of truth after restart.
        try
        {
            var link = Path.Combine(Market.Root, $"closet-{__0.Id}.txt");
            var list = new[] { 80, 81 }.Where(n => profile.CustomisationUnlocks!.Any(c => c.Id == new MongoId(Kit.Id(n))));
            File.WriteAllText(link + ".tmp", string.Join(",", list));
            File.Move(link + ".tmp", link, true);
        }
        catch (Exception e) { log.Warning("[NOCTURNE] Clothing unlocked. Reopen EFT to refresh. " + e.Message); }
    }
}
