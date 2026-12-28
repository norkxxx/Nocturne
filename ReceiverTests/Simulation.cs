// Small deterministic stand-ins for the API calls used by the local Q4.
// They exercise the real Fusion, Q4Signal and Exposure source, not a Unity renderer.
using UnityEngine;
using EFT.Ballistics;
using BSG.CameraEffects;
namespace UnityEngine
{
    public record struct Vector2(float x,float y) {public float magnitude=>MathF.Sqrt(x*x+y*y);}
    public record struct Vector3(float x,float y,float z)
    {
        public float sqrMagnitude=>x*x+y*y+z*z;
        public float magnitude=>MathF.Sqrt(sqrMagnitude);
        public static Vector3 right=>new(1,0,0);
        public static Vector3 up=>new(0,1,0);
        public static Vector3 forward=>new(0,0,1);
        public static Vector3 operator*(Vector3 a,float d)=>new(a.x*d,a.y*d,a.z*d);
        public static Vector3 operator*(float d,Vector3 a)=>a*d;
        public static Vector3 operator/(Vector3 a,float d)=>a*(1/d);
        public static Vector3 operator+(Vector3 a,Vector3 b)=>new(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator-(Vector3 a,Vector3 b)=>a+b*(-1);
        public float this[int i]=>i==0?x:i==1?y:z;
    }
    public static class Mathf
    {
        public static float Clamp(float x,float a,float b)=>Math.Clamp(x,a,b);
        public static int Clamp(int x,int a,int b)=>Math.Clamp(x,a,b);
        public static float Max(float x,float y)=>Math.Max(x,y);
        public static float Min(float x,float y)=>Math.Min(x,y);
        public static int RoundToInt(float x)=>(int)Math.Round(x);
        public static float Sqrt(float x)=>MathF.Sqrt(x);
        public static float Abs(float x)=>MathF.Abs(x);
    }
    public record struct Matrix4x4(float m11) { public static Matrix4x4 identity=>new(1); }
    public record struct Rect(float x,float y,float width,float height)
    {
        public float xMax=>x+width;public float yMax=>y+height;
        public Vector2 center=>new(x+width/2,y+height/2);
    }
    public record struct Bounds(Vector3 center,Vector3 extents);
    public record struct Color32(byte r,byte g,byte b,byte a)
    {public static implicit operator Color(Color32 c)=>new(c.r/255f,c.g/255f,c.b/255f,c.a/255f);}
    public record struct Color(float r,float g,float b,float a)
    {public static Color white=>new(1,1,1,1);public static Color black=>new(0,0,0,1);}
    public enum FindObjectsSortMode{None}
    public class Object
    {
        public static Object[] sceneObjects=[];
        public static T[] FindObjectsByType<T>(FindObjectsSortMode mode) where T:Object=>sceneObjects.OfType<T>().ToArray();
        public string name="";
        static int next; readonly int id=++next;
        public bool destroyed;
        public int GetInstanceID()=>id;
        public static implicit operator bool(Object o)=>o is not null && !o.destroyed;
        public static void Destroy(Object o)=>o.destroyed=true;
    }
    public class Transform:Object
    {
        public Vector3 right=>Vector3.right;public Vector3 up=>Vector3.up;
        public Vector3 lossyScale=new(1,1,1),position,dir=Vector3.up;
        public Vector3 TransformPoint(Vector3 v)=>position+v;
        public Vector3 TransformDirection(Vector3 v)=>dir*v.y+right*v.x+Vector3.forward*v.z;
        public bool IsChildOf(Transform t)=>this==t;
    }
    public class GameObject:Object
    {
        public int layer,scene;public bool activeInHierarchy=true;
        public T AddComponent<T>() where T:new()=>new T();
    }
    public class Component:Object
    {
        public GameObject gameObject=new();
        public Transform transform=new();
        public bool enabled=true;
    }
    public class SkinnedMeshRenderer:Component{
        public bool forceRenderingOff;
        public Transform rootBone; public Transform[] bones=[];
        public Component parent;
        public T GetComponentInParent<T>() where T:class=>parent as T;
    }
    public class MonoBehaviour:Component{}
    public class Camera:Component
    {
        public Rendering.CommandBuffer meter;
        public void AddCommandBuffer(Rendering.CameraEvent e,Rendering.CommandBuffer b){
            if(meter!=null)throw new Exception("duplicate meter");
            meter=b;
        }
        public void RemoveCommandBuffer(Rendering.CameraEvent e,Rendering.CommandBuffer b){
            if(meter==b)meter=null;
        }
        public int cullingMask=-1; public static Camera main;
        public bool isActiveAndEnabled=true;
        public ThermalVision local;
        public NightVision lowLight;
        public T GetComponent<T>() where T:class=>local as T??lowLight as T;
        public Matrix4x4 projectionMatrix=new(1.6f);
        public float nearClipPlane=.1f;
        public Vector3 WorldToViewportPoint(Vector3 v)=>new(.5f+v.x/v.z*.8f*Screen.height/Screen.width,.5f+v.y/v.z*.8f,v.z);
    }
    public static class Screen{public static int height=1080,width=1920;}
    public static class Time{public static int frameCount;public static float unscaledDeltaTime=1f/60,unscaledTime;}
    public enum QueryTriggerInteraction{Ignore}
    public class PhysicMaterial:Object{}
    public class Collider:Component
    {
        public Bounds bounds;
        public PhysicMaterial sharedMaterial;
        public BallisticCollider parent;
        public T GetComponentInParent<T>() where T:class=>parent as T;
        public Vector3 ClosestPoint(Vector3 pt)=>pt;
    }
    public class CapsuleCollider:Collider {public Vector3 center=new();public int direction=1;public float height,radius;}
    public class SphereCollider:Collider{}
    public class MeshCollider:Collider{public bool convex;}
    public struct RaycastHit {public Collider collider;}
    public static class Physics
    {
        public const int DefaultRaycastLayers=0;
        internal static Func<Vector3,Collider[]> cover;
        internal static int rays;
        public static int RaycastNonAlloc(Vector3 start,Vector3 dir,RaycastHit[] hits,float d,int layers,QueryTriggerInteraction opt)
        {
            rays++;
            var blockers=cover(start+dir*d);
            for(int i=0;i<Math.Min(blockers.Length,hits.Length);i++) hits[i].collider=blockers[i];
            return Math.Min(blockers.Length,hits.Length);
        }
    }
    public enum TextureFormat{RGBA32,Alpha8}
    public enum TextureWrapMode{Clamp}
    public enum FilterMode{Bilinear}
    public static class SystemInfo
    {
        public static bool supportsAsyncGPUReadback,alpha=true;
        public static bool SupportsTextureFormat(TextureFormat f)=>alpha;
    }
    public static class Debug{public static void LogWarning(string message)=>Console.WriteLine(message);}
    public class Texture:Object{public int width,height;}
    public class Texture2D:Texture
    {
        public static Texture2D whiteTexture=new(1,1,TextureFormat.RGBA32,false,true);
        public TextureWrapMode wrapMode; public FilterMode filterMode;
        public byte[] pixels;
        public Color32[] lookup;
        public void SetPixels32(Color32[] set)=>lookup=set.ToArray();
        public Color32[] GetPixels32()=>lookup;
        public void ReadPixels(Rect area,int x,int y,bool mip){
            var original=RenderTexture.active.source as Texture2D;
            lookup=original.lookup.ToArray();
        }
        public Texture2D(int w,int h,TextureFormat fmt,bool mip,bool linear){width=w;height=h;pixels=new byte[w*h*(fmt==TextureFormat.Alpha8?1:4)];}
        public void LoadRawTextureData(byte[] data)=>data.CopyTo(pixels,0);
        public void Apply(bool a,bool b){}
    }
    public class RectOffset{}
    public enum FontStyle{Normal}
    public enum TextAnchor{MiddleCenter}
    public class GUIStyle
    {
        public GUIStyle(GUIStyle x){}
        public GUIStyle normal=>this;
        public TextAnchor alignment; public FontStyle fontStyle;public RectOffset padding;
        public Color textColor;
        public int fontSize;
    }
    public class Skin {public GUIStyle label=new(null);}
    public static class GUI
    {
        public static int depth;public static Matrix4x4 matrix; public static Color color;
        public static Skin skin=new();
        public static readonly List<(Rect box,Texture2D image)> layers=new();
        public static readonly List<string> labels=new();
        public static void DrawTexture(Rect r,Texture2D tex)=>layers.Add((r,tex));
        public static void Label(Rect r,string s,GUIStyle style)=>labels.Add(s);
        public static void Clear(){layers.Clear();labels.Clear();}
    }
    public enum RenderTextureFormat{ARGB32}
    public enum RenderTextureReadWrite{Linear}
    public class RenderTexture:Texture
    {
        public static int mirrors;
        public RenderTexture(){}
        public RenderTexture(int w,int h,int d,RenderTextureFormat f,RenderTextureReadWrite m){width=w;height=h;}
        public bool Create(){mirrors++;return true;}
        public void Release(){mirrors--;}
        public Texture source;
        public static int held;
        public static RenderTexture active; public int antiAliasing=1;
        public static RenderTexture GetTemporary(int w,int h,int d,RenderTextureFormat f,RenderTextureReadWrite mode){held++;return new();}
        public static void ReleaseTemporary(RenderTexture t){held--;}
    }
    public static class Graphics{public static void Blit(Texture a,RenderTexture b){b.source=a;}}
}
namespace UnityEngine.Rendering
{
    public enum CameraEvent{AfterImageEffects}
    public enum BuiltinRenderTextureType{CameraTarget}
    public sealed class CommandBuffer
    {
        public string name;
        public RenderTexture dest;
        public void Blit(BuiltinRenderTextureType src,RenderTexture target)=>dest=target;
        public void SetRenderTarget(BuiltinRenderTextureType target){}
        public void Release()=>dest=null;
    }
    public static class AsyncGPUReadback
    {
        public class Read
        {
            public bool hasError;
            public Color32[] pixels;
            public T[] GetData<T>()=>pixels as T[];
        }
        public static Action<Read> next;
        public static bool fail;
        public static void Request(RenderTexture t,int n,TextureFormat f,Action<Read> cb)
        {if(fail)throw new Exception("Unsupported readback");next=cb;}
    }
}
namespace BSG.CameraEffects
{
    public class NightVision:MonoBehaviour
    {
        public float Intensity=1.2f,NoiseIntensity=.23f,MaskSize=.7f;
        public Color Color=new(.1f,1,.1f,1);
        public bool On=true;
        public bool InProcessSwitching;
        public float NoiseScale;
        public Texture Mask;
        public Texture anvis;
        public int switches;
        public void SetMask(EFT.InventoryLogic.NightVisionComponent.EMask id){Mask=anvis;}
        public void Switch(bool on){On=on;switches++;}
        public void FastForwardSwitch()=>InProcessSwitching=false;
        public void ApplySettings(){}
    }
}
namespace EFT.CameraControl
{
    public class CameraManager
    {
        public static CameraManager Instance=new();
        public Camera Camera=new();
        public NightVision NightVision=new(){On=false};
        public ThermalVision ThermalVision;
        public CameraManager(){
            Camera.lowLight=NightVision;
            NightVision.gameObject=Camera.gameObject;
            ThermalVision=Camera.local=new ThermalVision{gameObject=Camera.gameObject};
        }
    }
}
namespace EFT.Ballistics
{
    public enum MaterialType{Solid,Glass,GlassShattered,GlassVisor,Fabric}
    public class BallisticCollider:Component{public MaterialType TypeOfMaterial;}
    public class BodyPartCollider:BallisticCollider{public EFT.Player Player;public Collider Collider;}
}
namespace EFT
{
    public class PlayerBones:Component { public T GetComponentInParent<T>() where T:class=>null; public List<BodyPartCollider> BodyPartColliders=new(); }
    public class Health {public bool IsAlive=true;}
    public class Profile{public InventoryLogic.Inventory Inventory=new();}
    public class Player:Component {
        public Profile Profile;
        public InventoryLogic.Inventory PlayerBody;
        public InventoryLogic.Equipment Equipment=new();
        public Observer ThermalVisionObserver=new(),NightVisionObserver=new();
        public EPointOfView PointOfView;
        public int physical;
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        public void ToggleGoggles(){physical++;}
        public bool IsInventoryOpened; public GameWorld GameWorld;
        public Health HealthController=new();public bool IsYourPlayer;public PlayerBones PlayerBones=new();public Vector3 Position;}
    public class GameWorld:MonoBehaviour {public Player MainPlayer;public List<Player> AllAlivePlayersList=new();}
}
