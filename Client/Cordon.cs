using System;
using System.Collections.Generic;
namespace Nocturne
{
    // IDs are local to one raid. This never changes the map or any global exit states.
    internal sealed class Cordon
    {
        readonly HashSet<string> visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public string OpenExit
        {
            get; private set;
        }
        public bool Closed => !string.IsNullOrEmpty(OpenExit);
        public bool Start(string exit, int registered, int dead)
        {
            if (Closed || registered != 4 || dead >= 4 || string.IsNullOrWhiteSpace(exit))
                return false;
            OpenExit = exit;
            return true;
        }
        public bool Blocks(string key, bool transit = false) => Closed && !transit && !string.IsNullOrEmpty(key) && !string.Equals(key, OpenExit, StringComparison.OrdinalIgnoreCase);
        public bool Visit(string key) => Blocks(key) && visited.Add(key);
        public bool Remember(string key) => Blocks(key) && visited.Contains(key);
        public bool Reselect(string replacement)
        {
            if (!Closed || string.IsNullOrWhiteSpace(replacement) || string.Equals(replacement, OpenExit, StringComparison.OrdinalIgnoreCase))
                return false;
            OpenExit = replacement;
            visited.Remove(replacement);
            return true;
        }
        public bool Release(Operation state, bool leaving = false)
        {
            if (!leaving && !state.Eliminated)
                return false;
            OpenExit = null;
            visited.Clear();
            return true;
        }
        public static string Choose(List<(string key, int rank, float distance)> exits, Random random)
        {
            int best = 99;
            float near = float.PositiveInfinity;
            foreach (var e in exits)
            {
                if (string.IsNullOrWhiteSpace(e.key) || e.rank < 0 || e.rank > 2 || !(e.distance >= 0 && e.distance < 100000))
                    continue;
                if (e.rank < best)
                {
                    best = e.rank;
                    near = e.distance;
                }
                else if (e.rank == best && e.distance < near)
                    near = e.distance;
            }
            if (best == 99)
                return null;
            // Keep the draw close to the group, even on large maps.
            var choices = new List<string>();
            foreach (var e in exits)
                if (e.rank == best && e.distance >= 0 && e.distance <= near + Math.Max(25, near * .22f) &&
                   !string.IsNullOrWhiteSpace(e.key) && !choices.Contains(e.key))
                    choices.Add(e.key);
            return choices.Count > 0 ? choices[random.Next(choices.Count)] : null;
        }
    }
}
