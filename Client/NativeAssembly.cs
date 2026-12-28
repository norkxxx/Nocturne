using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;
using UnityEngine;

namespace Nocturne
{
    // EFT owns the build, preview, item purchases and inventory transactions.
    // These callbacks change the candidate list on the requested screen only.
    public partial class Plugin
    {
        readonly HashSet<string> nativeIds = new HashSet<string>(StringComparer.Ordinal);
        readonly HashSet<string> experimentalIds = new HashSet<string>(StringComparer.Ordinal);
        Weapon requested, buildBody, originalBody;
        object buildController;
        sealed class PartsTrip
        {
            internal Weapon Body, Original;
            internal object Controller;
            internal float Until,Returning=-1;
            internal bool InMarket;
            internal Action Restore;
        }
        PartsTrip shopping;
        partial void SaveShopFit(ref Action resume);
        float expires;
        bool requesting;
        EditBuildScreen editor;
        SocketCatalog sockets;
        bool readingTemplates;
        Item[] previewParts;
        [ThreadStatic] static bool findingFeed;
        bool InBuilder => twisted.Value && editor != null;
        static bool Ready => app != null && app.enabled && app.twisted != null && app.twisted.Value;
        static string ModePath => Path.Combine(Folder,"Twisted","native.txt");
        void NativeHooks()
        {
            try {
                if(File.Exists(ModePath)) foreach(var line in File.ReadLines(ModePath))
                    if(Rack.Key(line)) nativeIds.Add(line);
                    else if(line.StartsWith("exp-") && Rack.Key(line.Substring(4)))experimentalIds.Add(line.Substring(4));
                experimentalIds.ExceptWith(nativeIds);
                mounts.IntersectWith(experimentalIds);
            } catch(Exception e) { Logger.LogWarning(e.Message); }
            foreach(var method in AccessTools.GetDeclaredMethods(typeof(EditBuildScreen)).Where(m=>m.Name=="Show"))
                try { patches.Patch(method, prefix:new HarmonyMethod(typeof(Plugin),nameof(EnteringBuild))); }
                catch(Exception e){ brokenHooks.Add("EditBuildScreen.Show"); Logger.LogError(e); }
            Hook(typeof(ItemUiContext),"EditWeaponBuild",nameof(OtherRequest));
            Hook(typeof(EditBuildScreen),"FindBuildParts",nameof(GoingShopping));
            Hook(typeof(EFT.UI.Ragfair.RagfairScreen),"Show",nameof(ShopShown));
            Hook(typeof(EFT.UI.Ragfair.RagfairScreen),"Close",nameof(ShopClosed));
            Hook(typeof(EditBuildScreen),"Close",nameof(LeavingBuild));
            Hook(typeof(EditBuildScreen),"UpdateItemBody",nameof(ChangeBody));
            Hook(typeof(EditBuildManipulation),"GetItemCollections",nameof(ExpandChoices),true);
            Hook(typeof(Slot),"get_Filters",nameof(ActualFilters),true);
            Hook(typeof(Slot),"CheckCompatibility",nameof(AllowPart));
            Hook(typeof(Weapon),"IsModSuitable",nameof(Suitable));
            Hook(typeof(Weapon),"GetCurrentMagazine",nameof(FindFeed));
            Hook(typeof(Weapon),"GetMagazineSlot",nameof(FindFeedSlot));
            Hook(typeof(Weapon),"GetLauncherSlot",nameof(FindGLSlot));
            Hook(typeof(Weapon),"GetUnderbarrelWeapon",nameof(FindGL));
            Hook(typeof(Magazine),"IsAmmoCompatible",nameof(MagFits));
            Hook(typeof(Weapon),"get_AmmoCaliber",nameof(ActualCaliber),true);
            Hook(typeof(Weapon),"get_CurrentAmmoTemplate",nameof(ActualRound),true);
        }

        void RequestBuild(ItemUiContext ui, Weapon weapon)
        {
            if(ui==null || !twisted.Value || !Own(ui,weapon))return;
            ResetBuild();
            requested=weapon;
            expires=Time.unscaledTime+10f;
            try { requesting=true;ui.EditWeaponBuild(weapon); }
            catch {ResetBuild();throw;}
            finally {requesting=false;}
        }

        partial void ReleasePicker();
        partial void EndFitting();
        partial void FitOwner(Weapon w);
        void ResetBuild(bool keepTrip=false)
        {
            if(!keepTrip)shopping=null;
            buildBody=originalBody=null;
            buildController=null;
            EndFitting();
            ReleasePicker();
            editor=null;
            requested=null;
            previewParts=null;
            sockets=null;
            expires=0;
        }
        // An ordinary "Edit preset" request disarms any delayed handoff.
        static void OtherRequest(Weapon __0)
        {
            if(app==null || app.requesting)return;
            var t=app.shopping;
            // Some UI paths reissue EditWeaponBuild instead of resuming Show directly.
            if(Ready && t!=null && (t.InMarket || Time.unscaledTime<=t.Returning)
                && __0!=null && (__0.Id==t.Body.Id || __0.Id==t.Original.Id))return;
            app.ResetBuild();
        }
        static void ShopShown()
        {
            if(!Ready)return;
            if(app.shopping==null && app.editor!=null)GoingShopping(app.editor);
            if(app.shopping!=null)app.shopping.InMarket=true;
        }
        static void ShopClosed()
        {
            if(app==null || app.shopping==null)return;
            app.shopping.InMarket=false;
            app.shopping.Returning=Time.unscaledTime+1f;
            app.shopping.Until=Time.unscaledTime+30f;
        }
        void CheckHandoff()
        {
            if(requested!=null && (!twisted.Value || Time.unscaledTime>expires)){
                Logger.LogWarning("Twisted / native EditBuildScreen did not open. Use the character inventory outside a raid.");
                ResetBuild();
            }
            if(shopping!=null && (!Ready || (!shopping.InMarket && Time.unscaledTime>shopping.Until)))shopping=null;
            if(!twisted.Value && editor!=null) ResetBuild();
        }
        // A trip to "Find parts" can destroy this screen and later show it again
        // without another ItemUiContext request. Keep no live filters in the market.
        static void GoingShopping(EditBuildScreen __instance)
        {
            if(!Ready || !ReferenceEquals(app.editor,__instance) || app.buildBody==null)return;
            var t=new PartsTrip{Body=app.buildBody,Original=app.originalBody,
                Controller=app.buildController,Until=Time.unscaledTime+1800};
            app.SaveShopFit(ref t.Restore);
            app.shopping=t;
        }
        static void EnteringBuild(EditBuildScreen __instance,object[] __args)
        {
            if(!Ready || __args.Length==0 || (app.requested==null && app.shopping==null))return;
            object controller=__args.Length==1?__args[0]:null;
            var w=__args[0] as Weapon;
            if(controller!=null)
                w=AccessTools.Property(controller.GetType(),"Item")?.GetValue(controller) as Weapon;
            if(app.requested!=null){
                if(w==null || w.Id!=app.requested.Id || Time.unscaledTime>app.expires){app.ResetBuild();return;}
                app.originalBody=app.requested;
                app.requested=null;
                app.editor=__instance;app.buildController=controller;
                app.RememberNative(w);
                app.Logger.LogInfo("Twisted / native EditBuildScreen active");
                return;
            }
            var trip=app.shopping;
            app.shopping=null;
            bool sameController=controller!=null && ReferenceEquals(controller,trip.Controller);
            bool sameGun=w!=null && (w.Id==trip.Body.Id || w.Id==trip.Original.Id);
            if((!trip.InMarket && Time.unscaledTime>trip.Until) || (!sameController && !sameGun) ||
                !app.Own(ItemUiContext.Instance,trip.Body)){app.ResetBuild();return;}
            app.editor=__instance;app.buildController=controller;
            app.originalBody=trip.Original;
            app.RememberNative(trip.Body);
            trip.Restore?.Invoke();
            app.Logger.LogInfo("Twisted / returned from Find parts");
        }
        static void ChangeBody(EditBuildScreen __instance,Item __0)
        {
            if(Ready && ReferenceEquals(__instance,app.editor) && __0 is Weapon w && app.Own(ItemUiContext.Instance,w))
                app.RememberNative(w);
        }
        static void LeavingBuild(EditBuildScreen __instance)
        {
            if(app!=null && ReferenceEquals(app.editor,__instance))app.ResetBuild(true);
        }
        void RememberNative(Weapon w)
        {
            if(!Rack.Key(w.Id))return;
            if(InBuilder)buildBody=w;
            FitOwner(w);
            experimentalIds.Remove(w.Id);
            mounts.Remove(w.Id);
            if(ReferenceEquals(w,current))ClearModel();
            if(nativeIds.Add(w.Id))PersistModes();
        }
        void ChooseExperiment(Weapon w)
        {
            nativeIds.Remove(w.Id);
            experimentalIds.Add(w.Id);
            PersistModes();
        }
        void PersistModes()
        {
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(ModePath));
                var temp=ModePath+".tmp";
                File.WriteAllLines(temp,nativeIds.OrderBy(x=>x).Concat(experimentalIds.OrderBy(x=>x).Select(x=>"exp-"+x)));
                if(File.Exists(ModePath))File.Replace(temp,ModePath,null);
                else File.Move(temp,ModePath);
            } catch(Exception e){Logger.LogWarning("Twisted / "+e.Message);}
        }
        static bool Managed(Weapon w)=>Ready && w!=null && (app.InBuilder || app.nativeIds.Contains(w.Id) || FitData.Model(w.StringTemplateId));
        static bool PartSlot(Slot slot)
        {
            if(slot==null || slot.Deleted || slot.Locked || string.IsNullOrEmpty(slot.ID))return false;
            var item=slot.ParentItem;
            if(!(item is CompoundItem parent) || parent.Slots==null || Array.IndexOf(parent.Slots,slot)<0)return false;
            // Do not touch stack slots, chambers, armor, equipment, quest slots or unattached mods.
            for(int i=0;i<64;i++){
                if(item is Weapon weapon)return weapon.Chambers==null || Array.IndexOf(weapon.Chambers,slot)<0;
                if(!(item is Mod) || !(item.CurrentAddress?.Container is Slot up))return false;
                item=up.ParentItem;
            }
            return false;
        }
        // A saved model carries its own filters. The editor may close long
        // before a reload, and the original physical magazine may no longer exist.
        readonly Dictionary<string,Dictionary<string,SocketCatalog.Family>> magFamilies=
            new Dictionary<string,Dictionary<string,SocketCatalog.Family>>(StringComparer.Ordinal);
        static void ResetFeedIndex(string id){app?.magFamilies.Remove(id);}
        static bool MagazineSocket(Slot s)=>s?.ID!=null && (s.ID=="mod_magazine" ||
            (s.ID.StartsWith("mod_magazine_",StringComparison.Ordinal) && SocketCatalog.Key(s.ID)=="mod_magazine"));
        static Weapon SlotWeapon(Slot slot){
            Item item=slot.ParentItem;
            for(int i=0;i<64;i++){
                if(item is Weapon w)return w;
                if(!(item is Mod) || !(item.CurrentAddress?.Container is Slot parent))return null;
                item=parent.ParentItem;
            }
            return null;
        }
        static SocketCatalog.Family ReloadFamily(Slot slot){
            if(!MagazineSocket(slot)||!PartSlot(slot))return null;
            var weapon=SlotWeapon(slot);
            if(!Managed(weapon))return null;
            bool named=FitData.Model(weapon.StringTemplateId);
            string key=named?weapon.StringTemplateId:"";
            if(!app.magFamilies.TryGetValue(key,out var bySocket))
                app.magFamilies[key]=bySocket=new Dictionary<string,SocketCatalog.Family>(StringComparer.Ordinal);
            if(bySocket.TryGetValue(slot.ID,out var prior))return prior;
            var factory=Singleton<ItemFactory>.Instance;
            if(factory?.ItemTemplates==null)return null;
            var family=new SocketCatalog.Family();
            var allowed=new HashSet<MongoID>();
            try{
                app.readingTemplates=true;
                var t=weapon.Template as WeaponTemplate;
                if(named && t?.Slots!=null){
                    foreach(var s in t.Slots)
                        if(MagazineSocket(s) && s.ID==slot.ID)
                            foreach(var f in s.Filters??Array.Empty<ItemFilter>())
                                foreach(var id in f.Filter??Array.Empty<MongoID>())
                                    if(factory.ItemTemplates.TryGetValue(id,out var m) && m is MagazineTemplate && !m.QuestItem)
                                        allowed.Add(id);
                }
                // Bare Twisted builds have no registered feed yet. Nested
                // magazine sockets on a mod cannot change the shared mod template.
                if(allowed.Count==0){
                    foreach(var pair in factory.ItemTemplates){
                        if(!(pair.Value is MagazineTemplate mt)||mt.QuestItem)continue;
                        if(named && !string.IsNullOrEmpty(t?.ammoCaliber) &&
                           !(mt.Cartridges?.Any(c=>c.Filters?.Any(f=>f.Filter?.Any(id=>
                               factory.ItemTemplates.TryGetValue(id,out var ammo) && ammo is AmmoTemplate a &&
                               a.Caliber==t.ammoCaliber)==true)==true)==true))continue;
                        allowed.Add(pair.Key);
                    }
                }
            }finally{app.readingTemplates=false;}
            if(allowed.Count==0)return null;
            foreach(var id in allowed)family.Add(id);
            family.Finish();
            bySocket[slot.ID]=family;
            return family;
        }
        static SocketCatalog.Family FamilyOf(Slot slot)
        {
            if(!Ready || app.readingTemplates)return null;
            if(!app.InBuilder)return ReloadFamily(slot);
            if(!PartSlot(slot))return null;
            if(app.sockets==null){
                // Slot.Filters is itself patched. Read the original template filters only.
                try{
                    app.readingTemplates=true;
                    app.sockets=new SocketCatalog(Singleton<ItemFactory>.Instance.ItemTemplates);
                } finally {app.readingTemplates=false;}
            }
            return app.sockets.For(slot.ID);
        }
        static bool Candidate(Item part, Slot slot, SocketCatalog.Family family)
        {
            if(!family.Accepts(part) || part.QuestItem)return false;
            Item p=slot.ParentItem;
            for(int n=0;p!=null && n<64;n++){
                if(ReferenceEquals(p,part) || p.Id==part.Id)return false;
                if(p is Weapon)return true;
                p=(p.CurrentAddress?.Container as Slot)?.ParentItem;
            }
            return false;
        }
        static bool Suitable(Weapon __instance, Mod __0, ref bool __result)
        {
            if(!Ready || __0==null || __0.QuestItem || __instance.Slots==null)return true;
            if(!app.InBuilder){
                if(!(__0 is Magazine) || !Managed(__instance))return true;
                var slot=FeedSocket(__instance);
                var family=slot==null?null:FamilyOf(slot);
                if(family==null)return true;
                __result=Candidate(__0,slot,family);
                return false;
            }
            if(!__instance.AllSlots.Any(s=>FamilyOf(s) is SocketCatalog.Family f && Candidate(__0,s,f)))return true;
            __result=true;return false;
        }
        static bool AllowPart(Slot __instance, Item __0,ref bool __result)
        {
            if(!Ready)return true;
            if(__0 is Mod && FamilyOf(__instance) is SocketCatalog.Family family) {
                __result=Candidate(__0,__instance,family);
                return false;
            }
            if(__0 is Ammo round && Chamber(__instance,out var mag) && mag.CheckCompatibility(round)){
                __result=true;return false;
            }
            return true;
        }
        static void ExpandChoices(Slot __0,ref IEnumerable<Item> __result)
        {
            if(!Ready || !app.InBuilder)return;
            var family=FamilyOf(__0);
            if(family==null)return;
            try{
                if(app.previewParts==null)
                    app.previewParts=Singleton<ItemFactory>.Instance.CreateAllModsEver().Where(x=>x is Mod && !x.QuestItem).ToArray();
                __result=WithParts(__result,app.previewParts,__0,family);
            }catch(Exception e){app.Logger.LogWarning("Twisted / list "+e.Message);}
        }
        static IEnumerable<Item> WithParts(IEnumerable<Item> original,Item[] extras,Slot slot,SocketCatalog.Family family)
        {
            var listed=new HashSet<string>(StringComparer.Ordinal);
            if(original!=null)foreach(var x in original){
                if(!Ready || !app.InBuilder || !ReferenceEquals(extras,app.previewParts)){yield return x;continue;}
                if(x==null || (Candidate(x,slot,family) && listed.Add(x.StringTemplateId)))yield return x;
            }
            if(!Ready || !app.InBuilder || !ReferenceEquals(extras,app.previewParts))yield break;
            foreach(var x in extras)
                if(Ready && app.InBuilder && ReferenceEquals(extras,app.previewParts) && Candidate(x,slot,family)&&listed.Add(x.StringTemplateId))yield return x;
        }
        static void ActualFilters(Slot __instance,ref ItemFilter[] __result)
        {
            if(!Ready)return;
            if(FamilyOf(__instance) is SocketCatalog.Family family){
                __result=family.Filters;
            }else if(!app.readingTemplates && Chamber(__instance,out var m)){
                var filters=m.Cartridges?.Filters;
                if(filters!=null && filters.Length>0)__result=filters;
            }else if(!app.readingTemplates && __instance.ParentItem is Weapon w && Managed(w) &&
                FitData.Model(w.StringTemplateId) && w.Template is WeaponTemplate t && w.Chambers!=null && t.Chambers!=null){
                // A just-renamed live instance can still hold its donor's slot objects.
                int ix=Array.IndexOf(w.Chambers,__instance);
                if(ix<0 || ix>=t.Chambers.Length || t.Chambers[ix]==null)return;
                try{
                    app.readingTemplates=true;
                    var filters=t.Chambers[ix].Filters;
                    if(filters!=null && filters.Length>0)__result=filters;
                }finally{app.readingTemplates=false;}
            }
        }
        // Legacy builds keep their original feed until the player removes it.
        static Slot Mounted<T>(Weapon w,string preferred) where T:Mod
        {
            if(findingFeed || !Managed(w))return null;
            findingFeed=true;
            try{
                if(w.Slots!=null)foreach(var top in w.Slots)
                    if(top!=null && top.ID==preferred && top.ContainedItem is T)return top;
                Slot fallback=null;
                foreach(var s in w.AllSlots){
                    if(s==null || !(s.ContainedItem is T))continue;
                    if(s.ID==preferred)return s;
                    if(fallback==null)fallback=s;
                }
                return fallback;
            } finally {findingFeed=false;}
        }
        static bool FindFeed(Weapon __instance,ref Magazine __result)
        {
            var s=Mounted<Magazine>(__instance,"mod_magazine");
            if(s==null)return true;
            __result=(Magazine)s.ContainedItem;return false;
        }
        static Slot FeedSocket(Weapon w){
            if(!Managed(w) || findingFeed)return null;
            if(w.Slots!=null)foreach(var top in w.Slots)
                if(MagazineSocket(top) && PartSlot(top))return top;
            findingFeed=true;
            try{
                foreach(var s in w.AllSlots)
                    if(MagazineSocket(s) && PartSlot(s))return s;
            }finally{findingFeed=false;}
            return null;
        }
        static bool FindFeedSlot(Weapon __instance,ref Slot __result)
        {
            var s=Mounted<Magazine>(__instance,"mod_magazine")??FeedSocket(__instance);
            if(s==null)return true;
            __result=s;return false;
        }
        static bool FindGLSlot(Weapon __instance,ref Slot __result)
        {
            var s=Mounted<Launcher>(__instance,"mod_launcher");
            if(s==null)return true;
            __result=s;return false;
        }
        static bool FindGL(Weapon __instance,ref Launcher __result)
        {
            var s=Mounted<Launcher>(__instance,"mod_launcher");
            if(s==null)return true;
            __result=(Launcher)s.ContainedItem;return false;
        }
        static bool Chamber(Slot s,out Magazine mag)
        {
            mag=null;
            if(!(s.ParentItem is Weapon w) || !Managed(w) || w.Chambers==null || Array.IndexOf(w.Chambers,s)<0)return false;
            mag=w.GetCurrentMagazine();
            return mag!=null;
        }
        static bool MagFits(Magazine __instance,Slot[] __0,ref bool __result)
        {
            if(!Ready || __0==null || __0.Length==0 || !(__0[0]?.ParentItem is Weapon w) || !Managed(w))return true;
            if(w.Chambers==null || Array.IndexOf(w.Chambers,__0[0])<0)return true;
            if(!app.InBuilder && FamilyOf(FeedSocket(w)) is SocketCatalog.Family family){
                if(!family.Accepts(__instance)){__result=false;return false;}
                if(__instance.Count<=0){__result=true;return false;}
            }
            if(__instance.Count<=0 || !(__instance.FirstRealAmmo() is Ammo round)||!__instance.CheckCompatibility(round))return true;
            __result=true;return false;
        }
        static Ammo NextRound(Weapon w)
        {
            if(!Managed(w))return null;
            if(w.Chambers!=null)foreach(var c in w.Chambers)
                if(c?.ContainedItem is Ammo a && !a.IsUsed)return a;
            var mag=w.GetCurrentMagazine();
            return mag!=null && mag.Count>0 ? mag.FirstRealAmmo() as Ammo : null;
        }
        static void ActualCaliber(Weapon __instance,ref string __result)
        {
            var round=NextRound(__instance);
            if(round!=null && !string.IsNullOrEmpty(round.Caliber))__result=round.Caliber;
            else if(Ready && FitData.Model(__instance.StringTemplateId) && __instance.Template is WeaponTemplate t &&
                !string.IsNullOrEmpty(t.ammoCaliber))__result=t.ammoCaliber;
        }
        static void ActualRound(Weapon __instance,ref AmmoTemplate __result)
        {
            if(NextRound(__instance)?.Template is AmmoTemplate t)__result=t;
        }
    }
}
