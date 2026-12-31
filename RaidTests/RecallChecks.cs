using EFT;
using UnityEngine;
namespace Nocturne
{
    public partial class Plugin
    {
        void DifferentTeam(int wave)
        {
            var group=new BotsGroup();
            team=Enumerable.Range(0,4).Select(n=>Bot(new Profile { Id=$"recall{wave}-{n}" },group)).ToArray();
            sp.data=new BotCreationData();
            sp.data.Profiles=team.Select(b=>b.Profile).ToList();
        }
        static void RecallChecks()
        {
            foreach (int pending in new[]{0,1,3})
            {
                var a=New();
                string path=a.mission.file;
                if (pending>0) SweepFile.Write(path,pending,3);
                a.times["rezervbase"].Value=30;
                Started(World(map:"RezervBase"));
                a.Tick(15);
                for (int wave=1;wave<=3;wave++)
                {
                    float t=(wave==1?20:1820+(wave-2)*40);
                    var oldTeam=a.team;
                    var oldCallback=a.sp.callback;
                    a.DifferentTeam(wave);
                    a.RequestDispatch();a.RequestDispatch();a.Tick(t);
                    var d=a.mission;
                    Check(d.wave==wave && d.manual && d.announced && d.registered.Count==0 && !d.cordon.Closed,"clean manual group");
                    Check(a.pa.played==wave && a.horn.played==wave && a.sp.calls==wave-1,"one alert per group");
                    a.Tick(t+.3f);Check(d.audio.status=="PLAYING","direct voice samples advance");
                    a.pa.Stop();a.horn.Stop();a.Tick(t+15);
                    Check(a.sp.calls==wave && d.spawned,"one dispatch per group");
                    if (oldCallback!=null)
                    {
                        oldCallback(oldTeam[0]);DeathCredit(oldTeam[0].GetPlayer);
                        Check(d.registered.Count==0 && d.state.Dead.Count==0,"ignore last wave callbacks");
                    }
                    foreach (var b in a.team) a.sp.callback(b);
                    a.Tick(t+16);Check(d.cordon.Closed && d.registered.Count==4,"fresh cordon");
                    for(int i=0;i<3;i++) a.Kill(i,true);
                    a.RequestDispatch();Check(a.mission==d && d.cordon.Closed,"no recall with survivor");
                    a.Kill(3,true);a.Tick(t+17);
                    Check(d.state.Eliminated && !d.cordon.Closed,"lift cordon at wipe");
                    Check(SweepFile.Read(path).Remaining==(pending==0 ? 3 : pending-1),"one charge or one arming per raid");
                    if(wave==1)
                    {
                        a.sweepLength.Value=8;
                        a.Tick(1800);a.Tick(1818);
                        Check(a.mission==d && a.sp.calls==1 && a.pa.played==1,"Reserve no second group at 30:00");
                    }
                }
            }
            var b1=New();b1.RequestDispatch();b1.Tick(2);b1.FinishManualPA();b1.Join();
            for(int i=0;i<4;i++) b1.Kill(i,i<2);
            b1.RequestDispatch();b1.Tick(64);
            Check(b1.mission.wait.Contains("unique") && b1.sp.calls==1,"reject recycled profile IDs");
            b1.DifferentTeam(2);b1.sp._botCreator.index=0;b1.Tick(70);b1.pa.Stop();b1.Tick(83);
            foreach(var bot in b1.team)b1.sp.callback(bot);
            b1.Tick(84);for(int i=0;i<4;i++)b1.Kill(i,i>=2);
            Check(b1.mission.state.Remaining==0,"two partial wipes do not count as four kills");
            var auto=New();auto.Announce();auto.Launch();auto.Join();
            for(int i=0;i<4;i++)auto.Kill(i,false);
            auto.DifferentTeam(2);auto.RequestDispatch();auto.Tick(66);
            Check(auto.mission.wave==2 && auto.mission.manual && auto.pa.played==2,"recall automatic group");
            var p=New();
            p.RequestDispatch();p.Tick(1);
            Check(p.pa.priority==4 && p.pa.spatialBlend==0 && p.pa.bypassEffects,"priority and dedicated 2D voice");
            var first=p.pa;first.isVirtual=true;p.Tick(2);
            Check(p.pa!=first && p.mission.audio.status=="RETRY" && p.mission.lastAlert==14,"virtualized source replaced, lead extended");
            p.Tick(2.5f);p.pa.Stop();p.Tick(13);Check(p.sp.calls==0,"new deadline respected");
            p.Tick(14);Check(p.sp.calls==1 && p.mission.audio.status=="PLAYED","one group after recovery");
            p=New();p.RequestDispatch();p.Tick(1);p.pa.stalled=true;p.Tick(2);
            p.pa.stalled=true;p.Tick(3);p.Tick(5);
            Check(p.mission.audio.attempts==2 && p.DispatchStatus().Contains("PA FAILED"),"no endless PA retry");
            p=New();p.RequestDispatch();p.Tick(1);p.Tick(1.3f);p.pa.Stop();p.Tick(2.4f);
            Check(p.mission.audio.status=="RETRY","early interruption restarts once");
            p=New();p.loudness.Value=0;p.RequestDispatch();p.Tick(1);
            Check(p.sp.calls==1 && p.DispatchStatus().Contains("MUTED") && p.pa.played==0,"muted volume respected");
            p=New();p.announcement.Value=false;p.RequestDispatch();p.Tick(1);
            Check(p.DispatchStatus().Contains("PA OFF"),"disabled PA explicit");
            p=New();p.pa.destroyed=true;p.mission.voice=p.broadcast=null;p.RequestDispatch();p.Tick(1);
            Check(p.pa && p.pa.clip && p.pa.played==1,"lost clip and source restored");
            AudioListener.pause=true;p.Tick(6);AudioListener.pause=false;p.Tick(6.25f);
            Check(p.mission.lastAlert==18 && p.pa.played==1,"pause holds lead, no replay");
            DisposeWorld(world);
            Console.WriteLine("Reserve manual x3, timer suppression, sweep isolation, PA recovery, stale callbacks and automatic recall OK.");
        }
    }
}
