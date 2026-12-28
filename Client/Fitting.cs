using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.WeaponModding;
using HarmonyLib;
using UnityEngine;

namespace Nocturne
{
    public partial class Plugin
    {
        static readonly FieldInfo PreviewField=AccessTools.Field(typeof(EditBuildScreen),"_weaponPreview");
        static readonly FieldInfo OriginalField=AccessTools.Field(typeof(WeaponPreview),"_originalObject");
        static readonly FieldInfo PositionedField=AccessTools.Field(typeof(WeaponPreview),"_positionedObject");
        static readonly FieldInfo ShownItemField=AccessTools.Field(typeof(WeaponPreview),"_currentItem");
        static readonly FieldInfo EditorItemField=AccessTools.Field(typeof(EditBuildScreen),"Item");
        static readonly FieldInfo HandsMapField=AccessTools.Field(typeof(Player.FirearmController),"CCV");

        static readonly FieldInfo IconsField=AccessTools.Field(typeof(EditBuildScreen),"ModIcons");
        static readonly FieldInfo IconSlot=AccessTools.Field(typeof(ModdingScreenSlotView),"_slot");
        static readonly FieldInfo IconBone=AccessTools.Field(typeof(ModdingScreenSlotView),"_modBone");
        FitData fits;
        string fitOwnerId,fitTemplate;
        readonly Dictionary<WeaponPreview,FitRig> inspections=new Dictionary<WeaponPreview,FitRig>();
        partial void FitOwner(Weapon w)
        {
            if(fitTemplate!=w.StringTemplateId)activeFit=null;
            if(fitOwnerId!=w.Id){CancelFit();shownRig.Clear();}
            fitOwnerId=w.Id;fitTemplate=w.StringTemplateId;fitOwnerWeapon=w;
        }
        static void OpenFitInspection(WeaponPreview __instance,GameObject __0,Item ____currentItem)
        {
            if(!Ready || !__instance)return;
            app.inspections.Remove(__instance);
            if(!__0 || app.fits==null || app.fits.Count==0 || !(____currentItem is Weapon w) || !app.FittedWeapon(w))return;
            try{
                var rig=new FitRig();
                rig.Scan(__0,w,null,__0.transform);
                app.inspections[__instance]=rig;
            }catch(Exception e){app.Logger.LogWarning("Twisted / inspect fit "+e.Message);}
        }
        static void CloseFitInspection(WeaponPreview __instance)
        {
            if(app && __instance)app.inspections.Remove(__instance);
        }
        FitPanel pad;
        readonly FitRig shownRig=new FitRig(), heldRig=new FitRig();
        readonly FitMotion motion=new FitMotion();
        readonly FitPass fitPass=new FitPass();
        Camera rendering, previewCamera;
        Slot offered;
        Transform offeredBone;
        string editKey,wholeKey;
        FitOffset partDraft,wholeDraft;
        bool wholeMode, inPass;
        float scanAt, heldAt, retryFit;
        bool Moving=>pad!=null && pad.Expanded && editKey!=null;

        void InitFit()
        {
            try {
                fits=new FitData(Path.Combine(Folder,"Twisted","alignment.tsv"));
                Hook(typeof(ModdingScreenSlotView),"HoverStartHandler",nameof(FitHover),true);
                Hook(typeof(ModdingScreenSlotView),"DropDownButtonClickHandler",nameof(FitClick));
                Hook(typeof(WeaponPreview),"PositionGameObject",nameof(OpenFitInspection),true);
                Hook(typeof(WeaponPreview),"DestroyOriginalObject",nameof(CloseFitInspection));
                try{fits.Models=new FitData(Path.Combine(Folder,"Twisted","model-alignment.tsv"),true);}
                catch(Exception e){Logger.LogWarning("Twisted / model adjustments "+e.Message);}
                InitPresets();
                Camera.onPreCull+=BeginFitPass;
                Camera.onPostRender+=EndFitPass;
                Application.onBeforeRender+=FitBeforeFrame;
            } catch(Exception e){Logger.LogWarning("Twisted / alignment init "+e.Message);}
        }
        void FitBeforeFrame(){ if(inPass)ResetFitPass(); }
        void ShutdownFit()
        {
            DrainFits();
            Camera.onPreCull-=BeginFitPass;
            Camera.onPostRender-=EndFitPass;
            Application.onBeforeRender-=FitBeforeFrame;
            DisableFit();
        }
        partial void DisableFit()
        {
            EndFitting();
            heldRig.Clear();inspections.Clear();
        }
        partial void EndFitting()
        {
            ResetFitPass();
            CancelFit();
            pad?.Dispose();pad=null;
            previewCamera=null;fitOwnerWeapon=null;fitOwnerId=fitTemplate=null;activeFit=null;
            shownRig.Clear();
        }
        void CancelFit()
        {
            motion.End();editKey=wholeKey=null;
            offered=null;offeredBone=null;
            pad?.Close();
        }
        void FitFailure(Exception e)
        {
            retryFit=Time.unscaledTime+3;
            DisableFit();
            Logger.LogWarning("Twisted / alignment "+e);
        }

        static void FitHover(ModdingScreenSlotView __instance,Slot ____slot,Transform ____modBone,
            Transform ____moddingItemContainer,IItemObserverScreen ____moddingScreen)
        {
            if(!Ready || !app.InBuilder || app.fits==null || app.Moving || app.picker!=null ||
                !ReferenceEquals(____moddingScreen,app.editor) || Time.unscaledTime<app.retryFit)return;
            try {app.OfferFit(__instance,____slot,____modBone,____moddingItemContainer);}
            catch(Exception e){app.FitFailure(e);}
        }
        static bool FitClick(ModdingScreenSlotView __instance,Slot ____slot,Transform ____modBone,
            Transform ____moddingItemContainer,IItemObserverScreen ____moddingScreen)
        {
            if(!Ready || !app.InBuilder || app.fits==null || !ReferenceEquals(____moddingScreen,app.editor))return true;
            try {
                app.CancelFit();
                if((Input.GetKey(KeyCode.LeftAlt)||Input.GetKey(KeyCode.RightAlt)) && app.picker==null &&
                    app.OfferFit(__instance,____slot,____modBone,____moddingItemContainer)){
                    app.PanelActionFit(1);
                    return !app.Moving;
                }
            }catch(Exception e){app.FitFailure(e);}
            return true;
        }
        bool OfferFit(ModdingScreenSlotView view,Slot slot,Transform bone,Transform card)
        {
            if(!(slot?.ContainedItem is Mod) || slot.Deleted || slot.Locked || slot.ContainedItem.QuestItem ||
                desk!=null || editing!=null) {CancelFit();return false;}
            var anchor=card as RectTransform;
            if(!anchor || !anchor.gameObject.activeInHierarchy || anchor.rect.width<20 || anchor.rect.height<20)anchor=view.transform as RectTransform;
            if(!anchor || !(editor.transform is RectTransform parent))return false;
            if(pad==null || !pad.Valid)pad=new FitPanel(parent,Russian,PanelActionFit,FitDown,motion.End);
            offered=slot;offeredBone=bone;
            pad.Offer(anchor);return true;
        }

        void ReadPreview(bool force)
        {
            var preview=PreviewField?.GetValue(editor) as WeaponPreview;
            if(!preview)preview=editor.GetComponentInChildren<WeaponPreview>(true);
            previewCamera=preview?preview.WeaponPreviewCamera:null;
            var model=preview?OriginalField?.GetValue(preview) as GameObject:null;
            if(!model && preview && PositionedField?.GetValue(preview) is Transform pos && pos)model=pos.gameObject;
            var w=(preview?ShownItemField?.GetValue(preview) as Weapon:null)??EditorItemField?.GetValue(editor) as Weapon;
            if(!model || w==null || !previewCamera || fitOwnerId==null || w.StringTemplateId!=fitTemplate){shownRig.Clear();return;}
            if(!force && shownRig.Model==model && ReferenceEquals(shownRig.Weapon,w))force=shownRig.MagazineChanged();
            if(force || shownRig.Model!=model || !ReferenceEquals(shownRig.Weapon,w) || Time.unscaledTime>=scanAt){
                scanAt=Time.unscaledTime+.45f;
                if(!force && shownRig.Model==model && ReferenceEquals(shownRig.Weapon,w) && shownRig.Unchanged())return;
                shownRig.Scan(model,w,null,model.transform,fitOwnerId);
                if(IconsField?.GetValue(editor) is Dictionary<Transform,ModdingScreenSlotView> icons){
                    foreach(var kv in icons){
                        if(!kv.Value)continue;
                        var s=IconSlot?.GetValue(kv.Value) as Slot;
                        var b=IconBone?.GetValue(kv.Value) as Transform;
                        shownRig.FromIcon(s,b?b:kv.Key);
                    }
                }
                shownRig.FromIcon(offered,offeredBone);
                shownRig.Finish();
            }
        }
        void ReadHeld()
        {
            if(fits.Count==0 || !Active || !(local.HandsController is Player.FirearmController fc) ||
                fc.Weapon==null || !fc.WeaponRoot || !FittedWeapon(fc.Weapon)){
                if(heldRig.Weapon!=null)heldRig.Clear();
                return;
            }
            bool same=heldRig.Root==fc.WeaponRoot && ReferenceEquals(heldRig.Weapon,fc.Weapon);
            bool reload=same && heldRig.MagazineChanged();
            if(same && !reload && Time.unscaledTime<heldAt)return;
            var map=HandsMapField?.GetValue(fc) as ContainerCollectionView;
            heldAt=Time.unscaledTime+.55f;
            if(same && !reload && ReferenceEquals(heldRig.Map,map) && heldRig.Unchanged())return;
            heldRig.Scan(fc.WeaponRoot.gameObject,fc.Weapon,map,fc.WeaponRoot);
        }
        void PanelActionFit(int code)
        {
            try {
                motion.End();
                if(!InBuilder || !Ready || !pad.Valid || code==2){CancelFit();return;}
                if(code==1) {
                    ReadPreview(true);
                    var entry=shownRig.Find(offered,offeredBone);
                    if(entry==null || !entry.Live || !previewCamera){
                        Logger.LogWarning("Twisted / missing live item view "+offered?.ID+" ("+shownRig.Parts.Count+" items)");
                        CancelFit();return;
                    }
                    editKey=entry.Key;wholeKey=shownRig.WholeKey;wholeMode=entry.Grip;
                    partDraft=PreviewValue(editKey);wholeDraft=PreviewValue(wholeKey);
                    string name=null;
                    try{name=entry.Item.LocalizedShortName();}catch{}
                    pad.Expand(string.IsNullOrEmpty(name)?offered.ID:name,wholeMode);
                    return;
                }
                if(!Moving)return;
                if(code==3 || code==4){wholeMode=code==4;pad.Mode(wholeMode);}
                if(code==5){if(wholeMode)wholeDraft=default;else partDraft=default;}
                if(code==6){
                    var currentView=shownRig.Find(offered,offeredBone);
                    if(currentView==null || !currentView.Live || currentView.Key!=editKey || shownRig.WholeKey!=wholeKey){
                        CancelFit();return;
                    }
                    try {
                        fits.Save(shownRig.Storage(editKey),partDraft,shownRig.Storage(wholeKey),wholeDraft);
                        RefreshFitIcon(fitOwnerWeapon);
                        UpdatePreset();
                        heldAt=0; CancelFit();
                    }catch(Exception e){pad.Error();Logger.LogWarning("Twisted / save alignment "+e.Message);}
                }
            }catch(Exception e){FitFailure(e);}
        }
        static bool FitFine=>Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
        void FitDown(int direction)
        {
            if(!Moving)return;
            try {NudgeFit(motion.Begin(direction,Time.unscaledTime,FitFine));}
            catch(Exception e){FitFailure(e);}
        }
        void NudgeFit(float mm)
        {
            if(mm<=0 || !previewCamera || !Moving)return;
            var entry=shownRig.Find(offered,offeredBone);
            if(entry==null || !entry.Live || entry.Key!=editKey){CancelFit();return;}
            var basis=wholeMode ? shownRig.Reference : entry.Basis;
            if(!basis)return;
            var cam=previewCamera.transform;
            var dir=motion.Direction==1?cam.up:motion.Direction==2?cam.right:motion.Direction==3?-cam.up:-cam.right;
            // Keep the displacement in model-local millimetres. Orbiting the preview
            // changes the direction of subsequent nudges, never the existing offset.
            var v=basis.InverseTransformVector(dir).normalized*mm;
            var next=(wholeMode?wholeDraft:partDraft).Move(v.x,v.y,v.z);
            if(wholeMode)wholeDraft=next;else partDraft=next;
        }

        void TickFit()
        {
            DrainFits();
            FlushFitIcons();
            if(fits==null || Time.unscaledTime<retryFit)return;
            try {
                if(inPass)ResetFitPass();
                if(!Ready){
                    if(pad!=null || shownRig.Weapon!=null || heldRig.Weapon!=null || inspections.Count>0)DisableFit();
                    return;
                }
                ReadHeld();
                if(!InBuilder){
                    if(pad!=null || shownRig.Weapon!=null)EndFitting();
                    return;
                }
                if(fits.Count!=0 || activeFit!=null || Moving)ReadPreview(false);
                if(pad==null || !pad.Visible)return;
                if(!Application.isFocused || desk!=null || picker!=null || !pad.Follow() ||
                    Input.GetKeyDown(KeyCode.Escape)){ CancelFit();return; }
                if(!Moving)return;
                var entry=shownRig.Find(offered,offeredBone);
                if(entry==null || !entry.Live || entry.Key!=editKey || wholeKey!=shownRig.WholeKey){
                    CancelFit();return;
                }
                if(motion.Direction!=0)NudgeFit(motion.Tick(Time.unscaledTime,Input.GetMouseButton(0),FitFine));
            }catch(Exception e){FitFailure(e);}
        }

        // Camera callbacks isolate all draft and saved offsets from EFT animation,
        // hand placement, reload and inventory updates. Nested renders share the pose.
        void BeginFitPass(Camera cam)
        {
            if(!Ready || fits==null || inPass || !cam || (fits.Count==0 && !Moving && activeFit==null))return;
            try {
                if(cam==previewCamera && InBuilder && shownRig.Root){
                    rendering=cam;inPass=true;
                    DrawFit(shownRig,Moving,null,null,cam);
                    return;
                }
                foreach(var pair in inspections){
                    var rig=pair.Value;
                    if(!pair.Key || !rig.Root || pair.Key.WeaponPreviewCamera!=cam || !FittedWeapon(rig.Weapon))continue;
                    rendering=cam;inPass=true;
                    DrawFit(rig,false,null,null,cam);
                    return;
                }
                if(Active && heldRig.Root && local.HandsController is Player.FirearmController hands &&
                    hands.WeaponRoot==heldRig.Root && ReferenceEquals(heldRig.Weapon,hands.Weapon)){
                    var bones=local.PlayerBones;
                    if(!bones || !bones.LeftPalm || !bones.RightPalm)return;
                    rendering=cam;inPass=true;
                    DrawFit(heldRig,false,bones.LeftPalm,bones.RightPalm,cam);
                }
            }catch(Exception e){FitFailure(e);}
        }
        void DrawFit(FitRig rig,bool draft,Transform left,Transform right,Camera cam)
        {
            var preview=ReferenceEquals(rig,shownRig)?activeFit:null;
            var body=draft?wholeDraft:preview!=null && preview.Rows.TryGetValue(rig.WholeKey,out var whole)?whole:fits.Get(rig.WholeStored);
            fitPass.Shift(rig.Root,rig.Reference,body,left,right,cam);
            foreach(var entry in rig.Parts){
                var value=draft && entry.Key==editKey ? partDraft :
                    preview!=null && preview.Lookup(entry.Key,fits,entry.StoredKey,out var part)?part:fits.Get(entry.StoredKey);
                if(!value.Zero && entry.Live && entry.Target.IsChildOf(rig.Root))
                    fitPass.Shift(entry.Target,entry.Basis,value,left,right,cam);
            }
        }
        void EndFitPass(Camera cam){if(inPass && cam==rendering)ResetFitPass();}
        void ResetFitPass(){inPass=false;rendering=null;fitPass.Restore();}
    }
}
