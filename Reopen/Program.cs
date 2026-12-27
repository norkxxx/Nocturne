using Nocturne;
using SPTarkov.Server.Core.Models.Eft.Profile;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Utils;
using SPTarkov.Server.Core.Utils.Json;
// Separate processes, a disposable fixture beside the executable and the installed server's JSON converters.
string path = System.IO.Path.Combine(AppContext.BaseDirectory, "nocturne-test-profile.json");
var json = new JsonUtil([new SptJsonConverterRegistrator()]);
var version = typeof(SptProfile).Assembly.GetName().Version;
void Check(bool ok) { if (!ok) throw new InvalidDataException("Wardrobe assertion"); }
Item Token(int n, int instance) => new Item { Id = new MongoId(Kit.Id(instance)), Template = new MongoId(Kit.Id(n)) };
void CheckProfile(SptProfile data)
{
    Check(data.CustomisationUnlocks?.Count == 2);
    foreach (var n in new[] { 80, 81 })
        Check(data.CustomisationUnlocks!.Single(x => x.Id == new MongoId(Kit.Id(n))).Type == CustomisationType.SUITE &&
            data.CustomisationUnlocks!.Single(x => x.Id == new MongoId(Kit.Id(n))).Source == CustomisationSource.UNLOCKED_IN_GAME);
}
if (args.SequenceEqual(["write"]))
{
    var p = new SptProfile();
    foreach (var n in new[] { 6, 7 })
    {
        List<Item> rows = [Token(n, 400 + n), Token(5, 300)];
        List<Item> inv = [Token(n, 800 + n), Token(5, 300)];
        Check(!Redeem.Apply(p, n, inv, rows));
        inv.Add(Token(n, 400 + n));
        Check(Redeem.Apply(p, n, inv, rows));
        Check(inv.Count == 2 && rows.Count == 1 && inv.Any(i => i.Id == new MongoId(Kit.Id(800 + n))));
    }
    CheckProfile(p);
    File.WriteAllText(path, json.Serialize(p));
    Console.WriteLine($"SPT Core {version} / write: both voucher IDs consumed, unrelated inventory retained, two suite unlocks persisted");
}
else if (args.SequenceEqual(["read"]))
{
    var p = json.DeserializeFromFile<SptProfile>(path) ?? throw new InvalidDataException();
    CheckProfile(p);
    foreach (var n in new[] { 6, 7 })
    {
        List<Item> repeat = [Token(n, 700 + n)];
        Check(!Redeem.Apply(p, n, [.. repeat], repeat) && repeat.Count == 1);
    }
    CheckProfile(p);
    File.Delete(path);
    Console.WriteLine($"SPT Core {version} / new process: both suites unlocked, no duplicate grants");
}
else
    throw new ArgumentException("Pass write, then read");
