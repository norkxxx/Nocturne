using System;
namespace Nocturne
{
    // No nicknames, address guesses or substring checks. A local host can run Fika too.
    internal static class SessionPolicy
    {
        internal const string Core = "com.fika.core", Headless = "com.fika.headless";
        internal const string Solo = "{\"result\":\"noc-solo-v1\"}";
        internal const string Locked = "{\"result\":\"noc-locked\"}";
        internal static bool IsHeadless(string id) =>
            string.Equals(id, Headless, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(id, "Fika.Headless", StringComparison.OrdinalIgnoreCase);
        internal static bool IsFika(string id) => IsHeadless(id) ||
            string.Equals(id, Core, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(id, "Fika.Core", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(id, "Fika", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(id, "FikaServer", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(id, "Fika.Server", StringComparison.OrdinalIgnoreCase);
        internal static bool Permit(bool localLock, string reply) =>
            !localLock && string.Equals(reply?.Trim(), Solo, StringComparison.Ordinal);
    }

    internal static class Kit
    {
        public const string Prefix = "694ecc00aaf0b9a70000";
        public const int Helmet = 1, Armor = 2, Rig = 3, Pack = 4, Quad = 5;
        public static string Id(int n) => Prefix + n.ToString("x4");
        public static readonly string Thermal = Id(Quad);
        public const int Clearance = 8;
        public static readonly string Tag = Id(Clearance);
        public static bool CarriesTag(int role) => role == 0;
        public const int Strength = 2500;
        public enum Path
        {
            Clear, Glass, Cloth, Blocked
        }
        public static Path Merge(Path a, Path b) => a > b ? a : b;
        public static float Opacity(Path p) => p == Path.Clear ? .86f : p == Path.Glass ? .52f : p == Path.Cloth ? .24f : 0;
    }
}

namespace Nocturne
{
    // Stable indexes are shared by the merchant, N.O.C. loadout and client inspection.
    internal static class Protection
    {
        public static readonly string[] Head = { "Helmet_top", "Helmet_back", "helmet_eyes", "helmet_jaw", "Helmet_ears" };
        public static readonly string[] Soft = { "Soft_armor_front", "Soft_armor_back", "Soft_armor_left", "soft_armor_right", "Collar", "Shoulder_l", "Shoulder_r", "Groin", "N4_LeftForearm", "N4_RightForearm", "N4_LeftThigh", "N4_RightThigh", "N4_LeftCalf", "N4_RightCalf", "N4_PelvisBack" };
        public static readonly string[] Hard = { "Front_plate", "Back_plate", "Left_side_plate", "Right_side_plate" };
        static readonly string[] HeadRu = { "Макушка", "Затылок", "Визор", "Челюсть", "Уши" };
        static readonly string[] HeadEn = { "Crown", "Nape", "Visor", "Jaw", "Ears" };
        static readonly string[] BodyRu = { "Грудь", "Спина", "Левый бок", "Правый бок", "Ворот", "Левое плечо", "Правое плечо", "Напашник", "Левый наруч", "Правый наруч", "Левое бедро", "Правое бедро", "Левая голень", "Правая голень", "Пятиточечник" };
        static readonly string[] BodyEn = { "Chest", "Back", "Left flank", "Right flank", "Collar", "Left shoulder", "Right shoulder", "Groin", "Left forearm", "Right forearm", "Left thigh", "Right thigh", "Left shin", "Right shin", "Rear pelvis" };
        public static readonly string[] HeadHits = { "ParietalHead", "BackHead", "Eyes", "Jaw HeadCommon", "Ears" };
        public static readonly string[] BodyHits = { "RibcageLow RibcageUp", "SpineDown SpineTop", "LeftSideChestDown LeftSideChestUp", "RightSideChestDown RightSideChestUp", "NeckFront NeckBack", "LeftUpperArm", "RightUpperArm", "Pelvis", "LeftForearm", "RightForearm", "LeftThigh", "RightThigh", "LeftCalf", "RightCalf", "PelvisBack" };
        public static readonly string[] PlateHits = { "Plate_Granit_SAPI_chest", "Plate_Granit_SAPI_back", "Plate_Granit_SSAPI_side_left_high Plate_Granit_SSAPI_side_left_low", "Plate_Granit_SSAPI_side_right_high Plate_Granit_SSAPI_side_right_low" };
        public static string Part(bool helmet, int zone, bool ru) => (helmet ? (ru ? HeadRu : HeadEn) : (ru ? BodyRu : BodyEn))[zone];
        static readonly string[] Sockets = Array.ConvertAll(Soft, s => "N6_" + s);
        public static string Socket(bool helmet, int zone, bool liner) => helmet ? Head[zone] : liner ? Soft[zone] : zone < 4 ? Hard[zone] : Sockets[zone];
        public static int Number(bool helmet, int zone, bool liner) => helmet ? 10 + zone : 20 + zone * 2 + (liner ? 1 : 0);
        // Missing and unreadable are distinct. Neither should be presented as a fresh part.
        public const int Missing = -1, Unknown = -2;
        public static int Points(float value) => float.IsNaN(value) || float.IsInfinity(value) ? Unknown : Math.Max(0, Math.Min(Kit.Strength, (int)Math.Ceiling(Math.Min(Kit.Strength, Math.Max(0, value)))));
        public static int Mark(int points) => points < 0 || points >= Kit.Strength ? 0 : points <= Kit.Strength / 2 ? 2 : 1;
        public static string Value(int value, bool ru) => value == Missing ? (ru ? "нет" : "empty") : value < 0 ? "?" : value.ToString();
    }
}
