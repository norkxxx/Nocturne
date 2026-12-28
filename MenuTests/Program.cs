using Transport=SPT.Common.Http.RequestHandler;
using EFT;
using EFT.InventoryLogic;
using EFT.InputSystem;
using UnityEngine;
using System.Text.Json;

namespace Nocturne;
public partial class Plugin
{
    static int checks;
    static void Check(bool yes,string msg){if(!yes)throw new Exception(msg);checks++;}
    static void Geometry(DeskCanvas p,Desk d)
    {
        p.Build(d);
        foreach(var op in p.Draw)
            if(op.x<0||op.x+op.w>DeskCanvas.Width||op.y<0||op.y+op.h>DeskCanvas.Height||op.text?.Contains('|')==true)
                throw new Exception("overflow or unlocalized text "+op.text);
        for(int i=0;i<p.Hits.Count;i++){
            Region r=p.Hits[i];
            if(p.At(r.x+r.w/2f,r.y+r.h/2f)!=i)throw new Exception("hit testing");
            foreach(var q in p.Hits.Take(i))
                if(r.x<q.x+q.w&&r.x+r.w>q.x&&r.y<q.y+q.h&&r.y+r.h>q.y)throw new Exception("overlap "+r.action+" / "+q.action);
        }
        Check(p.Hits.Count(z=>z.action==ActionId.Tab)==8,"navigation");
    }
    static void Layout(string[] args)
    {
        var p=new DeskCanvas();
        var pages=new List<object>();
        Check(Enum.GetValues<Dial>().Length==40&&Desk.Specs.Length==40,"expected controls");
        foreach(bool ru in new[]{true,false}){
            var d=new Desk(ru){WeaponName="Mk47",WeaponCount=3,Allowed=true,CurrentFPS=73,Cap=960,Used=451,
                Memory=1241,Remaining=2,CanReset=true,Raid=true,Status="",Buttons="T  /  RightBracket"};
            for(int i=0;i<35;i++)d.Condition[i]=i%9==4?1230:i%5==1?2325:2500;
            Region Get(ActionId a,int key=0)=>p.Hits.Single(z=>z.action==a&&z.key==key);
            for(int page=0;page<8;page++){
                p.Build(d);var tab=Get(ActionId.Tab,page);
                Check(tab.Press(d,0)==ActionId.Tab&&d.Page==page,"switch");
                d.Status=page==5?new Operation(2).Report(ru,true).Split('\n')[0]:"";
                for(int extra=0;extra<=(page==1||page==4?1:0);extra++){
                    if(extra==1)Check(Get(ActionId.Flip).Press(d,0)==ActionId.Flip,"subpage");
                    Geometry(p,d);
                    pages.Add(new {ru,page,extra,strokes=p.Draw.ToArray(),regions=p.Hits.Select(r=>new{r.x,r.y,r.w,r.h,act=r.action.ToString(),r.key}).ToArray()});
                    if(page==7) Check(Get(ActionId.Report).Press(d,0)==ActionId.Report,"report button");
                    if(page==5){
                        Check(Get(ActionId.Reset).Press(d,0)==ActionId.None&&d.Confirm,"reset guard");
                        Get(ActionId.Tab,5).Press(d,0);Check(!d.Confirm,"guard invalidated");
                        Get(ActionId.Reset).Press(d,0);
                        Check(Get(ActionId.Reset).Press(d,0)==ActionId.Reset&&!d.Confirm,"two-step reset");
                    }
                    foreach(var s in Desk.Specs.Where(z=>z.tab==page)){
                        int k=(int)s.id;
                        if(page==1&&extra==1||page==4&&((s.id>=Dial.Interchange)!=(extra==1)))continue;
                        Check(Desk.Specs[k]==s&&s.initial==d.Get(s.id),"mapping "+s.id);
                        if(s.Flag)Get(ActionId.Toggle,k).Press(d,0);
                        else{
                            if(s.id!=Dial.Skill){
                                var slider=Get(ActionId.Slide,k);
                                slider.Press(d,slider.x-16);Check(d.V[k]==s.min,"min "+s.id);
                                slider.Drag(d,slider.x+slider.w+16);Check(d.V[k]==s.max,"max "+s.id);
                                d.Revert();
                            }
                            var plus=s.initial<s.max?ActionId.More:ActionId.Less;
                            Get(plus,k).Press(d,0);
                        }
                        Check(d.Changes>=1&&d.V[k]!=s.initial,"press "+s.id);
                        Geometry(p,d);
                        Get(ActionId.Undo).Press(d,0);
                        Check(d.Changes==0,"undo");
                        Geometry(p,d);
                    }
                }
            }
            d.Page=4;d.Set(Dial.Health,1);d.Set(Dial.Night,160);d.Defaults();
            Check(d.Changes==1&&d.On(Dial.Health)&&d.Get(Dial.Night)==15,"scoped defaults");
            d.Set(Dial.Early,3599);Check(d.Get(Dial.Late)==3600,"late follows early");
            d.Set(Dial.Late,-7);Check(d.Get(Dial.Early)==10,"early follows late");
            d.Set(Dial.Volume,float.NaN);Check(d.Get(Dial.Volume)==.65f,"NaN");
        }
        if(args.Length>0)File.WriteAllText(args[0],JsonSerializer.Serialize(pages,new JsonSerializerOptions{IncludeFields=true}));
        Console.WriteLine("All 40 controls, 8 sections, 2 secondary views, RU/EN, hit tests and drafts OK.");
    }
    static void Cycles(string temp)
    {
        string path=Path.Combine(temp,"cycle.txt");
        File.WriteAllText(path,"2\r\n");
        var old=SweepFile.Read(path);old.Begin(true);
        Check(old.Stage==2&&old.Remaining==2&&old.ConfirmArrival(4)&&old.Remaining==1&&old.Length==3,"legacy state");
        foreach(int length in Enumerable.Range(1,12)){
            var op=new Operation(0);op.Begin(true);
            foreach(string k in new[]{"a","b","c","d"})op.Roster.Add(k);
            foreach(string k in op.Roster)Check(op.Killed(k,true,length)==(k=="d"),"squad trigger");
            for(int stage=1;stage<=length;stage++){
                SweepFile.Write(path,op.Remaining,op.Length);op=SweepFile.Read(path);
                op.Begin(false);Check(!op.Revenge&&op.Remaining==length-stage+1,"suspended");
                op.Begin(true);Check(op.Revenge&&op.Stage==stage&&op.Remaining==length-stage+1&&op.ConfirmArrival(4)&&op.Remaining==length-stage,"raid count");
                Check(op.VoiceSlot==(stage>3?0:stage),"voice fallback");
            }
            op.Begin(true);Check(!op.Revenge,"back to normal");
        }
        foreach(string value in new[]{"2|1","5","3|14","-1|12","error","3|3|3","2|0",new string('x',64)}){
            File.WriteAllText(path,value);bool refused=false;
            try{SweepFile.Read(path);}catch(InvalidDataException){refused=true;}
            Check(refused&&File.ReadAllText(path)==value,"invalid save preserved");
        }
        Console.WriteLine("Legacy, malformed and 1-12 raid cycles, pause, re-open, reset, voice fallback OK.");
    }
    void Runtime(bool inherited)
    {
        app=this;local=null;god.Value=inherited;InitDesk();
        Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
        void Frame(KeyCode k=KeyCode.None){Time.unscaledTime+=.02f;Input.next=k;RunDesk();Input.next=KeyCode.None;}
        var session=Comfort.Common.Singleton<EFT.UI.TarkovApplication>.Instance;
        var character=session.Profile;
        session.Profile=null;
        Frame(KeyCode.Insert);
        Check(desk!=null&&veil.live&&Cursor.visible&&Cursor.lockState==CursorLockMode.None,"open and unlock");
        var canvas=new DeskCanvas();Geometry(canvas,desk);
        var button=canvas.Hits.Single(z=>z.action==ActionId.GiveKit);
        Check(canvas.At(124,626)>=0&&button.Press(desk,124)==ActionId.GiveKit&&desk.KitAvailable,"kit action even without a menu profile");
        Check(canvas.Hits.Single(z=>z.action==ActionId.VerifyClothes).Contains(124,668),"uniform check hitbox");
        var calls=Transport.Calls;GiveKit();GiveKit();Geometry(canvas,desk);
        Check(!canvas.Hits.Any(z=>z.action==ActionId.VerifyClothes),"verify blocked during kit");
        Check(Transport.Calls==calls+1&&desk.KitPending&&!canvas.Hits.Any(z=>z.action==ActionId.GiveKit),"one request");
        Transport.Result.SetResult("noc-ok-0");TickKit();GiveKit();
        Check(!desk.KitPending&&desk.Feedback.Length>0&&Transport.Calls==calls+1,"already-owned feedback and debounce");
        Time.unscaledTime+=2.1f;GiveKit();Transport.Result.SetResult("noc-ok-1");TickKit();
        Check(Transport.Calls==calls+2,"next click");
        session.Profile=character;
        Check(desk.On(Dial.Health)==inherited && Enumerable.Range(1,6).All(i=>!desk.On((Dial)i)),"independent solo defaults");
        var reset = new Desk(false);
        foreach (var toggle in new[]{Dial.Health,Dial.Weight,Dial.Food,Dial.Stamina,Dial.Bonus,Dial.Shield,Dial.Wear,Dial.Workshop}) {
            reset.Page=Desk.Specs[(int)toggle].tab; reset.Set(toggle,1); reset.Defaults();
            Check(!reset.On(toggle),"reset off "+toggle);
        }
        Check(wires.Distinct().Count()==40,"distinct F12 entries");
        Check(wires.Select(w=>Convert.ToSingle(w.BoxedValue)).Skip(4).SequenceEqual(Desk.Specs.Skip(4).Select(s=>s.initial)),"F12 defaults");
        var cmd=new List<ECommand>{ECommand.Shoot,ECommand.EndShooting,ECommand.Move,ECommand.ReleaseTactical};
        float[] axes={.5f,-1};
        PanelCommands(cmd,ref axes);Check(axes.All(z=>z==0)&&cmd.SequenceEqual([ECommand.EndShooting,ECommand.ReleaseTactical]),"block and release");
        desk.Set(Dial.Weight,1);desk.Set(Dial.Workshop,1);
        desk.Set(Dial.Skill,1);desk.Set(Dial.Signal,1.5f);desk.Set(Dial.Length,11);
        Config.Fail=true;
        try{ApplyDesk();throw new Exception("should fail");}catch(IOException){}
        Check(!twisted.Value&&skill.Value==3&&Config.SaveOnConfigSet&&desk.Changes==5,"rollback");
        Config.Fail=false;ApplyDesk();
        Check(Config.Count==1&&twisted.Value&&SelectedDifficulty()==BotDifficulty.normal&&sensitivity.Value==1.5f&&sweepLength.Value==11,"typed batch");
        Check(ignoreLoad.Value&&!rations.Value&&god.Value==inherited&&!endurance.Value,"independent");
        desk.Set(Dial.Volume,.31f);Listen(2);Frame();
        Check(audition.clip==sweepVoice[0]&&audition.volume==.31f&&loudness.Value==.65f&&!pa.isPlaying,"preview isolated");
        pa.isPlaying=true;Frame();Check(!audition.isPlaying,"live PA priority");
        Listen(1);Check(!audition.isPlaying,"no PA overlap");
        pa.isPlaying=false;Listen(1);
        Frame(KeyCode.Escape);Check(desk==null&&!audition.isPlaying&&!veil.live&&!Cursor.visible&&Cursor.lockState==CursorLockMode.Locked,"restore");
        PanelCommands(cmd=[ECommand.Shoot],ref axes);Check(cmd.Count==1,"input resumed");
        panelKey.Value=KeyCode.T;Frame(KeyCode.Insert);Check(desk==null,"rebind");
        Frame(KeyCode.T);PanelInventory().Stash.Contents.Add(new Weapon{Id="stash"});
        desk.Page=2;SwitchPage();Check(desk.WeaponName=="stash"&&desk.Allowed,"stash outside raid with game cursor");
        PanelInventory().Stash.Contents.Clear();HideDesk();
        local=new Player();Frame(KeyCode.T);
        GiveKit();Check(Transport.Calls==calls+2,"kit blocked in raid");
        Check(!((Player.FirearmController)local.HandsController).Pressed,"unlatch trigger");
        var eq=local.Inventory.Equipment;
        eq.Slots[EquipmentSlot.Headwear]=new(new Item{StringTemplateId="helmet"});
        eq.Slots[EquipmentSlot.ArmorVest]=new(new Item{StringTemplateId="chest"});
        desk.Page=1;desk.PlatesOpen=true;SwitchPage();
        for(int i=0;i<35;i++)Check(desk.Condition[i]==(i<5?i:(i-5)/2+(i%2==0?100:0)),"condition placement");
        eq.Contents.AddRange([new Weapon{Id="A"},new Weapon{Id="B"}]);
        local.Inventory.Stash.Contents.Add(new Weapon{Id="not equipped"});
        desk.Page=2;SwitchPage();PickWeapon(-1);
        Check(!desk.Allowed&&desk.WeaponName=="B"&&desk.WeaponCount==2,"raid selection");
        local.IsInventoryOpened=true;ReadTab();eq.Contents.RemoveAt(1);EditFromPanel();
        Check(editing==null&&desk.WeaponCount==1,"ownership refresh");
        EditFromPanel();Check(editing?.Id=="A"&&desk==null&&ru&&!testExperimental,"native editor handoff");
        Close();Frame(KeyCode.T);desk.Page=2;SwitchPage();EditFromPanel(true);
        Check(editing?.Id=="A" && testExperimental && desk==null,"explicit experimental handoff");
        Close();Frame(KeyCode.T);
        var path=ProgressPath(local.Profile);var op=new Operation(5,6);op.Begin(true);op.Roster.Add("one");
        mission=new Mission{file=path,state=op};SweepFile.Write(path,4,6);
        desk.Page=5;SwitchPage();desk.Confirm=true;
        local.Profile.AccountId="two";ResetSweep();Check(SweepFile.Read(path).Remaining==4,"profile switch");
        local.Profile.AccountId="one";ReadSweep();ResetSweep();
        Check(SweepFile.Read(path).Remaining==0&&op.Revenge&&op.Roster.Count==1&&op.Stage==2,"only future raids");
        desk.Page=7;SwitchPage();Check(desk.Cap==960&&desk.Used==31,"performance");
        autoBudget.Value=true;rate=30;Check(NextBudget()==480,"half frame rate");
        rate=12;Check(NextBudget()==240,"floor");rate=140;Check(NextBudget()==960,"cap");
        HideDesk();local=null;
        Time.unscaledTime+=3;Frame(KeyCode.T);
        GiveKit();
        var delayed=Transport.Result;
        var token=kitClick;
        Time.unscaledTime+=21;TickKit();
        Check(!desk.KitPending&&desk.KitAvailable&&desk.Feedback.Contains("20"),"no permanent disabled button");
        GiveKit();
        Check(token!=null&&token==kitClick&&desk.KitPending,"retry uses prior delivery receipt");
        delayed.SetResult("noc-ok-2");
        HideDesk();Transport.Result.SetResult("noc-ok-2");TickKit();
        Frame(KeyCode.T);
        Check(kitClick==null&&desk.Feedback.Length>0,"receipt received with menu closed");
        Time.unscaledTime+=3;GiveKit();Transport.Result.SetResult("noc-no-profile");TickKit();
        Check(desk.Feedback.Contains(desk.Ru?"Профиль":"Profile"),"server-side profile feedback");
        HideDesk();
    }
    public static void Main(string[] args)
    {
        Layout(args);
        string dir=Directory.CreateTempSubdirectory("noc-panel-").FullName;
        try{
            Cycles(dir);
            foreach(bool god in new[]{true,false})new Plugin{folder=dir}.Runtime(god);
        }finally{Directory.Delete(dir,true);}
        Console.WriteLine("Runtime with simulated EFT, BepInEx and Unity boundary. Migration, batch, rollback, cursor, input, editor handoff, kit, audio and budget OK.");
        Console.WriteLine(checks+" menu checks passed.");
    }
}
