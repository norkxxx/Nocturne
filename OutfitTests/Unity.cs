// Minimal headless boundary. Unity object lifetimes and mip sizing are represented,
// but this is not a GPU, an EFT renderer or an animation test.
using V=System.Numerics.Vector3;
using Q=System.Numerics.Quaternion;
namespace UnityEngine;
public class Object
{
    public string name="";
    bool gone;
    public static implicit operator bool(Object o)=>o!=null && !o.gone;
    public static void Destroy(Object o){if(o!=null)o.gone=true;}
}
public class UnityException(string message):Exception(message){}
public static class Debug { public static List<string> errors=new();public static void LogWarning(string s)=>errors.Add(s); }
public static class Time{ public static float unscaledTime; }
public sealed class DefaultExecutionOrder:Attribute{public DefaultExecutionOrder(int n){}}
public class GameObject:Object
{
    public bool activeSelf=true;
    public void SetActive(bool a)=>activeSelf=a;
    public bool activeInHierarchy=>activeSelf&&this;
    public int layer=17;
    public Transform transform;
    readonly List<Component> items=new();
    public GameObject(string key,params Type[] types)
    {
        name=key;
        transform=AddComponent<Transform>();
        foreach(var type in types)Register((Component)Activator.CreateInstance(type));
    }
    void Register(Component c){c.gameObject=this;c.name=name;items.Add(c);}
    public T AddComponent<T>() where T:Component,new(){var v=new T();Register(v);return v;}
    public T GetComponent<T>() where T:Component=>items.OfType<T>().FirstOrDefault();
    public bool TryGetComponent<T>(out T c) where T:Component=>c=GetComponent<T>();
    public IEnumerable<T> Tree<T>() where T:Component=>items.OfType<T>().Concat(transform.children.Where(x=>x.gameObject).SelectMany(x=>x.gameObject.Tree<T>()));
}
public class Component:Object
{
    public GameObject gameObject;
    public Transform transform=>gameObject.transform;
    public T GetComponentInParent<T>() where T:Component=>GetComponent<T>()??transform.parent?.GetComponentInParent<T>();
    public T[] GetComponentsInChildren<T>(bool inactive) where T:Component=>gameObject.Tree<T>().ToArray();
    public T GetComponent<T>() where T:Component=>gameObject.GetComponent<T>();
    public bool TryGetComponent<T>(out T c) where T:Component=>gameObject.TryGetComponent(out c);
}
public class Transform:Component
{
    public Transform parent;
    public Vector3 localPosition,localScale=Vector3.one;
    public Quaternion localRotation=Quaternion.identity;
    public Quaternion rotation=>parent?parent.rotation*localRotation:localRotation;
    public Vector3 position=>parent?parent.TransformPoint(localPosition):localPosition;
    public List<Transform> children=new();
    public void SetParent(Transform t,bool keep){parent=t;t.children.Add(this);}
    public bool IsChildOf(Transform t)=>this==t||parent&&parent.IsChildOf(t);
    public Transform Find(string key)=>children.FirstOrDefault(c=>c.name==key);
    public Vector3 lossyScale=>parent?Vector3.Scale(parent.lossyScale,localScale):localScale;
    public Vector3 TransformPoint(Vector3 v)=>parent?parent.TransformPoint(localPosition+localRotation*Vector3.Scale(v,localScale)):localPosition+localRotation*Vector3.Scale(v,localScale);
    public Vector3 TransformVector(Vector3 v)=>rotation*v;
    public Vector3 InverseTransformPoint(Vector3 v){
        v=Quaternion.Inverse(localRotation)*((parent?parent.InverseTransformPoint(v):v)-localPosition);
        return new(v.x/localScale.x,v.y/localScale.y,v.z/localScale.z);
    }
    public Vector3 InverseTransformDirection(Vector3 v)=>Quaternion.Inverse(rotation)*v;
}
public class MonoBehaviour:Component{}
public class Renderer:Component{public bool isVisible;public bool forceRenderingOff,enabled=true;public Bounds bounds=new(Vector3.zero,new(.4f,.55f,.32f));}
public class SkinnedMeshRenderer:Renderer{public Mesh sharedMesh; public void BakeMesh(Mesh m){m.vertices=sharedMesh.vertices.ToArray();} public Transform[] bones=Array.Empty<Transform>();}
public record struct Vector4(float x,float y,float z,float w);
public class MaterialPropertyBlock{public Vector4 ST;public void SetVector(string key,Vector4 v)=>ST=v;}
public class MeshRenderer:Renderer{
    public Material sharedMaterial;
    public Material[] sharedMaterials;
    public Dictionary<int,Vector4> offsets = new();
    public void SetPropertyBlock(MaterialPropertyBlock b,int slot)=>offsets[slot]=b.ST;
}
public class MeshFilter:Component{public Mesh sharedMesh;}
public class CapsuleCollider:Component{public float radius,height;public int direction=1;public Vector3 center;}
public class Shader:Object{public static Shader Find(string name)=>new(){name=name};}
public record struct Color(float r,float g,float b,float a);
public class Material(Shader sh):Object
{
    public Material(Material m):this(m.shader){}
    public void SetColor(string n,Color v){}
    public Shader shader=sh;
    public Texture2D mainTexture;
    public Color color;
    public bool HasProperty(string n)=>true;
    public Dictionary<string,Texture2D> textures=new();
    public Dictionary<string,float> parameters=new();
    public HashSet<string> keywords=new();
    public void SetTexture(string n,Texture2D t)=>textures[n]=t;
    public void EnableKeyword(string n)=>keywords.Add(n);
    public void SetFloat(string n,float f)=>parameters[n]=f;
}
public enum TextureFormat{RGBA32}
public enum FilterMode{Trilinear,Bilinear}
public enum TextureWrapMode{Clamp}
public class Texture2D(int width,int height,TextureFormat f,bool mip,bool linear):Object
{
    public static int uploads;
    public int resolution=>width;
    public FilterMode filterMode;
    public TextureWrapMode wrapMode;
    public int anisoLevel;
    bool valid;
    public void LoadRawTextureData(byte[] data){
        int total=0;
        for(int size=width;size>=1;size/=2){total+=size*size*4;if(!mip)break;}
        if(data.Length!=total)throw new UnityException("LoadRawTextureData: not enough data provided (will result in overread).");
    }
    public void SetPixelData<T>(T[] data,int level,int start){
        valid=typeof(T)==typeof(byte)&&level==0&&start==0&&mip&&width==height&&
            (name=="NOC / aperture" ? width is 512 or 256 or 128 or 64 : width is 4096 or 2048 or 1024 or 512)&&
            f==TextureFormat.RGBA32&&data.Length==width*height*4&&linear==!name.EndsWith("albedo");
        if(name=="NOC / contact") valid=typeof(T)==typeof(byte)&&level==0&&start==0&&!mip&&!linear&&
            width==256&&height==2&&data.Length==2048&&f==TextureFormat.RGBA32&&filterMode==FilterMode.Bilinear;
        if(valid && name=="NOC / contact"){
            var bytes=(byte[])(object)data;
            valid=bytes[0]==128 && bytes[1020]>0 && bytes[1020]<100;
            for(int i=0;i<1024;i+=4)
                valid &= bytes[i]==bytes[i+1] && bytes[i]==bytes[i+2] && bytes[i+3]==255 &&
                         (i==0 || bytes[i]<=bytes[i-4]) && bytes[i]==bytes[i+1024];
        }
        if(!valid)throw new Exception("Invalid base level");
    }
    public void Apply(bool generate,bool free){if(!valid||generate!=mip||!free)throw new Exception("bad mip chain");uploads++;}
}
public class Mesh:Object{
    public int subMeshCount=1;
    public readonly Dictionary<int,List<int>> subs=new();
    public void SetTriangles(List<int> t,int slot,bool recalc){
        if(slot<0||slot>=subMeshCount||t.Count%3!=0||t.Any(x=>x<0||x>=vertices.Length))throw new Exception("submesh");
        subs[slot]=t;
    }
    public Rendering.IndexFormat indexFormat;
    public Vector3[] vertices,normals;public Vector2[] uv,uv2;public int[] triangles;
    public Bounds bounds;public bool uploaded;
    public void RecalculateTangents(){}
    public void RecalculateBounds(){bounds=new(vertices[0],Vector3.zero);foreach(var v in vertices)bounds.Encapsulate(new Bounds(v,Vector3.zero));}
    public void UploadMeshData(bool free){
        if((vertices.Length>65534)!=(indexFormat==Rendering.IndexFormat.UInt32) || triangles.Max()>=vertices.Length)
            throw new Exception("Invalid index buffer");
        uploaded=free;
    }
}
public record struct Bounds(Vector3 center,Vector3 size)
{
    public void Encapsulate(Bounds b){
        var lo=V.Min(center-size*.5f,b.center-b.size*.5f);var hi=V.Max(center+size*.5f,b.center+b.size*.5f);
        center=(lo+hi)*.5f;size=hi-lo;
    }
}
public record struct Vector2(float x,float y){public static Vector2 zero=>default;}
public class CanvasRenderer:Component{}
public class Sprite:Object{}
public class RectTransform:Transform{public Vector2 anchorMin,anchorMax,offsetMin,offsetMax;}
public record struct Vector3(float x,float y,float z){
    public float sqrMagnitude=>x*x+y*y+z*z;
    public float magnitude=>MathF.Sqrt(sqrMagnitude);
    public Vector3 normalized=>magnitude>.0001f?V.Normalize(this):zero;
    public static implicit operator V(Vector3 v)=>new(v.x,v.y,v.z);
    public static implicit operator Vector3(V v)=>new(v.X,v.Y,v.Z);
    public static Vector3 up=>V.UnitY;
    public static Vector3 forward=>V.UnitZ;
    public static Vector3 right=>V.UnitX;
    public static Vector3 zero=>V.Zero;
    public static Vector3 one=>V.One;
    public static Vector3 operator-(Vector3 a)=>-(V)a;
    public static Vector3 operator-(Vector3 a,Vector3 b)=>(V)a-(V)b;
    public static Vector3 operator+(Vector3 a,Vector3 b)=>(V)a+(V)b;
    public static Vector3 operator*(Vector3 a,float d)=>(V)a*d;
    public static Vector3 Scale(Vector3 a,Vector3 b)=>(V)a*(V)b;
    public static float Dot(Vector3 a,Vector3 b)=>V.Dot(a,b);
    public static Vector3 Cross(Vector3 a,Vector3 b)=>V.Cross(a,b);
    public static Vector3 ProjectOnPlane(Vector3 a,Vector3 b)=>a-b.normalized*Dot(a,b.normalized);
}
public record struct Quaternion(Q value){
    public static Quaternion identity=>new(Q.Identity);
    public static Vector3 operator*(Quaternion q,Vector3 v)=>V.Transform((V)v,q.value);
    public static Quaternion operator*(Quaternion a,Quaternion b)=>new(a.value*b.value);
    public static Quaternion Inverse(Quaternion q)=>new(Q.Inverse(q.value));
    public static Quaternion AngleAxis(float angle,Vector3 axis)=>new(Q.CreateFromAxisAngle(axis,angle*Mathf.Deg2Rad));
    public static Quaternion Euler(float x,float y,float z)=>new(Q.CreateFromYawPitchRoll(y*Mathf.Deg2Rad,x*Mathf.Deg2Rad,z*Mathf.Deg2Rad));
    public static Quaternion FromToRotation(Vector3 a,Vector3 b)=>AngleAxis(MathF.Acos(Math.Clamp(Vector3.Dot(a,b),-1f,1f))/Mathf.Deg2Rad,Vector3.Cross(a,b).normalized);
    public static Quaternion LookRotation(Vector3 f,Vector3 up)=>new(Q.CreateFromRotationMatrix(System.Numerics.Matrix4x4.CreateWorld(V.Zero,-(V)f,up)));
}
public static class Mathf{
    public static float Abs(float x)=>MathF.Abs(x);
    public const float Deg2Rad=MathF.PI/180;
    public static float Max(float x,float y)=>MathF.Max(x,y);
    public static float Clamp(float x,float a,float b)=>Math.Clamp(x,a,b);
    public static float Sin(float x)=>MathF.Sin(x);
    public static float Cos(float x)=>MathF.Cos(x);
}

public class Camera:Component{
    public int cullingMask=-1;
    public bool orthographic;
    public (float m00,float m11) projectionMatrix=(1.1f,1.8f);
}
