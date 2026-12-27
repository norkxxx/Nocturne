using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using EFT;
using EFT.UI;
using EFT.Interactive;
using EFT.UI.BattleTimer;
using EFT.Communications;
using HarmonyLib;
using UnityEngine;
namespace Nocturne
{
    public partial class Plugin
    {
        // Per-local-player gates only. No global edit of exit availability or transit timers.
        static string ExitKey(ExfiltrationPoint ep) => ep ? ep.Settings?.Name : null;
        static string ClosedText => Russian ? "Выход закрыт. Работает группа зачистки" : "Exit closed. Sweep team active.";
        static int Rank(ExfiltrationPoint p)
        {
            if (!p || !p.gameObject.activeInHierarchy || p.Settings == null || p.Settings.ExfiltrationType != EExfiltrationType.Individual ||
               p.Status == EExfiltrationStatus.NotPresent || p.Status == EExfiltrationStatus.Hidden || p.Status == EExfiltrationStatus.Countdown ||
               p is EFT.Interactive.SecretExfiltrations.SecretExfiltrationPoint)
                return -1;
            var req = p.Requirements;
            if (req == null || req.Length == 0 || req.All(r => r == null || r.Requirement == ERequirementState.None))
                return p.Status == EExfiltrationStatus.RegularMode ? 0 : -1;
            if (req.Any(r => r != null && r.Requirement != ERequirementState.None && r.Requirement != ERequirementState.WorldEvent
                && r.Requirement != ERequirementState.Empty && r.Requirement != ERequirementState.EmptyOrSize))
                return -1;
            if (p.Status == EExfiltrationStatus.RegularMode)
                return 1;
            // Labs may require flipping a switch or leaving the backpack. Preserve those native requirements.
            return req.Any(r => r != null && (r.Requirement == ERequirementState.Empty || r.Requirement == ERequirementState.EmptyOrSize)) ? 2 : 1;
        }
        [ThreadStatic] static int inspectingRoutes;
        static ExfiltrationPoint[] Routes()
        {
            var ctr = world?.ExfiltrationController;
            if (ctr == null || !local)
                return Array.Empty<ExfiltrationPoint>();
            // Some eligible-point providers query requirements recursively. Safety
            // checks must see the native list, including exits we currently block.
            inspectingRoutes++;
            try { return ctr.EligiblePoints(local.Profile) ?? Array.Empty<ExfiltrationPoint>(); }
            finally { inspectingRoutes--; }
        }
        static Vector3 PositionOf(ExfiltrationPoint p)
        {
            var box = p.GetComponent<Collider>();
            return box && box.enabled ? box.bounds.center : p.transform.position;
        }
        static Vector3? ExitPosition(string name)
        {
            if (string.IsNullOrEmpty(name))
                return null;
            foreach (var p in Routes())
                if (SameRoute(p, name))
                    return PositionOf(p);
            return null;
        }
        static bool SameRoute(ExfiltrationPoint ep, string key) =>
            !string.IsNullOrWhiteSpace(key) && string.Equals(ExitKey(ep), key, StringComparison.OrdinalIgnoreCase);
        static bool RouteAvailable(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return false;
            foreach (var ep in Routes())
                if (SameRoute(ep, key) && Rank(ep) >= 0) return true;
            return false;
        }
        string PickRoute(Vector3? origin)
        {
            var options = new List<(string, int, float)>();
            foreach (var p in Routes())
            {
                var rank = Rank(p);
                if (rank < 0)
                    continue;
                options.Add((ExitKey(p), rank, origin.HasValue ? Vector3.Distance(origin.Value, PositionOf(p)) : 0f));
            }
            return Cordon.Choose(options, dice);
        }
        string PlanExit()
        {
            if (!lockExits.Value)
                return null;
            try
            {
                return PickRoute(null);
            }
            catch (Exception e) { Logger.LogWarning("NOC exit selection: " + e.Message); return null; }
        }
        void StartCordon(Deployment d)
        {
            if (!lockExits.Value || d.state.Eliminated || d.registered.Count < 4 || d.cordon.Closed)
                return;
            try
            {
                string open = RouteAvailable(d.intendedExit) ? d.intendedExit : PickRoute(d.anchor);
                if (!d.cordon.Start(open, d.registered.Count, d.state.Dead.Count))
                {
                    Trace(d, "NO ELIGIBLE ROUTE");
                    Logger.LogWarning("NOC: no eligible individual exit. Leaving native exits available.");
                    return;
                }
                Trace(d, "CORDON OPEN / " + open);
                Logger.LogInfo("NOC corridor open: " + open + " / transits untouched");
                var current = local.ExfiltrationPoint;
                if (current && d.cordon.Blocks(ExitKey(current)))
                {
                    world.ExfiltrationController.CancelExtractionForPlayer(local);
                    current.OnPlayerExit(local);
                    Denied(d, current);
                }
            }
            catch (Exception e) { Logger.LogWarning("NOC cordon: " + e.Message); }
        }
        void CheckRoute(Deployment d)
        {

            if (Time.time < d.nextRouteCheck)
                return;
            d.nextRouteCheck = Time.time + 3;
            try
            {
                // Some controllers stop listing the point while our countdown is in progress.
                var current = local.ExfiltrationPoint;
                if (current && SameRoute(current, d.cordon.OpenExit) &&
                    current.Status == EExfiltrationStatus.Countdown) return;
                if (RouteAvailable(d.cordon.OpenExit)) return;
                var replacement = PickRoute(d.anchor);
                if (d.cordon.Reselect(replacement))
                {
                    Trace(d, "REROUTE / " + replacement);
                    Logger.LogInfo("NOC replacement corridor: " + replacement);
                    foreach (var row in rows.Keys.ToArray())
                    {
                        if (!row || !SameRoute(PointField?.GetValue(row) as ExfiltrationPoint, replacement))
                            continue;
                        var previous = rows[row];
                        rows.Remove(row);
                        RestoreRow(row, previous);
                    }
                    foreach (var ep in d.inside.ToArray())
                        if (SameRoute(ep, replacement))
                        {
                            d.inside.Remove(ep);
                            Resume(ep);
                        }
                }
            }
            catch (Exception e) { Logger.LogWarning("NOC route check: " + e.Message); }
        }
        static bool Blocked(ExfiltrationPoint point, Player actor)
        {
            var d = app?.mission;
            return d != null && actor && ReferenceEquals(actor, local) && d.cordon.Blocks(ExitKey(point));
        }
        static bool GateEligible(ExfiltrationPoint __instance, string __0, ref bool __result)
        {
            if (inspectingRoutes > 0 || !local || __0 != local.ProfileId || !Blocked(__instance, local))
                return true;
            __result = false;
            return false;
        }
        static void ClosedHint(ExfiltrationPoint __instance, string __0, ref string[] __result)
        {
            if (local && __0 == local.ProfileId && app?.mission?.cordon.Remember(ExitKey(__instance)) == true)
                __result = new[] { ClosedText };
        }
        static bool GateEnter(ExfiltrationPoint __instance, Player __0)
        {
            if (!Blocked(__instance, __0))
                return true;
            app.Denied(app.mission, __instance);
            return false;
        }
        static bool GateLeave(ExfiltrationPoint __instance, Player __0)
        {
            if (!Blocked(__instance, __0))
                return true;
            return !app.mission.inside.Remove(__instance);
        }
        static bool GateProceed(ExfiltrationPoint __instance, Player __0) => GateEnter(__instance, __0);
        static bool GateStart(ExfiltrationPoint __0, Player __1) => GateEnter(__0, __1);
        static bool GatePay(ExfiltrationPoint __instance, Player __0, ref bool __result)
        {
            if (!Blocked(__instance, __0))
                return true;
            __result = false;
            app.Denied(app.mission, __instance);
            return false;
        }
        void Denied(Deployment d, ExfiltrationPoint p)
        {
            if (!d.inside.Add(p))
                return;
            if (d.cordon.Visit(ExitKey(p))) Trace(d, "DENIED / " + ExitKey(p));
            try
            {
                nextExitNotice = Time.unscaledTime + 1f;
                NotificationManager.DisplayWarningNotification(ClosedText, ENotificationDurationType.Long);
                var timers = UnityEngine.Object.FindObjectOfType<ExtractionTimersPanel>();
                if (timers)
                {
                    timers.ShowTimer(true, true);
                    Paint(timers);
                }
            }
            catch (Exception e) { Logger.LogWarning("NOC visit UI: " + e.Message); }
        }
        static readonly FieldInfo PointField = AccessTools.Field(typeof(ExitTimerPanel), "_point");
        static readonly FieldInfo NameField = AccessTools.Field(typeof(ExitTimerPanel), "_pointName");
        static readonly FieldInfo StatusField = AccessTools.Field(typeof(ExitTimerPanel), "_pointStatusLabel");
        static readonly FieldInfo VisitedField = AccessTools.Field(typeof(ExitTimerPanel), "_visited");
        sealed class Row
        {
            public ExfiltrationPoint point;
            public object state;
            public string name, status;
        }
        readonly Dictionary<ExitTimerPanel, Row> rows = new Dictionary<ExitTimerPanel, Row>();
        bool painting;
        float nextExitNotice;
        static string ReadLabel(FieldInfo field, ExitTimerPanel panel)
        {
            object label = field?.GetValue(panel);
            return label == null ? null : AccessTools.Property(label.GetType(), "text")?.GetValue(label) as string;
        }
        static void SetLabel(FieldInfo field, ExitTimerPanel panel, string text)
        {
            object label = field?.GetValue(panel);
            if (label != null && text != null)
                AccessTools.Property(label.GetType(), "text")?.SetValue(label, text);
        }
        static void ExitList(ExtractionTimersPanel __instance, bool __0)
        {
            if (!__0 || app?.mission?.cordon.Closed != true)
                return;
            try
            {
                app.Paint(__instance);
                if (app.rows.Count == 0 || Time.unscaledTime < app.nextExitNotice)
                    return;
                app.nextExitNotice = Time.unscaledTime + 1f;
                NotificationManager.DisplayWarningNotification(ClosedText, ENotificationDurationType.Default);
            }
            catch (Exception e) { app.Logger.LogWarning("NOC exit list: " + e.Message); }
        }
        static void ExitStatus(ExitTimerPanel __instance)
        {
            if (app?.mission?.cordon.Closed == true && !app.painting)
                app.Decorate(__instance);
        }
        void Paint(ExtractionTimersPanel panel)
        {
            if (!panel || painting)
                return;
            foreach (var row in panel.GetComponentsInChildren<ExitTimerPanel>(true))
                Decorate(row);
        }
        void Decorate(ExitTimerPanel row)
        {
            if (!row || painting || mission == null)
                return;
            try
            {
                var ep = PointField?.GetValue(row) as ExfiltrationPoint;
                if (rows.TryGetValue(row, out var saved) && !ReferenceEquals(saved.point, ep))
                    rows.Remove(row);
                if (!mission.cordon.Remember(ExitKey(ep)))
                    return;
                painting = true;
                if (!rows.TryGetValue(row, out var prev))
                {
                    prev = new Row { point = ep, state = VisitedField?.GetValue(row), name = ReadLabel(NameField, row), status = ReadLabel(StatusField, row) };
                    rows[row] = prev;
                }
                row.ForceLockedStatus();
                if (!string.IsNullOrEmpty(prev.name))
                    SetLabel(NameField, row, prev.name + "  <color=#f0a36f>[N.O.C.]</color>");
                SetLabel(StatusField, row, Russian ? "ЗАКРЫТ · N.O.C." : "CLOSED · N.O.C.");
            }
            catch (Exception e) { Logger.LogWarning("NOC timer row: " + e.Message); }
            finally { painting = false; }
        }
        void RestoreRow(ExitTimerPanel panel, Row previous)
        {
            if (!panel)
                return;
            try
            {
                if (!ReferenceEquals(previous.point, PointField?.GetValue(panel))) return;
                if (previous.state != null)
                    VisitedField?.SetValue(panel, previous.state);
                SetLabel(NameField, panel, previous.name);
                SetLabel(StatusField, panel, previous.status);
                panel.UpdateVisitedStatus();
                panel.RedrawCurrentVisitedStatus();
            }
            catch (Exception e) { Logger.LogWarning("NOC restore row: " + e.Message); }
        }
        void Resume(ExfiltrationPoint p)
        {
            if (!p || !p.gameObject.activeInHierarchy || !local || local.HealthController?.IsAlive != true)
                return;
            try
            {
                var box = p.GetComponent<Collider>();
                if (!box || !box.enabled || box.bounds.SqrDistance(local.Position) > .36f)
                    return;
                p.OnPlayerEnter(local);
            }
            catch (Exception e) { Logger.LogWarning("NOC re-enter: " + e.Message); }
        }
        void ReleaseExits(Deployment d, bool resume)
        {
            if (!d.cordon.Closed && rows.Count == 0)
                return;
            if (!d.cordon.Release(d.state, mission != d))
                return;
            Trace(d, "CORDON LIFTED");
            var saved = rows.ToArray();
            rows.Clear();
            foreach (var pair in saved)
                RestoreRow(pair.Key, pair.Value);
            if (resume)
                foreach (var p in d.inside.ToArray())
                    Resume(p);
            d.inside.Clear();
            Logger.LogInfo("NOC cordon lifted. Native extraction rules restored.");
        }
    }
}
