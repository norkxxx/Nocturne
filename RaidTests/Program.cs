using EFT;
using EFT.Interactive;
using EFT.Game.Spawning;
using EFT.UI.BattleTimer;
using UnityEngine;
using UnityEngine.AI;
using Comfort.Common;
using System.Text;
namespace Nocturne
{
    public partial class Plugin
    {
        static int checks;
        static void Check(bool ok,string reason)
        {
            checks++;
            if (!ok) throw new Exception($"#{checks} {reason}");
        }
        static ExfiltrationPoint Gate(string name,int x)
        {
            var gate=new ExfiltrationPoint();
            gate.Settings.Name=name;
            gate.box.bounds.center=new(x,0,0);
            return gate;
        }
        BotSpawner sp;
        BotOwner[] team;
        ExfiltrationPoint[] gates;
        static GameWorld World(string id="owner",string map="interchange")
        {
            var raid=new GameWorld{MainPlayer=new(){IsYourPlayer=true,Profile=new(){Id=id}},LocationId=map};
            raid.AllAlivePlayersList.Add(raid.MainPlayer);
            raid.ExfiltrationController.points=[Gate("A",80),Gate("B",240),Gate("C",400)];
            return raid;
        }
        static BotOwner Bot(Profile profile,BotsGroup g)
        {
            var p=new Player{IsAI=true, Profile=profile,AIData=new()};
            var bot=new BotOwner{GetPlayer=p,BotsGroup=g};
            p.AIData.BotOwner=bot;
            g.members.Add(bot);
            return bot;
        }
        static Plugin New(bool clear=true)
        {
            if(world!=null) DisposeWorld(world);
            Time.time=0;
            NavMesh.accessible=true;
            Singleton<ExtractionTimersPanel>.Instance=null;
            Singleton<IBotGame>.Instance=new();
            Singleton<ItemFactory>.Instance=new();
            Singleton<ObjectsFactory>.Instance=new();
            app=new Plugin{squadGuard=new(true),armorLog=new(true),pa=new(),horn=new(),broadcast=testVoice,squad=new(true),revenge=new(true),
                lockExits=new(true),announcement=new(true),regroup=new(true),spatial=new(true),
                early=new(300),late=new(480),lead=new(12),loudness=new(.7f),chance=new(100),sp=new()};
            app.sweepVoice[0]=testVoice;
            foreach(var pair in Operation.Normal)app.times[pair.Key]=new(1f);
            var z=new BotZone{NameZone="ZoneSanatoriumMain"};
            for(int i=0;i<60;i++) z.SpawnPoints.Add(new SpawnPoint{Id=i.ToString(),Position=new(25+8*i,0,0)});
            app.sp._openedZones=[z];
            Singleton<IBotGame>.Instance.BotsController.BotSpawner=app.sp;
            var group=new BotsGroup();
            app.team=Enumerable.Range(0,4).Select(i=>Bot(new Profile{Id="member"+i},group)).ToArray();
            app.sp.data.Profiles=app.team.Select(b=>b.Profile).ToList();
            var game=World();
            app.gates=game.ExfiltrationController.points;
            if(clear)File.Delete(ProgressPath(game.MainPlayer.Profile));
            Started(game);
            return app;
        }
        void Tick(float seconds){Time.time=seconds;TickOperation();}
        string Log(){var b=new StringBuilder();timeline.AppendTo(b);return b.ToString();}
        void Announce()
        {
            Tick(0);Check(mission.ready && !mission.announced,"short timer, early preparation only");
            Tick(18);Check(mission.ready && !mission.announced,"ready");
            Tick(48);Check(mission.announced && pa.played==1 && horn.played==1,"PA");
            Tick(60);Check(sp.calls==0,"wait for PA");
            pa.Stop();horn.Stop();
        }
        void Launch(bool cachedPlan=true)
        {
            int calls=Physics.calls,samples=NavMesh.samples;
            Tick(61);Tick(61.1f);
            Check(sp.calls==1 && sp.points.Count==4 && mission.data==null && mission.preview==null,"one submission");
            Check(sp.points.All(p=>Vector3.Distance(local.Position,p.Position)>=15),"safe positions");
            if(cachedPlan)Check(Physics.calls==calls && NavMesh.samples-samples==4,"cached plan checks only");
        }
        void Join(int n=4)
        {
            for(int i=0;i<n;++i)
            {
                sp.callback(team[i]);sp.callback(team[i]);
                world.AllAlivePlayersList.Add(team[i].GetPlayer);
            }
            Tick(62);
            Check(mission.team.Count==n && mission.registered.Count==n,"unique callbacks");
        }
        void Kill(int i,bool personal,bool late=false)
        {
            var bot=team[i];var p=bot.GetPlayer;
            bot.IsDead=true;p.HealthController.IsAlive=false;
            p.KillerId=personal?local.ProfileId:"other";
            if(late) DeathCredit(p);
            Killed(p,personal?local:null);
            DeathCredit(p);DeathCredit(p);
        }
        static IEnumerable<int[]> Orders(int[] ids)
        {
            if(ids.Length==0)yield return [];
            foreach(var id in ids)
                foreach(var tail in Orders(ids.Where(i=>i!=id).ToArray()))yield return [id,..tail];
        }
        void Cycle(int[] order,int mask)
        {
            Announce();Launch();Join();
            var d=mission;
            Check(d.cordon.Closed && d.cordon.OpenExit==d.intendedExit,"planned route");
            Check(gates.Count(p=>GateEnter(p,local))==1,"one open");
            Check(team.All(b=>!b.BotLight.IsEnable && b.BotsGroup.IsEnemy(local) && !b.BotsGroup.IsEnemy(b.GetPlayer)),"friend or foe");
            Check(GateEnter(gates[0],team[1].GetPlayer),"unrelated actors");
            Killed(new Player{Profile=new(){Id="other"}},local);
            for(int i=0;i<4;i++)
            {
                int id=order[i];
                Kill(id,(mask&(1<<id))!=0,i%2==0);
                Check(d.state.Dead.Count==i+1 && d.cordon.Closed==(i<3),"lock while any member survives");
                Check(d.state.Remaining==((i==3&&mask==15)?3:0),"personal credit only");
            }
            Check(gates.All(p=>GateEnter(p,local)) && d.inside.Count==0,"release");
            Check(SweepFile.Read(d.file).Remaining==(mask==15?3:0),"disk state");
            Check(Log().Contains("CORDON LIFTED") && Log().Contains("SWEEP ARMED")== (mask==15),"timeline");
            var old=world;DisposeWorld(old);DisposeWorld(old);
            Check(mission==null && d.team.Count==0 && d.spawner==null && ends==1 && Cleared,"teardown");
        }
        static void Reentry()
        {
            var a=New();a.Announce();a.Launch();a.Join();
            for(int i=0;i<4;i++)a.Kill(i,true);
            var prior=world;
            for(int i=1;i<=3;i++)
            {
                var game=World(map:"woods");Started(game);
                var d=a.mission;Started(game);DisposeWorld(prior);
                Check(d==a.mission && d.state.Stage==i && d.state.Remaining==4-i && d.spawn>=300 && d.spawn<=480,"stage");
                Check(SweepFile.Read(d.file).Remaining==4-i,"unchanged at entry");
                a.RequestDispatch();a.Tick(d.start+1);a.pa.Stop();a.horn.Stop();a.Tick(d.start+15);
                for(int n=0;n<4;n++)a.sp.callback(a.team[n]);
                Check(d.state.Remaining==3-i && d.state.ArrivalCounted,"four confirmations");
                Check(SweepFile.Read(d.file).Remaining==3-i && a.runs==i+1 && a.ends==i,"one write per raid");
                Check(!a.Log().Contains("CORDON") && a.Log().Contains($"SWEEP {i}/3"),"fresh timeline");
                prior=game;
            }
            Started(World(map:"woods"));Check(a.mission==null,"sweep ends");
            Started(World());Check(a.mission!=null && !a.mission.state.Revenge,"normal after 3 raids");
            SweepFile.Write(a.mission.file,2,3);
            a.failModel=true;
            Started(World("second"));Check(!a.mission.state.Revenge && a.Logger.errors==1,"isolation after cleanup error");
            a.failModel=false;
            var saved=a.mission;
            Started(new HideoutGameWorld{MainPlayer=local});Check(a.mission==saved,"ignore hideout");
            Started(World());Check(a.mission.state.Stage==2,"return to first profile");
            DisposeWorld(world);
        }
        static void RoutesAndUi()
        {
            var a=New();a.Announce();a.Launch();
            var d=a.mission;
            var open=a.gates.Single(e=>SameRoute(e,d.intendedExit));
            var others=a.gates.Where(e=>e!=open).ToArray();
            var shut=others[0];var next=others[1];
            var timer=new ExitTimerPanel{_point=shut};
            timer._pointName.text="original";timer._pointStatusLabel.text="ready";
            var panel=new ExtractionTimersPanel{rows=[timer]};
            Singleton<ExtractionTimersPanel>.Instance=panel;
            string[] hint=["vanilla"];
            ClosedHint(shut,local.ProfileId,ref hint);
            Check(hint[0]=="vanilla","no spoiler");
            local.ExfiltrationPoint=shut;a.Join();
            Check(shut.exit==1 && world.ExfiltrationController.cancelled==1,"cancel active blocked gate");
            Check(timer._pointName.text.Contains("[N.O.C.]") && timer._visited,"visit");
            ClosedHint(shut,local.ProfileId,ref hint);
            Check(hint[0]==ClosedText,"hint");
            Check(!GateLeave(shut,local),"leave");
            ExitList(panel,true);ExitList(panel,true);
            Check(timer._pointName.text.Split("[N.O.C.]").Length==2,"O+O no duplicate");
            bool ok=true;
            Check(!GateEligible(shut,local.ProfileId,ref ok)&&!ok && GateEligible(shut,"other",ref ok),"requirements");
            ok=true;Check(!GatePay(shut,local,ref ok)&&!ok && !GateProceed(shut,local)&&!GateStart(shut,local),"gate entry");
            local.ExfiltrationPoint=open;open.Status=EExfiltrationStatus.Countdown;
            world.ExfiltrationController.points=others;
            world.ExfiltrationController.filter=ep=>{bool result=true;return GateEligible(ep,local.ProfileId,ref result)||result;};
            a.Tick(66);Check(SameRoute(open,d.cordon.OpenExit),"countdown");
            local.ExfiltrationPoint=null;next.Status=EExfiltrationStatus.Hidden;
            local.Position=shut.box.bounds.center;
            a.Tick(70);
            Check(SameRoute(shut,d.cordon.OpenExit) && shut.enter==1 && timer._pointName.text=="original" && !timer._visited,"reselection and resume");
            next.Status=EExfiltrationStatus.RegularMode;
            timer._point=next;timer._pointName.text="next";
            Check(!GateEnter(next,local) && timer._visited,"other row");
            timer._point=shut;timer._pointName.text="reused";timer._pointStatusLabel.text="new";
            ExitStatus(timer);
            for(int i=0;i<4;i++)a.Kill(i,false);
            Check(timer._pointName.text=="reused" && timer._pointStatusLabel.text=="new" && a.rows.Count==0,"row reuse");
            Check(a.Log().Contains("REROUTE") && inspectingRoutes==0,"audit route");
            a=New();a.Announce();
            var unavailable=a.gates.Single(e=>SameRoute(e,a.mission.intendedExit));
            unavailable.Status=EExfiltrationStatus.NotPresent;
            a.Launch(false);a.Join();
            Check(!SameRoute(unavailable,a.mission.cordon.OpenExit) && a.mission.cordon.Closed,"route lost before dispatch");
            a=New();a.Announce();a.Launch();
            unavailable=a.gates.Single(e=>SameRoute(e,a.mission.intendedExit));
            unavailable.Status=EExfiltrationStatus.Hidden;a.Join();
            Check(!SameRoute(unavailable,a.mission.cordon.OpenExit) && a.mission.cordon.Closed,"route lost before fourth confirmation");
        }
        static void Delays()
        {
            var a=New();a.Announce();a.Launch();a.Join(3);
            a.Tick(85);Check(!a.mission.cordon.Closed && a.mission.partialReported && a.sp.calls==1,"partial");
            world.AllAlivePlayersList.Add(a.team[3].GetPlayer);
            a.Tick(86);Check(a.mission.cordon.Closed && a.mission.team.Count==4,"world fallback");
            var old=a.mission;
            a.sp.callback(a.team[3]);a.squad.Value=false;
            world.AllAlivePlayersList.Clear();a.Tick(87);Check(old.cordon.Closed,"absence is not death");
            foreach(var b in a.team){b.IsDead=true;b.GetPlayer.HealthController.IsAlive=false;b.GetPlayer.KillerId=local.ProfileId;}
            a.Tick(88);Check(!old.cordon.Closed && old.state.Remaining==3,"polled deaths with credit");
            a.squad.Value=true;
            Started(World("second"));a.sp.callback(a.team[0]);
            Check(a.mission!=old && a.mission.registered.Count==0,"late callback");
            a=New();a.sp._botCreator.stuck=new();a.Tick(30);
            old=a.mission;
            Check(old.loading,"await profiles");
            Started(World("next"));a.sp._botCreator.stuck.SetResult(a.sp.data.Profiles[0]);
            Check(!old.ready&&!old.loading&&!a.mission.ready && a.sp.calls==0,"cancelled before completion");
            foreach(var id in new string[]{null,"","owner","member0"})
            {
                a=New();a.sp.data.Profiles[1].Id=id;a.Tick(30);
                Check(!a.mission.ready&&a.mission.state.Roster.Count==0,"reject bad profile");
            }
            a=New();a.Announce();
            ((SpawnPoint)a.mission.preview[0]).SpawnBlocked=true;
            a.Launch(false);Check(!a.sp.points[0].SpawnBlocked&&a.Log().Contains("reselected"),"spawn blocked");
            a=New();a.Announce();local.Position=a.mission.anchor;
            a.Launch(false);Check(a.Log().Contains("reselected"),"player moved");
            a=New();a.Announce();NavMesh.accessible=false;a.Tick(61);
            Check(a.sp.calls==0&&!a.mission.cordon.Closed,"no route");
            NavMesh.accessible=true;a.Tick(67);Check(a.sp.calls==1 && a.pa.played==1,"retry without replay");
            a=New();a.gates.ToList().ForEach(g=>g.Status=EExfiltrationStatus.Hidden);
            a.Announce();a.Launch();a.Join();Check(!a.mission.cordon.Closed,"no suitable exit");
        }
        static void Load()
        {
            var a=New();a.Announce();a.Launch();
            var rivals=new BotsGroup();
            for(int i=0;i<50;i++)world.AllAlivePlayersList.Add(Bot(new Profile{Id="bot"+i},rivals).GetPlayer);
            a.Join();
            Check(rivals.checks==4 && rivals.enemies.Count==4 && a.team[0].BotsGroup.enemies.Count==51,"per group reverse checks");
            var d=a.mission;
            TrackTeam(a.sp,a.team[0],a.team[0].BotsGroup);
            BotsGroup g=null;
            Check(!SelectTeam(a.sp,a.team[1],ref g)&&g==d.sharedGroup&&SelectTeam(a.sp,rivals.Member(0),ref g),"team ownership");
            var file=d.file;
            Directory.CreateDirectory(file+".tmp");
            for(int i=0;i<4;i++)a.Kill(i,true);
            Check(d.savePending && !File.Exists(file) && !d.cordon.Closed,"I/O blocked");
            Directory.Delete(file+".tmp");a.Tick(75);
            Check(!d.savePending && SweepFile.Read(file).Remaining==3 && a.Log().Contains("SAVE RECOVERED"),"retry after error");
            for(int i=0;i<200;i++)a.Trace(d,"test"+i+"\nX");
            Check(a.Log().Contains("Earlier entries omitted")&&!a.Log().Contains("test103 ")&&a.Log().Contains("test104 X")&&a.Log().Contains("test199 X"),"bounded log");
            DisposeWorld(world);
        }
        static void Main()
        {
            root=Path.Combine(Path.GetTempPath(),"noc-test-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                int runs=0;
                foreach(var seq in Orders([0,1,2,3]))
                    for(int mask=0;mask<16;mask++){New().Cycle(seq,mask);runs++;}
                Check(runs==384,"coverage");
                Reentry();RoutesAndUi();Delays();Load();DispatchChecks();ArmorChecks();HotfixChecks();
                Console.WriteLine("384 squad outcomes / 24 death orders x 16 personal credit patterns. Native handlers linked, engine boundary simulated.");
                Console.WriteLine("Re-entry, sweep persistence, callback delays, gate countdown, UI reuse, cancellation, navigation retry, I/O retry, bounded trace OK.");
                Console.WriteLine("Cached dispatch in fixture / 4 NavMesh samples, 0 new visibility casts. Opposing squad of 50 / 4 reverse checks.");
                Console.WriteLine(checks+" raid checks passed.");
            }
            finally{Directory.Delete(root,true);}
        }
    }
}
