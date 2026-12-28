using System;
using System.Text;
namespace Nocturne
{
    // Normalise only when a skin or skeleton changes, never during the animation update.
    internal static class JointNames
    {
        public static string Key(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            int start = Math.Max(raw.LastIndexOf(':'), raw.LastIndexOf('/')) + 1;
            var b = new StringBuilder();
            for (int i = start; i < raw.Length; i++)
                if (char.IsLetterOrDigit(raw[i])) b.Append(char.ToLowerInvariant(raw[i]));
            string n = b.ToString();
            foreach (var prefix in new[] { "mixamorig", "bip001", "bip01", "basehuman", "human" })
                if (n.StartsWith(prefix, StringComparison.Ordinal)) { n = n.Substring(prefix.Length); break; }
            switch (n)
            {
                case "pelvis": case "hips": return "pelvis";
                case "spine3": case "upperchest": return "spine3";
                case "spine2": case "chest": case "ribcage": return "chest";
                case "head": return "head";
            }
            if (n.StartsWith("left", StringComparison.Ordinal)) n = "l" + n.Substring(4);
            if (n.StartsWith("right", StringComparison.Ordinal)) n = "r" + n.Substring(5);
            if (n.Length < 2) return "";
            string side = n.Substring(0, 1);
            if (side != "l" && side != "r") return "";
            string k = n.Substring(1);
            if (k.StartsWith("hand",StringComparison.Ordinal) && k.Length > 4) k = k.Substring(4);
            if (k.StartsWith("palm",StringComparison.Ordinal) && k.Length > 4) k = k.Substring(4);
            switch (k)
            {
                case "upperarm": case "upperarm1": case "arm": return side + "arm";
                case "shoulder": case "collarbone": case "clavicle": return side + "shoulder";
                case "thigh": case "thigh1": case "upleg": case "upperleg": return side + "thigh";
                case "leg": return side + "calf";
                case "palm": case "hand": case "wrist": return side + "palm";
                case "forearm1": case "forearm": case "lowerarm": case "elbow": return side + "elbow";
                case "forearm2": case "lowerarmtwist": return side + "twist";
                case "foot": case "ankle": return side + "foot";
                case "toe": case "toes": case "toe0": case "toebase": case "toe1": return side + "toe";
                case "calf": case "calf1": case "shin": case "lowerleg": case "knee": return side + "calf";
            }
            if (k.StartsWith("finger",StringComparison.Ordinal) && k.Length >= 7 && k.Length <= 8 && k[6] >= '0' && k[6] <= '4')
            {
                int bone = k.Length == 7 ? 1 : k[7] - '0' + 1;
                return bone >= 1 && bone <= 4 ? side + Fingers[k[6] - '0'] + bone : "";
            }
            k = k.Replace("finger","").Replace("pinky","little").Replace("pinkie","little")
                .Replace("small","little").Replace("pointer","index").Replace("wedding","ring")
                .Replace("proximal","1").Replace("intermediate","2").Replace("distal","3").Replace("end","4");
            foreach (string digit in Fingers)
            {
                if (!k.StartsWith(digit, StringComparison.Ordinal)) continue;
                if (int.TryParse(k.Substring(digit.Length), out int num) && num >= 0 && num <= 4) return side + digit + num;
            }
            return "";
        }
        // Sleeves and gloves belong to Body, boots belong to Feet. Third-person armour lives in Shell.
        public static int Outfit(bool first, bool top, bool lower, bool plate)
            => (top ? 1 : 0) | (!first && lower ? 2 : 0) | (first && plate ? 4 : 0);
        public static int FirstJoint(bool zero,bool three) => zero && !three ? 0 : 1;
        public static readonly string[] Fingers = { "thumb","index","middle","ring","little" };
    }
}
