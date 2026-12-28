using EFT.InventoryLogic;
using UnityEngine;
namespace EFT {public enum EBodyModelPart{Body,Feet,Hands}}
namespace EFT.Customization {
    public record CustomizationClothing(string Id,EBodyModelPart BodyPart);
    public class ClothingIcon(int key){public int Hash=key;public Sprite Sprite;}
}
namespace EFT.Trading {}
namespace EFT.UI {}
namespace EFT.InventoryLogic {
    public struct IntVec2 {public int X,Y;}
    public class Item {
        public string StringTemplateId;
        public int condition=2500;
        public IntVec2 dim=new(){X=1,Y=1};
        public IntVec2 CalculateCellSize()=>dim;
    }
    public class Weapon:Item{}
    public class CompoundItem:Item{public Slot[] Slots;}
    public class Slot{public Item ContainedItem;}
    public class ItemIcon(int key){public int Key=key;public Sprite Sprite;}
}
namespace UnityEngine {
    public record struct Color32(byte r, byte g, byte b, byte a);
    public enum TextureFormat {RGBA32}
    public enum TextureWrapMode {Clamp}
    public enum FilterMode {Bilinear}
    public enum SpriteMeshType {FullRect}
    public record Rect(float X,float Y,float W,float H);
    public record Vector2(float X,float Y);
    public static class Time{public static float unscaledTime;}
    public class Resource {
        public bool disposed;
        public static implicit operator bool(Resource r)=>r!=null&&!r.disposed;
        public static void Destroy(Resource r){if(r!=null)r.disposed=true;}
    }
    public class Sprite:Resource{
        public Texture2D texture;
        public static Sprite Create(Texture2D t,Rect area,Vector2 pivot,float scale,int border,SpriteMeshType type)=>new(){texture=t};
    }
    public class Texture2D(int w,int h,TextureFormat format,bool mip):Resource{
        public int width=w,height=h;
        public TextureWrapMode wrapMode;
        public FilterMode filterMode;
        public Color32[] samples;
        public Color32[] GetPixels32()=>samples;
        public void SetPixels32(Color32[] p)=>samples=p;
        public void Apply(bool m,bool free){if(m||!free||format!=TextureFormat.RGBA32||mip)throw new Exception();}
    }
    public static class ImageConversion {
        public static int reads;
        public static bool LoadImage(Texture2D t,byte[] buffer,bool free){
            reads++;
            t.samples=Nocturne.Png.Read(buffer,out t.width,out t.height);
            return true;
        }
    }
}
namespace Nocturne
{
    public static class Gallery {public static Texture2D Badge;}
    public static class Condition {public static int Read(Item item)=>item.condition;}
    public class Toggle{public bool Value;}
    public partial class Plugin:Resource {
        static readonly Plugin app=new();
        static readonly string shirt=Kit.Id(82),pants=Kit.Id(83);
        public Toggle twisted=new();
        Plugin Logger=>app;
        void LogWarning(string s)=>throw new Exception(s);
        static string Media(string name)=>Path.Combine(path,name);
        bool TwistedIcon(Weapon gun,ref IntVec2 size,ref ItemIcon result)=>false;
    }
}
