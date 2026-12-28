using System;
using System.IO;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Reflection;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.Builds;
using HarmonyLib;

namespace Nocturne
{
    public partial class Plugin
    {
        sealed class PresetFit
        {
            internal string Id,Template;
            internal readonly Dictionary<string,FitOffset> Rows=new Dictionary<string,FitOffset>(StringComparer.Ordinal);
            internal bool Lookup(string key,FitData data,string stored,out FitOffset result)
            {
                if(Rows.TryGetValue(key,out result))return true;
                string alias=FitData.MagazineKey(key);
                if(alias==null)return false;
                if(data.Exact(stored,out result))return true;
                foreach(var pair in Rows)if(pair.Key.StartsWith(alias,StringComparison.Ordinal)){
                    result=pair.Value;return true;
                }
                return false;
            }
        }
        sealed class ApplyFit
        {
            internal Weapon Body;
            internal PresetFit Preset;
        }
        static readonly FieldInfo BuildBodyField=AccessTools.Field(typeof(EditBuildScreen),"_itemBody");
        static readonly FieldInfo SelectedBuildField=AccessTools.Field(typeof(EditBuildScreen),"_selectedBuild");
        FitData presets;
        PresetFit activeFit;
        readonly Queue<KeyValuePair<Task,Action>> fitWrites=new Queue<KeyValuePair<Task,Action>>();

        void InitPresets()
        {
            try {
                presets=new FitData(Path.Combine(Folder,"Twisted","preset-alignment.tsv"),true);
                Hook(typeof(WeaponBuildsStorage),"SaveBuild",nameof(SavingFit),true);
                Hook(typeof(WeaponBuildsStorage),"RemoveBuild",nameof(DeletingFit),true);
                Hook(typeof(EditBuildScreen),"OpenBuild",nameof(OpeningFit),true);
                Hook(typeof(EditBuildScreen),"PerformAssemble",nameof(AssemblingFit));
                Hook(typeof(EditBuildScreen),"PerformAssemble",nameof(AssembledFit),true);
            }catch(Exception e){Logger.LogWarning("Twisted / preset init "+e.Message);}
        }
        // Keep file writes and access to EFT items on the main thread. A successful
        // task can outlive the editor that started it, so capture the target first.
        void OnFitComplete(Task task,Action success)
        {
            if(task==null)return;
            fitWrites.Enqueue(new KeyValuePair<Task,Action>(task,success));
            DrainFits();
        }
        void DrainFits()
        {
            while(fitWrites.Count>0 && fitWrites.Peek().Key.IsCompleted){
                var op=fitWrites.Dequeue();
                try {
                    if(op.Key.Status!=TaskStatus.RanToCompletion)continue;
                    if(op.Key is Task<IResult> r && r.Result?.Succeed!=true)continue;
                    op.Value();
                }catch(Exception e){Logger.LogWarning("Twisted / preset write "+e.Message);}
            }
        }
        static bool Personal(string id)=>Rack.Key(id) && id!="000000000000000000000000";
        static HashSet<string> FitKeys(Weapon weapon)
        {
            var keys=new HashSet<string>(StringComparer.Ordinal);
            var contacts=new List<string>();
            foreach(var s in weapon.AllSlots){
                if(!(s?.ContainedItem is Mod m))continue;
                string path=FitRig.Key(s,m,out var root);
                if(path==null || !ReferenceEquals(root,weapon) || !keys.Add(path))continue;
                if(FitRig.IsGrip(s,m) || SocketCatalog.Key(s.ID)=="mod_stock")contacts.Add(path);
            }
            keys.Add(FitData.Whole(weapon.StringTemplateId,contacts));
            return keys;
        }
        FitOffset PreviewValue(string key){
            var stored=FitData.For(fitOwnerId,key);
            return activeFit!=null && activeFit.Lookup(key,fits,stored,out var v)?v:fits.Get(stored);
        }
        PresetFit Snapshot(Weapon w)
        {
            var snapshot=new PresetFit{Template=w.StringTemplateId};
            foreach(var key in FitKeys(w))snapshot.Rows[key]=PreviewValue(key);
            return snapshot;
        }
        // Saving a personal build is authoritative, even when all offsets were reset.
        static void SavingFit(WeaponBuild __0,Task<IResult> __result)
        {
            if(!Ready || !app.InBuilder || __0==null || __0.FromPreset || app.fitOwnerId==null)return;
            var p=app;
            try {
                if(!(__0.Item is Weapon w) || w.StringTemplateId!=p.fitTemplate)return;
                var snapshot=p.Snapshot(w);
                p.OnFitComplete(__result,()=>{
                    string id=__0.Id.ToString();
                    if(!Personal(id))return;
                    p.presets.SavePreset(id,snapshot.Rows);
                    snapshot.Id=id;
                    if(p.activeFit?.Id==id)p.activeFit=snapshot;
                });
            }catch(Exception e){p.Logger.LogWarning("Twisted / capture preset "+e.Message);}
        }
        static void DeletingFit(MongoID __0,Task<IResult> __result)
        {
            var p=app;
            string id=__0.ToString();
            if(p==null || p.presets==null || !Personal(id))return;
            p.OnFitComplete(__result,()=>{
                if(p.presets.ReadPreset(id).Count!=0)p.presets.SavePreset(id,new Dictionary<string,FitOffset>());
                if(p.activeFit?.Id==id)p.activeFit=null;
            });
        }
        static void OpeningFit(EditBuildScreen __instance,WeaponBuild __0)
        {
            if(!Ready || !ReferenceEquals(app.editor,__instance))return;
            var p=app;
            p.CancelFit();p.activeFit=null;
            try {
                p.DrainFits();
                if(__0==null || __0.FromPreset || !(__0.Item is Weapon w) || !Personal(__0.Id.ToString()))return;
                var fit=new PresetFit{Id=__0.Id.ToString(),Template=w.StringTemplateId};
                var saved=p.presets.ReadPreset(fit.Id);
                if(saved.Count==0)return;
                foreach(var key in FitKeys(w))if(saved.TryGetValue(key,out var value))fit.Rows.Add(key,value);
                if(fit.Rows.Count>0)p.activeFit=fit;
            }catch(Exception e){p.Logger.LogWarning("Twisted / read preset "+e.Message);}
        }
        // The small pad's Save action also updates an already selected, identical build.
        // Never leak manual edits into a template for a different arrangement.
        void UpdatePreset()
        {
            if(presets==null || shownRig.Weapon==null)return;
            if(activeFit!=null){
                activeFit.Rows[editKey]=partDraft;activeFit.Rows[wholeKey]=wholeDraft;
            }
            var selected=SelectedBuildField?.GetValue(editor) as WeaponBuild;
            if(selected==null || selected.FromPreset || !Personal(selected.Id.ToString()) ||
                !(selected.Item is Weapon w) || w.StringTemplateId!=fitTemplate ||
                !FitKeys(w).SetEquals(FitKeys(shownRig.Weapon)))return;
            if(activeFit!=null && selected.Id.ToString()!=activeFit.Id)return;
            var fit=Snapshot(w);fit.Id=selected.Id.ToString();
            presets.SavePreset(fit.Id,fit.Rows);
            activeFit=fit;
        }
        static void AssemblingFit(EditBuildScreen __instance,out ApplyFit __state)
        {
            __state=null;
            if(!Ready || !ReferenceEquals(app.editor,__instance) || app.activeFit==null)return;
            try {
                var body=BuildBodyField?.GetValue(__instance) as Weapon;
                if(body==null || body.Id!=app.fitOwnerId || body.StringTemplateId!=app.activeFit.Template)return;
                var copy=new PresetFit{Id=app.activeFit.Id,Template=app.activeFit.Template};
                foreach(var pair in app.activeFit.Rows)copy.Rows.Add(pair.Key,pair.Value);
                var preview=app.shownRig.Weapon;
                if(preview!=null && preview.StringTemplateId==copy.Template){
                    foreach(var key in FitKeys(preview)){
                        var alias=FitData.MagazineKey(key);
                        if(alias==null)continue;
                        // Re-key just this magazine. Keep the exact post-assembly
                        // check for every other attachment in the saved build.
                        var sameSocket=new List<string>();
                        foreach(var k in copy.Rows.Keys)if(k.StartsWith(alias,StringComparison.Ordinal))sameSocket.Add(k);
                        if(sameSocket.Count==0)continue;
                        foreach(var k in sameSocket)copy.Rows.Remove(k);
                        copy.Rows[key]=app.PreviewValue(key);
                    }
                }
                __state=new ApplyFit{Body=body,Preset=copy};
            }catch(Exception e){app.Logger.LogWarning("Twisted / assemble preset "+e.Message);}
        }
        static void AssembledFit(Task __result,ApplyFit __state)
        {
            if(__state==null || app==null)return;
            var p=app;
            p.OnFitComplete(__result,()=>{
                var body=__state.Body;
                var keys=FitKeys(body);
                var rows=new Dictionary<string,FitOffset>();
                foreach(var pair in __state.Preset.Rows){
                    if(!keys.Contains(pair.Key))return;
                    rows.Add(FitData.For(body.Id,pair.Key),pair.Value);
                }
                if(rows.Count!=0){p.fits.Commit(rows);p.RefreshFitIcon(body);p.heldAt=0;}
            });
        }
        partial void SaveShopFit(ref Action resume)
        {
            var state=activeFit;
            if(state!=null)resume=()=>{if(fitTemplate==state.Template)activeFit=state;};
        }
    }
}
