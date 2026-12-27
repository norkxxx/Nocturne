using Nocturne;
using System.Numerics;
using System.Text.Json;
using EFT.InventoryLogic;
using static Nocturne.Plugin;
int count=0;
void Check(bool ok,[System.Runtime.CompilerServices.CallerLineNumber]int line=0){count++;if(!ok)throw new Exception("Test "+count+" failed at line "+line);}
const string host="64637076203536ad5600c990";
var opt=new JsonSerializerOptions{IncludeFields=true,IgnoreReadOnlyProperties=true,WriteIndented=true};
Solid Shape(Part p)=>Solid.Make(p.kind,p.kind switch {0=>.472f,1=>.28f,5=>.143f,7=>.277f,_=>.114f},95,p.tpl==Rack.Vss);
Rig Make(Rack r,float l=.57f){
    var g=new Rig();Check(g.Build(r,l,Shape));return g;
}
var tests=new Dictionary<string,Rack>{{"six",Rack.Six(host)},{"ten",Rack.Ten(host)},{"cross",Rack.Cross(host)}};
foreach(var pair in tests){
    var plan=pair.Value;var rig=Make(plan);
    Setup(plan,rig);Fire();
    int fired=plan.parts.Count(p=>p.Emits);
    Check(Fc.events.Count==fired+1&&app.fx==fired&&app.warnings==0);
    Check(Fc.events.Select(e=>e.pos).Distinct().Count()==fired+1);
    Check(Fc.events.All(e=>Math.Abs(e.dir.Length()-1)<1e-5f));
    Check(Fc.Weapon.mag.Count==699);
    if(pair.Key=="six")Check(Fc.events.Skip(1).All(e=>e.w is Launcher && e.a.StringTemplateId==Rack.Vog));
    if(pair.Key=="ten")Check(Fc.events.All(e=>e.a.StringTemplateId==Rack.M33));
    if(pair.Key=="cross")Check(Fc.events.Select(e=>e.dir).Distinct().Count()==5);
    Console.WriteLine($"{pair.Key} / 1 native + {fired} virtual, {fired+1} distinct origins, {app.fx} port effects, {Fc.events.Count(e=>e.w is Launcher)} launchers");
    var encoded=Blueprints.Pack(JsonSerializer.Serialize(plan,opt));
    Check(JsonSerializer.Deserialize<Rack>(Blueprints.Unpack(encoded),opt).Valid());
    if(args.Length>0){
        string dir=args[0];Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir,pair.Key+".txt"),encoded);
        File.WriteAllText(Path.Combine(dir,pair.Key+".json"),JsonSerializer.Serialize(plan,opt));
        foreach(var pose in new[]{("view",26f,13f),("front",88f,2f),("profile",0f,0f)}){
            var v=new BenchView(1420,748);
            v.Draw(rig,pose.Item2,pose.Item3,1,-1);
            File.WriteAllBytes(Path.Combine(dir,pair.Key+"-"+pose.Item1+".rgba"),v.pixels);
        }
    }
}
var six=Rack.Six(host);six.sequence=true;Setup(six,Make(six));
var all=new HashSet<Vector3>();
for(int s=0;s<120;s++){
    Fire();Check(Fc.events.Count==2);all.Add(Fc.events[1].pos);
}Check(all.Count==6);
six.sequence=false;six.parts[0].muted=true;Fire();Check(Fc.events.Count==6);
six.parts[1].ammo=Rack.M33;Fire();Check(Fc.events[1].a.StringTemplateId==Rack.M33&&Fc.events[2].a.StringTemplateId==Rack.Vog);
six.parts[1].ammo=new string('f',24);Fire();Check(Fc.events.Count==5&&app.warnings==1);six.parts[1].ammo=Rack.Vog;
Fire();Check(Fc.events.Count==6);
Fc.LauncherMode=true;Fire();Check(Fc.events.Count==1);Fc.LauncherMode=false;
Active=false;Fire();Check(Fc.events.Count==1);Active=true;
var a=new Ammo("original");Before(new EFT.Player.FirearmController(),Fc.Weapon,ref a,out var ok);Check(!ok);
Before(Fc,new Weapon(),ref a,out ok);Check(!ok);
int old=Fc.events.Count;After(Fc,Fc.Weapon,a,new UnityEngine.Vector3(Vector3.UnitZ),true,false);Check(Fc.events.Count==old);
var test=Rack.Cross(host);
Setup(test,Make(test));
for(int i=0;i<3;i++){Fire();Check(Fc.events.Count==5);}
Fire();Check(Fc.events.Count==1&&Fc.events[0].a.StringTemplateId=="original");
Fc.Weapon.mag.Id="replacement";Fire();Check(Fc.events.Count==5);
test.parts.Last().ammo=Rack.Vog;
test.parts.Add(new Part{tpl=Rack.Drum,kind=5,roll=150,ammo=Rack.M33});
Setup(test,Make(test));
for(int i=0;i<7;i++){
    Fire();Check(Fc.events[0].a.StringTemplateId==(i<3?Rack.Vog:i<6?Rack.M33:"original"));
}
Fc.Weapon.mag.Count=700;Fire();Check(Fc.events[0].a.StringTemplateId==Rack.Vog);
var handling=new Handling();handling.Add(-12,10,6,9);
Check(Math.Abs(handling.Speed(0)-.09)<.00001&&handling.Ergo(44)==54&&handling.Dispersion(0)<0&&handling.Recoil(0)<0);
Console.WriteLine("Cyclic mode, mutes, split ammo, fault isolation, secondary recursion, original cancellation, ownership, virtual magazine, handling OK.");
var branch=Rack.Six(host);branch.parts[1].parent=0;branch.parts[2].parent=1;
int at=0;Check(!branch.Move(ref at,2,0,45));Check(branch.Move(ref at,4,.9f,8));Check(at==3&&branch.parts[4].parent==3&&branch.parts[5].parent==4);
Check(branch.Duplicate(at)==6&&branch.parts.Count==9&&branch.parts[8].parent==7);
branch.Cut(3);Check(branch.parts.Count==6&&branch.Valid());Check(branch.parts[5].parent==4);
var hist=new BenchHistory();hist.Store(branch);branch.Cut(3);branch=hist.Step(branch,false);Check(branch.parts.Count==6);
branch=hist.Step(branch,true);Check(branch.parts.Count==3);
var preview=new BenchView(710,374);var r=Rack.Six(host);var basis=Make(r);
preview.Draw(basis,25,17,1,1);Check(!preview.Pick(-2,-5,out _,out _));int good=0,bad=0;
preview.Draw(basis,25,17,1,1,false,1,r,true);
for(int x=0;x<710;x+=7)for(int y=0;y<374;y+=7)if(preview.Pick(x,y,out var z,out var pt)){
    var move=r.Copy();int n=1;
    if(basis.Snap(move,ref n,z,pt)){
        good++;Check(move.Valid());var next=Make(move);Check(Vector3.Distance(pt,next.nodes[n+1].point)<.006f);
    }else bad++;
}
Check(good>60);int idx=2;Check(!basis.Snap(r,ref idx,-1,new Vector3(100,50,.12f)));
Console.WriteLine($"Software viewport / {good} surface drops accepted and reprojected, {bad} refused.");
var rng=new Random(212146);float Turn()=>(float)rng.NextDouble()*360-180;
for(int j=0;j<90;j++){
    var model=new Rack{source=host};
    for(int i=0;i<48;i++){
        int k=rng.Next(12);if(k==4)k=0;
        model.parts.Add(new Part{tpl=Rack.AK,kind=k,ammo=k==7?Rack.Vog:null,slide=i%11==0?1:i%13==0?0:(float)rng.NextDouble(),
            parent=rng.Next(-1,i),roll=Turn(),yaw=Turn(),spin=Turn(),pitch=Turn()});
    }
    var g=Make(model,.14f+j/120f);
    for(int i=0;i<48;i++){
        var node=g.nodes[i+1];var parent=g.nodes[model.parts[i].parent+1];var c=parent.Local(node.point);
        Check(float.IsFinite(node.Tip.X)&&Math.Abs(node.Direction.Length()-1)<.00001f);
        var normal=Vector3.Normalize(new Vector3(c.X,c.Y,0));
        Check(parent.shape.Hit(c+normal*.05f,-normal,out var hit)&&Vector3.Distance(hit,c)<.0002f);
    }
    var js=JsonSerializer.Serialize(model,opt);Check(Blueprints.Unpack(Blueprints.Pack(js))==js);
    model.parts.Add(new Part{tpl=Rack.AK});Check(!model.Valid());
}
string temp=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"),"save.json");
Blueprints.Write(temp,JsonSerializer.Serialize(r,opt));Blueprints.Write(temp,JsonSerializer.Serialize(test,opt));
Check(File.ReadAllText(temp)==JsonSerializer.Serialize(test,opt)&&!File.Exists(temp+".tmp"));Directory.Delete(Path.GetDirectoryName(temp),true);
foreach(var s in new[]{"","not json","NOC6-?","{[[[[]]]]}","{"+new string('a',48000)+"}"}){bool reject=false;try{Blueprints.Unpack(s);}catch(FormatException){reject=true;}Check(reject);}
Console.WriteLine($"90 random 48-part graphs, 4320 rigid contacts, undo/redo, preset persistence and malformed inputs checked.");
Console.WriteLine($"{count} Twisted checks passed. Actual client hooks, adapter geometry, rasterizer and feed code, simulated game/Unity boundary.");
