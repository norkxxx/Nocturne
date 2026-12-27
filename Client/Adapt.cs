using EFT;
using EFT.InventoryLogic;
using System;
using System.Collections.Generic;
namespace Nocturne
{
    public partial class Plugin
    {
        static readonly HashSet<string> inserts = InsertIds();
        static HashSet<string> InsertIds()
        {
            var ids = new HashSet<string>();
            for (int i = 10; i < 15; i++)
                ids.Add(Kit.Id(i));
            for (int i = 20; i < 50; i++)
                ids.Add(Kit.Id(i));
            return ids;
        }
        static bool Foreign(ArmorComponent armor, ArmorSlot slot)
        {
            var parent = slot?.ParentItem?.StringTemplateId;
            return parent != null && !parent.StartsWith(Kit.Prefix, StringComparison.Ordinal) && inserts.Contains(armor?.Item?.StringTemplateId);
        }
        // The target carrier determines actual masks. Never extend Korund to SAPI, left to right, etc.
        static void AdaptBody(ArmorComponent __instance, ArmorSlot __0, ref IEnumerable<EBodyPartColliderType> __result)
        {
            if (Foreign(__instance, __0))
                __result = __0.ArmorColliders ?? Array.Empty<EBodyPartColliderType>();
        }
        static void AdaptPlates(ArmorComponent __instance, ArmorSlot __0, ref EArmorPlateCollider __result)
        {
            if (Foreign(__instance, __0))
                __result = __0.ArmorPlateColliderMask;
        }
    }
}
