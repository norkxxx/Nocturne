using System;
using Comfort.Common;
using EFT;
using EFT.InputSystem;
using EFT.InventoryLogic;
using UnityEngine;

namespace Nocturne
{
    public partial class Plugin
    {
        HideoutPlayerOwner homeOwner;
        HideoutPlayer homePlayer;
        Player sensorOwner;
        int toggleFrame=-1;
        float retrySensor;
        string loggedChannel;
        int previousVisible=-1,previousCandidates=-1;
        float reportAfter;

        partial void DisableQ4(){Guard(()=>StopSensor());}
        void InitQ4()
        {
            Hook(typeof(EftGamePlayerOwner),"TranslateCommand",nameof(RaidCommand));
            Hook(typeof(Player),"ToggleGoggles",nameof(RaidToggle));
            Hook(typeof(HideoutPlayerOwner),"Init",nameof(HomeReady),true);
            Hook(typeof(HideoutPlayerOwner),"TranslateCommand",nameof(HomeCommand));
            Hook(typeof(HideoutPlayer),"ToggleNightVision",nameof(HomeToggle));
        }
        static void HomeReady(HideoutPlayerOwner __instance)
        {
            if(!app || !__instance)return;
            app.homeOwner=__instance;
            app.homePlayer=__instance.HideoutPlayer;
            app.Logger.LogInfo("NOCTURNE / Q4 hideout owner ready");
        }
        // A hideout or range inventory can be a stripped copy. Resolve the actual
        // worn Q4 by template ID, including items loaded from an earlier NV template.
        sealed class Q4Unit
        {
            public Item Item;
            public TogglableComponent Togglable;
            public bool VirtualOn;
            public bool On => Togglable?.On ?? VirtualOn;
            public void Toggle()
            {
                if (Togglable != null) Togglable.ForceToggle(!Togglable.On);
                else VirtualOn = !VirtualOn;
            }
        }
        Q4Unit cachedQ4;
        string lastSource;
        void ReportSource(string value)
        {
            if(lastSource==value)return;
            lastSource=value;
            Logger.LogInfo("NOCTURNE / Q4 source " + value);
        }
        Q4Unit ResolveQ4(Item item, string origin)
        {
            if(item?.StringTemplateId!=Kit.Thermal)return null;
            if(cachedQ4!=null && ReferenceEquals(cachedQ4.Item,item) && cachedQ4.Togglable!=null){
                if (lastSource==null || !lastSource.StartsWith(origin,StringComparison.Ordinal)) ReportSource(origin);
                return cachedQ4;
            }
            TogglableComponent toggle=null;
            string type="local";
            if(item.Components!=null)
                foreach(var c in item.Components){
                    if(c is ThermalVisionComponent tv && tv.Togglable!=null){toggle=tv.Togglable;type="thermal";break;}
                    if(c is NightVisionComponent nv && nv.Togglable!=null){toggle=nv.Togglable;type="NV";break;}
                    if(c is TogglableComponent t){toggle=t;type="switch";}
                }
            if(cachedQ4==null || !ReferenceEquals(cachedQ4.Item,item))cachedQ4=new Q4Unit{Item=item};
            cachedQ4.Togglable=toggle;
            if(lastSource==null || !lastSource.StartsWith(origin,StringComparison.Ordinal))ReportSource(origin+" / "+type);
            return cachedQ4;
        }
        static Item MountedOptic(Item head)
        {
            if(!(head is CompoundItem carrier) || carrier.Slots==null)return null;
            foreach(var slot in carrier.Slots)
            {
                var item=slot?.ContainedItem;
                if(item==null)continue;
                if(item.StringTemplateId==Kit.Thermal)return item;
                if(!string.Equals(slot.ID,"mod_nvg",StringComparison.OrdinalIgnoreCase))continue;
                if(item is CompoundItem adapter && adapter.Slots!=null)
                    foreach(var nested in adapter.Slots)
                        if(nested?.ContainedItem?.StringTemplateId==Kit.Thermal)return nested.ContainedItem;
                return item;
            }
            return null;
        }
        static Q4Unit EquippedQ4(Player p) => CurrentUnit(p,false);
        static Q4Unit CurrentUnit(Player p,bool raid)
        {
            if(raid && p.ThermalVisionObserver?.Component?.Item is Item active && active.StringTemplateId == Kit.Thermal)
                return app.ResolveQ4(active,"raid observer");
            var head=p.Equipment?.GetSlot(EquipmentSlot.Headwear)?.ContainedItem;
            Item item=MountedOptic(head);
            if(item?.StringTemplateId==Kit.Thermal)return app.ResolveQ4(item,"helmet");
            if(raid && head!=null)return null;
            var body=MountedOptic(p.PlayerBody?.Equipment?.GetSlot(EquipmentSlot.Headwear)?.ContainedItem);
            if(body?.StringTemplateId==Kit.Thermal)return app.ResolveQ4(body,"body");
            if(!raid){
                // The range can force its own NV device into a copy. Inspect the
                // local PMC's actual headwear, never a spare helmet in a bag.
                var pmc=app.PanelInventory()?.Equipment?.GetSlot(EquipmentSlot.Headwear)?.ContainedItem;
                if(pmc!=null)return app.ResolveQ4(MountedOptic(pmc),"PMC headwear");
                var profile=p.Profile?.Inventory?.Equipment?.GetSlot(EquipmentSlot.Headwear)?.ContainedItem;
                if(profile!=null)return app.ResolveQ4(MountedOptic(profile),"hideout profile");
            }
            if(item!=null || body!=null)return null;
            var observed=p.ThermalVisionObserver?.Component?.Item ?? p.NightVisionObserver?.Component?.Item;
            return app.ResolveQ4(observed,"observer");
        }
        bool rawPress;
        int rawUp=-1;
        bool PlainCapture()
        {
            if(rawPress && (Input.GetKeyUp(KeyCode.N) || !Input.GetKey(KeyCode.N))){
                rawPress=false;
                rawUp=Time.frameCount;
            }
            return rawPress || rawUp==Time.frameCount;
        }
        static bool PlainN() => Input.GetKeyDown(KeyCode.N) && !Input.GetKey(KeyCode.LeftControl) &&
            !Input.GetKey(KeyCode.LeftAlt) && !Input.GetKey(KeyCode.RightAlt) && !Input.GetKey(KeyCode.RightControl) &&
            !Input.GetKey(KeyCode.LeftShift) && !Input.GetKey(KeyCode.RightShift);
        static bool ToggleHome(HideoutPlayer player)
        {
            if(!app || !app.enabled || Active || !player || player.IsInventoryOpened ||
                !player.gameObject.activeInHierarchy || (app.homeOwner ? !app.homeOwner.FirstPersonMode : player.PointOfView!=EPointOfView.FirstPerson))return false;
            try{
                var device=EquippedQ4(player);
                if(device==null)return false;
                if(app.ModeKey(device) || app.toggleFrame==Time.frameCount || app.PlainCapture())return true;
                app.homePlayer=player;
                app.toggleFrame=Time.frameCount;
                device.Toggle();
                return true;
            }catch(Exception e){
                app.Logger.LogWarning("NOCTURNE / Q4 hideout toggle "+e);
                return false;
            }
        }
        static bool HomeToggle(HideoutPlayer __instance)=>!ToggleHome(__instance);
        static bool HomeCommand(HideoutPlayerOwner __instance,ECommand __0,ref InputNode.ETranslateResult __result)
        {
            if(__0!=ECommand.ToggleGoggles || !__instance || !__instance.FirstPersonMode ||
               !ToggleHome(__instance.HideoutPlayer))return true;
            app.homeOwner=__instance;
            __result=InputNode.ETranslateResult.Block;
            return false;
        }
        Player FindHomePlayer()
        {
            var scene=Singleton<GameWorld>.Instance;
            if(scene && !(scene is HideoutGameWorld) && !(scene.MainPlayer is HideoutPlayer))return null;
            Player wearer=homePlayer;
            if(homeOwner){
                if(!homeOwner.gameObject.activeInHierarchy || !homeOwner.FirstPersonMode)return null;
                wearer=homeOwner.HideoutPlayer;
            }
            if((!wearer || !wearer.gameObject.activeInHierarchy) && scene)wearer=scene.MainPlayer;
            return wearer && wearer.gameObject.activeInHierarchy &&
                (homeOwner || wearer.PointOfView==EPointOfView.FirstPerson)?wearer:null;
        }
        void StopSensor(bool stop=true,bool stopNight=true)
        {
            if(loggedChannel!=null)Logger.LogInfo("NOCTURNE / Q4 off");
            loggedChannel=null;
            previousVisible=previousCandidates=-1;
            reportAfter=0;
            sensorOwner=null;
            fusion.Reset(stop,stopNight);
        }
        // Do not assign Plugin.local or Plugin.world in the hideout. In particular
        // do not enter a raid, change health or dispatch a squad for camera access.
        void TickQ4()
        {
            if(Time.unscaledTime<retrySensor)return;
            try{
                bool raid=Active;
                var wearer=raid?local:FindHomePlayer();
                if(Input.GetKeyDown(KeyCode.N) && !raid && (wearer || Singleton<GameWorld>.Instance is HideoutGameWorld))
                    Logger.LogInfo("NOCTURNE / Q4 N / first person="+(wearer!=null)+" inventory="+
                        (wearer && wearer.IsInventoryOpened)+" input="+ModeInputAllowed());
                if(!wearer || (raid && wearer.HealthController?.IsAlive!=true)){
                    if(!raid && Singleton<GameWorld>.Instance is HideoutGameWorld && lastSource!="waiting for first person")
                        ReportSource("waiting for first person");
                    StopSensor();SelectDevice(null);cachedQ4=null;return;
                }
                var observed=wearer.ThermalVisionObserver?.Component;
                var unit=CurrentUnit(wearer,raid);
                if(unit!=null && !wearer.IsInventoryOpened){
                    bool chord=ModeKey(unit);
                    if(!raid){
                        PlainCapture();
                        if(!chord && PlainN() && toggleFrame!=Time.frameCount && ModeInputAllowed()){
                            rawPress=true;
                            toggleFrame=Time.frameCount;
                            unit.Toggle();
                            Logger.LogInfo("NOCTURNE / Q4 hideout N fallback");
                        }
                    }
                } else SelectDevice(unit);
                if(unit==null && !raid){
                    if(lastSource!="no Q4 on worn helmet")ReportSource("no Q4 on worn helmet");
                    cachedQ4=null;
                }
                if(unit?.On!=true || wearer.IsInventoryOpened){
                    // Hand off a camera that has already switched to a stock T-7.
                    bool other=observed?.Togglable?.On==true && observed.Item?.StringTemplateId!=Kit.Thermal;
                    bool otherNV=(fusion.NightRunning || fusion.Assisted) && unit==null && wearer.NightVisionObserver?.Component?.Togglable?.On==true;
                    StopSensor(!other,!otherNV);return;
                }
                if(sensorOwner && sensorOwner!=wearer)StopSensor();
                sensorOwner=wearer;
                fusion.Infrared=irFusion.Value && thermal.Value;
                fusion.ReversePalette=reverseRamp.Value;
                fusion.ThermalFloor=thermalFloor.Value;
                if(nightRequested && !fusion.ScanNight(wearer,manual.Value,intensity.Value)){
                    nightRequested=false;
                    Logger.LogWarning("NOCTURNE / Q4 NV unavailable, restoring WhiteHot");
                }
                if(!nightRequested)
                    fusion.Scan(raid?world:(wearer.GameWorld ?? Singleton<GameWorld>.Instance),wearer,range.Value,manual.Value,NextBudget(),
                        intensity.Value,sensitivity.Value,unit.Item.Template as ThermalVisionTemplate,thermal.Value);
                var channel=nightRequested?(fusion.NightRunning?"NVG":null):(fusion.Assisted?(fusion.Infrared?"IR fusion":"range assist"):fusion.Running?"WhiteHot":null);
                if(!raid && fusion.Running && Time.unscaledTime>=reportAfter &&
                   (previousVisible!=fusion.VisibleCount || previousCandidates!=fusion.CandidateCount)){
                    previousVisible=fusion.VisibleCount;
                    previousCandidates=fusion.CandidateCount;
                    reportAfter=Time.unscaledTime+2;
                    Logger.LogInfo("NOCTURNE / Q4 range / Fusion="+thermal.Value+
                        " candidates="+previousCandidates+" visible="+previousVisible+" rays="+fusion.UsedRays);
                }
                if(channel==null && loggedChannel!="waiting"){
                    loggedChannel="waiting";
                    Logger.LogInfo("NOCTURNE / Q4 waiting for camera / "+(raid?"raid":"hideout"));
                }
                if(channel!=null && channel!=loggedChannel){
                    loggedChannel=channel;
                    Logger.LogInfo("NOCTURNE / Q4 "+channel+" / "+(raid?"raid":"hideout"));
                }
            }catch(Exception e){
                retrySensor=Time.unscaledTime+2;
                Guard(()=>StopSensor());
                Logger.LogWarning("NOCTURNE / Q4 camera "+e);
            }
        }
    }
}
