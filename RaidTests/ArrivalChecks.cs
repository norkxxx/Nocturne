using EFT;
using UnityEngine;
namespace Nocturne
{
    public partial class Plugin
    {
        static void SweepArrivalChecks()
        {
            // Exercise the same save file across failed attempts, including the last stage.
            foreach (int pending in new[]{3,2,1})
            foreach (bool manual in new[]{false,true})
            foreach (bool death in new[]{false,true})
            foreach (int joined in new[]{-2,-1,0,1,2,3,4})
            {
                var a=New();
                string path=a.mission.file;
                SweepFile.Write(path,pending,3);
                Started(World(map:"Laboratory"));
                var d=a.mission;
                Check(d.state.Stage==4-pending && d.state.Remaining==pending,"pending stage untouched");
                if(manual)a.RequestDispatch();
                float at=manual?1:d.spawn-12;
                if(joined>=-1)
                {
                    a.Tick(at);
                    Check(a.pa.played==1 && a.sp.calls==0 && SweepFile.Read(path).Remaining==pending,"PA is not arrival");
                }
                if(joined>=0)
                {
                    a.pa.Stop();a.horn.Stop();a.Tick(at+13);
                    Check(a.sp.calls==1 && SweepFile.Read(path).Remaining==pending,"submission not charged");
                    for(int i=0;i<joined;i++){a.sp.callback(a.team[i]);a.sp.callback(a.team[i]);}
                }
                int left=pending-(joined==4?1:0);
                Check(SweepFile.Read(path).Remaining==left,"save immediately on fourth callback only");
                if(death)
                {
                    local.HealthController.IsAlive=false;
                    if(joined==3)a.sp.callback(a.team[3]);
                    a.Tick(at+14);
                }
                DisposeWorld(world);
                if(joined>=0)foreach(var b in a.team)a.sp.callback(b);
                Check(SweepFile.Read(path).Remaining==left,"death or extraction and stale callbacks");
                var again=New(false);
                Check(again.mission.state.Remaining==left && again.mission.state.Stage==(left>0?4-left:0),"stage on next raid");
            }
            var p=New();var file=p.mission.file;
            SweepFile.Write(file,3,3);Started(World());p.RequestDispatch();p.Tick(1);p.FinishManualPA(p.sweepVoice[0]);
            p.Join(3);world.AllAlivePlayersList.Add(p.team[3].GetPlayer);p.Tick(65);
            Check(SweepFile.Read(file).Remaining==2,"fourth found by world scan");
            p.sp.callback(p.team[3]);p.Tick(67);
            Check(SweepFile.Read(file).Remaining==2,"late fourth callback does not double count");
            p=New(false);p.RequestDispatch();p.Tick(1);p.FinishManualPA(p.sweepVoice[0]);p.Join(3);
            p.Kill(3,true);p.sp.callback(p.team[3]);
            Check(SweepFile.Read(file).Remaining==1,"death before Join confirms presence only once");
            p=New(false);p.RequestDispatch();p.Tick(1);p.FinishManualPA(p.sweepVoice[0]);
            System.IO.Directory.CreateDirectory(file+".tmp");p.Join();
            Check(p.mission.savePending && p.mission.state.Remaining==0,"arrival save deferred");
            System.IO.Directory.Delete(file+".tmp");DisposeWorld(world);
            Check(SweepFile.Read(file).Remaining==0,"retry save on unload");
            Console.WriteLine("Sweep count OK / 84 early exit, death and complete arrival scenarios plus callback, world and save retry tests.");
        }
    }
}
