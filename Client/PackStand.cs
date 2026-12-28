using System;
using System.Collections.Generic;
using EFT.InventoryLogic;
using EFT.UI.WeaponModding;
using UnityEngine;

namespace Nocturne
{
    // A backpack can be a folded, disabled or renderer-free prefab in the
    // compact window. Keep this model on the UI turntable, outside that prefab.
    public sealed class PackStand : MonoBehaviour
    {
        WeaponPreview view;
        GameObject donor,model;
        readonly List<Renderer> hidden=new List<Renderer>();
        MeshRenderer surface;
        bool framed;
        internal bool Rendered=>Visible && surface && surface.enabled && !surface.forceRenderingOff && surface.isVisible;
        int settling;
        internal bool Visible=>framed && model && model.activeInHierarchy;
        internal static bool Bind(WeaponPreview view,Item item,GameObject original)
        {
            if(!view)return false;
            var stand=view.GetComponent<PackStand>();
            if(item?.StringTemplateId!=Kit.Id(4) || !Gallery.Get("pack")){
                if(stand)stand.Clear();
                return false;
            }
            if(!stand)stand=view.gameObject.AddComponent<PackStand>();
            try{
                if(original && stand.donor!=original)stand.Clear();
                stand.view=view;
                if(original){
                    stand.donor=original;
                    if(original.TryGetComponent<Shell>(out var old))old.Remove();
                    stand.framed=false;
                }
                stand.settling=3;
                stand.Sync();
                return true;
            }catch(Exception e){
                stand.Clear();
                Debug.LogWarning("NOCTURNE / N-04 setup "+e.Message);
                return false;
            }
        }
        internal static void End(WeaponPreview view)
        {
            if(view && view.TryGetComponent<PackStand>(out var stand))stand.Clear();
        }
        static int VisibleLayer(Camera camera,int preferred,int alternate)
        {
            int mask=camera.cullingMask;
            if((mask&(1<<preferred))!=0)return preferred;
            if((mask&(1<<alternate))!=0)return alternate;
            for(int i=0;i<32;i++)if((mask&(1<<i))!=0)return i;
            return -1;
        }
        internal void Sync()
        {
            if(!view)return;
            var cam=view.WeaponPreviewCamera;
            var pivot=Shell.Pivot(view);
            if(!cam || !pivot || !pivot.gameObject.activeInHierarchy)return;
            int layer=VisibleLayer(cam,donor?donor.layer:pivot.gameObject.layer,pivot.gameObject.layer);
            if(layer<0)return;
            if(!model || model.transform.parent!=pivot){
                DropModel();
                model=Gallery.Add("pack",pivot,Vector3.zero,Quaternion.identity,Vector3.one,layer);
                if(!model)return;
                model.SetActive(false);
                surface=model.GetComponent<MeshRenderer>();
            }
            model.layer=layer;
            if(!framed || settling>0){
                if(!Shell.FrameModel(cam,pivot,model.transform,Gallery.Get("pack").bounds,"pack"))return;
                framed=true;
                if(settling>0)settling--;
            }
            if(!model.activeSelf)model.SetActive(true);
            var own=surface;
            own.enabled=true;own.forceRenderingOff=false;
            if(!donor)return;
            foreach(var r in donor.transform.GetComponentsInChildren<Renderer>(true)){
                if(!r || r==own || r.forceRenderingOff || !(r is SkinnedMeshRenderer || r is MeshRenderer))continue;
                if(!hidden.Contains(r))hidden.Add(r);
                r.forceRenderingOff=true;
            }
        }
        void LateUpdate()
        {
            if(!view)return;
            if(Visible && settling==0 && model.transform.parent==Shell.Pivot(view) && surface &&
               surface.enabled && !surface.forceRenderingOff && view.WeaponPreviewCamera &&
               (view.WeaponPreviewCamera.cullingMask & (1<<model.layer))!=0)return;
            try{Sync();}
            catch(Exception e){Clear();Debug.LogWarning("NOCTURNE / N-04 fitting "+e.Message);}
        }
        void DropModel()
        {
            if(model){model.SetActive(false);Destroy(model);}
            model=null;surface=null;framed=false;
        }
        void Clear()
        {
            DropModel();
            foreach(var r in hidden)if(r)r.forceRenderingOff=false;
            hidden.Clear();
            donor=null;view=null;settling=0;
        }
        void OnDisable()=>Clear();
        void OnDestroy()=>Clear();
    }
}
