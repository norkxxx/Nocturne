using System;
using System.Linq;
using EFT;
using UnityEngine;
using UnityEngine.AI;
namespace Nocturne
{
    public partial class Plugin
    {
        // Only redirect members whose exact profile IDs belong to this deployment.
        static bool SelectTeam(BotSpawner __instance, BotOwner __0, ref BotsGroup __result)
        {
            var d = app?.mission;
            if (d == null || !d.spawned || d.sharedGroup == null || !__0 || !ReferenceEquals(__instance, d.spawner) || !d.state.Roster.Contains(__0.Profile?.Id))
                return true;
            __result = d.sharedGroup;
            return false;
        }
        static void TrackTeam(BotSpawner __instance, BotOwner __0, BotsGroup __result)
        {
            var d = app?.mission;
            if (d == null || !d.spawned || d.sharedGroup != null || !__0 || __result == null || !ReferenceEquals(d.spawner, __instance) || !d.state.Roster.Contains(__0.Profile?.Id))
                return;
            for (int i = 0; i < __result.MembersCount; i++)
            {
                var member = __result.Member(i);
                if (member && !d.state.Roster.Contains(member.Profile?.Id))
                    return;
            }
            d.sharedGroup = __result;
            __result.Lock();
        }
        internal static bool SquadBody(PlayerBody body)
        {
            var d = app?.mission;
            if (!body || d == null || !d.spawned) return false;
            // Bind to the actual spawned player, never to a nickname or looted armor.
            foreach (var bot in d.team)
            {
                if (!bot || !bot.GetPlayer || !d.registered.Contains(bot.GetPlayer.ProfileId)) continue;
                if (ReferenceEquals(bot.GetPlayer.PlayerBody, body)) return true;
            }
            return false;
        }
        void Joined(Deployment d, BotOwner bot)
        {
            if (!bot || mission != d || !d.spawned || bot.Profile == null || !d.state.Roster.Contains(bot.Profile.Id) || !d.registered.Add(bot.Profile.Id))
                return;
            d.team.Add(bot);
            Guard(() => { if (bot.GetPlayer) ReportKit(d,bot.GetPlayer); });
            ConfirmSweep(d);
            // The body may already have been rendered before EFT fired the join callback.
            Guard(() => { if (bot.GetPlayer) Refit(bot.GetPlayer.PlayerBody); });
            Trace(d, $"JOIN {d.registered.Count}/4");
            Logger.LogInfo($"NOC active {bot.Profile.Nickname}, {d.team.Count}/4");
            if (bot.BotLight?.IsEnable == true)
                bot.BotLight.TurnOff(false, true);
        }
        void Patrol(Deployment d)
        {
            if (Time.time < d.nextHostility || d.state.Eliminated)
                return;
            d.nextHostility = Time.time + (d.registered.Count == 4 ? patrolSeconds.Value : .45f);
            if (d.registered.Count < 4)
            {
                if (world.AllAlivePlayersList != null)
                    foreach (var p in world.AllAlivePlayersList)
                        if (p && d.state.Roster.Contains(p.ProfileId) && !d.registered.Contains(p.ProfileId))
                            Joined(d, p.AIData?.BotOwner);
                if (d.registered.Count < 4)
                {
                    if (d.team.Count > 0)
                        Hostiles(d);
                    if (!d.partialReported && Time.time - d.launchedAt > 18)
                    {
                        d.partialReported = true;
                        Trace(d, $"PARTIAL {d.registered.Count}/4");
                        Logger.LogWarning($"NOC incomplete ({d.registered.Count}/4). Exits stay open. Waiting for outstanding callbacks.");
                    }
                    return;
                }
            }
            // Absence from the world is not a death. Only genuine deaths release the blockade.
            foreach (var bot in d.team)
                if (bot && bot.Profile != null && bot.IsDead && !d.state.Dead.Contains(bot.Profile.Id) &&
                    bot.GetPlayer && bot.GetPlayer.HealthController?.IsAlive == false)
                    DeathCredit(bot.GetPlayer);
            if (d.state.Eliminated)
            {
                ReleaseExits(d, true);
                return;
            }
            if (!d.started)
            {
                d.started = true;
                StartCordon(d);
                Logger.LogInfo("NOC 4/4 confirmed");
            }
            if (d.cordon.Closed)
                CheckRoute(d);
            Hostiles(d);
            if (regroup.Value && Time.time >= d.nextRegroup)
            {
                d.nextRegroup = Time.time + 4;
                Regroup(d);
            }
        }
        static bool OwnGroup(Deployment d, BotsGroup g)
        {
            for (int i = 0; i < g.MembersCount; i++)
            {
                var member = g.Member(i);
                if (member && !d.state.Roster.Contains(member.Profile?.Id))
                    return false;
            }
            return true;
        }
        void Hostiles(Deployment d)
        {
            if (world?.AllAlivePlayersList == null)
                return;
            d.groups.Clear();
            d.opponents.Clear();
            foreach (var bot in d.team)
            {
                if (!bot || bot.IsDead || bot.BotsGroup == null)
                    continue;
                if (bot.BotLight?.IsEnable == true)
                    bot.BotLight.TurnOff(false, true);
                var group = bot.BotsGroup;
                if (!d.groups.Add(group) || !OwnGroup(d, group))
                    continue;
                if (!group.Locked)
                    group.Lock();
                foreach (var p in world.AllAlivePlayersList)
                {
                    if (!p || p.HealthController?.IsAlive != true)
                        continue;
                    if (string.IsNullOrEmpty(p.ProfileId))
                        continue;
                    if (!d.state.Opponent(p.ProfileId))
                    {
                        if (group.IsEnemy(p))
                            group.RemoveEnemy(p, EBotEnemyCause.initial);
                        if (!group.IsAlly(p) && p.AIData?.BotOwner?.BotsGroup != group)
                            group.AddAlly(p);
                        continue;
                    }
                    var other = p.IsAI ? p.AIData?.BotOwner : null;
                    if (p.IsAI && (!other || !other.GetPlayer))
                        continue;
                    if (other && other.BotsGroup == group)
                        continue;
                    if (!group.IsEnemy(p))
                    {
                        if (other && group.IsAlly(p))
                            group.RemoveAlly(other);
                        group.AddEnemy(p, EBotEnemyCause.initial);
                    }
                    var opposing = other ? other.BotsGroup : null;
                    if (opposing == null || opposing == group || !d.opponents.Add(opposing))
                        continue;
                    foreach (var member in d.team)
                    {
                        if (!member || member.IsDead || !member.GetPlayer || member.BotsGroup == opposing || opposing.IsEnemy(member.GetPlayer))
                            continue;
                        if (opposing.IsAlly(member.GetPlayer))
                            opposing.RemoveAlly(member);
                        opposing.AddEnemy(member.GetPlayer, EBotEnemyCause.initial);
                    }
                }
            }
        }
        // Low-rate catch-up for stragglers only. Don't steer over combat logic, teleport or change global AI.
        void Regroup(Deployment d)
        {
            BotOwner leader = null;
            int first = 5;
            foreach (var bot in d.team)
                if (bot && !bot.IsDead && d.roles.TryGetValue(bot.Profile.Id, out int role) && role < first)
                {
                    leader = bot;
                    first = role;
                }
            if (!leader)
                return;
            foreach (var bot in d.team)
            {
                if (!bot || bot == leader || bot.IsDead || bot.Mover == null || bot.Mover.Pause || bot.Memory == null ||
                    bot.Memory.IsUnderFire || bot.Memory.GoalEnemy?.IsVisible == true)
                    continue;
                float dist = Vector3.Distance(bot.Position, leader.Position);
                if (dist < 22 || bot.Mover.IsMoving && Vector3.Distance(bot.Mover.RealDestPoint, leader.Position) < 12)
                    continue;
                Vector3 goal = leader.Position + Vector3.ClampMagnitude(bot.Position - leader.Position, 4);
                if (NavMesh.SamplePosition(goal, out var hit, 3f, NavMesh.AllAreas))
                    bot.GoToPoint(hit.position, true, 3f, true, true, false, false, false);
            }
        }
    }
}
