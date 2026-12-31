using EFT;
using EFT.UI;
using UnityEngine;
using Comfort.Common;

namespace Nocturne
{
    public partial class Plugin
    {
        static void HotfixChecks()
        {
            var a=New();
            a.RestoreAnnouncements(); // No external assets in the temporary directory.
            Check(a.broadcast.Samples==278134 && a.sweepVoice[0].Samples==319600,"shipped WAV sample counts");
            Check(a.broadcast.rate==24000 && a.broadcast.channels==1 && Math.Abs(a.broadcast.Duration-11.588917)<.001,"normal duration");
            Check(a.broadcast.pcm.Take(51360).Any(x=>Math.Abs(x)>.2f) &&
                  a.broadcast.pcm.Skip(51360).Take(3840).All(x=>x==0) &&
                  a.broadcast.pcm.Skip(55200).Any(x=>Math.Abs(x)>.5f),"cue, 160 ms gap, voice");
            File.WriteAllBytes(a.Media("noc-pa.wav"),[0,1,2]);
            a.RestoreAnnouncements();
            Check(a.broadcast.Samples==278134,"broken file uses embedded voice");
            File.Delete(a.Media("noc-pa.wav"));

            // Replay the four individual generation times and pool wait from Labs.
            a.times["laboratory"].Value=25;
            Started(World(map:"laboratory"));
            var c=a.sp._botCreator;
            var jobs=Enumerable.Range(0,4).Select(_=>new TaskCompletionSource<Profile>()).ToArray();
            c.provider=n=>jobs[n-1].Task;
            var pool=Singleton<ObjectsFactory>.Instance;
            pool.stuck=new();
            a.Tick(1367);Check(c.individual==0,"do not run too soon");
            a.Tick(1368);
            var times=new float[]{10.2f,20.9f,30.8f,37.4f};
            for (int i=0;i<4;i++)
            {
                a.Tick(1368+times[i]);
                Check(c.individual==i+1 && !c.token.IsCancellationRequested,"ordered single-slot generation");
                jobs[i].SetResult(a.sp.data.Profiles[i]);
            }
            a.Tick(1447.9f);pool.stuck.SetResult();
            Check(a.mission.ready && a.pa.played==0 && pool.Loads==1 && c.individual==4 && c.attempts==0,"79.9s load fits automatic window");
            a.Tick(1488);
            Check(a.pa.played==1 && a.pa.clip.samples==278134 && a.sp.calls==0,"automatic warning at T-12");
            a.Tick(1488.25f);a.pa.Stop();a.Tick(1500);
            Check(a.sp.calls==1 && a.mission.audio.status=="PLAYED","Labs T+25:00");

            // Previous bug: the Unity object exists, but has no native sample data.
            foreach(bool manual in new[]{false,true})
            {
                a=New();a.RestoreAnnouncements();Started(World());
                if (manual) a.RequestDispatch();
                int start=manual?1:48;
                a.Tick(start);
                var clip=a.pa.clip;
                clip.samples=0;
                Check(clip && clip.length==0,"zero-second native clip still truthy");
                a.Tick(start+.2f);a.Tick(start+1);
                Check(a.pa.clip!=clip && !clip && a.pa.clip.samples==278134 && a.mission.audio.status=="RETRY",
                    "rebuild zero-second clip on new speaker");
                a.Tick(start+1.1f);a.Tick(start+12);a.pa.Stop();
                Check(a.sp.calls==0,"restored clip owns full countdown");
                a.Tick(start+13);
                Check(a.sp.calls==1 && a.mission.audio.status=="PLAYED","dispatch once after successful recovery");
            }
            a=New();AudioClip.invalidCreates=1;a.RequestDispatch();a.Tick(1);
            Check(a.pa.played==0 && a.mission.audio.status=="SOURCE ERROR","reject invalid clip before Play");
            a.Tick(2);Check(a.pa.clip && a.pa.played==1,"recreate from retained PCM");
            a=New();var count=NotificationManager.calls;AudioClip.invalidCreates=2;
            a.RequestDispatch();a.Tick(1);a.Tick(2);a.Tick(3);
            Check(a.mission.audio.status=="FAILED" && NotificationManager.calls==count+1,"one visible warning on two audio failures");
            a.Tick(14);Check(a.sp.calls==1 && a.mission.audio.attempts==2,"bounded retries");
            a=New();a.RestoreAnnouncements();var proc=ConsoleScreen.Processor=new();a.BindDispatch();
            var saved=a.mission;
            proc.Commands["noc_pa"]();
            Check(a.pa.clip.samples==278134 && ConsoleScreen.Last.Contains("TEST") && !saved.announced,"sound test uses real PCM");
            proc.Commands["noc_pa"]();Check(a.pa.played==1 && a.sp._botCreator.individual==0,"probe does not call bots or overlap");
            proc.Commands["noc_spawn"]();a.Tick(1);
            Check(a.mission==saved && a.paTest==null && a.mission.announced && a.pa.played==2,"live warning preempts sound test");
            a=New();a.announcement.Value=false;Check(a.TestWarning()=="PA OFF" && a.pa.played==0,"test respects master switch");
            a=New();a.loudness.Value=0;Check(a.TestWarning()=="PA MUTED" && a.pa.played==0,"test respects volume");
            a=New();a.RestoreAnnouncements();SweepFile.Write(a.mission.file,2,3);Started(World());
            a.RequestDispatch();a.Tick(1);
            Check(a.pa.clip.samples==319600 && a.mission.lastAlert>14.71f,"sweep length from PCM");
            a.Tick(1.5f);a.pa.Stop();a.Tick(14.7f);
            Check(a.sp.calls==0,"sweep tail preserved");a.Tick(14.8f);Check(a.sp.calls==1,"sweep dispatched once");

            // Successes in slots 1 and 2 must survive a transient failure in slot 3.
            a=New();c=a.sp._botCreator;
            c.provider=n=>n==3 ? Task.FromException<Profile>(new IOException("temporary")) :
                Task.FromResult(a.sp.data.Profiles[n<=2?n-1:n-2]);
            a.Tick(1);Check(a.mission.profiles.Count==2 && c.individual==3,"two cached IDs");
            a.Tick(4);Check(c.individual==5 && a.mission.ready,"retry missing slots only");
            a=New();int[] kits=new int[4];
            Fixtures.Before=i=>{if (++kits[i]==1 && i==2) throw new IOException("kit");};
            a.Tick(1);a.Tick(4);Fixtures.Before=null;
            Check(a.sp._botCreator.individual==4 && kits.SequenceEqual(new[]{1,1,2,1}) && a.mission.ready,"kit retry reuses IDs");
            a=New();c=a.sp._botCreator;c.provider=_=>Task.FromException<Profile>(new IOException("provider"));
            for(int i=0;i<600;i++)a.Tick(i);
            Check(a.mission.suspended && c.individual==3 && a.sp.calls==0 && !a.mission.cordon.Closed,"fast throws stop after three attempts");
            a=New();c=a.sp._botCreator;var slow=Enumerable.Range(0,4).Select(_=>new TaskCompletionSource<Profile>()).ToArray();
            c.provider=n=>slow[n-1].Task;
            a.RequestDispatch();a.Tick(1);a.Tick(2);a.pa.Stop();
            for (int i=0;i<3;i++){a.Tick(41+40*i);slow[i].SetResult(a.sp.data.Profiles[i]);}
            a.Tick(151);Check(a.mission.suspended && c.token.IsCancellationRequested && a.DispatchStatus().Contains("150s"),"hard deadline across phases");
            slow[3].SetResult(a.sp.data.Profiles[3]);a.Tick(160);
            Check(a.mission.profiles.Count==3 && !a.mission.ready && a.sp.calls==0,"late result after hard deadline ignored");
            a=New();var controller=Singleton<IBotGame>.Instance.BotsController;
            controller.BotSpawner=null;
            for(int i=0;i<=30;i++)a.Tick(i);
            Check(a.mission.tries==0 && !a.mission.suspended && !a.mission.ready,"late EFT startup costs no profile attempts");
            controller.BotSpawner=a.sp;a.Tick(33);
            Check(a.mission.ready && a.sp._botCreator.individual==4,"resume when bot factory appears");
            var replacement=new BotSpawner{data=a.sp.data,_openedZones=a.sp._openedZones};
            controller.BotSpawner=replacement;a.Tick(34);a.Tick(37);a.Tick(48);a.Tick(49);a.pa.Stop();a.Tick(60);
            Check(a.sp.calls==0 && replacement.calls==1 && a.mission.spawner==replacement,"replace stale spawner before dispatch");
            DisposeWorld(world);
            Console.WriteLine("HF1: bundled PCM, native zero length, timer and manual, PA test, Labs timings, partial retry, hard deadline OK.");
        }
    }
}
