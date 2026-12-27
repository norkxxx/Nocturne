using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using System.Globalization;
using UnityEngine;
using IOPath=System.IO.Path;

namespace Nocturne
{
    public partial class Plugin
    {
        readonly RaidReport stats=new RaidReport();
        readonly List<string> brokenHooks=new List<string>();
        ConfigEntry<bool> recordPerformance;
        bool recording,skipFirstFrame;
        float nextSample,nextFlush;
        int workingAtStart,heapAtStart;
        string runName,runLocation;
        static string Reports=>IOPath.Combine(Folder,"Diagnostics");
        static string Plain(string text)=>new string((text??"").Where(c=>char.IsLetterOrDigit(c)||"._-+".Contains(c)).Take(128).ToArray());
        static int HeapMiB()=>(int)(GC.GetTotalMemory(false)/1048576);
        static int ResidentMiB(){
            try{
                using(var p=System.Diagnostics.Process.GetCurrentProcess()){
                    long bytes=p.WorkingSet64;
                    return bytes>0?(int)(bytes/1048576):-1;
                }
            }catch{return -1;}
        }
        static void WriteReport(string name,string text){
            Directory.CreateDirectory(Reports);
            string file=IOPath.Combine(Reports,name),tmp=file+".tmp";
            try {
                File.WriteAllText(tmp,text,new UTF8Encoding(false));
                if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
            }finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
        void BeginRun(){
            timeline.Reset();
            recording=recordPerformance.Value;
            if(!recording)return;
            stats.Reset();
            skipFirstFrame=true;
            runName="raid-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff",CultureInfo.InvariantCulture);
            runLocation=Plain(local?.Location);
            heapAtStart=HeapMiB();workingAtStart=ResidentMiB();
            nextSample=Time.unscaledTime+30;nextFlush=Time.unscaledTime+120;
        }
        void SampleWindow(){
            var d=mission;
            stats.Sample(HeapMiB(),ResidentMiB(),d?.registered.Count??0,d?.state.Dead.Count??0,d?.cordon.Closed==true);
            nextSample=Time.unscaledTime+30;
        }
        void TrackFrame(){
            if(!recording||!Active)return;
            if(skipFirstFrame){skipFirstFrame=false;return;}
            try{
                stats.Frame(Time.unscaledDeltaTime,fusion.UsedRays,world?.AllAlivePlayersList?.Count??0);
                if(Time.unscaledTime>=nextSample)SampleWindow();
                if(Time.unscaledTime>=nextFlush){
                    nextFlush=Time.unscaledTime+120;
                    WriteReport(runName+".tsv",stats.Table());
                    PruneReports();
                }
            }catch(Exception e){recording=false;Logger.LogWarning("NOCTURNE metrics paused / "+e.Message);}
        }
        static void PruneReports(){
            // Only expire files whose names match the exact generated timestamp format.
            var entries=Directory.EnumerateFiles(Reports,"raid-*.tsv")
                .Where(f=>DateTime.TryParseExact(IOPath.GetFileNameWithoutExtension(f).Substring(5),"yyyyMMdd-HHmmss-fff",
                    CultureInfo.InvariantCulture,DateTimeStyles.None,out _))
                .OrderByDescending(f=>f,StringComparer.Ordinal).Skip(6).ToArray();
            foreach(var file in entries)File.Delete(file);
        }
        void EndRun(){
            if(!recording)return;
            try{Snapshot(true);}catch(Exception e){Logger.LogWarning("NOCTURNE diagnostics / "+e.Message);}
            finally{recording=false;stats.Reset();}
        }
        void ExportReport(){
            try{
                Snapshot(false);
                desk.Feedback=desk.L("Отчёт сохранён   /   BepInEx/config/Nocturne/Diagnostics|Saved   /   BepInEx/config/Nocturne/Diagnostics");
            }catch(Exception e){
                Logger.LogWarning("NOCTURNE diagnostics / "+e.Message);
                desk.Feedback=desk.L("Запись не удалась. Проверь журнал BepInEx.|Export failed. See BepInEx log.");
            }
        }
        void Snapshot(bool final){
            var b=new StringBuilder("NOCTURNE 1.0.0   /   CLIENT   /   "+DateTime.UtcNow.ToString("u",CultureInfo.InvariantCulture)+"\n");
            b.AppendLine("Shared Harmony targets are review points, not proof of conflicts.");
            b.AppendLine("BepInEx plug-ins (GUID and version)");
            foreach(var e in Chainloader.PluginInfos.OrderBy(v=>v.Key,StringComparer.Ordinal))
                b.AppendLine(Plain(e.Key)+"  "+e.Value.Metadata.Version);
            b.AppendLine("\nHarmony / NOCTURNE targets");
            int count=0,shared=0;
            foreach(var target in patches.GetPatchedMethods().OrderBy(x=>x.DeclaringType?.FullName+"."+x.Name,StringComparer.Ordinal)){
                var info=Harmony.GetPatchInfo(target);
                if(info==null)continue;
                count++;
                bool overlap=info.Owners.Any(o=>o!=patches.Id);
                if(overlap)shared++;
                b.AppendLine((overlap?"SHARED ":"OWN ")+target.DeclaringType?.FullName+"."+target.Name);
                if(!overlap)continue;
                void Show(string kind,IEnumerable<Patch> set){
                    foreach(var patch in set)b.AppendLine("  "+kind+"  "+Plain(patch.owner)+"  priority "+patch.priority);
                }
                Show("prefix",info.Prefixes);Show("postfix",info.Postfixes);
                Show("transpiler",info.Transpilers);Show("finalizer",info.Finalizers);
            }
            b.AppendLine($"Patched {count}, shared {shared}, failed {brokenHooks.Count}");
            foreach(string item in brokenHooks)b.AppendLine("FAILED "+item);
            b.AppendLine($"\nSession / managed {HeapMiB()} MiB, working set {ResidentMiB()} MiB (-1 = unavailable)");
            b.AppendLine($"Cached Q4 planes {fusion.CachedPlanes}, Twisted icons {drawings.Count}, cycles {cycles.Count}, mounts {mounts.Count}");
            if(Active || final) timeline.AppendTo(b);
            if(recording){
                SampleWindow();
                b.AppendLine($"{runName} / {runLocation} / {(final?"end":"snapshot")}");
                b.AppendLine($"Start managed {heapAtStart} MiB, working set {workingAtStart} MiB");
                b.AppendLine("frames\tavg_fps\tp50_ms\tp95_ms\tp99_ms\tmax_ms\tover50\tover100\tpeak_q4_rays\tpeak_actors");
                b.AppendLine(stats.Total.Columns());
                WriteReport(runName+".tsv",stats.Table());PruneReports();
            }
            WriteReport(final?"last-raid.txt":"client.txt",b.ToString());
        }
    }
}
