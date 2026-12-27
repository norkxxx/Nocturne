using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using EFT;
using EFT.CameraControl;
using EFT.InventoryLogic;
using UnityEngine;
namespace Nocturne
{
    public partial class Plugin
    {
        ConfigEntry<KeyCode> lightKey,opticKey;
        ConfigEntry<bool> effects;
        readonly Dictionary<string,Sprite> drawings=new Dictionary<string,Sprite>();
        readonly HashSet<string> mounts=new HashSet<string>();
        readonly List<Tool> tools=new List<Tool>();
        readonly List<Lens> lenses=new List<Lens>();
        readonly List<Pulse> pulses=new List<Pulse>();
        readonly AudioClip[] noises=new AudioClip[2];
        int lightsMode,lensIndex;
        Camera activeLens;
        bool magnifying;
        float magnification=1;
        Matrix4x4 projection;
        Vector3 reticle;
        class Tool {public Transform tip;public Light lamp;public LineRenderer beam;}
        class Lens { public Transform anchor;public float zoom;public int vision; }
        sealed class Pulse{
            public Light flash;public AudioSource crack;public ParticleSystem plume;public float until;
            public void Fire(int count){
                until=Time.unscaledTime+.041f;
                if(flash){flash.enabled=true;flash.intensity=2.7f/Mathf.Sqrt(count);}
                if(plume)plume.Emit(4);
                if(crack){crack.volume=.13f/Mathf.Sqrt(count);crack.Play();}
            }
        }
        BSG.CameraEffects.NightVision scopeNight;
        global::ThermalVision scopeHeat;
        void ScopeEffect(int vision){
            var manager=CameraManager.Instance;
            var night=manager?.NightVision;var heat=manager?.ThermalVision;
            if(scopeNight&&(vision!=1||scopeNight!=night)){
                var prev=scopeNight;scopeNight=null;
                if(prev.On&&local?.NightVisionObserver?.Component?.Togglable?.On!=true)prev.Switch(false);
            }
            if(scopeHeat&&(vision!=2||scopeHeat!=heat)){
                var prev=scopeHeat;scopeHeat=null;
                if(prev.On&&local?.ThermalVisionObserver?.Component?.Togglable?.On!=true)prev.Switch(false);
            }
            if(vision==0 || night&&night.On || heat&&heat.On)return;
            if(vision==1&&night&&!night.InProcessSwitching){scopeNight=night;night.Switch(true);}
            if(vision==2&&heat&&!heat.InProcessSwitching){scopeHeat=heat;heat.Switch(true);}
        }
        void BenchHooks(){
            lightKey=Config.Bind("Twisted","Light mode",KeyCode.T,"ЛЦУ и фонари виртуальных обвесов. Выкл. / фонарь / ЛЦУ / оба.");
            opticKey=Config.Bind("Twisted","Next sight",KeyCode.RightBracket,"Следующая виртуальная оптика или кратность. После последней включится штатный прицел.");
            effects=Config.Bind("Twisted","Port FX",true,"Индивидуальные эффекты, дым и звук дополнительных стволов.");
            Hook(typeof(Weapon),"get_HeatFactorGun",nameof(ModHeat),true);
            Hook(typeof(Weapon),"get_CoolFactorGun",nameof(ModVent),true);
            Hook(typeof(Weapon),"get_DurabilityBurnRatio",nameof(ModBurn),true);
            Hook(typeof(Player.FirearmController),"get_AimingSensitivity",nameof(ScopeSensitivity),true);
            Hook(typeof(Weapon),"get_RecoilDelta",nameof(ModRecoil),true);
            Hook(typeof(Weapon),"get_ErgonomicsTotal",nameof(ModErgo),true);
            Hook(typeof(Weapon),"get_VelocityDelta",nameof(ModSpeed),true);
            Hook(typeof(Weapon),"get_CenterOfImpactDelta",nameof(ModSpread),true);
            Hook(typeof(Player.FirearmController),"get_IsSilenced",nameof(ModSilence),true);
            Camera.onPreCull+=BeforeLens;Camera.onPostRender+=AfterLens;
            try{if(Directory.Exists(Folder))foreach(var path in Directory.GetFiles(Folder,"*.json")){
                string id=Path.GetFileNameWithoutExtension(path);if(Rack.Key(id))mounts.Add(id);
            }}catch(Exception ex){Logger.LogWarning(ex.Message);}
        }
        void FreeBench(){
            Camera.onPreCull-=BeforeLens;Camera.onPostRender-=AfterLens;
            foreach(var a in noises)if(a)Destroy(a);
            ClearDrawings();cycles.Clear();
        }
        void ClearDrawings(){
            foreach(var s in drawings.Values)if(s){Destroy(s.texture);Destroy(s);}
            drawings.Clear();
        }
        void InvalidateBench(string id){
            if(File.Exists(Path.Combine(Folder,id+".json")))mounts.Add(id);else mounts.Remove(id);
            if(drawings.TryGetValue(id,out var s)&&s){Destroy(s.texture);Destroy(s);}
            drawings.Remove(id);cycles.Remove(id);
        }
        bool TwistedIcon(Weapon gun,ref IntVec2 size,ref ItemIcon result){
            if(!mounts.Contains(gun.Id))return false;
            try{
                var dim=gun.CalculateCellSize();if(dim.X<1||dim.Y<1||dim.X>15||dim.Y>10)return false;
                int w=dim.X*63-3,h=dim.Y*63-3;
                if(!drawings.TryGetValue(gun.Id,out var s)||!s||s.texture.width!=w||s.texture.height!=h){
                    if(s){Destroy(s.texture);Destroy(s);}
                    var layout=Load(gun);if(layout.Empty){mounts.Remove(gun.Id);return false;}
                    var rig=new Rig();if(!rig.Build(layout,Span(gun),Shape))return false;
                    var pic=new BenchView(w,h);pic.Draw(rig,12,8,1,-1,true);
                    for(int i=4;i<Math.Min(w-3,14);i++)for(int y=4;y<9;y++){
                        int n=4*(w*y+i);pic.pixels[n]=255;pic.pixels[n+1]=178;pic.pixels[n+2]=62;pic.pixels[n+3]=255;
                    }
                    var tex=new Texture2D(w,h,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
                    tex.LoadRawTextureData(pic.pixels);tex.Apply(false,true);
                    drawings[gun.Id]=s=Sprite.Create(tex,new Rect(0,0,w,h),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
                }
                size=dim;result=new ItemIcon(gun.Id.GetHashCode()^0x6E4F4342){Sprite=s};return true;
            }catch(Exception e){mounts.Remove(gun.Id);Logger.LogWarning("Twisted icon "+e.Message);return false;}
        }
        AudioClip Noise(int k){
            if(noises[k])return noises[k];
            const int rate=24000;var samples=new float[k==1?5600:3340];
            var rng=new System.Random(363+k);double low=0;
            for(int i=0;i<samples.Length;i++){
                double t=(double)i/rate,n=rng.NextDouble()*2-1;
                low+=(n-low)*(k==1?.11:.32);
                samples[i]=(float)((.33*n*Math.Exp(-125*t)+(.48*low+.35*Math.Sin(t*(k==1?478:762)))*Math.Exp(-t*(k==1?20:38)))*Math.Min(1,i*.3));
            }
            var clip=AudioClip.Create("NOC / port "+k,samples.Length,1,rate,false);clip.SetData(samples,0);return noises[k]=clip;
        }
        Pulse NewPulse(Transform tip,bool launcher){
            var pulse=new Pulse();pulses.Add(pulse);
            var f=tip.gameObject.AddComponent<Light>();f.enabled=false;f.type=LightType.Point;f.range=1.6f;
            f.color=new Color(1,.54f,.24f);f.shadows=LightShadows.None;pulse.flash=f;
            var a=tip.gameObject.AddComponent<AudioSource>();a.playOnAwake=false;a.spatialBlend=.82f;
            a.pitch=.92f+(pulses.Count%13)*.013f;a.clip=Noise(launcher?1:0);pulse.crack=a;
            var shader=Shader.Find("Sprites/Default");
            if(shader){
                var ps=tip.gameObject.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=ps.main;main.loop=false;main.playOnAwake=false;main.simulationSpace=ParticleSystemSimulationSpace.World;
                main.startLifetime=.21f;main.maxParticles=12;main.startSize=.026f;main.startSpeed=.64f;
                main.startColor=new Color(.69f,.70f,.71f,.15f);
                var emit=ps.emission;emit.enabled=false;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.radius=.009f;shape.angle=23;
                var grow=ps.sizeOverLifetime;grow.enabled=true;grow.size=new ParticleSystem.MinMaxCurve(1f,AnimationCurve.Linear(0,1,1,3));
                var mat=new Material(shader);customMaterials.Add(mat);ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=mat;
                pulse.plume=ps;
            }
            return pulse;
        }
        string Effect(Entry e){
            if(e.kind==5)return Text("Подача на залпов  /  ","Volley feed  /  ")+e.capacity;
            if(e.mod is BipodTemplate)return Text("Сошки  /  отдача лёжа","Bipod  /  prone recoil");
            if(e.mod is NightVisionTemplate)return Text("Прицел  /  ПНВ","Sight  /  night vision");
            if(e.mod is ThermalVisionTemplate)return Text("Прицел  /  тепло","Sight  /  thermal");
            if(e.kind==9)return Text("Смена прицела   /   ","Cycle sight   /   ")+opticKey.Value;
            if(e.kind==10)return Text("Свет и ЛЦУ   /   ","Light mode   /   ")+lightKey.Value;
            if(e.mod is SilencerTemplate)return Text("Глушитель","Suppressor");
            return Text("Точность  ","Accuracy  ")+e.mod.Accuracy+"%     "+Text("Скорость  ","Speed  ")+e.mod.Velocity+"%";
        }
        void AddTool(Entry entry,Part p,Transform node,float length){
            if(entry.mod is SightModTemplate sight){
                var levels=new SortedSet<float>();
                foreach(var group in sight.Zooms??Array.Empty<float[]>())if(group!=null)
                    foreach(float z in group)if(z>=1&&z<=60)levels.Add(z);
                if(levels.Count==0)levels.Add(1);
                int mode=sight is NightVisionTemplate?1:sight is ThermalVisionTemplate?2:0;
                foreach(var z in levels)lenses.Add(new Lens{anchor=node,zoom=z,vision=mode});
            }else if(entry.kind==10){
                var end=new GameObject("NOC / tactical").transform;end.SetParent(node,false);end.localPosition=Vector3.forward*length;
                var t=new Tool{tip=end};tools.Add(t);
                if(!(entry.mod is LightLaserTemplate)){
                    var l=end.gameObject.AddComponent<Light>();l.enabled=false;l.type=LightType.Spot;l.spotAngle=32;
                    l.range=57;l.intensity=3;l.color=new Color(1,.969f,.89f);l.shadows=LightShadows.None;t.lamp=l;
                }
                var shader=Shader.Find("Sprites/Default");
                if(!(entry.mod is FlashlightTemplate)&&shader){
                    var line=end.gameObject.AddComponent<LineRenderer>();line.enabled=false;line.useWorldSpace=true;line.positionCount=2;
                    line.startWidth=.0011f;line.endWidth=.0043f;line.startColor=new Color(1,.04f,.04f,.15f);line.endColor=new Color(1,.06f,.04f,.91f);
                    var mat=new Material(shader);customMaterials.Add(mat);line.sharedMaterial=mat;t.beam=line;
                }
            }
        }
        void ClearTools(){
            if(magnifying&&activeLens)activeLens.projectionMatrix=projection;
            activeLens=null;magnifying=false;magnification=1;lightsMode=0;lensIndex=0;
            pulses.Clear();tools.Clear();lenses.Clear();
            if(scopeNight||scopeHeat)try{ScopeEffect(0);}catch(Exception err){Logger.LogDebug(err.Message);}
        }
        void TickTools(Player.FirearmController fc){
            foreach(var p in pulses)if(p.flash&&p.flash.enabled&&Time.unscaledTime>p.until)p.flash.enabled=false;
            bool available=!local.IsInventoryOpened&&editing==null&&desk==null&&!fc.IsInLauncherMode();
            if(available&&tools.Count!=0&&Input.GetKeyDown(lightKey.Value))lightsMode=(lightsMode+1)%4;
            if(available&&lenses.Count!=0&&Input.GetKeyDown(opticKey.Value))lensIndex=(lensIndex+1)%(lenses.Count+1);
            foreach(var tool in tools){
                if(tool.lamp)tool.lamp.enabled=available&&(lightsMode&1)!=0;
                if(!tool.beam)continue;
                tool.beam.enabled=available&&(lightsMode&2)!=0;
                if(!tool.beam.enabled)continue;
                var origin=tool.tip.position;var dir=tool.tip.forward;
                var end=Physics.Raycast(origin,dir,out var hit,260,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)?hit.point:origin+dir*260;
                tool.beam.SetPosition(0,origin);tool.beam.SetPosition(1,end);
            }
            if(magnifying&&activeLens)AfterLens(activeLens);
            activeLens=null;magnification=1;
            bool show=available&&lensIndex<lenses.Count&&fc.IsAiming;
            if(show||scopeNight||scopeHeat)try{ScopeEffect(show?lenses[lensIndex].vision:0);}catch(Exception ex){Logger.LogDebug(ex.Message);}
            if(!show)return;
            var lens=lenses[lensIndex];if(!lens.anchor)return;
            activeLens=CameraManager.Instance?.Camera;magnification=lens.zoom;
            reticle=lens.anchor.position+30*lens.anchor.forward;
        }
        void BeforeLens(Camera cam){
            if(magnifying||!activeLens||cam!=activeLens||magnification<=1||!Active||!twisted.Value)return;
            projection=cam.projectionMatrix;var m=projection;
            m.m00*=magnification;m.m11*=magnification;cam.projectionMatrix=m;magnifying=true;
        }
        void AfterLens(Camera cam){if(magnifying&&cam==activeLens){cam.projectionMatrix=projection;magnifying=false;}}
        void DrawLens(){
            if(!activeLens||!twisted.Value||local.IsInventoryOpened||editing!=null)return;
            Vector3 p=activeLens.WorldToScreenPoint(reticle);if(p.z<=0)return;
            float x=Screen.width*.5f+(p.x-Screen.width*.5f)*magnification;
            float y=Screen.height*.5f-(p.y-Screen.height*.5f)*magnification;
            Fill(new Rect(x-2,y-2,4,4),new Color(1,.18f,.08f,.96f));
        }
    }
}
