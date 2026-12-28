using System;
using System.Collections.Generic;
namespace Nocturne
{
    internal sealed class Operation
    {
        static readonly Dictionary<string, string> Aliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase){
            {"56f40101d2720b2a4d8b45d6","bigmap"},
            {"56db0b3bd2720bb0678b4567","develop"},
            {"55f2d3fd4bdc2d5f408b4567","factory4_day"},
            {"59fc81d786f774390775787e","factory4_night"},
            {"599319c986f7740dca3070a6","hideout"},
            {"5714dbc024597771384a510d","interchange"},
            {"5b0fc42d86f7744a585f9105","laboratory"},
            {"6733700029c367a3d40b02af","labyrinth"},
            {"5704e4dad2720bb55b8b4567","lighthouse"},
            {"5704e64ad2720bb55b8b456e","privatearea"},
            {"5704e5fad2720bc05b8b4567","rezervbase"},
            {"rezervbase","rezervbase"},{"reservbase","rezervbase"},{"reserve","rezervbase"},{"rezerv","rezervbase"},
            {"653e6760052c01c1c805532f","sandbox"},
            {"65b8d6f5cdde2479cb2a3125","sandbox_high"},
            {"5704e554d2720bac5b8b456e","shoreline"},
            {"5714dc342459777137212e0b","suburbs"},
            {"5714dc692459777137212e12","tarkovstreets"},
            {"5704e5a4d2720bb45b8b4567","terminal"},
            {"5704e47ed2720bb35b8b4568","town"},
            {"5704e3c2d2720bac5b8b4567","woods"}
        };
        public static string Map(string map)
        {
            var id = (map ?? "").Trim().Replace(" ", "");
            return Aliases.TryGetValue(id, out var name) ? name : id;
        }
        public static readonly Dictionary<string, int> Normal = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase){
            {"interchange",Standard(40)},{"sandbox",Standard(35)},{"sandbox_high",Standard(35)},{"shoreline",Standard(45)},{"laboratory",Standard(35)},{"factory4_day",Standard(20)},{"factory4_night",Standard(25)},{"rezervbase",Standard(40)}
        };
        static readonly HashSet<string> Exclude = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "hideout", "privatearea", "develop", "menu", "base" };
        public static bool Combat(string map) => !string.IsNullOrWhiteSpace(map) && !Exclude.Contains(Map(map));
        public static bool Resort(string name) => !string.IsNullOrEmpty(name) && name.StartsWith("ZoneSanatorium", StringComparison.OrdinalIgnoreCase);
        public static bool MaySpawn(string map, string zone, bool retaliation) => Combat(map) &&
            (retaliation || Normal.ContainsKey(map)) && (!string.Equals(map, "shoreline", StringComparison.OrdinalIgnoreCase) || retaliation || Resort(zone));
        public static int Standard(int originalMinutes) => Math.Min(30, Math.Max(0, originalMinutes - 10));
        public static int Response(int minSeconds, int maxSeconds, Random rng)
        {
            return rng.Next(Math.Min(minSeconds, maxSeconds), Math.Max(minSeconds, maxSeconds) + 1);
        }
        public readonly HashSet<string> Roster = new HashSet<string>(StringComparer.Ordinal);
        public readonly HashSet<string> Credit = new HashSet<string>(StringComparer.Ordinal);
        public readonly HashSet<string> Dead = new HashSet<string>(StringComparer.Ordinal);
        public bool Eliminated => Dead.Count == 4;
        public int Length {get; private set;}
        public int Stage {get;private set;}
        public int VoiceSlot => Stage>=1 && Stage<=3 ? Stage : 0;
        public void ClearFuture(){ Remaining=0; }
        public static string Key(string account, string fallback)
        {
            bool Valid(string s) => !string.IsNullOrEmpty(s) && s != "0" && s.Length <= 64 && Array.TrueForAll(s.ToCharArray(), char.IsLetterOrDigit);
            return Valid(account) ? account : Valid(fallback) ? fallback : null;
        }
        public string Report(bool ru, bool enabled)
        {
            var tail = ru ? "Осталось рейдов после текущего  " : "Sweep raids after this one  ";
            if (!Revenge || !ArrivalCounted)
                tail = ru ? "Осталось рейдов  " : "Sweep raids remaining  ";
            var status = Revenge ? (ru ? "Зачистка   " : "Sweep   ") + Stage + " / " + Length : Remaining > 0 ?
                (enabled ? (ru ? "Зачистка назначена" : "Sweep pending") : (ru ? "Зачистка приостановлена" : "Sweep paused")) :
                (ru ? "Зачистка не активна" : "Sweep inactive");
            return status + "\n" + tail + Remaining;
        }
        public static bool Roll(bool revenge, float percent, double value) => revenge || percent >= 100 || percent > 0 && value < percent * .01;
        public bool Opponent(string id) => !string.IsNullOrEmpty(id) && !Roster.Contains(id);
        public bool Death(string id) => Roster.Count == 4 && Roster.Contains(id) && Dead.Add(id);
        public bool Revenge
        {
            get; private set;
        }
        public int Remaining
        {
            get; private set;
        }
        public Operation(int saved, int length=3)
        {
            Length=Math.Max(1,Math.Min(12,length));
            Remaining = Math.Max(0, Math.Min(Length, saved));
        }
        public bool ArrivalCounted { get; private set; }
        // Only a full roster confirmed in this raid consumes a pending stage.
        public bool ConfirmArrival(int confirmed)
        {
            if (!Revenge || ArrivalCounted || confirmed != 4 || Remaining <= 0) return false;
            ArrivalCounted = true;
            Remaining--;
            return true;
        }
        public void Begin(bool enabled)
        {
            Revenge = enabled && Remaining > 0;
            ArrivalCounted = false;
            Stage = Revenge ? Length - Remaining + 1 : 0;
            Roster.Clear();
            Credit.Clear();
            Dead.Clear();
        }
        // A later manual group belongs to the same raid. Keep its stage, but never carry
        // kills, deaths or profile ids over to the next roster.
        public Operation NextGroup()
        {
            if (!Eliminated) throw new InvalidOperationException("NOC still active");
            return new Operation(Remaining, Length)
            {
                Stage=this.Stage, Revenge=this.Revenge, ArrivalCounted=this.ArrivalCounted
            };
        }
        public bool Killed(string target, bool byPlayer,int length=3)
        {
            if (Revenge || !byPlayer || Roster.Count != 4 || !Roster.Contains(target) || !Credit.Add(target) || Credit.Count != 4 || Remaining > 0)
                return false;
            Length=Math.Max(1,Math.Min(12,length));
            Remaining = Length;
            return true;
        }
        public static bool Fabric(bool upper, bool lower, bool legs, bool validBody, float power) => validBody && (legs ? lower : upper) && power <= 25f;
    }
}
