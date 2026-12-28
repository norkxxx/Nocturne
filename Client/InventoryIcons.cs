using System;
using System.IO;
using System.Collections.Generic;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.Customization;
using EFT.Trading;
using UnityEngine;
namespace Nocturne
{
    internal static class IconLayout
    {
        public const int Tile = 384, Width = 4*Tile, Height = 3*Tile, Badge = 12;
        public static int Frame(int id, bool q4, int condition)
        {
            if (id == Kit.Clearance) return Badge;
            if (id == Kit.Helmet && q4) return 9;
            if (id >= 1 && id <= 7) return id-1;
            if (id >= 20 && id <= 49 && (id & 1) != 0) return 8;
            if ((id >= 10 && id <= 14) || (id >= 20 && id <= 49))
            {
                int wear=Protection.Mark(condition);
                return wear==0 ? 7 : 9+wear;
            }
            return -1;
        }
        // Unity's origin is the lower left. Keep the texture at the native EFT slot size.
        // Trim only transparent borders and area-average the premultiplied samples.
        public static Color32[] Raster(Color32[] src,int sw,int sh,int tile,int width,int height)
        {
            bool badge=tile==Badge;
            if (src==null || tile<0 || tile>Badge || (badge ? sw!=1612 || sh!=976 : sw!=Width || sh!=Height)
                || src.Length!=sw*sh || width<4 || height<4 || width>504 || height>504)
                throw new InvalidDataException("NOCTURNE icon dimensions");
            int x0=badge?0:tile%4*Tile, y0=badge?0:(2-tile/4)*Tile;
            int x1=badge?sw:x0+Tile, y1=badge?sh:y0+Tile;
            int left=x1,right=-1,low=y1,high=-1;
            for (int y=y0;y<y1;y++)
                for (int x=x0;x<x1;x++)
                {
                    if (src[y*sw+x].a<5) continue;
                    if (x<left) left=x;
                    if (x>right) right=x;
                    if (y<low) low=y;
                    if (y>high) high=y;
                }
            if (right<left || high<low) throw new InvalidDataException("Empty NOCTURNE icon");
            int sx=right-left+1,sy=high-low+1;
            double scale=Math.Min((width-4d)/sx,(height-4d)/sy);
            int tw=Math.Max(1,(int)Math.Round(sx*scale)),th=Math.Max(1,(int)Math.Round(sy*scale));
            var dst=new Color32[width*height];
            for (int y=0;y<th;y++)
                for (int x=0;x<tw;x++)
                {
                    int ax=x*sx,ay=y*sy,bx=ax+sx,by=ay+sy;
                    long r=0,g=0,b=0,a=0;
                    for (int j=ay/th;j*th<by;j++)
                    {
                        int dy=Math.Min(by,(j+1)*th)-Math.Max(ay,j*th);
                        for (int i=ax/tw;i*tw<bx;i++)
                        {
                            var p=src[(j+low)*sw+i+left];
                            int weight=dy*(Math.Min(bx,(i+1)*tw)-Math.Max(ax,i*tw))*p.a;
                            a+=weight;r+=(long)weight*p.r;g+=(long)weight*p.g;b+=(long)weight*p.b;
                        }
                    }
                    if (a==0) continue;
                    long area=sx*sy;
                    dst[((height-th)/2+y)*width+(width-tw)/2+x]=new Color32(
                        (byte)((r+a/2)/a),(byte)((g+a/2)/a),(byte)((b+a/2)/a),(byte)((a+area/2)/area));
                }
            return dst;
        }
    }

    public partial class Plugin
    {
        readonly Dictionary<int,Sprite> sprites=new Dictionary<int,Sprite>();
        Color32[] pixels;
        float releaseAtlas, retryAtlas;
        void ExpireAtlas()
        {
            if (pixels!=null && Time.unscaledTime>=releaseAtlas) pixels=null;
        }
        static bool Mounted(Item item)
        {
            if (item is CompoundItem carrier && carrier.Slots!=null)
                foreach (var slot in carrier.Slots)
                {
                    var optic=slot?.ContainedItem;
                    if (optic?.StringTemplateId==Kit.Thermal) return true;
                    if (optic is CompoundItem adapter && adapter.Slots!=null)
                        foreach (var nested in adapter.Slots)
                            if (nested?.ContainedItem?.StringTemplateId==Kit.Thermal) return true;
                }
            return false;
        }
        static bool Icon(Item __0, ref IntVec2 __1, ref ItemIcon __result)
        {
            if (!app || __0==null) return true;
            if (app.twisted?.Value == true && __0 is Weapon gun && app.TwistedIcon(gun,ref __1,ref __result)) return false;
            string tpl=__0.StringTemplateId;
            if (tpl==null || tpl.Length!=Kit.Prefix.Length+4 || !tpl.StartsWith(Kit.Prefix,StringComparison.Ordinal)) return true;
            try
            {
                if (!int.TryParse(tpl.Substring(Kit.Prefix.Length),System.Globalization.NumberStyles.AllowHexSpecifier,
                    System.Globalization.CultureInfo.InvariantCulture,out int id)) return true;
                int tile=IconLayout.Frame(id,id==Kit.Helmet && Mounted(__0),id>=10?Condition.Read(__0):Protection.Unknown);
                if (tile<0) return true;
                var size=__0.CalculateCellSize();
                if (size.X<1 || size.Y<1 || size.X>8 || size.Y>8) return true;
                var sprite=app.InventoryIcon(tile,size.X,size.Y);
                if (!sprite) return true;
                __1=size;
                int key=0x687A0000 | (id<<10) | (tile<<6) | ((size.X-1)<<3) | (size.Y-1);
                __result=new ItemIcon(key){Sprite=sprite};
                return false;
            }
            catch(Exception e)
            {
                app.retryAtlas=Time.unscaledTime+15;
                app.Logger.LogWarning("NOCTURNE inventory / "+e.Message);
                return true;
            }
        }
        // The Overall and Ragman views use ClothingIconCreator, bypassing the
        // inventory icon factory. Address the wearable pieces, never their shared prefabs.
        static bool UniformIcon(CustomizationClothing __0,IntVec2 __1,ref ClothingIcon __result)
        {
            if(!app || __0==null)return true;
            int tile;
            if(__0.BodyPart==EBodyModelPart.Body && __0.Id.ToString()==shirt)tile=5;
            else if(__0.BodyPart==EBodyModelPart.Feet && __0.Id.ToString()==pants)tile=6;
            else return true;
            try
            {
                int w=__1.X>0 && __1.X<=504?__1.X:256;
                int h=__1.Y>0 && __1.Y<=504?__1.Y:256;
                if(w<4 || h<4)return true;
                int key=0x6E000000 | tile<<18 | w<<9 | h;
                var sprite=app.ReadSprite(tile,key,w,h);
                if(!sprite)return true;
                __result=new ClothingIcon(key){Sprite=sprite};
                return false;
            }
            catch(Exception e)
            {
                app.retryAtlas=Time.unscaledTime+15;
                app.Logger.LogWarning("NOCTURNE / uniform icon " + e.Message);
                return true;
            }
        }
        Sprite InventoryIcon(int tile,int w,int h)
        {
            int key=(tile<<6)|((w-1)<<3)|(h-1);
            return ReadSprite(tile,key,63*w-3,63*h-3);
        }
        Sprite ReadSprite(int tile,int key,int width,int height)
        {
            if (sprites.TryGetValue(key,out var existing) && existing && existing.texture) return existing;
            if (Time.unscaledTime<retryAtlas) return null;
            bool badge=tile==IconLayout.Badge;
            if (!badge && pixels==null)
            {
                var atlas=new Texture2D(2,2,TextureFormat.RGBA32,false);
                try
                {
                    if (!ImageConversion.LoadImage(atlas,File.ReadAllBytes(Media("NOC.png")),false) ||
                        atlas.width!=IconLayout.Width || atlas.height!=IconLayout.Height)
                        throw new IOException("Expected the 1.0.0 inventory atlas, 1536 x 1152");
                    pixels=atlas.GetPixels32();
                }
                finally { Destroy(atlas); }
            }
            if (badge && !Gallery.Badge) return null;
            releaseAtlas=Time.unscaledTime+20;
            var data=IconLayout.Raster(badge?Gallery.Badge.GetPixels32():pixels,
                badge?Gallery.Badge.width:IconLayout.Width,badge?Gallery.Badge.height:IconLayout.Height,tile,width,height);
            var tex=new Texture2D(width,height,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            try
            {
                tex.SetPixels32(data);tex.Apply(false,true);
                var sprite=Sprite.Create(tex,new Rect(0,0,width,height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
                if (!sprite) throw new IOException("Sprite creation failed");
                return sprites[key]=sprite;
            }
            catch {Destroy(tex);throw;}
        }
        void ClearIcons()
        {
            foreach(var icon in sprites.Values)
                if (icon){ Destroy(icon.texture);Destroy(icon); }
            sprites.Clear();
            pixels=null;
        }
    }
}
