using System;
using EFT;
using UnityEngine;

namespace Nocturne
{
    public partial class Plugin
    {
        void Guard(Action action)
        {
            try { action(); }
            catch (Exception e) { Logger.LogError(e); }
        }
        GameWorld pendingRaid;
        float pendingAt;
        static bool ReadyForRaid(GameWorld game, Player p) =>
            p && p.IsYourPlayer && p.HealthController != null && p.Profile != null &&
            (!string.IsNullOrWhiteSpace(game.LocationId) || !string.IsNullOrWhiteSpace(p.Location));
        void CheckRaidStart()
        {
            if (ReferenceEquals(pendingRaid, null)) return;
            if (!pendingRaid || Time.time - pendingAt > 90)
            {
                pendingRaid = null;
                Logger.LogWarning("NOC / raid player not ready, start expired");
                return;
            }
            if (ReadyForRaid(pendingRaid, pendingRaid.MainPlayer)) Started(pendingRaid);
        }
        static void Started(GameWorld __instance)
        {
            if (!app || !__instance || ReferenceEquals(__instance, world)) return;
            Player p = __instance.MainPlayer;
            if (p is HideoutPlayer || __instance is HideoutGameWorld) { app.pendingRaid = null; return; }
            // OnGameStarted may fire while the local profile or location is still being bound.
            if (!ReferenceEquals(app.pendingRaid, __instance))
            {
                app.pendingRaid = __instance;
                app.pendingAt = Time.time;
            }
            if (!ReadyForRaid(__instance, p)) return;
            app.pendingRaid = null;
            if (!ReferenceEquals(world, null)) DisposeWorld(world);
            app.enteredAt = app.pendingAt;
            app.skipReason = null;
            world = __instance;
            local = p;
            app.retry = app.modelRetry = app.operationRetry = app.nextExitNotice = 0;
            app.before = false;
            app.Guard(app.HideDesk);
            app.Guard(app.ResetMetrics);
            app.Guard(() => Refit(p.PlayerBody));
            try { app.BeginRun(); }
            catch (Exception e) { app.recording = false; app.Logger.LogWarning(e.Message); }
            try { app.EnterOperation(); }
            catch (Exception e) { app.SkipDispatch("Init / " + e.Message); app.Logger.LogError(e); }
            app.Logger.LogInfo("Offline raid entered");
        }
        static void DisposeWorld(GameWorld __instance)
        {
            if (app && ReferenceEquals(__instance, app.pendingRaid)) app.pendingRaid = null;
            if (ReferenceEquals(world, null) || !ReferenceEquals(__instance, world)) return;
            if (app)
            {
                app.Guard(app.HideDesk);
                app.Guard(app.EndOperationRecord);
                app.Guard(app.EndRun); // Sample the final interval before clearing the team.
                app.Guard(() => app.LeaveOperation(false));
                app.Guard(app.ClearModel);
                app.cycles.Clear();
                app.Guard(app.ClearDrawings);
                app.Guard(app.Close);
                app.protect = app.shirtOn = false;
            }
            cached = null;
            local = null;
            world = null;
            if (app) app.Guard(app.fusion.Dispose);
        }
    }
}
