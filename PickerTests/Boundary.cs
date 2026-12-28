// Minimum non-rendering boundary for exercising the real picker, including its hook callbacks.
// Screen-space overlay, top-left root at (0, Screen.height), no rotation. No Unity runtime.
namespace HarmonyLib {
    static class AccessTools {
        public static System.Reflection.FieldInfo Field(Type t, string name) => t.GetField(name);
    }
}
namespace UnityEngine {
    public class Object {
        public static implicit operator bool(Object x) => x != null;
        public static void Destroy(GameObject go) {
            if (go.transform.Descendants().Any(v=>v.name.StartsWith("native")))
                throw new Exception("native object destroyed");
        }
    }
    public record struct Vector2(float x, float y) {
        public static Vector2 zero => default;
        public static Vector2 one => new(1,1);
        public static implicit operator Vector2(Vector3 v) => new(v.x,v.y);
        public static implicit operator Vector3(Vector2 v) => new(v.x,v.y,0);
    }
    public record struct Vector3(float x, float y, float z) {
        public static Vector3 one => new(1,1,1);
    }
    public record struct Rect(Vector2 center);
    public record struct Color(float r, float g, float b, float a);
    public class Component : Object {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public T GetComponent<T>() where T:class => GetComponents<T>().FirstOrDefault();
        public T[] GetComponents<T>() => gameObject.components.OfType<T>().ToArray();
        public T GetComponentInChildren<T>(bool includeInactive) where T:class =>
            GetComponent<T>() ?? transform.Descendants().Where(child=>includeInactive || child.activeInHierarchy)
                .Select(child=>child.transform.GetComponent<T>()).FirstOrDefault(c=>c!=null);
        public T GetComponentInParent<T>() where T:class => GetComponent<T>() ?? transform.parent?.GetComponentInParent<T>();
    }
    public class GameObject : Object {
        public readonly List<Component> components=new();
        public RectTransform transform;
        public bool activeSelf=true;
        public int layer;
        public readonly string name;
        public bool activeInHierarchy => activeSelf && (transform.parent==null || transform.parent.gameObject.activeInHierarchy);
        public GameObject(string n,params Type[] types) {name=n;transform=AddComponent<RectTransform>();}
        public T AddComponent<T>() where T:Component,new() {
            T obj=new(){gameObject=this};components.Add(obj);return obj;
        }
        public void SetActive(bool active)=>activeSelf=active;
    }
    public class Transform : Component {
        public Transform parent;
        public Vector3 localScale=Vector3.one, localPosition;
        readonly List<Transform> children=new();
        public int childCount=>children.Count;
        public Transform GetChild(int i)=>children[i];
        public int GetSiblingIndex()=>parent?.children.IndexOf(this)??0;
        public void SetSiblingIndex(int index) {
            parent.children.Remove(this);parent.children.Insert(Math.Min(parent.childCount,index),this);
        }
        public void SetParent(Transform up,bool preserve) {
            parent?.children.Remove(this);parent=up;up?.children.Add(this);
        }
        public bool IsChildOf(Transform t)=>this==t || parent!=null && parent.IsChildOf(t);
        public Vector3 TransformPoint(Vector3 p)=>localPosition;
        public Vector3 InverseTransformPoint(Vector3 p)=>p;
        public IEnumerable<GameObject> Descendants()=>children.SelectMany(x=>x.Descendants().Prepend(x.gameObject));
    }
    public class RectTransform : Transform {
        public enum Axis {Horizontal,Vertical}
        public Vector2 anchorMin,anchorMax,pivot=new(.5f,.5f),sizeDelta=new(99,99),offsetMin,offsetMax;
        public Vector3 anchoredPosition3D {get=>localPosition;set=>localPosition=value;}
        public Rect rect=>new(Vector2.zero);
        public void SetSizeWithCurrentAnchors(Axis a,float v) {if(a==Axis.Horizontal)sizeDelta.x=v;else sizeDelta.y=v;}
    }
    public class Behaviour:Component {public bool enabled=true;}
    public class Camera:Object {}
    public class Font:Object {}
    public enum RenderMode {ScreenSpaceOverlay}
    public enum TextAnchor {MiddleRight,MiddleLeft,MiddleCenter}
    public class Canvas:Behaviour {public Canvas rootCanvas=>this;public Camera worldCamera;public RenderMode renderMode;}
    public static class Screen {public static int width=1920,height=1080;}
    public static class Input {public static Vector2 mousePosition,mouseScrollDelta;}
    public static class Resources {public static T GetBuiltinResource<T>(string n) where T:new()=>new T();}
    public static class RectTransformUtility {
        public static bool inside;
        public static bool RectangleContainsScreenPoint(RectTransform t,Vector2 p,Camera c)=>inside;
        public static bool ScreenPointToLocalPointInRectangle(RectTransform t,Vector2 p,Camera c,out Vector2 m) {m=p;return true;}
    }
}
namespace UnityEngine.UI {
    public interface ILayoutController {}
    public class GridLayoutGroup:Behaviour,ILayoutController {public Vector2 cellSize=new(66,66);}
    public class RectMask2D:Behaviour {}
    public class Image:Behaviour {public Color color;public bool raycastTarget;}
    public class Text:Image {public bool supportRichText;public string text;public Font font;public int fontSize;public TextAnchor alignment;}
    public struct Navigation {public enum Mode {None} public Mode mode;}
    public class InputField:Behaviour {
        public Navigation navigation;
        public Image targetGraphic;
        public Text textComponent, placeholder;
        public int characterLimit;
        public enum LineType {SingleLine}
        public LineType lineType;
        public bool isFocused;
        public void ActivateInputField()=>isFocused=true;
        public void DeactivateInputField()=>isFocused=false;
        public class Signal {
            Action<string> change;
            public void AddListener(Action<string> handler)=>change+=handler;
            public void RemoveListener(Action<string> handler)=>change-=handler;
            public void Send(string value)=>change?.Invoke(value);
        }
        public Signal onValueChanged=new();
        public void SetTextWithoutNotify(string value)=>textComponent.text=value;
        public string text {get=>textComponent.text;set { textComponent.text=value;onValueChanged.Send(value); }}
    }
    public class Button:Behaviour {
        public Navigation navigation;
        public Image targetGraphic;
        public class Signal {
            Action click;
            public void AddListener(Action handler)=>click+=handler;
            public void RemoveListener(Action handler)=>click-=handler;
            public void Invoke()=>click?.Invoke();
        }
        public Signal onClick=new();
    }
    public class Scrollbar:Behaviour {
        public enum Direction {TopToBottom}
        public Direction direction;
        public Navigation navigation;
        public Image targetGraphic;
        public RectTransform handleRect;
        public float size,value;
        public class Signal {
            Action<float> changed;
            public void AddListener(Action<float> f)=>changed+=f;
            public void RemoveListener(Action<float> f)=>changed-=f;
            public void Send(float f)=>changed?.Invoke(f);
        }
        public Signal onValueChanged=new();
        public void SetValueWithoutNotify(float f)=>value=f;
    }
}
namespace EFT.UI {
    public class EditBuildScreen:UnityEngine.Behaviour {
        public WeaponModding.DropDownMenu _menu;
        public WeaponModding.WeaponPreview _weaponPreview;
    }
}
namespace EFT.UI.WeaponModding {
    public class DropDownMenu:UnityEngine.Behaviour {}
    public class ModdingScreenSlotView:UnityEngine.Behaviour {}
    public class WeaponPreview:UnityEngine.Behaviour {}
}

namespace EFT {
    public static class LocalizationExtensions {
        public static int calls;
        public static string LocalizedName(this InventoryLogic.Item i){
            calls++;
            if (i.BadLocale) throw new InvalidOperationException();
            return i.Full;
        }
        public static string LocalizedShortName(this InventoryLogic.Item i)=>i.Brief;
    }
}
namespace EFT.InventoryLogic {
    public class Item {
        public string Name, ShortName, Full, Brief;
        public bool BadLocale;
    }
}
namespace EFT.UI.DragAndDrop {
    public class ItemView:UnityEngine.Behaviour {
        public InventoryLogic.Item Item;
    }
}
