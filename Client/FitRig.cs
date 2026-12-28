using System;
using System.Collections.Generic;
using System.Reflection;
using EFT;
using EFT.InventoryLogic;
using EFT.AssetsManager;
using HarmonyLib;
using UnityEngine;

namespace Nocturne
{
    // Resolve the actual item view via EFT's slot dictionary. A bare mounting
    // bone, a stock hinge or a hand IK target must never be treated as a mesh.
    internal sealed class FitRig
    {
        internal sealed class Entry {
            internal string Key,StoredKey;
            internal Slot Slot;
            internal Item Item;
            internal Transform Target, Basis;
            internal ContainerCollectionView.SlotView View;
            internal bool Grip;
            internal bool Live => Target && Basis && Target.parent && (View!=null ? View.ItemView==Target : Target.parent==Basis) && ReferenceEquals(Slot.ContainedItem,Item);
        }
        internal readonly List<Entry> Parts=new List<Entry>();
        internal string WholeKey, WholeStored, Owner;
        internal string Storage(string path)=>Owner==null || path==null?null:path.Insert(2,Owner+"/");
        internal Transform Root, Reference;
        internal Weapon Weapon;
        internal GameObject Model;
        internal ContainerCollectionView Map;
        // Reload events may deliver the inventory item and the pooled mesh on
        // different frames. Watch just the magazine slot(s) between full scans.
        readonly struct MagazineWatch
        {
            readonly Slot slot;
            readonly ContainerCollectionView map;
            readonly Item loaded,visible;
            readonly Transform visual;
            internal MagazineWatch(Slot s,ContainerCollectionView c){
                slot=s;map=c;loaded=s.ContainedItem;
                c.ContainerBones.TryGetValue(s,out var v);
                visible=v?.Item;visual=v?.ItemView;
            }
            internal bool Changed(){
                if(!ReferenceEquals(loaded,slot.ContainedItem))return true;
                if(map.ContainerBones==null)return visible!=null || visual;
                map.ContainerBones.TryGetValue(slot,out var v);
                return !ReferenceEquals(visible,v?.Item) || !ReferenceEquals(visual,v?.ItemView);
            }
        }
        readonly List<MagazineWatch> watched=new List<MagazineWatch>();
        internal bool MagazineChanged(){
            foreach(var entry in watched)if(entry.Changed())return true;
            return false;
        }
        readonly List<AssetPoolObject> pools=new List<AssetPoolObject>();
        readonly List<string> contacts=new List<string>();
        static readonly FieldInfo Collection = AccessTools.Field(typeof(AssetPoolObject),"ContainerCollectionView");
        internal void Clear()
        {
            Parts.Clear();contacts.Clear();pools.Clear();watched.Clear();
            WholeKey=WholeStored=Owner=null; Root=Reference=null;Weapon=null;Model=null;Map=null;
        }
        // The entire chain is part of the key: a stock on a tube is distinct
        // from the same stock mounted directly, including numbered rail positions.
        internal static string Key(Slot slot, Item item, out Weapon owner)
        {
            owner=null;
            if(!(item is Mod) || slot==null || !ReferenceEquals(slot.ContainedItem,item))return null;
            string path="";
            for(int i=0;i<32 && slot!=null;i++){
                if(string.IsNullOrEmpty(slot.ID) || string.IsNullOrEmpty(item.StringTemplateId))return null;
                path=FitData.Segment(slot.ID,item.StringTemplateId)+(path.Length>0?"/"+path:"");
                var parent=slot.ParentItem;
                if(parent is Weapon weapon){
                    owner=weapon;
                    return FitData.Part(weapon.StringTemplateId,path);
                }
                if(!(parent is Mod))break;
                item=parent; slot=parent.CurrentAddress?.Container as Slot;
            }
            return null;
        }
        internal static bool IsGrip(Slot slot,Item mod)
        {
            string type=SocketCatalog.Key(slot.ID);
            if(type=="mod_foregrip"||type=="mod_pistol_grip")return true;
            if(type!="mod_stock")return false;
            if((mod.Template?._name??"").IndexOf("cqr",StringComparison.OrdinalIgnoreCase)>=0)return true;
            try{return (mod.LocalizedShortName()??"").IndexOf("cqr",StringComparison.OrdinalIgnoreCase)>=0;}
            catch{return false;}
        }
        internal Entry Find(Slot slot,Transform bone)
        {
            foreach(var e in Parts)if(ReferenceEquals(e.Slot,slot) || (bone && e.Basis==bone))return e;
            var key=Key(slot,slot?.ContainedItem,out _);
            return key==null?null:Parts.Find(x=>x.Key==key);
        }
        internal void Scan(GameObject model,Weapon weapon,ContainerCollectionView map,Transform root,string owner=null)
        {
            Clear();
            if(!model || !root || weapon==null)return;
            Model=model;Weapon=weapon;Map=map;Root=root;Owner=owner??weapon.Id;
            Read(map);
            model.GetComponentsInChildren<AssetPoolObject>(true,pools);
            foreach(var pool in pools){
                if(!pool)continue;
                var c=Collection?.GetValue(pool) as ContainerCollectionView;
                if(c!=null && c!=map)Read(c);
            }
            pools.Clear();
            // The first direct socket in template order provides the same reference
            // axes in the rotating preset preview and on the animated weapon.
            Finish();
        }
        internal void Finish()
        {
            var weapon=Weapon;
            Reference=null;
            if(weapon.Slots!=null)foreach(var s in weapon.Slots){
                foreach(var e in Parts)if(e.Slot.ParentItem is Weapon && e.Slot.ID==s.ID){
                    Reference=e.Basis;break;
                }
                if(Reference)break;
            }
            if(!Reference)Reference=Root;
            WholeKey=FitData.Whole(weapon.StringTemplateId,contacts);
            WholeStored=Storage(WholeKey);
        }

        // Some preview instances release their collection after assembly. Resolve
        // only an unambiguous pooled item directly below the mod icon's own bone.
        internal void FromIcon(Slot s,Transform bone)
        {
            if(!bone || !bone.IsChildOf(Root) || !(s?.ContainedItem is Mod mod))return;
            foreach(var p in Parts)if(p.Basis==bone || ReferenceEquals(p.Slot,s))return;
            Transform target=null;
            for(int i=0;i<bone.childCount;i++){
                var child=bone.GetChild(i);
                if(!child.GetComponent<AssetPoolObject>())continue;
                if(target)return;
                target=child;
            }
            if(target)Add(s,mod,target,bone,null);
        }
        internal bool Unchanged()
        {
            if(Weapon==null || !Root || !Reference || Parts.Count==0)return false;
            foreach(var part in Parts)if(!part.Live || !part.Target.IsChildOf(Root))return false;
            int n=0;
            foreach(var s in Weapon.AllSlots)if(s?.ContainedItem is Mod)n++;
            return n==Parts.Count;
        }
        void Read(ContainerCollectionView map)
        {
            if(map?.ContainerBones==null)return;
            foreach(var pair in map.ContainerBones){
                if(!(pair.Key is Slot s))continue;
                if(s.ID!=null && s.ID.StartsWith("mod_magazine",StringComparison.Ordinal) &&
                    SocketCatalog.Key(s.ID)=="mod_magazine")watched.Add(new MagazineWatch(s,map));
                if(!(s.ContainedItem is Mod mod))continue;
                var view=pair.Value;
                if(view==null || !view.ItemView || !view.Bone || view.Bone==view.ItemView ||
                    view.ItemView==Root || !view.ItemView.IsChildOf(Root))continue;
                if(view.Item!=null && view.Item.StringTemplateId!=mod.StringTemplateId)continue;
                Add(s,mod,view.ItemView,view.Bone,view);
            }
        }
        void Add(Slot s,Mod mod,Transform target,Transform bone,ContainerCollectionView.SlotView view)
        {
            string key=Key(s,mod,out var owner);
            if(key==null || owner.StringTemplateId!=Weapon.StringTemplateId)return;
            foreach(var p in Parts)if(p.Target==target || p.Key==key)return;
            var entry=new Entry{Key=key,StoredKey=Storage(key),Slot=s,Item=mod,View=view,Target=target,
                Basis=bone,Grip=IsGrip(s,mod)};
            Parts.Add(entry);
            if(entry.Grip || SocketCatalog.Key(s.ID)=="mod_stock")contacts.Add(key);
        }
    }

    // Render-scope changes only. Do not write to item templates, mount bones,
    // fire control, hands or animation targets. Capture every new animated pose.
    internal sealed class FitPass
    {
        readonly struct Edit {
            internal readonly Transform Target,Parent;
            internal readonly Vector3 Local;
            internal Edit(Transform t){Target=t;Parent=t.parent;Local=t.localPosition;}
        }
        readonly List<Edit> edits=new List<Edit>();
        internal void Shift(Transform target,Transform basis,FitOffset offset,Transform left,Transform right,Camera camera)
        {
            if(offset.Zero || !offset.Valid || !target || !target.parent || !basis ||
               (left && left.IsChildOf(target)) || (right && right.IsChildOf(target)) ||
               (camera && camera.transform.IsChildOf(target)))return;
            var delta=basis.TransformVector(new Vector3(offset.X,offset.Y,offset.Z)*.001f);
            var d=target.parent.InverseTransformVector(delta);
            if(!(d.sqrMagnitude<=4f))return;
            edits.Add(new Edit(target));
            target.localPosition+=d;
        }
        internal void Restore()
        {
            for(int i=edits.Count-1;i>=0;i--){
                var e=edits[i];
                if(e.Target && e.Target.parent==e.Parent)e.Target.localPosition=e.Local;
            }
            edits.Clear();
        }
    }
}
