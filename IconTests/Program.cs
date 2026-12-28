using UnityEngine;
using EFT;
using EFT.Customization;
using EFT.InventoryLogic;
namespace Nocturne;
public partial class Plugin
{
    static string path;
    static int checks;
    static void Check(bool v,string description)
    {
        checks++;
        if(!v)throw new Exception($"Icon {checks} / "+description);
    }
    static ItemIcon Request(Item item)
    {
        ItemIcon result=null;
        var size=new IntVec2();
        bool original=Icon(item,ref size,ref result);
        if(original){Check(result==null && size.X==0 && size.Y==0,"native fallback");return null;}
        Check(result?.Sprite?.texture!=null && size.X==item.dim.X && size.Y==item.dim.Y,"cell");
        return result;
    }
    static void Verify(Texture2D tex,int w,int h)
    {
        int width=63*w-3,height=63*h-3;
        Check(tex.width==width && tex.height==height && tex.samples.Length==width*height,"native extents");
        int x0=width,y0=height,x1=-1,y1=-1;
        for(int y=0;y<height;y++)for(int x=0;x<width;x++)
        {
            var p=tex.samples[y*width+x];if(p.a==0)continue;
            x0=Math.Min(x0,x);y0=Math.Min(y0,y);x1=Math.Max(x1,x);y1=Math.Max(y1,y);
        }
        Check(x0>=2 && y0>=2 && x1<width-2 && y1<height-2,"transparent gutter");
        Check(x1>x0 && y1>y0 && Math.Abs(x0+x1+1-width)<=2 && Math.Abs(y0+y1+1-height)<=2,"centred");
    }
    static void Main(string[] args)
    {
        path=args[0];
        var atlas=Png.Read(File.ReadAllBytes(Media("NOC.png")),out int sw,out int sh);
        Gallery.Badge=new Texture2D(2,2,TextureFormat.RGBA32,false);
        ImageConversion.LoadImage(Gallery.Badge,File.ReadAllBytes(Media("black-clearance.png")),false);
        Check(sw==1536 && sh==1152 && Gallery.Badge.width==1612 && Gallery.Badge.height==976,"dimensions");
        var seen=new HashSet<string>();
        for(int frame=0;frame<12;frame++)
        {
            int edge=0,solid=0;
            for(int y=0;y<384;y++)for(int x=0;x<384;x++)
            {
                var px=atlas[((2-frame/4)*384+y)*sw+frame%4*384+x];
                if(px.a==0)continue;
                if(x<5 || x>=379 || y<5 || y>=379)edge++;
                if(px.a==255)solid++;
            }
            Check(edge==0 && solid>13500,"isolated artwork "+frame);
            var cell=IconLayout.Raster(atlas,sw,sh,frame,249,249);
            var raw=cell.SelectMany(p=>new byte[]{p.r,p.g,p.b,p.a}).ToArray();
            Check(seen.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(raw))),"distinct artwork");
        }
        var keys=new HashSet<int>();
        for(int id=0;id<=83;id++)
        {
            bool valid=id is >=1 and <=8 or >=10 and <=14 or >=20 and <=49;
            var item=new Item{StringTemplateId=Kit.Id(id)};
            var result=Request(item);
            Check((result!=null)==valid,"template "+id);
            if(!valid)continue;
            Verify(result.Sprite.texture,1,1);
            Check(keys.Add(result.Key) && Request(item).Sprite==result.Sprite,"cache");
        }
        Check(Request(new Item())==null&&Request(null)==null&&Request(new Weapon{StringTemplateId=Kit.Prefix+"zzz!"})==null,"foreign items");
        var helmet=new CompoundItem{StringTemplateId=Kit.Id(1)};
        var optic=new Item{StringTemplateId=Kit.Thermal};
        var blank=Request(helmet);
        helmet.Slots=[new Slot{ContainedItem=optic}];
        var mounted=Request(helmet);
        Check(blank.Key!=mounted.Key && blank.Sprite!=mounted.Sprite,"mounted");
        helmet.Slots=[new Slot{ContainedItem=new CompoundItem{Slots=[new Slot{ContainedItem=optic}]}}];
        Check(Request(helmet).Key==mounted.Key,"adapter");
        helmet.Slots=[];
        Check(Request(helmet).Sprite==blank.Sprite,"remove");
        var plate=new Item{StringTemplateId=Kit.Id(20)};
        var fresh=Request(plate);plate.condition=2499;
        var light=Request(plate);plate.condition=1250;
        var deep=Request(plate);
        Check(fresh.Sprite!=light.Sprite && light.Sprite!=deep.Sprite && deep.Sprite!=fresh.Sprite,"plate damage");
        Check(IconLayout.Frame(21,false,0)==8 && IconLayout.Frame(10,false,-1)==7,"soft / unknown");
        for(int i=1;i<=8;i++)for(int j=1;j<=8;j++)
        {
            helmet.dim=new(){X=i,Y=j};
            Verify(Request(helmet).Sprite.texture,i,j);
        }
        helmet.dim=new(){X=0,Y=1};Check(Request(helmet)==null,"bad footprint");
        Time.unscaledTime=21;app.ExpireAtlas();
        int reads=ImageConversion.reads;
        Check(app.pixels==null && Request(plate).Sprite==deep.Sprite && ImageConversion.reads==reads,"atlas idle release");
        plate.dim=new(){X=2,Y=3};Verify(Request(plate).Sprite.texture,2,3);
        Check(ImageConversion.reads==reads+1,"lazy reload");
        ClothingIcon Suit(string id,EBodyModelPart part,int w,int h)
        {
            ClothingIcon icon=null;
            bool stock=UniformIcon(new CustomizationClothing(id,part),new IntVec2{X=w,Y=h},ref icon);
            Check(stock==(icon==null),"clothing hook result");
            return icon;
        }
        foreach(var (id,part,tile) in new[]{(82,EBodyModelPart.Body,5),(83,EBodyModelPart.Feet,6)})
        {
            foreach(var size in new[]{98,123,256,512})
            {
                int effective=size==512?256:size;
                var a=Suit(Kit.Id(id),part,size,size);
                Check(a?.Sprite?.texture?.width==effective,"clothing size");
                Check(a.Sprite==Suit(Kit.Id(id),part,size,size).Sprite,"stable wardrobe sprite");
                Check(a.Sprite.texture.samples.SequenceEqual(IconLayout.Raster(atlas,sw,sh,tile,effective,effective)),"correct uniform art");
            }
            Check(Suit("ordinary",part,100,100)==null && Suit(Kit.Id(id),EBodyModelPart.Hands,100,100)==null,"no donor override");
        }
        app.ClearIcons();
        Check(app.sprites.Count==0 && app.pixels==null && !blank.Sprite && !blank.Sprite.texture,"cleanup");
        Console.WriteLine("Icons / PNG decoded, 12 distinct tiles and clearance tag, 43 template IDs, Q4, wear variants, 64 sizes, cleanup. Unity boundary simulated.");
        Console.WriteLine(checks+" icon checks passed.");
    }
}
