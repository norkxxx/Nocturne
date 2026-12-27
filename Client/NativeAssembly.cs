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
        Weapon requested;
        float expires;
        bool requesting;
        EditBuildScreen editor;
        ItemFilter[] modFilters;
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

        void ResetBuild()
        {
            editor=null;
            requested=null;
            previewParts=null;
            modFilters=null;
            expires=0;
        }
        // An ordinary "Edit preset" request disarms any delayed handoff.
        static void OtherRequest()
        {
            if(app!=null && !app.requesting)app.ResetBuild();
        }
        void CheckHandoff()
        {
            if(requested!=null && (!twisted.Value || Time.unscaledTime>expires)){
                Logger.LogWarning("Twisted / native EditBuildScreen did not open. Use the character inventory outside a raid.");
                ResetBuild();
            }
            if(!twisted.Value && editor!=null) ResetBuild();
        }
        static void EnteringBuild(EditBuildScreen __instance,object[] __args)
        {
            if(!Ready || app.requested==null)return;
            var w=__args[0] as Weapon;
            if(__args.Length==1 && __args[0]!=null)
                w=AccessTools.Property(__args[0].GetType(),"Item")?.GetValue(__args[0]) as Weapon;
            if(w==null)return;
            if(w.Id!=app.requested.Id || Time.unscaledTime>app.expires){app.ResetBuild();return;}
            app.requested=null;
            app.editor=__instance;
            app.RememberNative(w);
            app.Logger.LogInfo("Twisted / native EditBuildScreen active");
        }
        static void ChangeBody(EditBuildScreen __instance,Item __0)
        {
            if(Ready && ReferenceEquals(__instance,app.editor) && __0 is Weapon w && app.Own(ItemUiContext.Instance,w))
                app.RememberNative(w);
        }
        static void LeavingBuild(EditBuildScreen __instance)
        {
            if(app!=null && ReferenceEquals(app.editor,__instance))app.ResetBuild();
        }
        void RememberNative(Weapon w)
        {
            if(!Rack.Key(w.Id))return;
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
        static bool Managed(Weapon w)=>Ready && w!=null && (app.InBuilder || app.nativeIds.Contains(w.Id));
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
        static bool Candidate(Item part, Slot slot)
        {
            if(!(part is Mod) || part.QuestItem || !(part.Template is ModTemplate))return false;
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
            if(!Ready || !app.InBuilder || __0==null || __0.QuestItem || __instance.Slots==null)return true;
            if(!__instance.Slots.Any(s=>PartSlot(s)&&Candidate(__0,s)))return true;
            __result=true;return false;
        }
        static bool AllowPart(Slot __instance, Item __0,ref bool __result)
        {
            if(!Ready)return true;
            if(app.InBuilder && PartSlot(__instance) && __0 is Mod) {
                __result=Candidate(__0,__instance);
                return false;
            }
            if(__0 is Ammo round && Chamber(__instance,out var mag) && mag.CheckCompatibility(round)){
                __result=true;return false;
            }
            return true;
        }
        static void ExpandChoices(Slot __0,ref IEnumerable<Item> __result)
        {
            if(!Ready || !app.InBuilder || !PartSlot(__0))return;
            try{
                if(app.previewParts==null)
                    app.previewParts=Singleton<ItemFactory>.Instance.CreateAllModsEver().Where(x=>x is Mod && !x.QuestItem).ToArray();
                __result=WithParts(__result,app.previewParts,__0);
            }catch(Exception e){app.Logger.LogWarning("Twisted / list "+e.Message);}
        }
        static IEnumerable<Item> WithParts(IEnumerable<Item> original,Item[] extras,Slot slot)
        {
            var listed=new HashSet<string>(StringComparer.Ordinal);
            if(original!=null)foreach(var x in original){
                if(x!=null)listed.Add(x.StringTemplateId);
                yield return x;
            }
            if(!Ready || !app.InBuilder || !ReferenceEquals(extras,app.previewParts))yield break;
            foreach(var x in extras)
                if(Candidate(x,slot)&&listed.Add(x.StringTemplateId))yield return x;
        }
        static void ActualFilters(Slot __instance,ref ItemFilter[] __result)
        {
            if(!Ready)return;
            if(app.InBuilder && PartSlot(__instance)){
                if(app.modFilters==null){
                    var ids=new List<MongoID>();
                    foreach(var kv in Singleton<ItemFactory>.Instance.ItemTemplates)
                        if(kv.Value is ModTemplate m && !m.QuestItem)ids.Add(kv.Key);
                    if(ids.Count==0)return;
                    app.modFilters=new[]{new ItemFilter{Filter=ids.ToArray(),ExcludedFilter=Array.Empty<MongoID>()}};
                }
                __result=app.modFilters;
            }else if(Chamber(__instance,out var m)){
                var filters=m.Cartridges?.Filters;
                if(filters!=null && filters.Length>0)__result=filters;
            }
        }
        // Prefer the normal socket. A nonstandard magazine or launcher can also
        // live on a rail. Return the actual mounted item, never a cloned round.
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
        static bool FindFeedSlot(Weapon __instance,ref Slot __result)
        {
            var s=Mounted<Magazine>(__instance,"mod_magazine");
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
        }
        static void ActualRound(Weapon __instance,ref AmmoTemplate __result)
        {
            if(NextRound(__instance)?.Template is AmmoTemplate t)__result=t;
        }
    }
}
