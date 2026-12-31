using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using Comfort.Common;
using EFT;
using EFT.InputSystem;
using EFT.InventoryLogic;
using EFT.Trading;
using EFT.UI;
using UnityEngine;
using Cursor=UnityEngine.Cursor;

namespace Nocturne
{
    public partial class Plugin
    {
        ConfigEntry<bool> suitBonus, fabric, ignoreLoad, rations, endurance, autoBudget;
        ConfigEntry<float> wearRate, patrolSeconds, intensity, sensitivity;
        ConfigEntry<int> sweepLength, aimFps, skill;
        ConfigEntry<KeyCode> panelKey;
        ConfigEntryBase[] wires;
        Desk desk;
        AudioSource audition;
        readonly List<Weapon> choices = new List<Weapon>();
        CursorLockMode oldLock;
        bool oldVisible;
        int lastPage, frames;
        float startSample, rate, nextRead;
        string inspectedProfile;
        KeyCode OpenKey => panelKey.Value==KeyCode.None||panelKey.Value==KeyCode.Escape?KeyCode.Insert:panelKey.Value;
        void InitDesk()
        {
            ConfigEntry<T> Number<T>(string group, string key, T initial, T min, T max, string hint) where T:IComparable
                =>Config.Bind(group,key,initial,new ConfigDescription(hint,new AcceptableValueRange<T>(min,max)));
            panelKey=Config.Bind("NOCTURNE","Panel key",KeyCode.Insert,"Меню NOCTURNE / Control panel");
            // A new section ignores legacy on-by-default entries without resetting other preferences.
            ignoreLoad=Config.Bind("Solo","Ignore load",false,"Отключить перегруз / Ignore encumbrance");
            rations=Config.Bind("Solo","Food and water",false,"Вода и энергия / Energy and hydration");
            endurance=Config.Bind("Solo","Endurance",false,"Выносливость / Endurance");
            suitBonus=Config.Bind("Solo","Uniform bonuses",false,"Бонусы куртки и брюк / Uniform bonuses");
            fabric=Config.Bind("Solo","Fabric armor",false,"БР2+ формы / Class 2+ fabric");
            wearRate=Number("Solo","Wear percent",1f,0f,100f,"Износ N.O.C. в процентах / Wear %");
            intensity=Number("Q4","Brightness",1f,.25f,2f,"Яркость / Brightness");
            sensitivity=Number("Q4","Sensitivity",1f,.25f,2f,"Чувствительность / Thermal sensitivity");
            skill=Number("NOC","Difficulty",3,0,3,"0 easy, 1 normal, 2 hard, 3 impossible");
            sweepLength=Number("NOC","Sweep duration",3,1,12,"Длина следующего цикла / Next sweep duration");
            autoBudget=Config.Bind("Performance","Adaptive rays",false,"Лимит Q4 по FPS / Budget Q4 by frame rate");
            aimFps=Number("Performance","Target FPS",60,30,165,"Целевой FPS для Q4 / Q4 target FPS");
            patrolSeconds=Number("Performance","Patrol interval",1.25f,.5f,3f,"Проверка целей N.O.C., с / Hostility check interval, s");
            // Enum order is also checked by MenuTests. Each entry is the live F12 binding.
            wires=new ConfigEntryBase[]{
                god,ignoreLoad,rations,endurance,suitBonus,fabric,wear,wearRate,twisted,effects,
                thermal,range,manual,intensity,sensitivity,squad,chance,skill,regroup,lockExits,
                times[Desk.Maps[0]],times[Desk.Maps[1]],times[Desk.Maps[2]],times[Desk.Maps[3]],
                times[Desk.Maps[4]],times[Desk.Maps[5]],times[Desk.Maps[6]],times[Desk.Maps[7]],
                revenge,sweepLength,early,late,announcement,loudness,spatial,lead,rayBudget,autoBudget,aimFps,patrolSeconds};
            ResetMetrics();
            Hook(typeof(InputNode),"TranslateInput",nameof(PanelCommands));
            Hook(typeof(PlayerOwner),"ShouldLockCursor",nameof(PanelPointer));
        }
        // Preserve release commands, including trigger-up, when opening while a key is held.
        static void PanelCommands(List<ECommand> __0, ref float[] __1)
        {
            if(!app || app.desk==null)return;
            if(__1!=null)Array.Clear(__1,0,__1.Length);
            if(__0==null)return;
            for(int i=__0.Count-1;i>=0;i--){
                var c=__0[i];
                if(c!=ECommand.ReleaseTactical && c!=ECommand.StopTalk && !c.ToString().StartsWith("End",StringComparison.Ordinal))
                    __0.RemoveAt(i);
            }
        }
        static bool PanelPointer(ref ECursorResult __result)
        {
            if(!app || app.desk==null)return true;
            __result=ECursorResult.ShowCursor;
            return false;
        }
        BotDifficulty SelectedDifficulty()=>skill.Value==0?BotDifficulty.easy:skill.Value==1?BotDifficulty.normal:
            skill.Value==2?BotDifficulty.hard:BotDifficulty.impossible;
        int NextBudget()=>Desk.Budget(rayBudget.Value,autoBudget.Value,rate,aimFps.Value);
        void ResetMetrics(){frames=0;rate=0;startSample=Time.unscaledTime;}
        void ReadSettings()
        {
            for(int i=0;i<wires.Length;i++)
                desk.Saved[i]=desk.V[i]=Desk.Specs[i].Clip(Convert.ToSingle(wires[i].BoxedValue));
            if(desk.Get(Dial.Early)>desk.Get(Dial.Late)){
                desk.V[(int)Dial.Early]=desk.Saved[(int)Dial.Late];
                desk.V[(int)Dial.Late]=desk.Saved[(int)Dial.Early];
            }
        }
        void ApplyDesk()
        {
            var prior=Config.SaveOnConfigSet;
            var undo=new Dictionary<ConfigEntryBase,object>();
            try {
                Config.SaveOnConfigSet=false;
                for(int i=0;i<wires.Length;i++){
                    var w=wires[i]; float n=desk.V[i];
                    if(n==desk.Saved[i])continue;
                    object before=w.BoxedValue;
                    undo.Add(w,before);
                    w.BoxedValue=before is bool?(object)(n>.5f):before is int?(object)(int)n:n;
                }
                Config.Save();
            } catch {
                foreach(var pair in undo)pair.Key.BoxedValue=pair.Value;
                throw;
            } finally {Config.SaveOnConfigSet=prior;}
            ReadSettings();
            if(pa)pa.volume=loudness.Value;
            if(horn)horn.volume=loudness.Value*.22f;
            desk.Feedback=desk.L("Настройки сохранены|Settings saved");
            nextRead=0;
        }
        void RunDesk()
        {
            try {
                float now=Time.unscaledTime;
                frames++;
                if(now-startSample>=.5f){rate=frames/(now-startSample);startSample=now;frames=0;}
                if(editing!=null)return;
                bool pressed=Input.GetKeyDown(OpenKey);
                if(desk==null){
                    if(!pressed)return;
                    oldLock=Cursor.lockState;oldVisible=Cursor.visible;
                    desk=new Desk(Russian){Key=OpenKey.ToString(),Page=lastPage,Raid=Active};
                    ReadSettings();
                    EnsureVeil();veil.SetActive(true);
                    if(Active && local.HandsController is Player.FirearmController gun)gun.SetTriggerPressed(false);
                    SwitchPage();
                } else if(pressed||Input.GetKeyDown(KeyCode.Escape)){
                    if(desk.Confirm){desk.Confirm=false;desk.Feedback="";InvalidatePanel();return;}
                    HideDesk();return;
                }
                Cursor.lockState=CursorLockMode.None;
                Cursor.visible=true;
                if(audition&&audition.isPlaying){
                    if(pa&&pa.isPlaying)audition.Stop();
                    else audition.volume=desk.Get(Dial.Volume);
                }
                if(now>=nextRead){
                    nextRead=now+.65f;
                    ReadTab();
                    InvalidatePanel();
                }
            }catch(Exception e){ HideDesk(); Logger.LogError(e); }
        }
        void HideDesk()
        {
            if(desk==null)return;
            lastPage=desk.Page;
            desk=null;choices.Clear();inspectedProfile=null;
            if(veil)veil.SetActive(false);
            StopAudition();
            Cursor.lockState=oldLock;Cursor.visible=oldVisible;
            ClearPanel();
        }
        partial void DisablePicker();
        partial void DisableFit();
        partial void DisableQ4();
        partial void RefreshQ4Caption(Desk d);
        void OnDisable(){DisableQ4();DisableFit();DisablePicker();HideDesk();}
        Profile PanelProfile()=>local?local.Profile:(Singleton<TarkovApplication>.Instance?.GetClientBackEndSession() as IProfileSession)?.Profile;
        Inventory PanelInventory()=>local?local.Inventory:PanelProfile()?.Inventory;
        void SwitchPage()
        {
            StopAudition();
            choices.Clear();
            if(desk.Page==2)Weapons();
            nextRead=0; ReadTab();
        }
        void ReadTab()
        {
            var d=desk;
            d.Ru=Russian;d.Raid=Active;
            KitStatus(d);
            switch(d.Page){
                case 0:
                    d.Status=!Active?"":Top&&Legs?d.L("Куртка и брюки активны|Jacket and trousers active"):
                        Top?d.L("Куртка активна|Jacket active"):Legs?d.L("Брюки активны|Trousers active"):"";
                    break;
                case 1:
                    if(d.PlatesOpen)ReadKit();
                    break;
                case 2:
                    d.Allowed=local?local.IsInventoryOpened:PanelInventory()!=null;
                    d.Buttons=lightKey.Value+"  /  "+opticKey.Value;
                    PickWeapon(0);break;
                case 3: RefreshQ4Caption(d);break;
                case 5: ReadSweep();break;
                case 6:d.AudioOn=audition&&audition.isPlaying;break;
                case 7:
                    d.CurrentFPS=(int)Math.Round(rate);d.Memory=(int)(GC.GetTotalMemory(false)/1048576);
                    d.Cap=NextBudget();d.Used=fusion.UsedRays;break;
            }
        }
        void ReadKit()
        {
            var eq=PanelInventory()?.Equipment;
            Item head=eq?.GetSlot(EquipmentSlot.Headwear)?.ContainedItem;
            Item armor=eq?.GetSlot(EquipmentSlot.ArmorVest)?.ContainedItem;
            for(int i=0;i<35;i++){
                Item carrier=i<5?head:armor;
                int zone=i<5?i:(i-5)/2;
                desk.Condition[i]=carrier?.StringTemplateId!=(i<5?Condition.Helmet:Condition.Chest)?-3:
                    Condition.Read(Condition.Zone(carrier,zone,i>=5&&(i-5)%2==1)?.ContainedItem);
            }
        }
        void ReadSweep()
        {
            string path=ProgressPath(PanelProfile());
            if(inspectedProfile!=path){desk.Confirm=false;inspectedProfile=path;}
            desk.CanReset=false;desk.Remaining=0;
            desk.Status=desk.L("Нет активного профиля|No active profile");
            if(path==null)return;
            try {
                var state=mission!=null&&mission.file==path?mission.state:SweepFile.Read(path);
                desk.Remaining=state.Remaining;desk.CanReset=state.Remaining>0;
                desk.Status=state.Report(desk.Ru,revenge.Value&&squad.Value).Split('\n')[0];
            } catch { desk.Status=desk.L("Ошибка чтения прогресса|Cannot read sweep state"); }
        }
        void ResetSweep()
        {
            string path=ProgressPath(PanelProfile());
            if(!desk.CanReset||path==null||path!=inspectedProfile){ReadSweep();return;}
            SweepFile.Write(path,0,3);
            if(mission!=null&&mission.file==path)mission.state.ClearFuture();
            ReadSweep();desk.Feedback=desk.L("Будущие зачистки сброшены|Upcoming sweeps cleared");
        }
        void Weapons()
        {
            choices.Clear();desk.WeaponIndex=0;
            var inv=PanelInventory();
            void Collect(Item root){
                if(root!=null)choices.AddRange(ItemExtensions.GetAllItems(root).OfType<Weapon>().Where(w=>Rack.Key(w.Id)));
            }
            Collect(inv?.Equipment);
            if(!local)Collect(inv?.Stash);
            PickWeapon(0);
        }
        void PickWeapon(int by)
        {
            int n=desk.WeaponCount=choices.Count;
            desk.WeaponIndex=n==0?0:(desk.WeaponIndex+by+n)%n;
            desk.WeaponName=n==0?desk.L("Нет оружия|No weapons"):choices[desk.WeaponIndex].Template.ShortNameLocalizationKey.Localized();
        }
        void EditFromPanel(bool experiment=false)
        {
            if(!desk.Allowed||!twisted.Value||desk.Changes>0||choices.Count==0)return;
            var id=choices[desk.WeaponIndex].Id;
            Weapons();
            var weapon=choices.FirstOrDefault(w=>w.Id==id);
            if(weapon==null||local&&!local.IsInventoryOpened)return;
            ru=desk.Ru;
            HideDesk();
            try{if(experiment)OpenExperiment(weapon);else Open(weapon);}catch{Close();throw;}
        }
        void StopAudition()
        {
            if(!audition)return;
            audition.Stop();
            var clip=audition.clip;
            audition.clip=null;
            if(clip)Destroy(clip);
        }
        void Listen(int mode)
        {
            StopAudition();
            if(mode!=0){
                if(pa&&pa.isPlaying){desk.Feedback=desk.L("Идёт объявление в рейде|Raid announcement in progress");return;}
                var clip=mode==1?broadcast:sweepVoice[0];
                if(clip==null){desk.Feedback=desk.L("Запись недоступна|Clip unavailable");return;}
                if(!audition){audition=gameObject.AddComponent<AudioSource>();audition.playOnAwake=false;audition.spatialBlend=0;}
                audition.clip=clip.CreateClip();audition.volume=desk.Get(Dial.Volume);audition.Play();
            }
            desk.AudioOn=mode!=0;
        }
    }
}
