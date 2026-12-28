using EFT;
using EFT.Ballistics;
namespace Nocturne
{
    public partial class Plugin
    {
        static void Cloth(Player __instance, ref DamageInfo __0, EBodyPart __1, EBodyPartColliderType __2)
        {
            if (!Active || !__instance || __0.Damage <= 0 || (__0.DamageType != EDamageType.Bullet && __0.DamageType != EDamageType.GrenadeFragment))
                return;
            // Preserve the actual contact for health callbacks that otherwise only carry the body part.
            if (__2!=EBodyPartColliderType.None && app.squadGuard.Value && Member(app.mission,__instance,out _))
                __0.BodyPartColliderType=__2;
            if (ReferenceEquals(__instance, local) && !app.fabric.Value) return;
            var parts = __instance.Profile?.Customization;
            if (parts == null)
                return;
            bool bottom = __1 == EBodyPart.LeftLeg || __1 == EBodyPart.RightLeg;
            bool zone = bottom || __1 == EBodyPart.Chest || __1 == EBodyPart.Stomach || __1 == EBodyPart.LeftArm || __1 == EBodyPart.RightArm;
            if (!zone || !parts.TryGetValue(bottom ? EBodyModelPart.Feet : EBodyModelPart.Body, out var key))
                return;
            bool worn = key.ToString() == (bottom ? pants : shirt);
            if (!Operation.Fabric(worn, worn, bottom, zone, __0.PenetrationPower))
                return;
            __0.Damage *= .055f;
            __0.HeavyBleedingDelta = -1;
            __0.LightBleedingDelta = -1;
        }
    }
}
