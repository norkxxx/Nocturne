using Nocturne;
using Route = Nocturne.Kit.Path;
int n = 0;
void Require(bool b, [System.Runtime.CompilerServices.CallerLineNumber] int line = 0) { n++; if (!b) throw new Exception($"Test {n} at line {line}"); }
foreach (var p in Enum.GetValues<Route>())
    foreach (var q in Enum.GetValues<Route>())
    {
        Require(Kit.Merge(p, q) == Kit.Merge(q, p));
        Require(Kit.Merge(p, q) >= p);
        if (p == Route.Blocked || q == Route.Blocked)
            Require(Kit.Opacity(Kit.Merge(p, q)) == 0);
    }
Require(Kit.Opacity(Route.Glass) < Kit.Opacity(Route.Clear));
Require(Kit.Opacity(Route.Cloth) < Kit.Opacity(Route.Glass));
Require(Q4Signal.Target(0, 1) > 3 && Math.Abs(Q4Signal.Target(.17f, 1)-1)<1e-5 && Q4Signal.Target(1,1) < .5f);
var id = Kit.Id(1);
Require(!Rack.Key("../test"));
Require(!Rack.Key(null));
Require(Rack.Key(id));
var r = Rack.Ten(id);
Require(r.parts.Count == 9 && r.Valid());
r.parts.Add(new Part { tpl = id, kind = 0 });
Require(r.Valid());
r.parts[9].kind = 1;
Require(r.Valid());
r.parts[9].parent = 9;
Require(!r.Valid());
r.parts[9].parent = 8;
r.parts[8].parent = 9;
Require(!r.Valid());
r.parts[8].parent = 0;
Require(r.Valid());
r.parts[8].slide = float.NaN;
Require(!r.Valid());
r.parts[8].slide = 1.1f;
Require(!r.Valid());
r.parts[8].slide = .5f;
r.parts[8].pitch = 181;
Require(!r.Valid());
r.parts[8].pitch = -35;
Require(r.Valid());
r.parts[8].tpl = "../outside";
Require(!r.Valid());
Require(Enumerable.Range(1, 2000).Select(Kit.Id).Distinct().Count() == 2000);
foreach (var (mins, due) in new[] { (5, 0), (20, 10), (25, 15), (30, 20), (35, 25), (40, 30), (45, 30), (120, 30) })
    Require(Operation.Standard(mins) == due);
foreach(var reserveId in new []{"RezervBase","5704e5fad2720bc05b8b4567","Reserve","Rezerv Base","reservbase"})
{
    Require(Operation.Map(reserveId)=="rezervbase" && Operation.Normal[Operation.Map(reserveId)]==30);
    Require(Operation.MaySpawn(Operation.Map(reserveId),"ZoneBarrack",false));
}
Require(Operation.Normal["Factory4_day"] == 10 && Operation.Normal["factory4_night"] == 15);
Require(Operation.Normal["Sandbox_high"] == 25 && Operation.Normal["Sandbox"] == 25);
Require(Operation.Normal[Operation.Map("5714dbc024597771384a510d")] == 30);
Require(Operation.MaySpawn("Shoreline", "ZoneSanatorium", false));
Require(!Operation.MaySpawn("shoreline", "ZonePier", false));
Require(Operation.MaySpawn("Shoreline", "ZonePier", true));
Require(Operation.MaySpawn("Woods", "ZoneWood", true));
Require(!Operation.MaySpawn("Woods", "ZoneWood", false));
Require(!Operation.MaySpawn("hideout", "", true) && !Operation.MaySpawn("Private Area", "", true));
Require(!Operation.Combat("599319c986f7740dca3070a6"));
Require(Operation.Response(300, 300, new Random(0)) == 300);
var rng = new Random(23);
var delays = Enumerable.Range(0, 10000).Select(_ => Operation.Response(480, 300, rng)).ToArray();
Require(delays.Min() == 300 && delays.Max() == 480);
var state = new Operation(-1);
state.Begin(true);
Require(!state.Revenge && state.Remaining == 0);
string[] roster = { "A", "B", "C", "D" };
state.Roster.UnionWith(roster);
Require(!state.Killed("X", true) && state.Credit.Count == 0);
Require(!state.Killed("A", true) && !state.Killed("A", true) && state.Credit.Count == 1);
Require(!state.Killed("B", true) && !state.Killed("C", true));
Require(!state.Killed("D", false) && state.Remaining == 0);
Require(state.Killed("D", true) && state.Remaining == 3);
Require(!state.Killed("D", true));
state.Begin(false);
Require(state.Remaining == 3 && !state.Revenge);
for (int i = 2; i >= 0; i--)
{
    state = new Operation(state.Remaining);
    state.Begin(true);
    Require(state.Revenge && state.Remaining == i+1);
    Require(!state.ConfirmArrival(3) && state.Remaining == i+1);
    Require(state.ConfirmArrival(4) && !state.ConfirmArrival(4) && state.Remaining == i);
    state.Roster.UnionWith(roster);
    foreach (var key in roster)
        Require(!state.Killed(key, true));
    Require(state.Remaining == i);
}
state.Begin(true);
Require(!state.Revenge && state.Remaining == 0 && state.Roster.Count == 0 && state.Credit.Count == 0);
Require(Operation.Fabric(true, false, false, true, 25));
Require(!Operation.Fabric(true, false, true, true, 19));
Require(!Operation.Fabric(true, true, true, true, 25.1f));
Require(!Operation.Fabric(true, true, true, false, 19));
Require(Operation.Fabric(false, true, true, true, 10));
string[] guns = { "606587252535c57a13424cfd", "606587252535c57a13424cfd", "674fe9a75e51f1c47c04ec23", "64637076203536ad5600c990" };
for (int j = 0; j < 4; j++)
{
    var rows = Recipes.For(j);
    Require(rows[0].tpl == guns[j] && rows[0].parent == -1);
    Require(rows.Select((row, i) => Rack.Key(row.tpl) && row.parent < i && (i == 0 || row.parent >= 0)).All(v => v));
    Require(rows.Select(row => (row.parent, row.slot)).Distinct().Count() == rows.Length);
    Require(rows.Count(x => x.slot == "mod_magazine") == 1);
    Require(!rows.Any(x => x.slot.Contains("tactical") || x.slot.Contains("flashlight")));
    Require(rows.Any(x => x.slot == "mod_scope"));
}
Require(Recipes.For(2).Single(x => x.slot == "mod_magazine").tpl == "674fe8f6f34d761ab8020cc8");

// Raid-level tests. The fourth death lifts the cordon regardless of who killed the squad.
Require(Enumerable.Range(0, 4).Count(Kit.CarriesTag) == 1 && Kit.CarriesTag(0));
Require(Kit.Tag == Kit.Id(8) && Kit.Tag != Kit.Thermal);
Require(Operation.Key("123", "xx") == "123");
Require(Operation.Key("../a", id) == id && Operation.Key("0", id) == id);
Require(Operation.Key(null, "../b") == null);
Require(Operation.Roll(true, 0, 1) && Operation.Roll(false, 100, .999));
Require(!Operation.Roll(false, 0, 0) && !Operation.Roll(false, 40, .4) && Operation.Roll(false, 40, .3999));
foreach (var wave in new[] { 0, 1, 2, 3 })
{
    var op = new Operation(wave);
    op.Begin(true);
    op.Roster.UnionWith(roster);
    Require(op.Stage == (wave == 0 ? 0 : 4 - wave) && op.Remaining == wave);
    Require(op.ConfirmArrival(4) == (wave > 0));
    Require(op.Report(true, true).Contains(op.Remaining.ToString()));
    Require(op.Report(false, true).Contains(op.Remaining.ToString()));
    Require(!op.Opponent("") && !op.Opponent("A") && !op.Opponent("D"));
    Require(op.Opponent("scav") && op.Opponent("boss") && op.Opponent("bear") && op.Opponent("usec") && op.Opponent("player"));
    var gate = new Cordon();
    Require(!gate.Start(null, 4, 0) && !gate.Start("A", 3, 0) && !gate.Start("A", 4, 4));
    Require(gate.Start("Gate 3", 4, 0) && !gate.Start("Gate 2", 4, 0));
    Require(!gate.Blocks("gate 3") && gate.Blocks("Gate 0"));
    Require(!gate.Blocks("Transit", true) && !gate.Visit("Gate 3"));
    Require(!gate.Remember("Gate 0") && gate.Visit("Gate 0") && gate.Remember("Gate 0"));
    Require(!gate.Visit("Gate 0") && !gate.Remember("Cellars"));
    Require(!op.Death("civilian") && !op.Eliminated);
    for (int k = 0; k < 4; k++)
    {
        Require(op.Death(roster[k]) && !op.Death(roster[k]));
        Require(!op.Killed(roster[k], k < 3));
        Require(gate.Release(op) == (k == 3));
        if (k < 3)
            Require(gate.Remember("Gate 0") && gate.Blocks("Cellars") && !gate.Blocks("Gate 3"));
        Require(gate.Closed == (k < 3));
    }
    Require(!gate.Remember("Gate 0") && !gate.Blocks("Gate 0") && op.Credit.Count == (wave == 0 ? 3 : 0));
    Require(op.Remaining == Math.Max(0, wave - 1));
}
var sweep = new Operation(0);
sweep.Begin(true);
sweep.Roster.UnionWith(roster);
foreach (var target in roster)
{
    sweep.Death(target);
    Require(sweep.Killed(target, true) == (target == "D"));
}
Require(sweep.Remaining == 3 && sweep.Eliminated);
for (int raid = 1; raid <= 4; raid++)
{
    sweep = new Operation(sweep.Remaining);
    sweep.Begin(true);
    Require(sweep.Stage == raid % 4 && sweep.Revenge == (raid < 4));
    Require(!sweep.Eliminated && sweep.Credit.Count == 0);
    Require(sweep.ConfirmArrival(4) == (raid < 4));
}
var choices = new List<(string, int, float)> { ("car", -1, 1), ("bunker", 1, 3), ("A", 0, 70), ("B", 0, 80), ("C", 0, 186) };
var outcomes = Enumerable.Range(0, 96).Select(i => Cordon.Choose(choices, new Random(i))).ToHashSet();
Require(outcomes.SetEquals(new[] { "A", "B" }));
Require(Cordon.Choose(new() { ("X", -1, 1), ("Y", 2, float.NaN) }, rng) == null);
Require(Cordon.Choose(new() { ("vent", 2, 3), ("power", 1, 100) }, rng) == "power");
Require(Cordon.Choose(new(), rng) == null);
var held = new Cordon();
var liveOne = new Operation(0);
liveOne.Begin(true);
liveOne.Roster.UnionWith(roster);
Require(held.Start("E", 4, 0));
Require(held.Visit("B") && held.Visit("A"));
foreach (var victim in roster.Take(3)) Require(liveOne.Death(victim));
Require(!held.Release(liveOne) && held.Closed);
Require(!liveOne.Death("bad") && !liveOne.Death("A") && !held.Release(liveOne));
Require(!held.Reselect(null) && held.OpenExit == "E");
Require(held.Reselect("A") && held.OpenExit == "A" && !held.Remember("A") && held.Remember("B") && held.Blocks("E"));
Require(!held.Release(liveOne) && held.Closed);
Require(liveOne.Death("D") && held.Release(liveOne) && !held.Closed);
Require(held.Start("E", 4, 0) && held.Release(new Operation(0), true));
var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
var partNos = new HashSet<int>();
foreach (bool helmet in new[] { true, false })
    for (int zone = 0; zone < (helmet ? 5 : 15); zone++)
    {
        Require(Protection.Part(helmet, zone, true) != Protection.Part(helmet, zone, false));
        foreach (bool liner in helmet ? new[] { false } : new[] { true, false })
        {
            var num = Protection.Number(helmet, zone, liner);
            Require(partNos.Add(num));
            Require(keys.Add(Protection.Socket(helmet, zone, liner)));
            Require(helmet ? num == 10 + zone : num == 20 + zone * 2 + (liner ? 1 : 0));
            if (!helmet)
                Require((num ^ 1) == Protection.Number(false, zone, !liner));
        }
    }
Require(partNos.Count == 35 && keys.Count == 35);
Require(Protection.Mark(Protection.Points(0)) == 2);
Require(Protection.Mark(Protection.Points(2500)) == 0);
Require(Protection.Mark(Protection.Points(25000)) == 0);
Require(Protection.Mark(Protection.Points(1800)) == 1);
Require(Protection.Mark(Protection.Points(1250)) == 2);
Require(Protection.Mark(Protection.Points(1250.1f)) == 1);
Require(Protection.Mark(Protection.Missing) == 0 && Protection.Mark(Protection.Unknown) == 0);
Require(Protection.Points(float.NaN) == Protection.Unknown && Protection.Points(float.PositiveInfinity) == Protection.Unknown);
Require(Protection.Value(0, true) == "0" && Protection.Value(Protection.Missing, false) == "empty");
var entries = Enumerable.Range(1, 8).Concat(Enumerable.Range(10, 5)).Concat(Enumerable.Range(20, 30)).Concat(Enumerable.Range(60, 3)).ToList();
Require(entries.Count == 46);
foreach (var ru in new[] { true, false })
{
    var desc = new HashSet<string>();
    foreach (var num in entries)
    {
        var text = Archive.Description(num, ru);
        Require(desc.Add(text) && text.Length > 95);
        Require(text.Any(c => c >= 'А' && c <= 'я') == ru);
        if (num >= 20 && num < 50)
            Require(text.Contains(Protection.Part(false, (num - 20) / 2, ru)));
    }
    Require(desc.Count == 46);
}
Console.WriteLine(n + " independent logic checks passed");
