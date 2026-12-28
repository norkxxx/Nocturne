using Comfort.Common;
using EFT;
using EFT.CameraControl;
using EFT.InputSystem;
using EFT.InventoryLogic;
using EFT.Settings;
using EFT.Settings.Control;
using UnityEngine;
using static UnityEngine.KeyCode;
using static UnityEngine.Input;

namespace Nocturne
{
    public partial class Plugin
    {
        static bool Cmd(EftGamePlayerOwner owner,ECommand cmd=ECommand.ToggleGoggles){
#if WITH_HARMONY
            return owner.TranslateCommand(cmd)==InputNode.ETranslateResult.Block;
#else
            var result=InputNode.ETranslateResult.Ignore;
            return !RaidCommand(owner,cmd,ref result) && result==InputNode.ETranslateResult.Block;
#endif
        }
        static void Direct(Player p){
#if WITH_HARMONY
            p.ToggleGoggles();
#else
            if(RaidToggle(p))p.ToggleGoggles();
#endif
        }
        static void HotkeysInHideout(Plugin pl,HideoutPlayer p,HideoutPlayerOwner owner,Action<bool,string> check){
            var v=pl.fusion;
            var nv=CameraManager.Instance.NightVision;
            var t=CameraManager.Instance.ThermalVision;
            var before=(nv.Color,nv.Intensity,nv.MaskSize,nv.NoiseIntensity,nv.NoiseScale);
            pl.intensity=new(1);
            nv.enabled=false;
            var unit=EquippedQ4(p);
            Keys(LeftControl,N);
            check(Command(owner,ECommand.ToggleGoggles),"home command intercept");
            Toggle(p);pl.TickQ4();
            check(unit.Togglable.On && nv.On && nv.enabled && !t.On && v.NightRunning && !v.Running,"NV only, no thermal");
            check(nv.Intensity==2.5f && nv.Color.g==1 && v.UsedRays==0,"native fallback NV");
            Keys(N);pl.TickQ4();Keys();
            check(Command(owner,ECommand.ToggleGoggles),"release consumed without ctrl");
            pl.TickQ4();
            check(unit.Togglable.On && nv.On,"lift control first");
            p.IsInventoryOpened=true;Keys(LeftControl,N);pl.TickQ4();
            check(!nv.enabled && !nv.On && !t.On && (nv.Color,nv.Intensity,nv.MaskSize,nv.NoiseIntensity,nv.NoiseScale)==before,"inventory clean and restored");
            p.IsInventoryOpened=false;Keys();pl.TickQ4();
            check(nv.On && !t.On,"resume NV from inventory");
            owner.FirstPersonMode=false;Keys();pl.TickQ4();
            check(!nv.On && !t.On,"no NV in overview");
            owner.FirstPersonMode=true;Keys();pl.TickQ4();
            check(t.On && !nv.On,"new first person session defaults to thermal");
            var manager=CameraManager.Instance;
            Camera.main=manager.Camera;
            CameraManager.Instance=null;
            Keys(LeftControl,N);pl.TickQ4();
            check(nv.On&&!t.On,"raw fallback, camera on hideout main");
            Keys();pl.TickQ4();Keys(LeftControl,N);pl.TickQ4();
            check(!nv.On&&t.On,"return to thermal in hideout");
            CameraManager.Instance=manager;Camera.main=null;
            Keys();pl.TickQ4();
        }
        static void HotkeysInRaid(Plugin pl,Player p,ThermalVisionComponent unit,Action<bool,string> check){
            var v=pl.fusion;
            var manager=CameraManager.Instance;
            var nv=manager.NightVision;
            var t=manager.ThermalVision;
            var owner=new EftGamePlayerOwner{Player=p};
            var input=Singleton<SettingsManager>.Instance=new();
            var controls=input.Control.Settings;
            KeyGroup Bind(params KeyCode[] keys)=>new(){variants=[new(){keyCode=keys.ToList()}]};
            var factory=Singleton<ItemFactory>.Instance=new();
            var quad=new NightVisionTemplate{Intensity=3.1f,NoiseIntensity=.32f,NoiseScale=.65f,Color=new(50,230,120,255)};
            factory.ItemTemplates.Add("5c0558060db834001b735271",quad);
            var prior=(nv.Color,nv.Intensity,nv.MaskSize,nv.NoiseIntensity,nv.NoiseScale);
            void Frame(params KeyCode[] keys){Keys(keys);pl.TickQ4();}
            controls.keys=[Bind(N),Bind(LeftControl,T),Bind(LeftShift,N,LeftControl)];
            check(Q4Shortcut.Resolve(false)==LeftControl,"no overlap with plain N or a longer chord");
            Keys(LeftControl,N);
            check(!Cmd(new(){Player=new Player()}) && !Cmd(owner,ECommand.Other),"no remote or unrelated action");
            check(Cmd(owner),"Ctrl+N captured in raid");
            Direct(p);pl.TickQ4();
            check(p.physical==0 && unit.Togglable.On && nv.On && !t.On && v.UsedRays==0,"one press, multiple callbacks, no physical change");
            check(nv.Intensity==quad.Intensity && nv.NoiseIntensity==.03f && nv.NoiseScale==.65f && nv.Color==(Color)quad.Color,"GPNVG calibration");
            int count=nv.switches;
            for(int i=0;i<80;i++)Frame(LeftControl,N);
            check(nv.On && count==nv.switches,"no repeated switching while held");
            Frame(N);Keys();Direct(p);pl.TickQ4();
            check(p.physical==0 && nv.On,"release suppressed, modifier up first");
            Keys(N);check(!Cmd(owner),"ordinary N passes");Direct(p);
            check(p.physical==1,"native N handler available");
            unit.Togglable.On=false;pl.TickQ4();
            check(!nv.On && !t.On && (nv.Color,nv.Intensity,nv.MaskSize,nv.NoiseIntensity,nv.NoiseScale)==prior,"restore prior camera settings");
            Frame();Frame(LeftControl,N);Frame();
            unit.Togglable.On=true;t.On=true;Frame();
            check(!t.On && nv.On && unit.Togglable.On,"ignore raised chord and suppress observer on lowering");
            t.On=true;t.InProcessSwitching=true;Frame();
            check(nv.On && !t.On,"no thermal bleed from native update");
            pl.modal=true;Frame(LeftControl,N);Frame();pl.modal=false;
            Frame(RightControl,N);Frame();Frame(LeftControl,LeftShift,N);Frame();Frame(LeftControl,LeftAlt,N);Frame();
            check(nv.On && !t.On,"no extra modifiers or modal input");
            Frame(LeftControl,N);Frame();check(t.On && !nv.On,"raw fallback if game suppresses command");
            controls.keys=[Bind(N,LeftControl)];
            check(Q4Shortcut.Resolve(false)==LeftAlt,"fallback to alt");
            Keys(LeftControl,N);check(!Cmd(owner),"occupied control is not intercepted");pl.TickQ4();Frame();
            check(t.On && !nv.On,"occupied key preserved");
            Frame(LeftAlt,N);Frame();check(nv.On && !t.On,"alt fallback switches");
            ControlSettingsGroup.ReservedKeys=[Bind(LeftAlt,N)];
            check(Q4Shortcut.Resolve(false)==None,"both busy");
            Frame(LeftAlt,N);Frame();check(nv.On && !t.On,"both busy leave channels alone");
            ControlSettingsGroup.ReservedKeys=null;controls.keys=[];
            controls.UserAxisBindings.Value=[new(){pairs=[new(){negative=new(){keyCode=[N,LeftControl]}}]}];
            check(Q4Shortcut.Resolve(false)==LeftAlt,"axis bindings included");
            controls.UserAxisBindings.Value=[];
            pl.q4PreferAlt=new(true);Frame(LeftAlt,N);Frame();check(!nv.On && t.On,"prefer Alt for mod conflicts");
            pl.q4PreferAlt=new(false);
            Frame(LeftControl,N);Frame();check(nv.On && !t.On,"control restored");
            p.HealthController.IsAlive=false;Frame();check(!nv.On && !t.On,"death while NV selected");
            p.HealthController.IsAlive=true;Frame();check(!nv.On && t.On,"new activation thermal");
            Frame(LeftControl,N);Frame();
            p.ThermalVisionObserver.Component=Wear(p,"other",true);Keys(LeftControl,N);
            check(!Cmd(owner),"non-Q4 key passes");pl.TickQ4();check(!nv.On && !v.NightRunning,"remove NV on change");
            p.ThermalVisionObserver.Component=unit;
            Frame();
            for(int i=0;i<40;i++){
                Frame(LeftControl,N);Frame();
                check(nv.On==(i%2==0) && t.On!=nv.On && unit.Togglable.On,"repeat handoff "+i);
            }
            Singleton<SettingsManager>.Instance=null;Singleton<ItemFactory>.Instance=null;
        }
    }
}
