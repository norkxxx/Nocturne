using System;
using EFT;

namespace Nocturne
{
    public partial class Plugin
    {
        void Guard(Action action)
        {
            try { action(); }
            catch (Exception e) { Logger.LogError(e); }
        }
        static void Started(GameWorld __instance)
        {
            if (!app || ReferenceEquals(__instance, null) || ReferenceEquals(__instance, world)) return;
            Player p = __instance.MainPlayer;
            if (!p || !p.IsYourPlayer || p is HideoutPlayer || __instance is HideoutGameWorld) return;
            if (!ReferenceEquals(world, null)) DisposeWorld(world);
            world = __instance;
            local = p;
            app.retry = app.modelRetry = app.operationRetry = app.nextExitNotice = 0;
            app.before = false;
            app.Guard(app.HideDesk);
            app.Guard(app.ResetMetrics);
            app.Guard(() => Refit(p.PlayerBody));
            try { app.BeginRun(); }
            catch (Exception e) { app.recording = false; app.Logger.LogWarning(e.Message); }
            app.Guard(app.EnterOperation);
            app.Logger.LogInfo("Offline raid entered");
        }
        static void DisposeWorld(GameWorld __instance)
        {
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
