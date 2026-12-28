using System;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.WeaponModding;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Nocturne
{
    public partial class Plugin
    {
        static void SetupPack(WeaponPreview __instance,Item __0)
        {
            if(app)PackStand.Bind(__instance,__0,null);
        }
        static void ClosePack(WeaponPreview __instance)=>PackStand.End(__instance);
        static void ShroudHint(ModdingScreenSlotView __instance, Slot __2, CompoundItem __3)
        {
            // The common EFT filter row paints weapon class pictograms even
            // on a shroud. Do not remove its actual item, label or drop target.
            if(app && __instance && __3?.StringTemplateId==Kit.Id(1) && __2?.ID=="mod_nvg")
                try{AccessTools.Method(typeof(ModdingScreenSlotView),"ClearFilters")?.Invoke(__instance,null);}
                catch(Exception e){app.Logger.LogWarning("NOCTURNE / N-01 shroud "+e.Message);}
        }
        static void ShowPackPanel(ItemSpecificationPanel panel,Item item)
        {
            if(!panel)return;
            try{
                if(panel.TryGetComponent<PackPanel>(out var old))old.ResetPanel();
                if(item?.StringTemplateId!=Kit.Id(4))return;
                var fallback=old?old:panel.gameObject.AddComponent<PackPanel>();
                fallback.Open(panel,item,()=>app.ReadSprite(3,0x6E011000,384,384));
            }catch(Exception e){app.Logger.LogWarning("NOCTURNE / pack window "+e.Message);}
        }
    }

    // Some compact panels populate the camera asynchronously, without a
    // PositionGameObject callback. The icon is also available during loading.
    public sealed class PackPanel:MonoBehaviour
    {
        static readonly System.Reflection.FieldInfo preview=AccessTools.Field(typeof(ItemSpecificationPanel),"_weaponPreview");
        static readonly System.Reflection.FieldInfo image=AccessTools.Field(typeof(ItemSpecificationPanel),"_cameraImage");
        static readonly System.Reflection.FieldInfo subject=AccessTools.Field(typeof(WeaponPreview),"_currentItem");
        static readonly System.Reflection.FieldInfo original=AccessTools.Field(typeof(WeaponPreview),"_originalObject");
        ItemSpecificationPanel panel;
        Item item;
        WeaponPreview view;
        GameObject donor;
        PackStand stand;
        Image icon;
        Func<Sprite> load;
        internal void Open(ItemSpecificationPanel owner,Item pack,Func<Sprite> fallback)
        {
            panel=owner;item=pack;load=fallback;
        }
        void LateUpdate()=>RefreshPanel();
        internal void RefreshPanel()
        {
            if(!panel)return;
            try{
                var current=preview?.GetValue(panel) as WeaponPreview;
                var model=current?original?.GetValue(current) as GameObject:null;
                var shown=current?subject?.GetValue(current) as Item:null;
                if(current && (!stand || current!=view || model!=donor) &&
                    (shown==null || shown.StringTemplateId==item.StringTemplateId)){
                    view=current;donor=model;
                    PackStand.Bind(view,item,donor);
                    stand=view.GetComponent<PackStand>();
                }
                bool show=!current || current!=view || !stand || !stand.Rendered;
                if(show && !icon && load!=null && image?.GetValue(panel) is CameraImage target && target){
                    var sprite=load();load=null;
                    if(!sprite)return;
                    icon=new GameObject("NOC / N-04 loading",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image)).GetComponent<Image>();
                    icon.gameObject.layer=target.gameObject.layer;
                    var rect=icon.rectTransform;
                    rect.SetParent(target.transform,false);
                    rect.anchorMin=new Vector2(.05f,.06f);rect.anchorMax=new Vector2(.95f,.94f);
                    rect.offsetMin=rect.offsetMax=Vector2.zero;
                    icon.sprite=sprite;icon.preserveAspect=true;icon.raycastTarget=false;
                }
                if(icon && icon.enabled!=show)icon.enabled=show;
            }catch(Exception e){ResetPanel();Debug.LogWarning("NOCTURNE / N-04 panel "+e.Message);}
        }
        internal void ResetPanel()
        {
            if(icon){icon.enabled=false;Destroy(icon.gameObject);}
            icon=null;load=null;panel=null;stand=null;item=null;view=null;donor=null;
        }
        void OnDisable()=>ResetPanel();
        void OnDestroy()=>ResetPanel();
    }
}
