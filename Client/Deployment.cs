using BepInEx.Configuration;
using Comfort.Common;
using EFT;
using EFT.Game.Spawning;
using HarmonyLib;
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AI;
using IOPath = System.IO.Path;
using Rand = System.Random;
namespace Nocturne
{
    public partial class Plugin
    {
        readonly Dictionary<string, ConfigEntry<float>> times = new Dictionary<string, ConfigEntry<float>>(StringComparer.OrdinalIgnoreCase);
        readonly Rand dice = new Rand();
        ConfigEntry<bool> squad, revenge, announcement, lockExits, regroup, spatial;
        ConfigEntry<int> early, late;
        ConfigEntry<float> lead, loudness, chance;
        Deployment mission;
        AudioSource pa;
        AudioClip broadcast;
        readonly AudioClip[] sweepVoice = new AudioClip[4];
        AudioSource horn;
        AudioClip ForRaid(Operation state) => state.Revenge ? (sweepVoice[state.VoiceSlot] ? sweepVoice[state.VoiceSlot] : sweepVoice[0]) : broadcast;
        sealed class Deployment
        {
            public string map, file;
            public BotDifficulty difficulty;
            public float start, spawn, prepareAfter, alertAt, lastAlert, nextHostility;
            public Operation state;
            public CancellationTokenSource stop = new CancellationTokenSource();
            public bool loading, ready, spawned, announced, savePending, ended;
            public float retrySaveAt;
            public BotZone previewZone;
            public List<ISpawnPoint> preview;
            public readonly HashSet<BotsGroup> opponents = new HashSet<BotsGroup>();
            public BotSpawner spawner;
            public BotCreationData data;
            public readonly List<BotOwner> team = new List<BotOwner>();
            public readonly Cordon cordon = new Cordon();
            public readonly HashSet<string> registered = new HashSet<string>();
            public readonly HashSet<EFT.Interactive.ExfiltrationPoint> inside = new HashSet<EFT.Interactive.ExfiltrationPoint>();
            public readonly Dictionary<string, int> roles = new Dictionary<string, int>();
            public readonly HashSet<BotsGroup> groups = new HashSet<BotsGroup>();
            public BotsGroup sharedGroup;
            public string intendedExit;
            public Vector3 anchor;
            public float launchedAt, nextRegroup, nextRouteCheck;
            public bool started, partialReported;
            public AudioClip voice;
        }
        void SaveProgress(Deployment d)
        {
            try
            {
                SweepFile.Write(d.file, d.state.Remaining, d.state.Length);
                if (d.savePending) Trace(d, "SAVE RECOVERED");
                d.savePending = false;
            }
            catch (Exception e)
            {
                if (!d.savePending) Trace(d, "SAVE PENDING");
                d.savePending = true;
                d.retrySaveAt = Time.unscaledTime + 10;
                Logger.LogError("NOC save: " + e.Message);
            }
        }
        void EnterOperation()
        {
            LeaveOperation(false);
            string map = Operation.Map(world.LocationId);
            if (string.IsNullOrWhiteSpace(map))
                map = Operation.Map(local.Location);
            if (!squad.Value || !Operation.Combat(map))
                return;
            string path = ProgressPath(local.Profile);
            if (path == null)
                return;
            var state = SweepFile.Read(path);
            state.Begin(revenge.Value);
            if (!state.Revenge && (!times.ContainsKey(map) || times[map].Value <= 0))
                return;
            if (!Operation.Roll(state.Revenge, chance.Value, dice.NextDouble()))
                return;
            float seconds = state.Revenge ? Operation.Response(early.Value, late.Value, dice) : times[map].Value * 60;
            var d = new Deployment { difficulty=SelectedDifficulty(), map = map, file = path, start = Time.time, state = state, spawn = seconds };
            d.voice = ForRaid(state);
            mission = d;
            Trace(d, state.Revenge ? $"SWEEP {state.Stage}/{state.Length}" : "NORMAL");
            if (state.Revenge)
                SaveProgress(d);
            Logger.LogInfo($"NOC {map} / {(state.Revenge ? "sweep" : "normal")} / T+{seconds:0}s, following sweep raids: {state.Remaining}");
        }
        void EndOperationRecord()
        {
            var d = mission;
            if (d == null || d.ended) return;
            if (d.savePending) SaveProgress(d);
            Trace(d, d.savePending ? "END / SAVE FAILED" : "END");
            d.ended = true;
        }
        void LeaveOperation(bool resume = true)
        {
            var d = mission;
            if (d == null) return;
            EndOperationRecord();
            mission = null; // Reject callbacks before cancelling the in-flight task.
            Guard(() => { if (pa) pa.Stop(); });
            Guard(() => { if (horn) horn.Stop(); });
            Guard(() => ReleaseExits(d, resume && Active && local.HealthController?.IsAlive == true));
            Guard(d.stop.Cancel);
            d.stop.Dispose();
            d.preview = null;
            d.previewZone = null;
            d.data = null;
            d.spawner = null;
            d.groups.Clear();
            d.opponents.Clear();
            d.team.Clear();
            d.sharedGroup = null;
        }
        static readonly System.Reflection.FieldInfo BotFactory = AccessTools.Field(typeof(BotSpawner), "_botCreator");
        static readonly System.Reflection.FieldInfo Areas = AccessTools.Field(typeof(BotSpawner), "_openedZones");
        static readonly System.Reflection.FieldInfo AllAreas = AccessTools.Field(typeof(BotSpawner), "_allBotZones");
        static BotSpawner cached;
        static void Remember(BotsController __instance)
        {
            cached = __instance.BotSpawner;
        }
        BotSpawner Spawner()
        {
            return Singleton<IBotGame>.Instance?.BotsController?.BotSpawner ?? cached;
        }
        bool Current(Deployment d) => d == mission && Active && squad.Value && local.HealthController?.IsAlive == true;
        async Task Prepare(Deployment d)
        {
            d.loading = true;
            try
            {
                var sp = Spawner() ?? throw new InvalidOperationException("Waiting for active BotSpawner");
                var creator = BotFactory.GetValue(sp) as IBotCreator ?? throw new InvalidOperationException("Bot creator unavailable");
                using (var cancel = CancellationTokenSource.CreateLinkedTokenSource(d.stop.Token, sp.GetCancelToken()))
                {
                    var token = cancel.Token;
                    var group = new BotSpawnParams { ShallBeGroup = new ShallBeGroupParams(true, false, 4) };
                    var request = new GetProfileDataParams(EPlayerSide.Savage, WildSpawnType.pmcBot, d.difficulty, Math.Max(1, d.spawn), group, false);
                    var batch = await BotCreationData.Create(request, creator, 4, sp);
                    token.ThrowIfCancellationRequested();
                    if (!Current(d))
                        return;
                    if (batch?.Profiles == null || batch.Profiles.Count != 4 ||
                        batch.Profiles.Any(x => x == null || string.IsNullOrWhiteSpace(x.Id) || x.Id == local.ProfileId) ||
                        batch.Profiles.Select(x => x.Id).Distinct().Count() != 4)
                        throw new InvalidOperationException("Need four unique profiles");
                    string groupId = Singleton<ItemFactory>.Instance.NextId.ToString();
                    for (int i = 0; i < 4; i++)
                        Fixtures.Apply(batch.Profiles[i], i, groupId,d.difficulty);
                    var resources = batch.Profiles.SelectMany(p => p.GetAllPrefabPaths(false)).Distinct().ToArray();
                    var factory = Singleton<ObjectsFactory>.Instance ?? throw new InvalidOperationException("No ObjectsFactory");
                    await factory.LoadBundlesAndCreatePools(ObjectsFactory.PoolsCategory.Raid, ObjectsFactory.AssemblyType.Local, resources, null, null, token);
                    token.ThrowIfCancellationRequested();
                    if (!Current(d))
                        return;
                    d.spawner = sp;
                    d.data = batch;
                    d.state.Roster.UnionWith(batch.Profiles.Select(x => x.Id));
                    for (int i = 0; i < 4; i++)
                        d.roles[batch.Profiles[i].Id] = i;
                    d.ready = true;
                    Trace(d, "READY 4/4");
                    Logger.LogInfo("NOC ready: four profiles, four kits, 40 grenades");
                }
            }
            catch (OperationCanceledException) { if (mission == d) d.prepareAfter = Time.time - d.start + 15; }
            catch (Exception e) { if (mission == d) { Logger.LogWarning("NOC prepare: " + e); d.prepareAfter = Time.time - d.start + 25; } }
            finally { d.loading = false; }
        }
        void TickOperation()
        {
            var d = mission;
            if (d == null)
                return;
            if (d.savePending && Time.unscaledTime >= d.retrySaveAt) SaveProgress(d);
            if (d.spawned && Active && local.HealthController?.IsAlive == true)
            {
                Patrol(d);
                return;
            }
            if (!Current(d) || d.state.Revenge && !revenge.Value)
            {
                LeaveOperation();
                return;
            }

            float t = Time.time - d.start;
            if (!d.state.Revenge && !d.announced)
            {
                d.spawn = times[d.map].Value * 60;
                if (d.spawn <= 0)
                {
                    LeaveOperation();
                    return;
                }
            }
            float ahead = announcement.Value && d.voice ? Math.Max(lead.Value, d.voice.length + .4f) : 0;
            if (!d.ready && !d.loading && t >= Math.Max(d.prepareAfter, d.spawn - ahead - 30))
                _ = Prepare(d);
            if (!d.ready)
                return;
            if (!d.announced && t >= d.spawn - ahead)
            {
                if (t < d.alertAt)
                    return;
                d.intendedExit = PlanExit();
                if (!Pick(d, out d.previewZone, out d.preview))
                {
                    d.alertAt = t + 5;
                    return;
                }
                d.anchor = d.preview[0].Position;
                Trace(d, "PLANNED / " + (d.intendedExit ?? "native"));
                d.announced = true;
                d.alertAt = t;
                if (announcement.Value && d.voice)
                {
                    pa.volume = loudness.Value;
                    pa.clip = d.voice;
                    pa.Play();
                    Trace(d, "ALERT");
                    if (spatial.Value && horn)
                    {
                        horn.transform.position = d.anchor + Vector3.up * 3;
                        horn.volume = loudness.Value * .22f;
                        horn.clip = d.voice;
                        horn.PlayDelayed(.086f);
                    }
                }
                d.lastAlert = Math.Max(d.spawn, t + ahead);
            }
            if (!d.announced || t < d.lastAlert || pa.isPlaying)
                return;
            var zone = d.previewZone;
            var points = d.preview;
            d.previewZone = null;
            d.preview = null;
            bool lostRoute = d.intendedExit != null && !RouteAvailable(d.intendedExit);
            if (lostRoute) d.intendedExit = PlanExit();
            bool reuse = !lostRoute && ValidPlan(d, zone, points);
            if (!reuse && !Pick(d, out zone, out points))
            {
                d.lastAlert = t + 5;
                Logger.LogWarning("NOC waiting for a valid group spawn in " + d.map);
                return;
            }
            // One group through the game's normal spawner, never four independent waves.
            d.anchor = points[0].Position;
            d.launchedAt = Time.time;
            d.spawned = true;
            Trace(d, reuse ? "DISPATCH / cached" : "DISPATCH / reselected");
            // Once submitted, a delayed callback may still register a bot. Never resubmit the batch.
            try { d.spawner.SpawnBotsInZoneOnPositions(points, zone, d.data, bot => Joined(d, bot)); }
            catch { Trace(d, "SPAWNER ERROR"); throw; }
            finally { d.data = null; }
            Logger.LogInfo($"NOC dispatched {zone.NameZone} at {t:F1}s");
        }
        static BotZone[] OpenZones(Deployment d)
        {
            var zones = Areas.GetValue(d.spawner) as BotZone[];
            return zones == null || zones.Length == 0 ? AllAreas.GetValue(d.spawner) as BotZone[] : zones;
        }
        // Check the four actual positions again after the PA clip. A moving player, a
        // blocked spawn or a closed zone invalidates the plan and triggers a full search.
        static bool ValidPlan(Deployment d, BotZone zone, List<ISpawnPoint> points)
        {
            if (!zone || points == null || points.Count != 4 || OpenZones(d)?.Contains(zone) != true ||
                zone.SpawnPoints == null || !zone.SpawnPoints.Contains(points[0])) return false;
            Vector3 origin = default;
            for (int i = 0; i < points.Count; ++i)
            {
                var point = points[i];
                if (point == null || point.IsSnipeZone || point.SpawnBlocked ||
                    Vector3.Distance(local.Position, point.Position) < 15 ||
                    !NavMesh.SamplePosition(point.Position, out var hit, i == 0 ? 2f : .45f, NavMesh.AllAreas))
                    return false;
                if (i == 0) origin = hit.position;
                else if (Mathf.Abs(hit.position.y - origin.y) > 1.1f ||
                    Vector3.Distance(hit.position, origin) > 8 ||
                    NavMesh.Raycast(origin, hit.position, out _, NavMesh.AllAreas)) return false;
                for (int j = 0; j < i; ++j)
                    if (Vector3.Distance(point.Position, points[j].Position) < 1.25f) return false;
            }
            return true;
        }
        bool Pick(Deployment d, out BotZone chosen, out List<ISpawnPoint> selected)
        {
            chosen = null;
            selected = null;
            float best = float.MaxValue;
            var zones = OpenZones(d);
            if (zones == null)
                return false;
            Vector3? route = null;
            try
            {
                route = ExitPosition(d.intendedExit);
            }
            catch (Exception e) { Logger.LogWarning("NOC anchor " + e.Message); }
            foreach (var z in zones)
            {
                if (!z || !Operation.MaySpawn(d.map, z.NameZone, d.state.Revenge) || z.SpawnPoints == null)
                    continue;
                foreach (var point in z.SpawnPoints)
                {
                    if (point == null || point.IsSnipeZone || point.SpawnBlocked)
                        continue;
                    float dist = Vector3.Distance(local.Position, point.Position);
                    if (dist < 15 || !NavMesh.SamplePosition(point.Position, out var near, 2f, NavMesh.AllAreas))
                        continue;
                    float cost = Math.Abs(dist - (d.state.Revenge ? 48 : 78)) + (float)dice.NextDouble() * 18;
                    if (route.HasValue)
                        cost = Vector3.Distance(near.position, route.Value) + (float)dice.NextDouble() * 16 + cost * .12f;
                    if (d.announced)
                        cost += .65f * Vector3.Distance(near.position, d.anchor);
                    if (cost >= best) continue;
                    if (!Physics.Linecast(local.Position + Vector3.up * 1.5f, near.position + Vector3.up, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                        cost += 80;
                    if (cost >= best)
                        continue;
                    var candidates = new List<ISpawnPoint> { point };
                    for (int i = 0; i < 16 && candidates.Count < 4; i++)
                    {
                        float phi = i * 2.399963f;
                        float r = 2f + .25f * i;
                        Vector3 want = near.position + new Vector3(Mathf.Cos(phi) * r, 0, Mathf.Sin(phi) * r);
                        if (!NavMesh.SamplePosition(want, out var pos, 1.3f, NavMesh.AllAreas) ||
                            Mathf.Abs(pos.position.y - near.position.y) > 1.1f ||
                            Vector3.Distance(local.Position, pos.position) < 15 ||
                            NavMesh.Raycast(near.position, pos.position, out _, NavMesh.AllAreas) ||
                            candidates.Any(p => Vector3.Distance(p.Position, pos.position) < 1.25f))
                            continue;
                        var spot = new SpawnPoint
                        {
                            Id = Guid.NewGuid().ToString(),
                            Name = "NOC-" + i,
                            Position = pos.position,
                            Rotation = point.Rotation,
                            BotZone = z,
                            Sides = point.Sides,
                            Categories = point.Categories,
                            CorePointId = point.CorePointId,
                            Infiltration = point.Infiltration,
                            Collider = point.Collider
                        };
                        candidates.Add(spot);
                    }
                    if (candidates.Count != 4)
                        continue;
                    chosen = z;
                    best = cost;
                    selected = candidates;
                }
            }
            return selected != null;
        }
        static void DeathCredit(Player __instance)
        {
            if (!local || !__instance)
                return;
            Credit(__instance, __instance.KillerId == local.ProfileId);
        }
        static void Killed(Player __instance, IPlayer __0)
        {
            if (local && __instance)
                Credit(__instance, __0?.ProfileId == local.ProfileId);
        }
        static void Credit(Player __instance, bool player)
        {
            var d = app?.mission;
            if (d == null || !d.spawned)
                return;
            var id = __instance.ProfileId;
            if (d.state.Death(id))
            {
                d.registered.Add(id);
                app.Trace(d, $"DOWN {d.state.Dead.Count}/4");
                app.Logger.LogInfo($"NOC confirmed down {d.state.Dead.Count}/4");
                if (d.state.Eliminated)
                    app.ReleaseExits(d, true);
            }
            if (app.revenge.Value && d.state.Killed(id, player && !string.IsNullOrEmpty(local?.ProfileId),app.sweepLength.Value))
            {
                app.Trace(d, "SWEEP ARMED " + d.state.Remaining);
                app.SaveProgress(d);
                app.Logger.LogInfo("NOC squad eliminated. Sweep armed for "+d.state.Remaining+" raids.");
            }
        }
    }
}
