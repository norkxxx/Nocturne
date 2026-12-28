using Nocturne;
using UnityEngine;
using EFT;
using EFT.Ballistics;
using EFT.CameraControl;
using UnityEngine.Rendering;
using System.Reflection;
using System.Text.Json;
using Signal=Nocturne.Q4Signal;
using M=Nocturne.Kit.Path;

int checks=0;
void Check(bool ok,string name){if(!ok)throw new Exception(name);checks++;}
static Collider Block(MaterialType kind)=>new Collider{parent=new BallisticCollider{TypeOfMaterial=kind}};
static Player Figure(float x,float z,bool prone=false)
{
    var p=new Player{Position=new Vector3(x,-1,z)};
    Vector3 At(float a,float b)=>prone?new Vector3(x+b,-.75f-a,z):new Vector3(x+a,b,z);
    void Add(float x0,float y0,float x1,float y1,float r)
    {
        Vector3 u=At(x0,y0), v=At(x1,y1), delta=v-u;
        var c=new CapsuleCollider{radius=r,height=delta.magnitude+2*r,center=(u+v)*.5f};
        c.bounds=new Bounds(c.center,new Vector3(r,r,r));
        c.transform.dir=delta.magnitude<.001?Vector3.up:delta/delta.magnitude;
        var part=new BodyPartCollider{Player=p,Collider=c};
        c.parent=part;
        p.PlayerBones.BodyPartColliders.Add(part);
    }
    Add(0,.655f,0,.722f,.09f);
    Add(0,.46f,0,.585f,.069f);
    Add(0,.295f,0,.40f,.165f);
    Add(0,.03f,0,.215f,.146f);
    Add(-.071f,-.044f,.071f,-.044f,.107f);
    foreach(int i in new[]{-1,1})
    {
        Add(i*.172f,.445f,i*.264f,.195f,.065f);
        Add(i*.267f,.19f,i*.29f,.007f,.062f);
        Add(i*.29f,-.004f,i*.28f,-.092f,.045f);
        Add(i*.093f,-.085f,i*.137f,-.423f,.092f);
        Add(i*.144f,-.482f,i*.191f,-.825f,.065f);
        Add(i*.187f,-.838f,i*.223f,-.905f,.061f);
    }
    return p;
}
var game=new GameWorld();
var self=new Player{IsYourPlayer=true};
var target=Figure(0,7);
game.AllAlivePlayersList.AddRange([self,target]);
var receiver=new Fusion();
var cam=CameraManager.Instance;
var nv=cam.NightVision;
var heat=cam.ThermalVision;
var original=heat.ThermalVisionUtilities;
Plugin.ControlChecks(Check);
CameraManager.Instance=cam;

var glass=Block(MaterialType.Glass);
var cloth=Block(MaterialType.Fabric);
var wall=Block(MaterialType.Solid);
var no=Array.Empty<Collider>();
var g=new[]{glass};var t=new[]{cloth};var solid=new[]{wall};
Physics.cover=_=>no;
void Tick(int budget=960,bool adapt=false,float range=1200,float brightness=1,float sensitivity=1)
{
    Physics.rays=0;Time.frameCount++;Time.unscaledTime+=Time.unscaledDeltaTime;GUI.Clear();
    receiver.Scan(game,self,range,adapt,budget,brightness,sensitivity);receiver.Draw();
    Check(Physics.rays<=budget,"budget overrun");
}
int Peak()=>GUI.layers.Count>0?GUI.layers[0].image.pixels.Where((_,i)=>i%4==3).Max():0;
var json=new List<object>();
void Save(string key)
{
    if(GUI.layers.Count==0){json.Add(new{key,mask="",rays=Physics.rays});return;}
    var (region,image)=GUI.layers[0];
    var box=GUI.layers[^4].box;
    json.Add(new{key,mask=Convert.ToBase64String(image.pixels.Where((_,i)=>i%4==3).ToArray()),rays=Physics.rays,label=GUI.labels[0],
       region=new[]{region.x,region.y,region.width,region.height},
       box=new[]{box.x,box.y,box.width,GUI.layers[^1].box.height}});
}
Check(Q4Signal.InfraredTarget(.105f,1)==1 && Q4Signal.InfraredTarget(0,1)==2.85f &&
    Q4Signal.InfraredTarget(1,1)==.16f && Q4Signal.InfraredTarget(float.NaN,1)==1,"IR meter limits");
receiver.Infrared=true;
Tick();
Check(receiver.Assisted && !receiver.NightRunning && nv.On && !heat.On && nv.Color==Color.white && Peak()>112,"raid IR background with signatures");
Check(Math.Abs(nv.Intensity-.9125f)<.001f,"IR starts at 36.5 percent of NV");
for(int j=0;j<20;j++){Tick();Check(nv.On && !heat.On && Peak()>112,"stable IR pass");}
Physics.cover=_=>solid;Tick();Check(Peak()==0,"no IR mask behind wall");
Physics.cover=_=>no;
receiver.ScanNight(self,false,1);Check(receiver.NightRunning && !receiver.Assisted && !heat.On,"IR to green");
Tick();Check(receiver.Assisted && nv.On && !heat.On,"green to IR");
receiver.Infrared=false;
Tick();int clear=Peak();
Check(GUI.layers[0].image.pixels.Where((_,i)=>i%4!=3).All(v=>v==255),"unambiguous white RGB under mask");
Check(GUI.layers.Count==9 && GUI.labels.SequenceEqual(new[]{"7 m","7 m"}),"single heat plane and frame");
Save("open");
float tall=GUI.layers[^1].box.height;
Check(heat.On && !nv.On && heat.ThermalVisionUtilities.CurrentRampPalette==EFT.InventoryLogic.ThermalVisionComponent.SelectablePalette.WhiteHot,
    "native thermal pass with WhiteHot palette");
Check(!heat.IsNoisy && !heat.IsPixelated && !heat.IsFpsStuck && !heat.IsMotionBlurred && !heat.IsGlitch && heat.ThermalVisionUtilities.MaskDescription.MaskSize==5,"clean channel");
Check(heat.ThermalVisionUtilities!=original && original.MaskDescription.MaskSize==.68f,"isolated settings");
Physics.cover=_=>g;Tick();int pane=Peak();Save("glass");
Physics.cover=_=>t;Tick();int curtain=Peak();Save("fabric");
Check(clear>0 && clear<25 && pane>curtain && curtain>0,"transmissive material attenuation");
Physics.cover=_=>[glass,cloth];Tick();Check(Peak()==curtain,"combined cloth");
Physics.cover=v=>v.y<.29f?solid:no;Tick();Save("low");
Check(GUI.layers.Count==9 && GUI.layers[^1].box.height<tall*.57f,"frame contracts around exposed portion");
Physics.cover=_=>solid;Tick();Save("solid");
Check(GUI.layers.Count==0&&GUI.labels.Count==0,"no ghost when cover closes");
Physics.cover=_=>no;
Tick(brightness:.25f,sensitivity:.5f);
Check(Math.Abs(receiver.Gain-.25f)<.001f&&Math.Abs(Peak()*2-clear)<=1,"new gain controls");
Check(receiver.UsedRays==Physics.rays,"ray metrics");
Tick(brightness:2,sensitivity:2);
Check(receiver.Gain==2 && Peak()<=20,"gain clips instead of overflowing");
Physics.cover=_=>solid;Tick(brightness:2,sensitivity:2);
Check(Peak()==0&&GUI.labels.Count==0,"max sensitivity leaves solid cover opaque");
Physics.cover=_=>[glass,wall,cloth];Tick();Check(Peak()==0,"wall first");
Physics.cover=_=>[cloth,wall,glass];Tick();Check(Peak()==0,"wall last");
Physics.cover=_=>Enumerable.Repeat(glass,48).ToArray();Tick();Check(Peak()==0,"overflow fails closed");
Physics.cover=_=>[new Collider()];Tick();Check(Peak()==0,"unknown material fails closed");
Physics.cover=_=>[new Collider{sharedMaterial=new PhysicMaterial{name="GLASS_02"}}];Tick();Check(Peak()==pane,"fallback glass");
Physics.cover=_=>[new Collider{sharedMaterial=new PhysicMaterial{name="cloth"}}];Tick();Check(Peak()==curtain,"fallback cloth");
Physics.cover=_=>[target.PlayerBones.BodyPartColliders[0].Collider];Tick();Check(Peak()==clear,"own collider");
Physics.cover=_=>no;
target.HealthController.IsAlive=false;Tick();Check(Peak()==0 && Physics.rays==0,"dead");
target.HealthController.IsAlive=true;
game.AllAlivePlayersList[1]=Figure(0,7,true);Tick();Save("prone");
Check(GUI.layers[^4].box.width>2*GUI.layers[^1].box.height,"horizontal pose");
game.AllAlivePlayersList[1]=Figure(0,1201);Tick();Check(Peak()==0 && Physics.rays==0,"range cutoff");
game.AllAlivePlayersList[1]=Figure(0,1199);Tick();Check(Peak()>0 && GUI.labels[0]=="1199 m","distant");
game.AllAlivePlayersList[1]=Figure(100,20);Tick();Check(Physics.rays==0 && Peak()==0,"frustum");
game.AllAlivePlayersList[1]=Figure(0,-5);Tick();Check(Physics.rays==0 && Peak()==0,"behind camera");
game.AllAlivePlayersList[1]=target;Tick();GUI.Clear();Time.frameCount++;receiver.Draw();Check(GUI.layers.Count==0,"no previous-frame draw");
Tick();receiver.Reset();GUI.Clear();receiver.Draw();
Check(GUI.layers.Count==0 && nv.Intensity==1.2f && nv.MaskSize==.7f && nv.NoiseIntensity==.23f,"NV unchanged");
Check(!heat.On && heat.ThermalVisionUtilities==original && heat.IsPixelated && heat.IsGlitch && heat.IsNoisy && heat.IsFpsStuck,"native settings restored");
Tick();receiver.Reset();GUI.Clear();receiver.Draw();Check(Peak()==0,"inventory reset");
SystemInfo.alpha=false;var copy=new Fusion();copy.Scan(game,self,1200,false,960);copy.Draw();
Check(GUI.layers[0].image.pixels.Length==Signal.Plane.W*Signal.Plane.H*4,"RGBA fallback");copy.Dispose();SystemInfo.alpha=true;
Console.WriteLine($"Q4: peak alpha /255, direct {clear}, glass {pane}, fabric {curtain}, solid 0. No previous-frame marks.");
{
    var range=new HideoutGameWorld();
    var viewer=new HideoutPlayer{IsYourPlayer=true};
    var dummy=Figure(-.9f,7);
    var rig=new SkinnedMeshRenderer{rootBone=new Transform()};
    Transform Bone(string name,float x,float y)=>new Transform{name="Bip01 "+name,position=new Vector3(.9f+x,y,7)};
    rig.bones=[Bone("Pelvis",0,-.18f),Bone("Spine3",0,.45f),Bone("Head",0,.7f),
        Bone("L UpperArm",-.2f,.47f),Bone("R UpperArm",.2f,.47f),
        Bone("L Forearm",-.27f,.3f),Bone("R Forearm",.27f,.3f),
        Bone("L Thigh",-.11f,-.2f),Bone("R Thigh",.11f,-.2f),
        Bone("L Calf",-.14f,-.5f),Bone("R Calf",.14f,-.5f),Bone("L Foot",-.15f,-.89f),Bone("R Foot",.15f,-.89f)];
    rig.parent=new PlayerBones();
    rig.gameObject.scene=4;
    dummy.PlayerBones.gameObject.scene=4;
    UnityEngine.Object.sceneObjects=[dummy.PlayerBones,rig,viewer.PlayerBones];
    var rangeView=new Fusion();
    void Practice(){
        GUI.Clear();Time.frameCount++;Physics.rays=0;
        rangeView.Scan(range,viewer,50,false,480);rangeView.Draw();
        Check(Physics.rays<=480,"range budget");
    }
    Practice();
    Console.WriteLine($"Range / layers {GUI.layers.Count}, labels {GUI.labels.Count}, peak {Peak()}, rays {Physics.rays}");
    Check(GUI.labels.Count==4 && GUI.layers.Count==18 && Peak()>84 && Peak()<112,"two unregistered stands using colliders and skin");
    Check(rangeView.CandidateCount==2 && rangeView.VisibleCount==2,"range visibility log");
    Physics.cover=_=>solid;Practice();Check(Peak()==0 && GUI.labels.Count==0,"no practice labels through wall");
    Check(rangeView.CandidateCount==2 && rangeView.VisibleCount==0,"occluded range count");
    Physics.cover=_=>no;
    range.AllAlivePlayersList.Add(dummy);Practice();Check(GUI.layers.Count==18,"one label per registered figure");
    rig.enabled=false;Practice();Check(GUI.layers.Count==9,"inactive stand disappears before next survey");
    var oldHeat=cam.ThermalVision;
    cam.ThermalVision=cam.Camera.local=null;
    Practice();
    Check(rangeView.Assisted && !rangeView.NightRunning && nv.On && nv.Color==Color.white && Peak()>120,"range with no thermal component");
    Physics.cover=_=>solid;Practice();Check(Peak()==0,"assist occlusion");
    Physics.cover=_=>no;
    rangeView.ScanNight(viewer,false,1);
    Check(!rangeView.Running && rangeView.NightRunning && nv.Color!=Color.white,"range fallback to night");
    cam.ThermalVision=cam.Camera.local=oldHeat;Practice();
    Check(!rangeView.Assisted && rangeView.Running && !nv.On && oldHeat.On,"native pass recovered");
    rangeView.Dispose();
    UnityEngine.Object.sceneObjects=[];
}
var bins=new int[32];bins[0]=575;bins[31]=1;
Check(Signal.Meter(bins,576,1)<.01f,"ignore isolated highlights");
Check(Signal.Target(float.NaN,1)==1 && Signal.Target(-1,1)==1,"invalid exposure");
Check(Signal.Target(.17f,1)>.999f && Signal.Target(.17f,1)<1.001f,"thermal neutral point");
Check(Signal.Target(1,1)==.32f && Signal.Target(0,1)==3.35f,"thermal limits");
Check(Signal.Target(1,1)<.5f && Signal.Target(0,1)>3,"dark and bright");
float bright=Signal.Adapt(1,.32f,.1f),dark=Signal.Adapt(1,1.68f,.1f);
Check(1-bright>dark-1,"asymmetric recovery");
var baseSpan=new Signal.Span(10,20,110,240);
var trend=Signal.Follow(baseSpan,new Signal.Span(11,21,111,241),.016f,1.5f);
Check(trend.Left>10 && trend.Left<11,"small jitter damped");
Check(Signal.Follow(baseSpan,default,.01f,4).Valid==false,"no prediction behind cover");
var strip=new Signal.Strip(1,1,1,30,4,9);
for(int i=0;i<9;i++)strip.Set(i,M.Clear);
strip.Set(3,M.Blocked);Check(strip.Signal(3,14)==0 && strip.Signal(-1,14)>0,"lateral occlusion");
var flag=BindingFlags.Instance|BindingFlags.NonPublic;
Check(typeof(Exposure).GetMethod("OnRenderImage",flag)==null,"no camera compositing callback");
var render=typeof(Exposure).GetMethod("OnPostRender",flag);
void Probe()
{
    var probe=typeof(Fusion).GetField("probe",flag).GetValue(receiver);
    var frameBuffer=RenderTexture.active=new RenderTexture();
    render.Invoke(probe,null);
    Check(RenderTexture.active==frameBuffer && frameBuffer.source==null,"scene untouched on metering frame");
    RenderTexture.active=null;
}
SystemInfo.supportsAsyncGPUReadback=true;
var brightGpu=new AsyncGPUReadback.Read{pixels=Enumerable.Repeat(new Color32(255,255,255,255),576).ToArray()};
Tick(960,true);Probe();Check(RenderTexture.held==1 && Peak()>0,"thermal target and pending exposure");
GUI.Clear();Physics.rays=0;
Check(receiver.ScanNight(self,true,1),"switch to NV with pending exposure");
AsyncGPUReadback.next(brightGpu);
receiver.Draw();
Check(RenderTexture.held==0 && !heat.On && nv.On && GUI.layers.Count==0 && GUI.labels.Count==0 && Physics.rays==0,"no thermal frame leaks into NV");
Probe();AsyncGPUReadback.next(brightGpu);receiver.ScanNight(self,true,1);
Check(nv.Intensity<2.5f && nv.Intensity>0,"NV reacts to glare");
receiver.Reset();
Tick(960,true);Probe();Check(RenderTexture.held==1,"probe owns temporary texture");
AsyncGPUReadback.next(brightGpu);Tick(960,true);Check(receiver.Gain<1 && RenderTexture.held==0,"daylight reduces gain below unity");
Tick();Check(receiver.Gain==1,"manual returns unity");
Tick(960,true);Probe();receiver.Reset();AsyncGPUReadback.next(brightGpu);
Check(RenderTexture.held==0 && receiver.Gain==1 && !heat.On,"late callback ignored");
Tick(960,true);Probe();AsyncGPUReadback.next(new(){hasError=true});Tick(960,true);
Check(RenderTexture.held==0 && receiver.Gain==1,"bad readback");
Tick();Tick(960,true);AsyncGPUReadback.fail=true;Probe();Check(RenderTexture.held==0,"synchronous readback failure");
AsyncGPUReadback.fail=false;Tick();Tick(960,true);
Time.unscaledTime+=2;Tick(960,true);Check(receiver.Gain==1,"probe timeout");
receiver.Reset();
foreach(var rtTarget in new RenderTexture[]{null,new RenderTexture{antiAliasing=4}}){
    Tick(960,true);RenderTexture.active=rtTarget;
    render.Invoke(typeof(Fusion).GetField("probe",flag).GetValue(receiver),null);
    Check(RenderTexture.active==rtTarget && RenderTexture.held==0,"no backbuffer or MSAA writes");
    Check(RenderTexture.mirrors==1 && CameraManager.Instance.Camera.meter?.dest.width==64,"single private copy attached");
    render.Invoke(typeof(Fusion).GetField("probe",flag).GetValue(receiver),null);
    Check(RenderTexture.held==1 && RenderTexture.active==rtTarget,"backbuffer and MSAA metering");
    AsyncGPUReadback.next(brightGpu);
    Tick(960,true);Check(receiver.Gain<1,"fallback contracts on glare");
    receiver.Reset();
    Check(RenderTexture.mirrors==0 && CameraManager.Instance.Camera.meter==null,"release fallback copy");
}
RenderTexture.active=null;
// Exercise sampling and ordinary frames with no change in scene surface
// or native switch count. This boundary cannot check the final GPU pixels.
foreach(bool nightMode in new[]{false,true}){
    receiver.Reset();
    int transitions=-1,measurements=0;
    for(int f=0;f<120;f++){
        if(nightMode){
            GUI.Clear();Time.frameCount++;Time.unscaledTime+=Time.unscaledDeltaTime;
            receiver.ScanNight(self,true,1);
        }else Tick(960,true);
        var instance=(Exposure)typeof(Fusion).GetField("probe",flag).GetValue(receiver);
        var scene=RenderTexture.active=new RenderTexture();
        render.Invoke(instance,null);
        if(RenderTexture.held>0){measurements++;AsyncGPUReadback.next(brightGpu);}
        if(f==0)transitions=heat.switches+nv.switches;
        Check(scene.source==null && RenderTexture.active==scene && RenderTexture.held==0 &&
            heat.On!=nightMode && nv.On==nightMode && transitions==heat.switches+nv.switches,
            "stable render ownership during 120 consecutive frames");
    }
    Check(measurements>2 && measurements<120,"sampling cadence");
}
receiver.Reset();RenderTexture.active=null;
SystemInfo.supportsAsyncGPUReadback=false;
foreach(int n in new[]{1,4,12,30,60})
{
    game.AllAlivePlayersList.Clear();
    for(int i=0;i<n;++i) game.AllAlivePlayersList.Add(Figure((i%8-3.5f)*.7f,8+i*.8f));
    foreach(int b in new[]{128,480,960,2048,4096})
    {
        Tick(b);
        Check(GUI.labels.Count==n*2,"shared ray quota "+n+" / "+b);
        if(b==960)Console.WriteLine($"Q4 synthetic frame: {n} figures in view, {Physics.rays} rays of {b}, {GUI.layers.Count/9} masks");
    }
}
foreach(var (w,h) in new[]{(1920,1080),(3440,1440),(3840,2160),(1280,720)})
{
    Screen.width=w;Screen.height=h;
    game.AllAlivePlayersList.Clear();game.AllAlivePlayersList.Add(target);
    Tick();Check(GUI.layers[0].box.center.x>w*.48f && GUI.layers[0].box.center.x<w*.52f,"screen ratio");
}
// Stress re-entry on the same Fusion instance, as in the actual plug-in.
for(int i=0;i<100;i++){
    Tick();var old=GUI.layers.First().image;
    Check(receiver.CachedPlanes>=1 && old,"plane acquired");
    receiver.Dispose();
    Check(!old && receiver.CachedPlanes==0&&receiver.UsedRays==0,"raid exit released all thermal planes");
}
receiver.Dispose();
if(args.Length==1)File.WriteAllText(args[0],JsonSerializer.Serialize(json));
Console.WriteLine($"{checks} receiver assertions passed. Simulated colliders, GUI and readback. No EFT or Unity runtime.");
