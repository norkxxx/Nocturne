using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using EFT.InventoryLogic;
using UnityEngine;
using Capture = IconCreatorBase<EFT.InventoryLogic.Item,ItemIcon>.SpriteFactory;

namespace Nocturne
{
    // One immutable snapshot per fitted weapon. A render can finish several frames
    // after a new adjustment has been saved. Its sprite belongs to the old key.
    internal sealed class IconOffsets
    {
        readonly Dictionary<string,FitOffset> moves=new Dictionary<string,FitOffset>(StringComparer.Ordinal);
        int stamp=unchecked((int)0x4e4f4303);
        internal int CacheKey(int original)
        {
            int mixed=unchecked((original*16777619)^stamp);
            return mixed!=original && mixed!=0?mixed:original^0x471d03;
        }
        internal static IconOffsets Read(FitData data,string owner,string template=null)
        {
            IconOffsets result=null;
            var rows=data.IconRows(owner,template);
            var keys=new List<string>(rows.Keys);
            keys.Sort(StringComparer.Ordinal);
            foreach(string k in keys){
                // Moving the whole gun relative to the hands has no meaning in
                // the inventory. Let EFT center the final silhouette in the cell.
                if(k[0]!='P')continue;
                if(rows[k].Zero){
                    var alias=FitData.MagazineKey(k);
                    if(alias==null || !rows.TryGetValue(alias,out var inherited) || inherited.Zero)continue;
                }
                if(result==null)result=new IconOffsets();
                result.moves.Add(k,rows[k]);
                result.Mix(FitData.Model(template)?k:FitData.For(owner,k));
                result.Mix(rows[k].X.GetHashCode());result.Mix(rows[k].Y.GetHashCode());result.Mix(rows[k].Z.GetHashCode());
            }
            return result;
        }
        void Mix(int x){stamp=unchecked((stamp^x)*16777619);}
        void Mix(string s){foreach(char c in s)Mix(c);}

        internal void Place(GameObject model,Weapon source,FitPass pass)
        {
            var rig=new FitRig();
            // The pool may use cloned item IDs. Resolve the original owner from
            // RenderModel and the relative slot/template paths from the clone.
            rig.Scan(model,source,null,model.transform,source.Id);
            foreach(var e in rig.Parts){
                if(!moves.TryGetValue(e.Key,out var value)){
                    var socket=FitData.MagazineKey(e.Key);
                    if(socket==null || !moves.TryGetValue(socket,out value))continue;
                }
                if(value.Zero || !e.Live || e.Target==rig.Root ||
                   !e.Target.IsChildOf(rig.Root))continue;
                pass.Shift(e.Target,e.Basis,value,null,null,null);
            }
        }
    }

    public partial class Plugin
    {
        readonly Dictionary<string,IconOffsets> fittedIcons=new Dictionary<string,IconOffsets>(StringComparer.Ordinal);
        readonly HashSet<Weapon> refreshWeapons=new HashSet<Weapon>();
        Weapon fitOwnerWeapon;
        bool FittedWeapon(Weapon gun)=>gun!=null && (nativeIds.Contains(gun.Id)||FitData.Model(gun.StringTemplateId));
        IconOffsets ReadIconFit(Item item)
        {
            if(fits==null || fits.Count==0 || !(item is Weapon gun) || string.IsNullOrEmpty(gun.Id) ||
                !FittedWeapon(gun))return null;
            if(!fittedIcons.TryGetValue(gun.Id,out var entry)){
                entry=IconOffsets.Read(fits,gun.Id,gun.StringTemplateId);
                fittedIcons[gun.Id]=entry;
            }
            return entry;
        }
        void RefreshFitIcon(Weapon gun)
        {
            if(gun==null)return;
            fittedIcons.Remove(gun.Id);
            refreshWeapons.Add(gun);
        }
        void FlushFitIcons()
        {
            if(refreshWeapons.Count==0)return;
            var pending=new List<Weapon>(refreshWeapons);
            refreshWeapons.Clear();
            foreach(var gun in pending){
                try{gun.RaiseRefreshEvent(true,false);}
                catch(Exception e){Logger.LogWarning("Twisted / inventory refresh "+e.Message);}
            }
        }
        static int FitIconKey(int original,Item item)
        {
            if(!Ready)return original;
            try{return app.ReadIconFit(item)?.CacheKey(original)??original;}
            catch(Exception e){app.Logger.LogWarning("Twisted / inventory key "+e.Message);return original;}
        }
        static void WrapFitIcon(Item __0,ref Capture __1)
        {
            if(!Ready || __1==null || !(__0 is Weapon w))return;
            try {
                var fit=app.ReadIconFit(w);
                if(fit==null)return;
                var capture=__1;
                __1=(model,pivot)=>CaptureFit(model,pivot,w,fit,capture);
            }catch(Exception e){app.Logger.LogWarning("Twisted / inventory render "+e.Message);}
        }
        static async Task<Sprite> CaptureFit(GameObject model,PreviewPivot pivot,Weapon w,IconOffsets fit,Capture capture)
        {
            var pass=new FitPass();
            try {
                try{if(model)fit.Place(model,w,pass);}
                catch(Exception e){
                    pass.Restore();
                    if(app!=null)app.Logger.LogWarning("Twisted / inventory offset "+e.Message);
                }
                // Native factory handles lights, bounds, aspect ratio, texture size and mips.
                return await capture(model,pivot);
            }finally{pass.Restore();}
        }
    }
}
