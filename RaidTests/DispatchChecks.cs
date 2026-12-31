using EFT.Interactive;
using EFT;
using EFT.UI;
using UnityEngine;
using UnityEngine.AI;

namespace Nocturne
{
    public partial class Plugin
    {
        void FinishManualPA(PaRecording voice = null)
        {
            var d = mission;
            var expected = voice ?? broadcast;
            Check(d.manual && d.announced && pa.played == 1 && pa.clip.data == expected.pcm && sp.calls == 0,
                "manual PA uses the selected recording once");
            Check(!d.cordon.Closed && d.lastAlert >= d.alertAt + expected.Duration, "no cordon until after PA and confirmation");
            float end = d.start + d.lastAlert;
            pa.Stop();horn.Stop();
            Tick(end - .1f);
            Check(sp.calls == 0, "respect warning lead");
            Tick(end + .1f);
            Check(sp.calls == 1 && pa.played == 1, "one dispatch after announcement");
        }
        static void WatchdogChecks()
        {
            var a=New();Started(World(map:"RezervBase"));
            var creator=a.sp._botCreator;
            var pending=creator.stuck=new();
            a.RequestDispatch();a.Tick(633);
            var first=creator.token;
            Check(a.DispatchStatus().Contains("PROFILE 1/4") && a.pa.played==1,"pending job, live warning");
            a.Tick(634);a.pa.Stop();a.Tick(677);
            Check(!first.IsCancellationRequested && a.sp.calls==0,"no early timeout");
            a.Tick(678);
            Check(first.IsCancellationRequested && a.DispatchStatus().Contains("timeout"),"cancel only the profile request");
            pending.SetCanceled();creator.stuck=null;
            var pool=Comfort.Common.Singleton<ObjectsFactory>.Instance;
            pool.stuck=new();a.Tick(681);
            Check(creator.individual==5 && creator.attempts==0 && a.DispatchStatus().Contains("POOL"),"one missing slot retried");
            var stalled=pool.stuck;var loading=pool.token;
            a.Tick(746);Check(loading.IsCancellationRequested && !a.mission.loading && a.pa.played==1,"pool timeout");
            stalled.SetException(new Exception("obsolete pool"));pool.stuck=null;
            a.Tick(749);
            Check(pool.urgent && pool.Loads==2 && a.mission.ready && creator.individual==5,"resume same kits at immediate priority");
            Check(a.mission.wait==null && a.mission.tries==3,"obsolete pool cannot assign error");
            Check(a.sp.calls==1 && a.pa.played==1,"one PA and one batch after both timeouts");
            a=New();creator=a.sp._botCreator;var stale=creator.stuck=new();
            a.RequestDispatch();a.Tick(1);a.Tick(2);a.pa.Stop();a.Tick(46);a.Tick(49);a.Tick(300);
            Check(a.mission.suspended && a.DispatchStatus().Contains("отмены") && a.mission.tries==1 &&
                a.pa.played==1 && !a.mission.cordon.Closed,"uncooperative task blocks automatic retries");
            a.RequestDispatch();a.Tick(301);
            Check(creator.individual==1 && a.sp.calls==0,"no overlapping requests even on manual retry");
            creator.stuck=null;stale.SetResult(a.sp.data.Profiles[0]);
            Check(a.mission.profiles.Count==0,"old profile ignored");
            a.RequestDispatch();a.Tick(302);a.Tick(303);a.pa.Stop();a.Tick(315);
            Check(a.sp.calls==1 && a.pa.played==2 && !a.mission.suspended,"explicit resume after provider settles");
            DisposeWorld(world);
            Console.WriteLine("Reserve, cancellation, stale jobs, pool retry without regeneration and manual restart OK.");
        }
        static void DispatchChecks()
        {
            var a=New();
            bool rejected=false;
            try { Comfort.Common.Singleton<ObjectsFactory>.Instance.LoadBundlesAndCreatePools(
                ObjectsFactory.PoolsCategory.Raid,ObjectsFactory.AssemblyType.Local,["kit"],null,null,default).GetAwaiter().GetResult(); }
            catch(NotImplementedException ex) { rejected=ex.Message=="JobYieldPriority.Priority"; }
            Check(rejected,"reject missing job priority as observed on Labs");
            ConsoleScreen.Processor=null;
            a.BindDispatch();
            var proc=ConsoleScreen.Processor=new();
            Time.time=2;a.BindDispatch();
            Time.time=5;a.BindDispatch();
            Check(proc.Commands.Count==3,"three registered commands");
            void Run(string name)=>proc.Commands[name]();
            Run("noc_status");
            Check(ConsoleScreen.Last.Contains("00:55") && !a.mission.manual,"status does not dispatch");
            Run("noc_spawn"); Run("noc_spawn"); a.Tick(6);
            Check(a.pa.isPlaying && a.horn.played==1 && a.horn.clip.data==a.broadcast.pcm && a.sp.calls==0,"console plays PA and echo");
            Run("noc_status");Check(ConsoleScreen.Last.Contains("Объявление") && ConsoleScreen.Last.Contains("00:12"),"manual PA countdown");
            Run("noc_spawn");a.Tick(7);
            Check(a.pa.isPlaying && a.pa.played==1 && a.horn.played==1 && a.mission.lastAlert==18,"repeat leaves recording and countdown alone");
            a.FinishManualPA();
            Check(Comfort.Common.Singleton<ObjectsFactory>.Instance.Loads==1,"one manual pool load with known priority");
            Run("noc_status");Check(ConsoleScreen.Last.Contains("0/4"),"submitted, not yet joined");
            a.Join();
            Check(a.mission.cordon.Closed && !a.mission.cordon.Blocks(a.mission.cordon.OpenExit)
                && !a.mission.cordon.Blocks("transit",true),"manual confirmation keeps corridor and transit");
            Check(SquadBody(a.team[0].GetPlayer.PlayerBody) && !SquadBody(local.PlayerBody),"only a confirmed squad body");
            Run("noc_spawn");Check(ConsoleScreen.Last.Contains("4/4") && a.sp.calls==1,"cannot double launch");
            for(int i=0;i<4;i++)a.Kill(i,false);
            Run("noc_status");a.Tick(63);
            Check(a.sp.calls==1 && a.mission.state.Eliminated && ConsoleScreen.Last.Contains("noc_spawn"),"nothing scheduled after wipe");
            Run("noc_spawn");Run("noc_spawn");
            Check(!a.mission.spawned && a.mission.wave==2 && a.mission.manual,"one explicit recall");
            DisposeWorld(world);Run("noc_spawn");
            Check(!SquadBody(a.team[0].GetPlayer.PlayerBody) && a.mission==null,"no lobby command or leaked outfit");
            Started(new HideoutGameWorld{MainPlayer=new HideoutPlayer{IsYourPlayer=true}});
            Run("noc_spawn");Check(a.mission==null && world==null,"no hideout dispatch");
            Time.time=67;ConsoleScreen.Processor=new();a.BindDispatch();
            Check(proc.Commands.Count==0 && ConsoleScreen.Processor.Commands.Count==3,"rebind on replaced processor");
            a.UnbindDispatch();Check(ConsoleScreen.Processor.Commands.Count==0,"unregister both");

            a=New();a.chance.Value=0;Started(World(map:"Laboratory"));
            Check(a.mission==null && a.DispatchStatus().Contains("chance"),"roll reported");
            a.RequestDispatch();a.Tick(1);a.FinishManualPA();
            Check(a.sp.calls==1 && a.mission.manual && a.chance.Value==0,"ignore chance without config writes");
            a=New();a.times["laboratory"].Value=0;Started(World(map:"5b0fc42d86f7744a585f9105"));
            Check(a.mission==null,"disabled timer");
            a.RequestDispatch();a.Tick(2);a.FinishManualPA();
            Check(a.sp.calls==1 && a.mission.map=="laboratory" && a.times["laboratory"].Value==0,"zero timer manually bypassed");
            a=New();Started(World(map:"woods"));a.RequestDispatch();a.Tick(3);a.FinishManualPA();
            Check(a.sp.calls==1 && !a.mission.state.Revenge,"unscheduled combat map");
            a=New();a.squad.Value=false;Started(World());a.RequestDispatch();a.Tick(3);
            Check(a.mission==null && a.sp.calls==0,"master switch");
            a=New();local.HealthController.IsAlive=false;a.RequestDispatch();a.Tick(1);
            Check(a.mission==null && a.sp.calls==0,"dead player");
            a=New();a.sp._botCreator.stuck=new();a.Tick(30);
            var d=a.mission;a.RequestDispatch();a.Tick(31);
            Check(a.mission==d && d.loading && a.sp.calls==0,"in-flight group is retained");
            var job=a.sp._botCreator.stuck;
            a.sp._botCreator.stuck=null;a.sp._botCreator.index=1;
            job.SetResult(a.sp.data.Profiles[0]);a.Tick(32);
            a.FinishManualPA();
            a=New();a.Tick(48);
            Check(a.pa.isPlaying && a.sp.calls==0,"automatic announcement started");
            a.RequestDispatch();a.Tick(49);
            Check(a.sp.calls==0 && a.pa.isPlaying && a.horn.isPlaying && a.mission.lastAlert==60,"preserve active automatic PA");
            a.pa.Stop();a.horn.Stop();a.Tick(60);
            Check(a.sp.calls==1 && a.pa.played==1 && a.horn.played==1,"no second auto announcement");
            a=New();a.announcement.Value=false;a.RequestDispatch();a.Tick(1);
            Check(a.sp.calls==1 && a.pa.played==0 && a.horn.played==0,"announcement disabled by setting");
            a=New();a.spatial.Value=false;a.lead.Value=2;a.mission.voice=a.broadcast=new PaRecording(new float[14*8000],1,8000);a.RequestDispatch();a.Tick(1);
            Check(a.horn.played==0 && a.mission.lastAlert>=15.39f,"long recording and disabled echo");
            a.FinishManualPA();
            a=New();a.RequestDispatch();a.Tick(1);a.Tick(13);
            Check(a.sp.calls==0 && a.pa.isPlaying,"wait for audio while still playing");
            a.pa.Stop();a.Tick(13.2f);Check(a.sp.calls==1,"dispatch after playback");
            a=New();a.RequestDispatch();a.Tick(1);NavMesh.accessible=false;
            a.pa.Stop();a.horn.Stop();a.Tick(13);a.RequestDispatch();NavMesh.accessible=true;a.Tick(18);
            Check(a.pa.played==1 && a.sp.calls==1,"placement retry after PA does not repeat sound");
            a=New();a.sweepVoice[2]=new PaRecording(new float[9*8000],1,8000);SweepFile.Write(a.mission.file,2,3);Started(World(map:"woods"));
            var sweep=a.mission;a.RequestDispatch();a.Tick(1);a.FinishManualPA(a.sweepVoice[2]);
            Check(a.sp.calls==1 && a.mission==sweep && sweep.state.Revenge &&
                SweepFile.Read(sweep.file).Remaining==2,"no debit on submission");
            a.Join();Check(SweepFile.Read(sweep.file).Remaining==1,"manual arrival counts once");
            a=New();a.times["laboratory"].Value=25;
            Started(World(map:"Laboratory"));a.Tick(1367);
            Check(!a.mission.loading && !a.mission.ready,"25 min not early");
            a.Tick(1368);Check(a.mission.ready && !a.mission.announced,"25 min profile preparation");
            Check(Comfort.Common.Singleton<ObjectsFactory>.Instance.Loads==1,"one automatic pool load with known priority");
            a.Tick(1488);Check(a.mission.announced && a.pa.played==1 && a.sp.calls==0,"25 min PA");
            a.pa.Stop();a.Tick(1500);Check(a.sp.calls==1 && a.sp.points.Count==4,"Lab T+25:00");
            a=New();a.times["rezervbase"].Value=30;
            Started(World(map:"RezervBase"));a.sp._openedZones[0].NameZone="ZoneBarrack";
            a.Tick(1667);Check(!a.mission.ready && a.DispatchStatus().Contains("02:13"),"Reserve T-133");
            a.Tick(1668);a.Tick(1788);
            Check(a.mission.announced && a.pa.played==1 && a.sp.calls==0,"Reserve automatic PA");
            a.pa.Stop();a.horn.Stop();a.Tick(1800);
            Check(a.sp.calls==1 && a.sp.points.Count==4 && !a.mission.manual,"Reserve T+30:00");
            foreach(var b in a.team)a.sp.callback(b);
            a.Tick(1801);Check(a.mission.cordon.Closed,"Reserve cordon only after arrival");
            a=New();a.times["rezervbase"].Value=0;
            Started(World(map:"5704e5fad2720bc05b8b4567"));a.Tick(628);
            Check(a.mission==null,"Reserve timer disabled");
            a.RequestDispatch();a.Tick(636);Check(a.pa.played==1 && a.mission.manual,"Reserve manual PA");
            a.pa.Stop();a.horn.Stop();a.Tick(650);Check(a.sp.calls==1,"Reserve manual override");
            a=New();a.lockExits.Value=false;a.RequestDispatch();a.Tick(1);a.FinishManualPA();a.Join();
            Check(!a.mission.cordon.Closed && a.mission.registered.Count==4,"manual respects Lock exits off");
            a=New();a.RequestDispatch();a.Tick(1);a.FinishManualPA();a.Join(3);
            Check(!a.mission.cordon.Closed,"manual 3/4 keeps exits open");
            a=New();a.gates.ToList().ForEach(g=>g.Status=EExfiltrationStatus.Hidden);
            a.RequestDispatch();a.Tick(1);a.FinishManualPA();a.Join();
            Check(!a.mission.cordon.Closed,"manual with no usable route leaves exits open");
            a=New();NavMesh.accessible=false;a.Tick(48);
            Check(a.sp.calls==0 && a.DispatchStatus().Contains("nav=0") && a.Log().Contains("WAIT"),"placement wait diagnosis");
            NavMesh.accessible=true;a.RequestDispatch();a.Tick(49);a.pa.Stop();a.Tick(61);
            Check(a.sp.calls==1 && a.mission.wait==null,"immediate manual retry");
            a=New();a.sp._openedZones=[];a.RequestDispatch();a.Tick(1);
            Check(a.sp.calls==0 && a.DispatchStatus().Contains("zones=0"),"no bot zones");
            a=New();a.sp.data.Profiles[1].Id="bad";a.sp.data.Profiles[2].Id="bad";
            a.RequestDispatch();a.Tick(1);Check(a.DispatchStatus().Contains("unique"),"prepare error visible");
            a.sp._botCreator.index=2;a.sp.data.Profiles[2].Id="fixed";a.Tick(6);a.FinishManualPA();Check(a.sp.calls==1,"recovery after preparation error");
            a=New();var lateWorld=World(map:"5b0fc42d86f7744a585f9105");var player=lateWorld.MainPlayer;
            lateWorld.MainPlayer=null;Time.time=5;Started(lateWorld);Time.time=8;a.CheckRaidStart();
            lateWorld.MainPlayer=player;Time.time=12;a.CheckRaidStart();
            Check(world==lateWorld && a.mission.start==5 && a.mission.map=="laboratory","late player keeps raid clock");
            var gone=World();gone.MainPlayer=null;Started(gone);DisposeWorld(gone);
            Check(a.pendingRaid==null,"do not start disposed world");
            DisposeWorld(world);
            RecallChecks();
            WatchdogChecks();
            SweepArrivalChecks();
            Console.WriteLine("Dispatch OK / Labs T+25, manual PA, console lifecycle, squad identity, guards, retries and sweeps.");
        }
    }
}
