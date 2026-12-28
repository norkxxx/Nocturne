using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using System;
using System.Linq;
using EFT;
using EFT.InventoryLogic;
using EFT.HealthSystem;
using UnityEngine;
namespace Nocturne
{
    [BepInPlugin("nork.nocturne.client", "NOCTURNE", "1.0.0")]
    [BepInDependency("com.SPT.core", BepInDependency.DependencyFlags.HardDependency)]
    [BepInDependency(SessionPolicy.Core, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(SessionPolicy.Headless, BepInDependency.DependencyFlags.SoftDependency)]
    public partial class Plugin : BaseUnityPlugin
    {
        static Plugin app;
        readonly Harmony patches = new Harmony("nork.nocturne.client");
        static Player local;
        static GameWorld world;
        ConfigEntry<bool> god, thermal, irFusion, wear, manual, q4PreferAlt, reverseRamp;
        partial void RefreshQ4Caption(Desk d)
        {
            SelectShortcut();
            d.Shortcut=modeModifier==KeyCode.None?d.L("Ctrl+N и Alt+N заняты в EFT|Ctrl+N and Alt+N are assigned in EFT"):
                (modeModifier==KeyCode.LeftAlt?"Left Alt + N":"Left Ctrl + N")+
                d.L("     /     ПНВ ↔ Тепловизор    ·    Очки опущены|     /     Night vision ↔ Thermal    ·    Goggles down");
        }
        bool ModeInputAllowed()
        {
            if(desk!=null || editing!=null || !Application.isFocused ||
               (Cursor.visible && Cursor.lockState==CursorLockMode.None))return false;
            var ui=EFT.UI.PreloaderUI.Instantiated?EFT.UI.PreloaderUI.Instance:null;
            return !ui || !ui.Console || !ui.Console.IsConsoleVisible;
        }
        ConfigEntry<float> range;
        ConfigEntry<int> rayBudget, thermalFloor;
        readonly Fusion fusion = new Fusion();
        bool before;
        float retry, modelRetry, operationRetry;
        ConfigEntry<bool> extendedLod, zoomLod;
        internal static bool ExtendedLod => app && app.extendedLod?.Value==true;
        internal static float DistanceSquared(PlayerBody body,out float zoom)
        {
            zoom=1f;
            if (!Active || !body || body==local.PlayerBody || !SquadBody(body)) return 0;
            var target=body.transform.position;
            float d=(target-local.Position).sqrMagnitude;
            if (d<20*20 || app.zoomLod?.Value!=true) return d;
            zoom=app.ThroughOptic(target);
            return d;
        }
        // Only the local player's live sight influences LOD. Never use an inspection camera.
        float ThroughOptic(Vector3 target)
        {
            try
            {
                Camera cam=activeLens;
                float zoom=cam ? magnification : 1f;
                bool pip=false;
                if (!(zoom>1f))
                {
                    var pwa=local.ProceduralWeaponAnimation;
                    if (pwa==null || !pwa.IsAiming) return 1f;
                    var sight=pwa.CurrentAimingMod;
                    if (sight==null) return 1f;
                    zoom=sight.GetCurrentOpticZoom();
                    var manager=EFT.CameraControl.CameraManager.Instance;
                    if (manager==null) return 1f;
                    var scope=manager.OpticCameraManager;
                    pip=scope!=null && scope.IsAnyOpticCameraRendering && scope.Camera;
                    cam=pip ? scope.Camera : manager.Camera;
                }
                if (!cam || !(zoom>1f) || float.IsInfinity(zoom)) return 1f;
                zoom=Mathf.Min(zoom,40f);
                var axis=cam.transform;
                var delta=target+Vector3.up*.90f-axis.position;
                float depth=Vector3.Dot(delta,axis.forward);
                if (!(depth>0)) return 1f;
                // The PiP camera FOV already contains the optical magnification.
                float halfHeight=depth*Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad)/(pip ? 1f : zoom);
                float halfWidth=halfHeight*cam.aspect;
                if (Mathf.Abs(Vector3.Dot(delta,axis.right))>halfWidth+1.15f ||
                    Mathf.Abs(Vector3.Dot(delta,axis.up))>halfHeight+1.15f) return 1f;
                return zoom;
            }
            catch (Exception) { return 1f; } // Item and scope can disappear during a weapon swap.
        }
        static bool Active => app && app.solo && app.enabled && local && local.IsYourPlayer;
        static bool God => Active && app.god.Value;
        static bool Top => Active && app.suitBonus.Value && Outfit(EBodyModelPart.Body, 82);
        static bool Legs => Active && app.suitBonus.Value && Outfit(EBodyModelPart.Feet, 83);
        static bool Metabolism => Active && (app.rations.Value || Top);
        static bool LightLoad => Active && (app.ignoreLoad.Value || Legs);
        static readonly string shirt = Kit.Id(82), pants = Kit.Id(83);
        static bool Outfit(EBodyModelPart zone, int id) => local.Profile?.Customization != null &&
            local.Profile.Customization.TryGetValue(zone, out var c) && c.ToString() == (id == 82 ? shirt : pants);
        static bool OurHealth(ActiveHealthController h) => Active && ReferenceEquals(h, local.ActiveHealthController);
        bool solo;
        bool checkAccess;
        System.Threading.Tasks.Task<string> pendingAccess;
        float deadline;

        static bool NetworkClient(out bool headless)
        {
            // Soft dependencies order installed plugins. Check assemblies too, including
            // a plugin that was loaded but failed before BepInEx recorded its GUID.
            var ids = Chainloader.PluginInfos.Keys.Concat(
                AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetName().Name)).ToArray();
            headless = Application.isBatchMode || ids.Any(SessionPolicy.IsHeadless);
            return headless || ids.Any(SessionPolicy.IsFika);
        }

        void Awake()
        {
            bool locked = NetworkClient(out bool headless);
            if (headless)
            {
                Logger.LogInfo("NOC / Headless: no client hooks");
                enabled = false;
                return;
            }
            app = this;
            InstallVisuals();
            checkAccess = !locked;
            if (locked) Logger.LogInfo("NOC / Fika: visuals only, solo controls locked");
        }

        void InstallVisuals()
        {
            Hook(typeof(PlayerBody.SlotView), "CreateAndParent", nameof(Dress), true);
            Hook(typeof(EFT.AssetsManager.AssetPoolObject), "OnGetFromPool", nameof(Reuse));
            try
            {
                Gallery.Load(Media("nocturne.geo"));
                Logger.LogInfo(Gallery.Report);
            }
            catch (Exception e) { Gallery.Clear(); Logger.LogWarning("NOC / using built-in gear models: " + e.Message); }
            try
            {
                Gallery.LoadTag(Media("black-clearance.png"));
            }
            catch (Exception e) { Logger.LogWarning("NOC tag image " + e.Message); }
            Hook(typeof(EFT.UI.ItemSpecificationPanel), "Show", nameof(ShowBadge), true);
            Hook(typeof(EFT.UI.WeaponModding.ModdingScreenSlotView), "Show", nameof(InspectPin));
            Hook(typeof(EFT.UI.WeaponModding.WeaponPreview), "PositionGameObject", nameof(InspectReady), true);
            Hook(typeof(EFT.UI.WeaponModding.WeaponPreview), "SetupItemPreview", nameof(SetupPack), true);
            Hook(typeof(EFT.UI.WeaponModding.WeaponPreview), "Hide", nameof(ClosePack));
            Hook(typeof(EFT.UI.WeaponModding.ModdingScreenSlotView), "Show", nameof(ShroudHint), true);
            Hook(typeof(ObjectsFactory), "CreateCleanLootPrefab", nameof(Inspect), true);
            Hook(typeof(ObjectsFactory), "CreateLootPrefab", nameof(Inspect), true);
            Hook(typeof(ItemIconCreator), "GetItemIcon", nameof(Icon));
            Hook(typeof(ClothingIconCreator), "GetIcon", nameof(UniformIcon));
            Hook(typeof(PlayerBody), "OnSlotViewChanged", nameof(Refit), true);
            Hook(typeof(PlayerBody), "UpdatePlayerRenders", nameof(Refit), true);
            Hook(typeof(PlayerBody), "SetSkin", nameof(Refit), true);
            Hook(typeof(PlayerBody), "Dispose", nameof(Undress));
        }

        // Poll on the Unity thread. Until a positive response, no game-state patch,
        // command, shortcut, cheat binding or squad timer has been registered.
        void CheckAccess()
        {
            if (!checkAccess) return;
            try
            {
                if (pendingAccess == null)
                {
                    if (NetworkClient(out _)) { checkAccess = false; return; }
                    pendingAccess = PostNocturne("/nocturne/access", "{}")
                        ?? throw new InvalidOperationException("No policy task");
                    deadline = Time.realtimeSinceStartup + 20f;
                }
                if (!pendingAccess.IsCompleted && Time.realtimeSinceStartup < deadline) return;
                checkAccess = false;
                if (!pendingAccess.IsCompleted) throw new TimeoutException("No policy reply");
                var reply = pendingAccess.GetAwaiter().GetResult();
                pendingAccess = null;
                if (!SessionPolicy.Permit(NetworkClient(out _), reply))
                {
                    Logger.LogWarning("NOC / Server locked or outdated. Visuals only.");
                    return;
                }
            }
            catch (Exception e)
            {
                checkAccess = false;
                Logger.LogWarning("NOC / Access unavailable. Visuals only. " + e.GetBaseException().Message);
                return;
            }
            InstallSolo();
            solo = true;
        }

        void InstallSolo()
        {
            twisted = Config.Bind("Solo", "Twisted Weapmod", false, "Ебанутые модификации. ПКМ по собственному оружию.");
            Hook(typeof(EFT.UI.ItemUiContext), "ShowContextMenu", nameof(Menu), true);
            Hook(typeof(EFT.UI.InventoryScreen), "Close", nameof(Shut));
            Hook(typeof(Player.FirearmController), "InitiateShot", nameof(Round));
            Hook(typeof(Player.FirearmController), "InitiateShot", nameof(Salvo), true);
            BenchHooks();
            NativeHooks();
            PickerHooks();
            InitFit();
            extendedLod = Config.Bind("LOD", "Extended range", false, "Выкл. 25 / 60 / 150 м. Вкл. 30 / 78 / 180 м. / Extend distance thresholds.");
            zoomLod = Config.Bind("LOD", "Scope zoom", true, "Учитывать кратность прицела для бойцов в его поле зрения. / Use magnification inside the scope view.");
            god = Config.Bind("Solo", "God mode", false, "Неуязвимость персонажа. Вес, питание и выносливость включаются отдельно.");
            wear = Config.Bind("Solo", "Slow gear wear", false, "Применять установленную долю износа экипировки N.O.C.");
            q4PreferAlt = Config.Bind("Q4", "Prefer Alt", false, "Смена режима Q4. Выкл. — левый Ctrl+N, вкл. — левый Alt+N. Занятое сочетание EFT пропускается. / Prefer Left Alt+N over Left Ctrl+N. Skip occupied EFT bindings.");
            thermal = Config.Bind("Q4", "Fusion", true, "Подсветка тепла и дальномер при опущенном Q4");
            irFusion = Config.Bind("Q4", "IR fusion", true, "ИК-канал ПНВ с лазерами и подсветкой EFT независимо от рамок Fusion. Выкл. — штатный WhiteHot без ближнего ИК. / Keep EFT near-IR lasers and illumination with or without Fusion markers. Off selects native thermal only.");
            range = Config.Bind("Q4", "Distance", 1200f, new ConfigDescription("Предел в метрах", new AcceptableValueRange<float>(25, 2500)));
            thermalFloor=Config.Bind("Q4","Thermal floor",38,new ConfigDescription("Яркость холодного фона Q4 (из 255) / Cold background level out of 255",new AcceptableValueRange<int>(12,84)));
            reverseRamp = Config.Bind("Q4", "Reverse thermal ramp", true, "Инверсия исходной палитры EFT для тёмного фона / Reverse the native thermal LUT");
            manual = Config.Bind("Q4", "Adaptive gain", true, "Автоподстройка яркости");
            rayBudget = Config.Bind("Q4", "Ray budget", 960, new ConfigDescription("Максимум лучей Q4 на кадр. При большом числе целей уменьшается детализация силуэта.", new AcceptableValueRange<int>(128, 4096)));
            squadGuard=Config.Bind("NOC","Salvo guard",true,"Защита бойцов от залпа в исправные секции N-01 и N-02. Только отряд NOC. / Squad armor protection.");
            armorLog=Config.Bind("NOC","Armor log",true,"Показатели брони и урона первых попаданий по группе NOC. / Log native armor and health damage.");
            Configure();
            InitDesk();
            recordPerformance=Config.Bind("Performance","Raid reports",true,"Локальная статистика рейдов. Изменения со следующего входа. / Local raid reports from next raid.");
            Hook(typeof(BotSpawner), "GetGroupAndSetEnemies", nameof(SelectTeam));
            Hook(typeof(BotSpawner), "GetGroupAndSetEnemies", nameof(TrackTeam), true);
            Hook(typeof(EFT.Interactive.ExfiltrationPoint), "OnPlayerEnter", nameof(GateEnter));
            Hook(typeof(EFT.Interactive.ExfiltrationPoint), "OnPlayerExit", nameof(GateLeave));
            Hook(typeof(EFT.Interactive.ExfiltrationPoint), "GetTips", nameof(ClosedHint), true);
            Hook(typeof(EFT.Interactive.ExfiltrationPoint), "HasMetRequirements", nameof(GateEligible));
            Hook(typeof(EFT.Interactive.ExfiltrationPoint), "Proceed", nameof(GateProceed));
            Hook(typeof(EFT.Interactive.ExfiltrationPoint), "TransferExitItem", nameof(GatePay));
            Hook(typeof(CommonAssets.Scripts.Game.EndByExitTrigerScenario), "StartExtraction", nameof(GateStart));
            Hook(typeof(EFT.UI.ExtractionTimersPanel), "ShowTimer", nameof(ExitList), true);
            Hook(typeof(EFT.UI.BattleTimer.ExitTimerPanel), "UpdateVisitedStatus", nameof(ExitStatus), true);
            Hook(typeof(EFT.UI.BattleTimer.ExitTimerPanel), "OnLocaleUpdatedHandler", nameof(ExitStatus), true);
            InitFitIcons();
            InitModelNames();
            InitWardrobe();
            InitQ4();
            Hook(typeof(Player), "ApplyDamageInfo", nameof(Cloth));
            Hook(typeof(Player), "OnDead", nameof(DeathCredit), true);
            Hook(typeof(BotsController), "Init", nameof(Remember), true);
            Hook(typeof(Player), "OnBeenKilledByAggressor", nameof(Killed), true);
            Hook(typeof(GameWorld), "OnGameStarted", nameof(Started), true);
            Hook(typeof(GameWorld), "Dispose", nameof(DisposeWorld));
            Hook(typeof(Player), "ApplyDamageInfo", nameof(Body));
            Hook(typeof(Player), "ApplyExplosionDamageToArmor", nameof(Body));
            Hook(typeof(Player), "KillMe", nameof(Body));
            Hook(typeof(ActiveHealthController), "ApplyDamage", nameof(Damage));
            Hook(typeof(ActiveHealthController), "ApplyDamage", nameof(GuardHit));
            Hook(typeof(Player), "ProceedDamageThroughArmor", nameof(NativeHit), true);
            Hook(typeof(ActiveHealthController), "Kill", nameof(Kill));
            Hook(typeof(ActiveHealthController), "DestroyBodyPart", nameof(Kill));
            Hook(typeof(ActiveHealthController), "ChangeHealth", nameof(Change));
            Hook(typeof(ActiveHealthController), "ChangeHydration", nameof(Consume));
            Hook(typeof(ActiveHealthController), "ChangeEnergy", nameof(Consume));
            Hook(typeof(PhysicalBase), "UpdateInternalParameters", nameof(Weight));
            Hook(typeof(ArmorComponent), "GetBothColliders", nameof(AdaptBody), true);
            Hook(typeof(ArmorComponent), "GetBothArmorPlates", nameof(AdaptPlates), true);
            Hook(typeof(ArmorComponent), "ApplyDurabilityDamage", nameof(Wear));
            Logger.LogInfo("NOCTURNE 1.0.0 · forge-prism · " + panelKey.Value + " / F12");
        }
        void Hook(Type t, string name, string method, bool post = false)
        {
            try
            {
                var hook = new HarmonyMethod(typeof(Plugin), method);
                patches.Patch(AccessTools.Method(t, name) ?? throw new MissingMethodException(name), prefix: post ? null : hook, postfix: post ? hook : null);
            }
            catch (Exception e) { brokenHooks.Add(t.FullName+"."+name+" / "+method); Logger.LogError(name + ": " + e); }
        }
        static bool Body(Player __instance) => !ReferenceEquals(__instance, local) || !God;
        static bool Damage(ActiveHealthController __instance, ref float __result)
        {
            if (!OurHealth(__instance) || !God)
                return true;
            __result = 0;
            return false;
        }
        static bool Kill(ActiveHealthController __instance) => !OurHealth(__instance) || !God;
        static bool Change(ActiveHealthController __instance, float __1) => __1 >= 0 || !OurHealth(__instance) || !God;
        static bool Consume(ActiveHealthController __instance, float __0) => __0 >= 0 || !OurHealth(__instance) || !Metabolism;
        static void Weight(PhysicalBase __instance, ref float __0)
        {
            if (Active && ReferenceEquals(__instance, local.Physical) && LightLoad)
                __0 = 0;
        }
        static void Wear(ArmorComponent __instance, ref float __0)
        {
            if (Active && app.wear.Value && __0 > 0 && __instance?.Item?.StringTemplateId?.StartsWith(Kit.Prefix, StringComparison.Ordinal) == true)
                __0 *= app.wearRate.Value * .01f;
        }
        static void Fill(Stamina value)
        {
            if (value?.TotalCapacity != null)
                value.Current = value.TotalCapacity.Value;
        }
        bool protect, shirtOn;
        void Sustain()
        {
            var phys = local.Physical;
            var h = local.ActiveHealthController;
            if (phys == null || h == null)
                return;
            bool upper = Metabolism, lower = LightLoad;
            if (lower != before)
            {
                before = lower;
                phys.MarkWeightAsDirty();
            }
            if (God && !protect)
                h.RestoreFullHealth();
            if (upper && (!shirtOn || God && !protect))
            {
                h.ChangeEnergy(Math.Max(0, h.Energy.Maximum - h.Energy.Current));
                h.ChangeHydration(Math.Max(0, h.Hydration.Maximum - h.Hydration.Current));
            }
            shirtOn = upper;
            protect = God;
            if (endurance.Value || Top)
            {
                Fill(phys.HandsStamina);
                Fill(phys.Oxygen);
            }
            if (endurance.Value || Legs)
                Fill(phys.Stamina);
            if (lower)
            {
                phys.Overweight = phys.WalkOverweight = phys.SprintOverweight = 0;
            }
        }
        void LateUpdate()
        {
            if (!solo) { CheckAccess(); ExpireAtlas(); return; }
            BindDispatch();
            // Keep the raid timer independent of the wardrobe and workbench update paths.
            if (Time.unscaledTime >= operationRetry)
            {
                try
                {
                    CheckRaidStart();
                    TickOperation();
                }
                catch (Exception e)
                {
                    operationRetry = Time.unscaledTime + 2;
                    if (mission != null && !mission.spawned)
                    {
                        mission.wait = "Tick / " + e.Message;
                        Trace(mission, mission.wait);
                    }
                    Logger.LogError(e);
                }
            }
            RunDesk();
            TickKit();
            TrackFrame();
            SyncClothes();
            CheckHandoff();
            TickPicker();
            TickFit();
            try{TickModels();}catch(Exception e){CloseModelPanel();Logger.LogWarning("Twisted / naming panel "+e.Message);}
            ExpireAtlas();
            if (editing != null && Input.GetKeyDown(KeyCode.Escape))
                Close();
            if (Active && Time.unscaledTime >= modelRetry)
                try
                {
                    Model();
                }
                catch (Exception e) { ClearModel(); Logger.LogWarning(e); modelRetry = Time.unscaledTime + 3; }
            TickQ4();
            if (!Active || local.HealthController?.IsAlive != true)
            {
                protect = shirtOn = false;
                return;
            }
            try
            {
                Sustain();
            }
            catch (Exception e) { if (Time.unscaledTime >= retry) { Logger.LogError(e); retry = Time.unscaledTime + 3; } }
        }
        void OnGUI()
        {
            if (!solo) return;
            if (desk != null) { RenderDesk(); return; }
            if (editing != null)
            {
                try
                {
                    DrawWorkshop();
                }
                catch (ExitGUIException) { throw; }
                catch (Exception e) { GUI.matrix = Matrix4x4.identity; GUI.color = Color.white; GUI.depth = 0; Close(); Logger.LogError(e); }
            }
            if (Active && Event.current.type == EventType.Repaint) DrawLens();
            if (Event.current.type == EventType.Repaint && fusion.Running)fusion.Draw();
        }
        void OnDestroy()
        {
            if (app != this)
                return;
            if (solo) CloseSolo();
            ClearIcons();
            Gallery.Clear();
            app = null;
            world = null;
            local = null;
            patches.UnpatchSelf();
            fusion.Dispose();
        }
        void CloseSolo()
        {
            UnbindDispatch();
            Guard(CloseModelPanel);
            Guard(ShutdownFit);
            Guard(HideDesk);
            Guard(EndOperationRecord);
            Guard(EndRun);
            if (audition) Destroy(audition);
            Guard(ClearModel);
            Guard(Close);
            if (veil)
                Destroy(veil);
            LeaveOperation();
            cached = null;
            if (broadcast)
                Destroy(broadcast);
            foreach (var clip in sweepVoice)
                if (clip)
                    Destroy(clip);
            if (horn)
                Destroy(horn.gameObject);
            if (pa)
                Destroy(pa.gameObject);
            ResetBuild();
            FreeBench();
        }
    }
}
