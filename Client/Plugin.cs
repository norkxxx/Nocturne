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
    public partial class Plugin : BaseUnityPlugin
    {
        static Plugin app;
        readonly Harmony patches = new Harmony("nork.nocturne.client");
        static Player local;
        static GameWorld world;
        ConfigEntry<bool> god, thermal, wear, manual;
        ConfigEntry<float> range;
        ConfigEntry<int> rayBudget;
        readonly Fusion fusion = new Fusion();
        bool before;
        float retry, modelRetry, operationRetry;
        static bool Active => app && app.enabled && local && local.IsYourPlayer;
        static bool God => Active && app.god.Value;
        static bool Top => Active && app.suitBonus.Value && Outfit(EBodyModelPart.Body, 82);
        static bool Legs => Active && app.suitBonus.Value && Outfit(EBodyModelPart.Feet, 83);
        static bool Metabolism => Active && (app.rations.Value || Top);
        static bool LightLoad => Active && (app.ignoreLoad.Value || Legs);
        static readonly string shirt = Kit.Id(82), pants = Kit.Id(83);
        static bool Outfit(EBodyModelPart zone, int id) => local.Profile?.Customization != null &&
            local.Profile.Customization.TryGetValue(zone, out var c) && c.ToString() == (id == 82 ? shirt : pants);
        static bool OurHealth(ActiveHealthController h) => Active && ReferenceEquals(h, local.ActiveHealthController);
        void Awake()
        {
            if (Chainloader.PluginInfos.Keys.Any(x => x.IndexOf("fika", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                Logger.LogWarning("NOCTURNE requires a standalone SPT raid.");
                enabled = false;
                return;
            }
            app = this;
            twisted = Config.Bind("NOCTURNE", "Twisted Weapmod", false, "Ебанутые модификации. ПКМ по собственному оружию.");
            Hook(typeof(EFT.UI.ItemUiContext), "ShowContextMenu", nameof(Menu), true);
            Hook(typeof(EFT.UI.InventoryScreen), "Close", nameof(Shut));
            Hook(typeof(Player.FirearmController), "InitiateShot", nameof(Round));
            Hook(typeof(Player.FirearmController), "InitiateShot", nameof(Salvo), true);
            BenchHooks();
            NativeHooks();
            god = Config.Bind("NOCTURNE", "God mode", true, "Неуязвимость персонажа. Вес, питание и выносливость включаются отдельно.");
            wear = Config.Bind("NOCTURNE", "Slow gear wear", true, "Применять установленную долю износа экипировки N.O.C.");
            thermal = Config.Bind("Q4", "Fusion", true, "Подсветка тепла и дальномер при опущенном Q4");
            range = Config.Bind("Q4", "Distance", 1200f, new ConfigDescription("Предел в метрах", new AcceptableValueRange<float>(25, 2500)));
            manual = Config.Bind("Q4", "Adaptive gain", true, "Автоподстройка яркости");
            rayBudget = Config.Bind("Q4", "Ray budget", 960, new ConfigDescription("Максимум лучей Q4 на кадр. При большом числе целей уменьшается детализация силуэта.", new AcceptableValueRange<int>(128, 4096)));
            Hook(typeof(PlayerBody.SlotView), "CreateAndParent", nameof(Dress), true);
            Hook(typeof(EFT.AssetsManager.AssetPoolObject), "OnGetFromPool", nameof(Reuse));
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
            try
            {
                Gallery.Load(Media("nocturne.geo"));
            }
            catch (Exception e) { Gallery.Clear(); Logger.LogWarning("NOC / using built-in gear models: " + e.Message); }
            try
            {
                Gallery.LoadTag(Media("black-clearance.png"));
            }
            catch (Exception e) { Logger.LogWarning("NOC tag image " + e.Message); }
            Hook(typeof(EFT.UI.ItemSpecificationPanel), "Show", nameof(ShowBadge), true);
            Hook(typeof(ObjectsFactory), "CreateCleanLootPrefab", nameof(Inspect), true);
            Hook(typeof(ObjectsFactory), "CreateLootPrefab", nameof(Inspect), true);
            Hook(typeof(ItemIconCreator), "GetItemIcon", nameof(Icon));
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
            Hook(typeof(ActiveHealthController), "Kill", nameof(Kill));
            Hook(typeof(ActiveHealthController), "DestroyBodyPart", nameof(Kill));
            Hook(typeof(ActiveHealthController), "ChangeHealth", nameof(Change));
            Hook(typeof(ActiveHealthController), "ChangeHydration", nameof(Consume));
            Hook(typeof(ActiveHealthController), "ChangeEnergy", nameof(Consume));
            Hook(typeof(PhysicalBase), "UpdateInternalParameters", nameof(Weight));
            Hook(typeof(ArmorComponent), "GetBothColliders", nameof(AdaptBody), true);
            Hook(typeof(ArmorComponent), "GetBothArmorPlates", nameof(AdaptPlates), true);
            Hook(typeof(PlayerBody), "UpdatePlayerRenders", nameof(Refit), true);
            Hook(typeof(PlayerBody), "SetSkin", nameof(Refit), true);
            Hook(typeof(PlayerBody), "Dispose", nameof(Undress));
            Hook(typeof(ArmorComponent), "ApplyDurabilityDamage", nameof(Wear));
            Logger.LogInfo("NOCTURNE 1.0.0 · " + panelKey.Value + " / F12");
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
            RunDesk();
            TrackFrame();
            SyncClothes();
            CheckHandoff();
            ExpireAtlas();
            try
            {
                if (Time.unscaledTime >= operationRetry)
                    TickOperation();
            }
            catch (Exception e)
            {
                operationRetry = Time.unscaledTime + 2;
                Logger.LogError(e);
            }
            if (editing != null && Input.GetKeyDown(KeyCode.Escape))
                Close();
            if (Active && Time.unscaledTime >= modelRetry)
                try
                {
                    Model();
                }
                catch (Exception e) { ClearModel(); Logger.LogWarning(e); modelRetry = Time.unscaledTime + 3; }
            if (!Active || local.HealthController?.IsAlive != true)
            {
                protect = shirtOn = false;
                fusion.Reset();
                return;
            }
            try
            {
                Sustain();
            }
            catch (Exception e) { if (Time.unscaledTime >= retry) { Logger.LogError(e); retry = Time.unscaledTime + 3; } }
            if (Time.unscaledTime < retry)
                { fusion.Reset(); return; }
            try
            {
                var vision = local.NightVisionObserver?.Component;
                if (!thermal.Value || vision?.Togglable?.On != true || vision.Item?.StringTemplateId != Kit.Thermal || local.IsInventoryOpened)
                {
                    fusion.Reset();
                    return;
                }
                fusion.Scan(world, local, range.Value, manual.Value, NextBudget(), intensity.Value, sensitivity.Value);
            }
            catch (Exception e) { retry = Time.unscaledTime + 3; fusion.Reset(); Logger.LogError(e); }
        }
        void OnGUI()
        {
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
            if (Active && Event.current.type == EventType.Repaint)
                fusion.Draw();
        }
        void OnDestroy()
        {
            if (app != this)
                return;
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
                Destroy(pa);
            ResetBuild();
            FreeBench();
            ClearIcons();
            Gallery.Clear();
            app = null;
            world = null;
            local = null;
            patches.UnpatchSelf();
            fusion.Dispose();
        }
    }
}
