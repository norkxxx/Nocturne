public enum EBodyPart {Head,Chest,Stomach,LeftArm,RightArm,LeftLeg,RightLeg,Common}
public enum EBodyPartColliderType {
    None=-1,HeadCommon=0,RibcageUp=1,Pelvis=3,LeftUpperArm,LeftForearm,RightUpperArm,RightForearm,
    LeftThigh,LeftCalf,RightThigh,RightCalf,ParietalHead,BackHead,Ears,Eyes,Jaw,NeckFront,NeckBack,
    RightSideChestUp,LeftSideChestUp,SpineTop,SpineDown,PelvisBack,RightSideChestDown,LeftSideChestDown,RibcageLow}
public enum EArmorPlateCollider { Plate_Granit_SAPI_chest }
namespace EFT {
    public enum EDamageType {Bullet,Blunt,Explosion,GrenadeFragment,Flame,Fall,HeavyBleeding,Melee}
}
namespace EFT.InventoryLogic {
    public enum EquipmentSlot {Headwear,ArmorVest}
    public class Item {
        public string StringTemplateId;
        public List<object> Components=new();
        public Dictionary<string,Slot> Slots=new();
    }
    public class InventoryEquipment {
        public Slot[] slots=[new(),new()];
        public Slot GetSlot(EquipmentSlot slot)=>slots[(int)slot];
    }
    public class Slot { public Item ContainedItem; }
    public class RepairableComponent { public float Durability=2500; }
    public class ArmorComponent { public RepairableComponent Repairable=new(); }
}
namespace EFT.Ballistics {
    public struct DamageInfo {
        public EDamageType DamageType;
        public EBodyPartColliderType BodyPartColliderType;
        public EBodyPart? OverDamageFrom;
        public int? BlockedBy,DeflectedBy;
        public float Damage,HeavyBleedingDelta,LightBleedingDelta,PenetrationPower;
        public bool BleedBlock;
        public string SourceId;
    }
}
namespace EFT.HealthSystem {
    public class ActiveHealthController {
        public (float Current, float Maximum) GetBodyPartHealth(EBodyPart part,bool rounded) {
            float hp=part==EBodyPart.Head?35:part==EBodyPart.Chest?85:65;
            return (hp,hp);
        }
    }
}
namespace Nocturne {
    using EFT.InventoryLogic;
    static class Condition {
        public static string Helmet=Kit.Id(1),Chest=Kit.Id(2);
        public static Slot Zone(Item carrier,int zone,bool soft)=>carrier.Slots.GetValueOrDefault(Protection.Socket(carrier.StringTemplateId==Helmet,zone,soft));
    }
    public partial class Plugin {
        static bool OurHealth(EFT.HealthSystem.ActiveHealthController h)=>ReferenceEquals(local.ActiveHealthController,h);
    }
}
