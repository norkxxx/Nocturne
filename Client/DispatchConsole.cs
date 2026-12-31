using System;
using EFT;
using EFT.UI;
using UnityEngine;

namespace Nocturne
{
    public partial class Plugin
    {
        object boundProcessor;
        Action unbindSpawn, unbindStatus, unbindPa;
        float nextConsoleCheck;
        bool consoleWarning;
        string skipReason;
        float enteredAt;
        string TextNoc(string ru, string en) => Russian ? ru : en;

        void UnbindDispatch()
        {
            if (unbindPa != null) Guard(unbindPa);
            if (unbindStatus != null) Guard(unbindStatus);
            if (unbindSpawn != null) Guard(unbindSpawn);
            unbindPa = unbindStatus = unbindSpawn = null;
            boundProcessor = null;
        }
        // EFT may construct the processor after chainloader startup or replace it.
        void BindDispatch()
        {
            if (Time.unscaledTime < nextConsoleCheck) return;
            nextConsoleCheck = Time.unscaledTime + 2;
            try
            {
                var processor = ConsoleScreen.Processor;
                if (processor == null || ReferenceEquals(processor, boundProcessor)) return;
                UnbindDispatch();
                unbindSpawn = processor.RegisterCommand("noc_spawn", (Action)(() => DispatchCommand(RequestDispatch)),
                    "Вызвать отряд N.O.C. / Request N.O.C. deployment");
                unbindStatus = processor.RegisterCommand("noc_status", (Action)(() => DispatchCommand(DispatchStatus)),
                    "Состояние отряда N.O.C. / N.O.C. deployment status");
                unbindPa = processor.RegisterCommand("noc_pa", (Action)(() => DispatchCommand(TestWarning)),
                    "Проверить оповещение без вызова отряда / Test the PA without deploying a squad");
                boundProcessor = processor;
                consoleWarning = false;
                Logger.LogInfo("NOC console ready / noc_spawn / noc_status / noc_pa");
            }
            catch (Exception e)
            {
                UnbindDispatch();
                if (!consoleWarning) Logger.LogWarning("NOC console registration: " + e);
                consoleWarning = true;
            }
        }
        void DispatchCommand(Func<string> command)
        {
            string result;
            try { result = command(); }
            catch (Exception e) { result = e.Message; Logger.LogError(e); }
            var line = "NOC / " + result;
            Logger.LogInfo(line);
            ConsoleScreen.Log(line);
        }
        bool InRaid() => Active && world && !(world is HideoutGameWorld) && !(local is HideoutPlayer)
            && ReferenceEquals(world.MainPlayer, local) && local.HealthController?.IsAlive == true;
        string RaidMap()
        {
            string map = Operation.Map(world.LocationId), playerMap = Operation.Map(local.Location);
            if (string.IsNullOrEmpty(map) || (Operation.Combat(map) && !Operation.Normal.ContainsKey(map)
                && Operation.Normal.ContainsKey(playerMap))) return playerMap;
            return map;
        }
        string RequestDispatch()
        {
            if (pendingRaid) return DispatchStatus();
            if (!InRaid()) return TextNoc("Нужен активный рейд за живого игрока.", "Join a raid with a living player.");
            var d = mission;
            // A PA already in progress owns its countdown and must run exactly once.
            if (d != null && !d.state.Eliminated && (d.spawned || (!d.suspended && (d.manual || d.announced)))) return DispatchStatus();
            if (!squad.Value) return TextNoc("Включи отряд в настройках N.O.C.", "Enable NOC / Squad first.");
            string map = RaidMap();
            if (!Operation.Combat(map)) return TextNoc("Недоступно на этой карте.", "Unavailable on this map.");
            if (d!=null && d.spawned && d.state.Eliminated)
            {
                // Only an explicit command may advance the wave. Keep the existing raid clock.
                var next=new Deployment
                {
                    map=d.map, file=d.file, difficulty=SelectedDifficulty(), start=d.start,
                    manual=true, wave=d.wave+1, state=d.state.NextGroup(),
                    previousProfiles=d.previousProfiles ?? new System.Collections.Generic.HashSet<string>()
                };
                next.previousProfiles.UnionWith(d.state.Roster);
                next.voice=ForRaid(next.state);
                Trace(d,"MANUAL RECALL / group "+next.wave);
                LeaveOperation();
                next.savePending=d.savePending;
                next.retrySaveAt=d.retrySaveAt;
                mission=d=next;
            }
            // Reuse a scheduled sweep, cached batch or in-flight preparation. Never draw again
            // or consume a second sweep stage. A manual-only deployment is a normal encounter.
            if (d == null)
            {
                var path = ProgressPath(local.Profile);
                if (path == null) return TextNoc("Профиль ещё не готов.", "Profile is not ready.");
                d = new Deployment { map = map, file = path, difficulty = SelectedDifficulty(),
                    start = enteredAt, state = SweepFile.Read(path) };
                d.voice = ForRaid(d.state);
                mission = d;
            }
            if (d.suspended)
            {
                if (d.pendingJob!=null && !d.pendingJob.IsCompleted)
                    return TextNoc("Ждём отмены предыдущего запроса EFT. Повтори noc_spawn после отмены.",
                        "Waiting for EFT cancellation. Repeat noc_spawn once it completes.");
                if (d.audio.checking) return DispatchStatus();
                d.suspended=false;
                d.preparingSince=-1;
                d.tries=0;
                d.pendingJob=null;
                d.announced=false;
                d.audio.attempts=0;
                d.audio.status=null;
                d.nextPlacement=0;
            }
            d.manual = true;
            d.spawn = Math.Max(0, Time.time - d.start);
            d.prepareAfter = d.alertAt = d.lastAlert = operationRetry = 0;
            d.wait = null;
            Trace(d, "MANUAL / noc_spawn #"+d.wave);
            return map+" / #"+d.wave+TextNoc(" / вызов принят. Проверка — noc_status", " / request accepted. Check noc_status")
                + (!announcement.Value ? " / PA OFF" : loudness.Value<=0 ? " / PA MUTED" : "");
        }
        string DispatchStatus()
        {
            if (pendingRaid) return TextNoc("Ждём игрока и карту.", "Waiting for player and location.");
            if (!InRaid()) return TextNoc("Нет активного рейда.", "No active raid.");
            var d = mission;
            float elapsed = Math.Max(0, Time.time - enteredAt);
            string prefix = $"{d?.map ?? RaidMap()} / T+{(int)elapsed/60:00}:{(int)elapsed%60:00} / ";
            if (d == null) return prefix + (skipReason ?? TextNoc("Выход не назначен.", "No deployment scheduled."));
            if (d.state.Revenge)
                prefix += $"sweep {d.state.Stage}/{d.state.Length}" + TextNoc(" · осталось ", " · remaining ") + d.state.Remaining + " / ";
            if (d.manual) prefix += "noc_spawn / ";
            prefix+="#"+d.wave+" / ";
            if (d.audio.status!=null) prefix+="PA "+d.audio.status+" / ";
            if (d.spawned)
            {
                prefix+=TextNoc("защита ","guard ")+(squadGuard.Value?d.guarded.ToString():"OFF")+" / ";
                if (d.state.Eliminated) return prefix + TextNoc("Отряд уничтожен. Новый вызов — noc_spawn", "Squad eliminated. Send noc_spawn to recall.");
                string confirmed = $"{d.registered.Count}/4";
                if (d.registered.Count < 4)
                    return prefix + (d.wait ?? TextNoc("Ждём подтверждения от игры", "Awaiting game confirmation")) + " / " + confirmed;
                return prefix + confirmed + TextNoc(" на карте, живы ", " deployed, alive ") + (4 - d.state.Dead.Count);
            }
            if (d.suspended && d.pendingJob!=null && !d.pendingJob.IsCompleted)
                return prefix+d.wait+TextNoc(" / ждём отмены запроса EFT"," / waiting for EFT cancellation");
            if (!string.IsNullOrEmpty(d.wait)) return prefix + d.wait;
            if (d.loading) return prefix + $"prepare {d.tries}/{MaxAttempts} / {d.phase} / {(int)(Time.unscaledTime-d.phaseAt)}/{d.limit:0}s";
            if (d.manual && !d.announced) return prefix + TextNoc("Вызов уже принят", "Request pending");
            var left = Math.Max(0, (int)Math.Ceiling((d.announced ? d.lastAlert : d.spawn) - elapsed));
            return prefix + (d.announced ? (d.audio.attempts>0 ? TextNoc("Объявление","PA") : TextNoc("Выход","Dispatch")) : d.ready ? TextNoc("Отряд готов", "Ready") :
                TextNoc("Запланировано", "Scheduled")) + $" / {left/60:00}:{left%60:00}";
        }
        void SkipDispatch(string reason)
        {
            skipReason = reason;
            timeline.Add(Time.time - enteredAt, "SKIP / " + reason);
            Logger.LogInfo("NOC / " + (mission?.map ?? RaidMap()) + " / " + reason);
        }
        void AwaitPositions(Deployment d)
        {
            d.wait = TextNoc("Нет 4 точек, повтор через 5 с. ", "No group positions, retry in 5 s. ") + d.search;
            if (Time.time < d.nextWarning) return;
            d.nextWarning = Time.time + 30;
            Trace(d, "WAIT / " + d.search);
            Logger.LogWarning("NOC " + d.map + " / " + d.wait);
        }
    }
}
