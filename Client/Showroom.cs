using System;
using System.Collections.Generic;
using EFT.InventoryLogic;
using EFT.UI.WeaponModding;
using UnityEngine;

namespace Nocturne
{
    public partial class Plugin
    {
        // Overlook also caches the original locators in ModIcons. Returning a
        // different Transform to the slot view alone leaves the lines in mid-air.
        static void InspectPin(Slot __2, CompoundItem __3, ref Transform __5)
        {
            if(!app || !__5 || __2==null || __3==null)return;
            var id=__3.StringTemplateId;
            if(id!=Kit.Id(1) && id!=Kit.Id(2))return;
            for(var p=__5;p;p=p.parent)
                if(p.TryGetComponent<Shell>(out var shell) && shell.Pin(__3,__2.ID,out var pin)){
                    shell.AlignMarker(__5,pin);
                    __5=pin;
                    return;
                }
        }
    }

    public sealed partial class Shell
    {
        readonly Dictionary<Transform,Vector3> movedMarkers=new Dictionary<Transform,Vector3>();
        internal void AlignMarker(Transform original,Transform pin)
        {
            // Only detached body armor in the inspection window. Never move a
            // real attachment mount, player skeleton or ancestor of our model.
            if(preview!="chest" || body || !original.parent || original==transform ||
                pin.IsChildOf(original) || original.IsChildOf(pieces[0].transform))return;
            if(!movedMarkers.ContainsKey(original))movedMarkers.Add(original,original.localPosition);
            original.localPosition=original.parent.InverseTransformPoint(pin.position);
        }
        void RestoreMarkers()
        {
            foreach(var pair in movedMarkers)if(pair.Key)pair.Key.localPosition=pair.Value;
            movedMarkers.Clear();
        }
        static readonly System.Reflection.FieldInfo rotationField=typeof(WeaponPreview).GetField("Rotator",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
        internal static Transform Pivot(WeaponPreview view)=>rotationField?.GetValue(view) as Transform;
        WeaponPreview pendingPreview;
        int attempts;
        internal void Place(WeaponPreview view)
        {
            pendingPreview=null;
            if(!view || preview==null || pieces.Count==0 || !pieces[0])return;
            attempts=3;
            pendingPreview=view;
            PositionPreview();
        }
        void PositionPreview()
        {
            if(!pendingPreview || preview==null || pieces.Count==0 || !pieces[0])return;
            var view=pendingPreview;
            if(--attempts<=0)pendingPreview=null;
            var cam=view.WeaponPreviewCamera;
            var pivot=Pivot(view);
            if(!cam || !pivot)return;
            // Work in the model's own frame. Skinned donor bounds can still be
            // in a character rest pose when the preview object is constructed.
            var root=pieces[0].transform;
            var box=Gallery.Get(preview).bounds;
            for(int i=1;i<pieces.Count;i++)Include(pieces[i],root,ref box);
            if(optic)Include(optic,root,ref box);
            if(FrameModel(cam,pivot,root,box,preview))pendingPreview=null;
        }
        internal static bool FrameModel(Camera cam,Transform pivot,Transform root,Bounds box,string label)
        {
            var transform=root.parent;
            if(!transform)return false;
            var focus=pivot.position;
            var lens=cam.transform.rotation;
            float depth=Vector3.Dot(focus-cam.transform.position,lens*Vector3.forward);
            var projection=cam.projectionMatrix;
            float px=Mathf.Abs(projection.m00),py=Mathf.Abs(projection.m11);
            if(!(depth>.001f && px>.001f && py>.001f))return false;

            var facing=Quaternion.Euler(0,label=="helmet"?158:label=="quad"?164:label=="pack"?155:171,0);
            var turn=lens*facing;
            float maximum=0;
            // Bound all eight corners in perspective, including the near side
            // of the box. Leave room for the title and slot labels.
            for(int i=0;i<8;i++){
                var d=facing*Corner(box.size,i);
                float support=Mathf.Max(px*Mathf.Abs(d.x),py*Mathf.Abs(d.y));
                maximum=Mathf.Max(maximum,support-(cam.orthographic?0:.715f*d.z));
            }
            float size=.715f*(cam.orthographic?1:depth)/maximum;
            if(!(size>.0001f && size<1000f))return false;
            var parent=transform.lossyScale;
            if(Mathf.Abs(parent.x*parent.y*parent.z)<.00000001f)return false;
            root.localRotation=Quaternion.Inverse(transform.rotation)*turn;
            root.localScale=new Vector3(size/parent.x,size/parent.y,size/parent.z);
            root.localPosition=transform.InverseTransformPoint(focus-turn*(box.center*size));
            return true;
        }
        static Vector3 Corner(Vector3 size,int n)=>new Vector3(
            size.x*((n&1)==0?-.5f:.5f),size.y*((n&2)==0?-.5f:.5f),size.z*((n&4)==0?-.5f:.5f));
        static void Include(GameObject part,Transform root,ref Bounds bounds)
        {
            if(!part || part.transform.parent!=root || !part.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh)return;
            var b=f.sharedMesh.bounds;
            var t=part.transform;
            for(int j=0;j<8;j++){
                var v=t.localPosition+t.localRotation*Vector3.Scale(b.center+Corner(b.size,j),t.localScale);
                bounds.Encapsulate(new Bounds(v,Vector3.zero));
            }
        }

        // Local marker coordinates in metres, measured on the N-01/N-02 meshes.
        static readonly Vector3[] crownPins={
            new Vector3(0,.127f,0),new Vector3(0,.028f,-.116f),new Vector3(0,.015f,.132f),
            new Vector3(0,-.071f,.151f),new Vector3(-.10f,-.01f,0)};
        static readonly Vector3[] vestPins={
            new Vector3(0,-.067f,.161f),new Vector3(0,-.06f,-.154f),
            new Vector3(-.176f,-.082f,0),new Vector3(.176f,-.082f,0),
            new Vector3(0,.173f,.078f),new Vector3(-.235f,.096f,.008f),new Vector3(.235f,.096f,.008f),
            new Vector3(0,-.413f,.177f)};
        internal bool Pin(CompoundItem item,string slot,out Transform result)
        {
            result=null;
            if(preview==null || source?.StringTemplateId!=item?.StringTemplateId || pieces.Count==0 || !pieces[0] || string.IsNullOrEmpty(slot))return false;
            Vector3? point=null;
            if(preview=="helmet"){
                if(slot.Equals("mod_nvg",StringComparison.OrdinalIgnoreCase))point=Socket;
                for(int i=0;i<crownPins.Length;i++)
                    if(slot.Equals(Protection.Head[i],StringComparison.OrdinalIgnoreCase))point=crownPins[i];
            }else if(preview=="chest"){
                for(int i=0;i<vestPins.Length;i++){
                    if(slot.Equals(Protection.Soft[i],StringComparison.OrdinalIgnoreCase))point=vestPins[i];
                    if(slot.Equals(Protection.Socket(false,i,false),StringComparison.OrdinalIgnoreCase))
                        point=vestPins[i]+Vector3.up*(i<4?.083f:.04f);
                }
                if(slot.Equals(Protection.Soft[14],StringComparison.OrdinalIgnoreCase) ||
                    slot.Equals(Protection.Socket(false,14,false),StringComparison.OrdinalIgnoreCase))point=new Vector3(0,-.374f,-.18f);
            }
            if(!point.HasValue)return false;
            var root=pieces[0].transform;
            string name="NOC_pin_"+slot;
            result=root.Find(name);
            if(!result){
                result=new GameObject(name).transform;
                result.SetParent(root,false);
            }
            result.localPosition=point.Value;
            return true;
        }
    }
}
