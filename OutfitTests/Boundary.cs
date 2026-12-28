using EFT;
using EFT.InventoryLogic;
using UnityEngine;
namespace EFT.AssetsManager{public class AssetPoolObject:Component{}}
namespace HarmonyLib { public static class AccessTools {public static System.Reflection.MethodInfo Method(Type t,string n)=>t.GetMethod(n);public static System.Reflection.FieldInfo Field(Type t,string n)=>t.GetField(n);}}
namespace EFT.InventoryLogic
{
    public class Item{public string StringTemplateId;public List<object> Components=new();}
    public class Slot{public string ID;public Item ContainedItem;}
    public class CompoundItem:Item{public Slot[] Slots;}
    public class TogglableComponent{public bool On=true;}
    public class ThermalVisionComponent{public TogglableComponent Togglable=new();}
    public class NightVisionComponent{public TogglableComponent Togglable=new();}
    public enum EquipmentSlot{ArmorVest,Headwear,TacticalVest,Backpack}
    public class Equipment{public Dictionary<EquipmentSlot,Slot> slots=new();public Slot GetSlot(EquipmentSlot s)=>slots.GetValueOrDefault(s);}
}
namespace EFT
{
    public enum EPointOfView{FirstPerson,ThirdPerson}
    public enum EBodyModelPart{Hands,Feet,Body,Head}
    public class Skin:Component{public Renderer[] renderers;public Renderer[] GetRenderers()=>renderers;}
    public class Skeleton:Component{public Dictionary<string,Transform> Bones=new();}
    public class Joint{public Transform Original;}
    public class Part:Component{public Component Collider;public string BodyPartColliderType;}
    public class Bones:Component{public Joint Head,Spine3,Pelvis,Ribcage,LeftThigh1,RightThigh1,LeftShoulder,RightShoulder;public Part[] BodyPartColliders;}
    public class View{public GameObject Model;}
    public class Player:Component { public Vector3 LookDirection=Vector3.forward; }
    public class PlayerBody:Component{
        public class ViewPoint{public EPointOfView Value;}
        public ViewPoint PointOfView;
        public Skeleton SkeletonHands,SkeletonRootJoint;
        public Transform MeshTransform;
        public Equipment Equipment=new();
        public Bones PlayerBones;
        public Dictionary<EBodyModelPart,Skin> BodySkins=new();
        public Dictionary<EBodyModelPart,string> BodyCustomization=new();
        public Dictionary<Item,View> views=new();
        public View GetSlotViewByItem(Item i)=>views.GetValueOrDefault(i);
    }
}
namespace Nocturne
{
    public partial class Plugin:MonoBehaviour{
        static Plugin app=new();
        public class Log{ public void LogWarning(string s)=>throw new Exception(s);}
        public Log Logger=new();
        public static void Preview(Item i,GameObject g,EFT.UI.WeaponModding.WeaponPreview view=null)=>InspectReady(g,i,view);
        public static Transform Mark(Slot slot, CompoundItem i,Transform bone){InspectPin(slot,i,ref bone);return bone;}
        public static PlayerBody Confirmed;
        internal static bool ExtendedLod {get;set;}
        internal static float distance2;
        internal static float scopeFactor=1;
        internal static float DistanceSquared(PlayerBody b,out float zoom){zoom=scopeFactor;return distance2;}
        internal static bool SquadBody(PlayerBody body) => ReferenceEquals(body,Confirmed);
        public static void FitBody(PlayerBody body)=>Refit(body);
        Sprite ReadSprite(int tile,int key,int w,int h)=>tile==3 && w==384 && h==384?new Sprite():null;
        public static void Compact(EFT.UI.ItemSpecificationPanel panel,Item item)=>ShowPackPanel(panel,item);
        public static void Filter(EFT.UI.WeaponModding.ModdingScreenSlotView slot,CompoundItem item)=>ShroudHint(slot,new Slot{ID="mod_nvg"},item);
    }
    public sealed class HandLifetime:MonoBehaviour {internal void SelectLevel(int level){}}
    internal static partial class Gallery{
        static Material badgeMat;
        static Texture2D badgeFace;
        static void Remember(string id,Vector3[] v,Vector3[] n,Vector2[] uv,int[] tri,int lod,Vector2[] contact){}
        static void ClearHands(){}
        internal static int Count=>meshes.Count;
    }
    public sealed partial class Shell{
        Item source; float at;
        List<string> wear=new();
        void RegisterDamage(string name, GameObject go,int n=-1)=>wear.Add(name);
        void UpdateDamage(){if(at>1)at=0;}
        public void Step()=>LateUpdate();
    }
    public sealed partial class Tailor{
        sealed class Arm{public bool IsValid=>true;public void Place(){}}
        readonly List<Arm> arms=new();
        void AttachHand(JointMap m,bool left,bool first,int worn){}
        public void Step()=>LateUpdate();
    }
}

namespace EFT.UI.WeaponModding{
    public class WeaponPreview:Component{public Transform Rotator;public Camera WeaponPreviewCamera;public Item _currentItem; public GameObject _originalObject;}
    public class ModdingScreenSlotView:Component{public int clears;public void ClearFilters()=>clears++;}
}

namespace EFT.UI{
    public class CameraImage:Component{}
    public class ItemSpecificationPanel:Component{public WeaponModding.WeaponPreview _weaponPreview;public CameraImage _cameraImage;}
}
namespace UnityEngine.UI{
    public class Image:Component{public RectTransform rectTransform=>GetComponent<RectTransform>();public bool raycastTarget,preserveAspect,enabled;public Sprite sprite;}
}
