using Comfort.Common;
using EFT;
using EFT.InputSystem;
using EFT.InventoryLogic;
using EFT.CameraControl;
using UnityEngine;
#if WITH_HARMONY
using HarmonyLib;
#endif

namespace Nocturne
{
    public partial class Plugin:MonoBehaviour
    {
        partial void DisableQ4();
        static Plugin app;
        static Player local;
        static GameWorld world;
        static bool Active=>local && local.IsYourPlayer;
        sealed record Setting<T>(T Value);
        Setting<bool> q4PreferAlt=new(false);
        Inventory profileInventory;
        Inventory PanelInventory()=>profileInventory;
        bool modal;
        bool ModeInputAllowed()=>!modal;
        Setting<bool> irFusion=new(false),manual=new(false),thermal=new(true),reverseRamp=new(true);
        Setting<float> range=new(1200),intensity=new(1),sensitivity=new(1);
        int NextBudget()=>960;
        Setting<int> thermalFloor=new(38);
        readonly Fusion fusion=new();
        void Guard(Action f)=>f();
        class Log {
            public void LogInfo(string message){}
            public void LogWarning(string message)=>throw new Exception(message);
        }
        readonly Log Logger=new();
#if WITH_HARMONY
        readonly Harmony patches=new("nocturne.check.thermal");
        void Hook(Type t,string n,string fn,bool post=false){
            var hook=new HarmonyMethod(typeof(Plugin),fn);
            patches.Patch(AccessTools.Method(t,n),prefix:post?null:hook,postfix:post?hook:null);
        }
        static void Init(HideoutPlayerOwner o)=>o.Init();
        static bool Command(HideoutPlayerOwner o,ECommand cmd)=>o.TranslateCommand(cmd)==InputNode.ETranslateResult.Block;
        static void Toggle(HideoutPlayer p)=>p.ToggleNightVision();
#else
        void Hook(Type t,string n,string fn,bool post=false){}
        static void Init(HideoutPlayerOwner o)=>HomeReady(o);
        static bool Command(HideoutPlayerOwner o,ECommand cmd){
            var r=InputNode.ETranslateResult.Ignore;
            return !HomeCommand(o,cmd,ref r) && r==InputNode.ETranslateResult.Block;
        }
        static void Toggle(HideoutPlayer p){if(HomeToggle(p))p.ToggleNightVision();}
#endif
        static ThermalVisionComponent Wear(Player p,string id,bool down){
            var item=new Item{StringTemplateId=id,Template=new ThermalVisionTemplate()};
            var unit=new ThermalVisionComponent{Item=item};
            unit.Togglable.On=down;
            item.Components.Add(unit);
            p.Equipment.Head.ContainedItem=new CompoundItem{Slots=[new Slot{ID="mod_nvg",ContainedItem=item}]};
            return unit;
        }
        internal static void ControlChecks(Action<bool,string> check){
            var pl=app=new Plugin();
            pl.InitQ4();
            var scene=new HideoutGameWorld();
            var p=new HideoutPlayer{GameWorld=scene,HealthController=null,IsYourPlayer=true};
            Singleton<GameWorld>.Instance=scene;
            scene.MainPlayer=p;
            var owner=new HideoutPlayerOwner{HideoutPlayer=p};
            var manager=CameraManager.Instance=new CameraManager();
            var h=manager.ThermalVision;
            var unmodified=h.ThermalVisionUtilities;
            manager.NightVision.On=true;
            h.enabled=false;
            var device=Wear(p,Kit.Thermal,false);
            var view=pl.fusion;
            void Tick(){Time.frameCount++;GUI.Clear();pl.TickQ4();view.Draw();}
            Tick();check(!h.On,"hideout, raised");
            check(manager.NightVision.On && !h.enabled,"leave prior camera alone while raised");
            Init(owner);
            check(!Command(owner,ECommand.Other),"unrelated command");
            check(Command(owner,ECommand.ToggleGoggles),"native key, correct scope");
            Toggle(p);Tick();
            check(h.On && h.switches==1 && device.Togglable.On && p.nativeToggles==0,"one command per frame");
            check(!manager.NightVision.On && h.enabled,"no simultaneous green pass, enable thermal component");
            check(!Active && local==null && world==null && GUI.layers.Count==0 && view.UsedRays==0,"thermal without a raid or targets");
            check(h.ThermalVisionUtilities.ValuesCoefs.MinimumTemperatureValue==.15f,"thermal component calibration");
            var film=(Texture2D)h.ThermalVisionUtilities.RampTexPalletteConnectors.Single().Texture;
            var source=(Texture2D)unmodified.RampTexPalletteConnectors.Single().Texture;
            pl.intensity=new(2);Tick();
            check(film!=source && film.lookup[100].r>70 && source.lookup[100].r==100,"isolated gain");
            check(film.lookup[0].r==220 && film.lookup[255].r==38 && film.lookup.All(x=>x.r==x.g && x.g==x.b),"bounded grayscale endpoints");
            var high=film.lookup[100].r;
            pl.intensity=new(.5f);Tick();check(film.lookup[100].r<high-35,"manual gain range");
            check(film.lookup[200].r>46 && film.lookup[200].r<60,"no crushed shadows at low gain");
            pl.intensity=new(1f);Tick();
            check(film.lookup[250].r>=42 && film.lookup[200].r>=60 && film.lookup[200].r<=68 && film.lookup[100].r>=116 && film.lookup[100].r<132,"preserve walls, cold detail and hot contrast");
            for(int j=1;j<256;j++)check(film.lookup[j-1].r>=film.lookup[j].r,"no reversed thermal steps");
            pl.thermalFloor=new(64);Tick();
            check(film.lookup[255].r==64 && film.lookup[0].r==220 && h.switches==1,"thermal floor changes in place");
            pl.thermalFloor=new(38);
            pl.reverseRamp=new(false);Tick();
            check(film.lookup[0].r==38 && film.lookup[255].r==220,"other native ramp orientation");
            pl.reverseRamp=new(true);Tick();
            for(int i=0;i<60;i++)Tick();
            check(h.switches==1,"stable camera");
            p.IsInventoryOpened=true;Tick();
            check(!h.On && h.ThermalVisionUtilities==unmodified && !Command(owner,ECommand.ToggleGoggles),"inventory");
            check(!h.enabled,"restore previously disabled component");
            p.IsInventoryOpened=false;Tick();check(h.On,"resume from inventory");
            owner.FirstPersonMode=false;Tick();check(!h.On,"leave first person");
            owner.FirstPersonMode=true;Tick();check(h.On,"return to first person");
            Toggle(p);Tick();check(!h.On && !device.Togglable.On && p.nativeToggles==0,"alternate hideout path");
            Wear(p,"factory",false);Toggle(p);Tick();
            check(!Command(owner,ECommand.ToggleGoggles)&&p.nativeToggles==1&&!h.On,"ordinary goggles keep their own controls");
            Wear(p,Kit.Thermal,true);Tick();
            var old=h;
            manager=CameraManager.Instance=new CameraManager();h=manager.ThermalVision;
            Tick();check(!old.On && old.ThermalVisionUtilities==unmodified && h.On,"camera swap");
            h.enabled=false;Tick();check(h.enabled && view.Running,"Q4 restores disabled thermal camera");
            Camera.main=manager.Camera;
            CameraManager.Instance=null;
            Tick();check(h.On && view.Running,"first-person hideout fallback without camera singleton");
            CameraManager.Instance=manager;Camera.main=null;
            HotkeysInHideout(pl,p,owner,check);
            p.Equipment.Head.ContainedItem=null;
            Wear(p,"forcedRangeNV",false);
            pl.profileInventory=new Inventory();
            var sensor=new Item {StringTemplateId=Kit.Thermal};
            var legacy=new NightVisionComponent {Item=sensor};
            sensor.Components.Add(legacy);
            pl.profileInventory.Equipment.Head.ContainedItem=new CompoundItem{Slots=[new Slot{ID="mod_nvg",ContainedItem=sensor}]};
            Input.Keys();Tick();
            Input.Keys(KeyCode.N);Tick();
            check(legacy.Togglable.On && h.On && !manager.NightVision.On,"profile legacy Q4, native N callback missing");
            Input.Keys();check(Command(owner,ECommand.ToggleGoggles),"suppress release after raw fallback");Tick();
            check(h.On,"no double toggle on release");
            Input.Keys(KeyCode.LeftControl,KeyCode.N);Tick();
            check(!h.On && manager.NightVision.On,"legacy component switches channels");
            Input.Keys();Tick();pl.profileInventory=null;Tick();
            check(!manager.NightVision.On && !h.On,"remove profile headwear");
            p.Equipment.Head.ContainedItem=null;
            p.Profile=new Profile();
            var shell=new Item{StringTemplateId=Kit.Thermal};
            p.Profile.Inventory.Equipment.Head.ContainedItem=new CompoundItem{Slots=[new Slot{ID="mod_nvg",ContainedItem=new CompoundItem{
                Slots=[new Slot{ID="mod_nvg",ContainedItem=shell}]}}]};
            Input.Keys(KeyCode.N);Tick();check(h.On,"range copy without a toggle");
            Input.Keys();Tick();
            p.Profile=null;Tick();check(!h.On,"leave range inventory");
            Wear(p,Kit.Thermal,true);Tick();

            owner.gameObject.activeInHierarchy=false;Tick();check(!h.On,"hideout exit");
            world=new GameWorld();
            local=world.MainPlayer=new Player{IsYourPlayer=true,GameWorld=world};
            var lowered=Wear(local,Kit.Thermal,true);
            local.ThermalVisionObserver.Component=lowered;
            pl.thermal=new(false);Tick();
            check(h.On && view.UsedRays==0 && !manager.NightVision.On,"native thermal with target assist off");
            HotkeysInRaid(pl,local,lowered,check);
            lowered.Togglable.On=false;Tick();check(!h.On,"raise in raid");
            lowered.Togglable.On=true;Tick();check(h.On,"lower in raid");
            local.HealthController.IsAlive=false;Tick();check(!h.On,"death");
            local.HealthController.IsAlive=true;Tick();check(h.On,"alive");
            local.ThermalVisionObserver.Component=Wear(local,"T7",true);Tick();
            check(h.On && h.IsPixelated,"hand over to vanilla thermal");
            h.On=false;Tick();check(!h.On && !view.Running,"stock T7 not started by Q4");
            local=null;world=null;app=null;Singleton<GameWorld>.Instance=null;
            view.Dispose();
#if WITH_HARMONY
            pl.patches.UnpatchSelf();
            Console.WriteLine("Real Harmony input hooks passed on simulated hideout commands.");
#endif
        }
    }
}
