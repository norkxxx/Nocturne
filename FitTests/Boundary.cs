// Test doubles for the inventory, camera, transforms and pointer surface.
// No game binaries or Unity runtime are required. Rotations here are around Z.
using UnityEngine;
using EFT.InventoryLogic;
using EFT.UI.WeaponModding;
namespace UnityEngine {
    public class Obj { public static implicit operator bool(Obj o)=>o!=null; }
    public record struct Vector3(float x,float y,float z) {
        public static Vector3 operator-(Vector3 a)=>a*(-1);
        public static Vector3 operator+(Vector3 a,Vector3 b)=>new(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator*(Vector3 a,float f)=>new(a.x*f,a.y*f,a.z*f);
        public float sqrMagnitude=>x*x+y*y+z*z;
        public Vector3 normalized=>this*(1/MathF.Sqrt(sqrMagnitude));
        public Vector3 Turn(float r)=>new(x*MathF.Cos(r)-y*MathF.Sin(r),y*MathF.Cos(r)+x*MathF.Sin(r),z);
    }
    public class GameObject:Obj {
        public bool activeInHierarchy=true;
        public Transform transform;
        internal object asset;
        public GameObject(Transform parent=null){transform=new RectTransform(this);transform.parent=parent;parent?.children.Add(transform);}
        public void GetComponentsInChildren<T>(bool inactive,List<T> result){
            if(asset is T match)result.Add(match);
            foreach(var child in transform.children)child.gameObject.GetComponentsInChildren(inactive,result);
        }
    }
    public class Transform(GameObject go):Obj {
        public readonly GameObject gameObject=go;
        public Transform parent;
        public List<Transform> children=new();
        public int childCount=>children.Count;
        public Transform GetChild(int i)=>children[i];
        public T GetComponent<T>() where T:class=>gameObject.asset as T;
        public float turn;
        public Vector3 localPosition;
        public Vector3 up=>TransformVector(new(0,1,0));
        public Vector3 right=>TransformVector(new(1,0,0));
        public Vector3 TransformVector(Vector3 v)=>parent==null?v.Turn(turn):parent.TransformVector(v.Turn(turn));
        public Vector3 InverseTransformVector(Vector3 v)=>(parent==null?v:parent.InverseTransformVector(v)).Turn(-turn);
        public bool IsChildOf(Transform root)=>this==root||parent!=null&&parent.IsChildOf(root);
    }
    public class RectTransform(GameObject go):Transform(go) { public (int width,int height) rect=>(66,66); }
    public class Camera:Obj {
        public Transform transform=new GameObject().transform;
        public static event Action<Camera> onPreCull,onPostRender;
        public void Begin()=>onPreCull?.Invoke(this);
        public void End()=>onPostRender?.Invoke(this);
    }
    public static class Application {public static bool isFocused=true;public static Action onBeforeRender;}
    public static class Time {public static float unscaledTime;}
    public enum KeyCode{LeftAlt,RightAlt,LeftShift,RightShift,Escape}
    public static class Input {public static bool down;public static bool GetKey(KeyCode k)=>false;
        public static bool GetKeyDown(KeyCode k)=>false;public static bool GetMouseButton(int n)=>down;}
}
namespace HarmonyLib { static class AccessTools {public static System.Reflection.FieldInfo Field(Type t,string n)=>t.GetField(n);}}
namespace EFT.AssetsManager {public class AssetPoolObject:Obj {public ContainerCollectionView ContainerCollectionView;}}
public class ContainerCollectionView {
    public class SlotView {public Transform ItemView,Bone;public Item Item;}
    public Dictionary<object,SlotView> ContainerBones=new();
}
namespace EFT.InventoryLogic {
    public class Slot {public Item ParentItem,ContainedItem;public string ID;public bool Deleted,Locked;}
    public class Address{public Slot Container;}
    public class Template{public string _name;}
    public class Item{public string StringTemplateId,Id;public Address CurrentAddress;public Template Template=new();public bool QuestItem;}
    public class Mod:Item{}
    public class Weapon:Item{public Slot[] Slots,AllSlots;public int RefreshCount;public void RaiseRefreshEvent(bool icon,bool mag){if(icon&&!mag)RefreshCount++;}}
}
namespace EFT {
    public static class Localized {public static string LocalizedShortName(this Item m)=>m.Template._name;}
    public class Player:Obj {
        public class FirearmController {public ContainerCollectionView CCV;public Weapon Weapon;public Transform WeaponRoot;}
        public object HandsController;
        public class Bones:Obj {public Transform LeftPalm=new GameObject().transform,RightPalm=new GameObject().transform;}
        public Bones PlayerBones=new();
    }
}
namespace EFT.UI.WeaponModding {
    public class WeaponPreview:Obj {public Camera WeaponPreviewCamera=new();public GameObject _originalObject;public Transform _positionedObject;public Item _currentItem;}
    public class ModdingScreenSlotView:Obj {public Transform transform=new GameObject().transform;public Transform _modBone;public Slot _slot;}
}
namespace EFT.UI {
    public interface IItemObserverScreen {}
    public class EditBuildScreen:Obj,IItemObserverScreen {
        public WeaponPreview _weaponPreview=new();
        public Item _itemBody;public Builds.WeaponBuild _selectedBuild;
        public Item Item;public Dictionary<Transform,ModdingScreenSlotView> ModIcons=new();
        public Transform transform=new GameObject().transform;
        public T GetComponentInChildren<T>(bool b) where T:class=>_weaponPreview as T;
    }
}
namespace Nocturne {
    static class SocketCatalog{public static string Key(string s)=>s;}
    internal sealed class FitPanel {
        public bool Valid=true,Visible,Expanded;
        public FitPanel(RectTransform parent,bool ru,Action<int> act,Action<int> down,Action up){}
        public void Offer(RectTransform r){Visible=true;}
        public void Close(){Visible=Expanded=false;}
        public void Dispose()=>Close();
        public void Expand(string n,bool b)=>Expanded=true;
        public void Error()=>throw new Exception("save failure");
        public void Mode(bool b){}
        public bool Follow()=>true;
    }
}

namespace EFT{public record struct MongoID(string Id){public override string ToString()=>Id;}}
namespace Comfort.Common{public interface IResult{bool Succeed{get;}}}
namespace EFT.UI.Builds{
    public class WeaponBuildsStorage{}
    public class WeaponBuild{public Item Item;public MongoID Id;public bool FromPreset;}
}
namespace Nocturne{
    static class Rack{public static bool Key(string k)=>k?.Length==24&&k.All(Uri.IsHexDigit);}
}
namespace UnityEngine{public class Sprite{}}
public class ItemIcon{}
public class PreviewPivot{}
public class IconCreatorBase<T,U>{ public delegate Task<Sprite> SpriteFactory(GameObject model,PreviewPivot pivot); }
