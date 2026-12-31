using BepInEx.Configuration;
using Comfort.Common;
using EFT;
using EFT.Game.Spawning;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AI;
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
        PaRecording broadcast;
        readonly PaRecording[] sweepVoice = new PaRecording[4];
        AudioSource horn;
        PaRecording ForRaid(Operation state) => state.Revenge ? sweepVoice[state.VoiceSlot] ?? sweepVoice[0] : broadcast;
        sealed partial class Deployment
        {
            public string map, file, wait, search;
            public bool manual;
            public int wave=1;
            public HashSet<string> previousProfiles;
            public readonly AlertPlayback audio=new AlertPlayback();
            public float nextWarning;
            public BotDifficulty difficulty;
            public float start, spawn, prepareAfter, alertAt, lastAlert, nextHostility;
            public Operation state;
            public CancellationTokenSource stop = new CancellationTokenSource();
            public bool loading, ready, spawned, announced, savePending, ended;
            public float retrySaveAt;
            public CancellationTokenSource attempt;
            public int tries, kitted;
            public readonly List<Profile> profiles=new List<Profile>(4);
            public string groupId;
            public Task pendingJob;
            public float nextPlacement;
            public string phase;
            public float phaseAt, limit, preparingSince=-1;
            public bool urgent, suspended;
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
            public bool anchorSet;
            public float launchedAt, nextRegroup, nextRouteCheck;
            public bool started, partialReported;
            public PaRecording voice;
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
            string map = RaidMap();
            if (!squad.Value) { SkipDispatch(TextNoc("Отряд отключён", "Squad disabled")); return; }
            if (!Operation.Combat(map)) { SkipDispatch("Map unavailable"); return; }
            string path = ProgressPath(local.Profile);
            if (path == null) { SkipDispatch("Profile unavailable"); return; }
            var state = SweepFile.Read(path);
            state.Begin(revenge.Value);
            if (!state.Revenge && (!times.ContainsKey(map) || times[map].Value <= 0))
            {
                SkipDispatch(TextNoc("Нет таймера карты", "No map timer"));
                return;
            }
            double roll = dice.NextDouble();
            if (!Operation.Roll(state.Revenge, chance.Value, roll))
            {
                SkipDispatch($"Roll {roll*100:F2}% / chance {chance.Value:F2}%");
                return;
            }
            float seconds = state.Revenge ? Operation.Response(early.Value, late.Value, dice) : times[map].Value * 60;
            var d = new Deployment { difficulty=SelectedDifficulty(), map = map, file = path, start = enteredAt, state = state, spawn = seconds };
            d.voice = ForRaid(state);
            mission = d;
            Trace(d, state.Revenge ? $"SWEEP {state.Stage}/{state.Length}" : "NORMAL");
            Logger.LogInfo($"NOC {map} / {(state.Revenge ? "sweep" : "normal")} / T+{seconds:0}s, pending sweep raids: {state.Remaining}");
        }
        void ConfirmSweep(Deployment d)
        {
            // Run on the fourth unique confirmation, before AI, exit or render work.
            // A callback queued across a world change or death cannot spend the next raid.
            if (mission != d || d.ended || !d.spawned || !d.state.Revenge ||
                d.registered.Count != 4 || !InRaid() || !d.state.ConfirmArrival(d.registered.Count)) return;
            Trace(d, $"SWEEP ARRIVED {d.state.Stage}/{d.state.Length} / remaining {d.state.Remaining}");
            SaveProgress(d);
            Logger.LogInfo($"NOC sweep 4/4 arrived / remaining {d.state.Remaining}");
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
            Guard(StopTest);
            var d = mission;
            if (d == null) return;
            EndOperationRecord();
            mission = null; // Reject callbacks before cancelling the in-flight task.
            Guard(StopWarning);
            Guard(() => ReleaseExits(d, resume && Active && local.HealthController?.IsAlive == true));
            Guard(d.stop.Cancel);
            d.stop.Dispose();
            d.preview = null;
            d.previewZone = null;
            d.data = null;
            d.profiles.Clear();
            d.pendingJob=null;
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
        const int MaxAttempts = 3;
        const float PrepareBudget = 150;
        const float PrepareAhead = 120;
        void Phase(Deployment d, string name, float limit)
        {
            d.phase=name;
            d.phaseAt=Time.unscaledTime;
            d.limit=limit;
            Trace(d, name + " #" + d.tries);
            Logger.LogInfo($"NOC / {d.map} / T+{Time.time-d.start:F1}s / group {d.wave} / prepare {d.tries}/{MaxAttempts} / {name} / timeout {limit:0}s");
        }
        void PreparationFailed(Deployment d, string reason, bool stop=false)
        {
            d.suspended=stop || d.tries>=MaxAttempts;
            d.prepareAfter=Time.time-d.start+3;
            d.wait=$"{d.phase} / {reason} / {d.tries}/{MaxAttempts}" + (d.suspended ?
                TextNoc(" / пауза, повтор — noc_spawn"," / paused, retry via noc_spawn") :
                TextNoc(" / повтор через 3 с"," / retry in 3 s"));
            Trace(d,d.wait);
            Logger.LogWarning("NOC / "+d.map+" / "+d.wait);
        }
        void CheckPreparation(Deployment d, float t)
        {
            if (d.suspended || d.ready) return;
            bool over=d.preparingSince>=0 && Time.unscaledTime-d.preparingSince>=PrepareBudget;
            if (!over && !d.loading)
            {
                // A provider can ignore cancellation. Do not stack more work on it.
                if (d.pendingJob!=null && !d.pendingJob.IsCompleted && t>=d.prepareAfter)
                    PreparationFailed(d,"cancellation pending",true);
                return;
            }
            if (!over && (d.attempt==null || Time.unscaledTime-d.phaseAt<d.limit)) return;
            var expired=d.attempt;
            d.attempt=null; // Cancel can synchronously resume the old await.
            d.loading=false;
            if (d.data!=null) d.urgent=true;
            PreparationFailed(d,over?"150s":"timeout",over);
            if (expired!=null) { Guard(expired.Cancel); expired.Dispose(); }
        }
        static BotCreationData NewRequest(Deployment d, int count)
        {
            var group=new BotSpawnParams { ShallBeGroup=new ShallBeGroupParams(count>1,false,count) };
            return new BotCreationData(new GetProfileDataParams(EPlayerSide.Savage,WildSpawnType.pmcBot,
                d.difficulty,Math.Max(1,d.spawn),group,false));
        }
        void StartPreparation(Deployment d, float t)
        {
            if (d.preparingSince<0) d.preparingSince=Time.unscaledTime;
            var sp=Spawner();
            // A short map timer may open the preparation window before EFT has
            // attached the bot factory. Waiting here consumes no profile requests.
            if (sp==null || (d.data==null && BotFactory?.GetValue(sp)==null))
            {
                d.phase="SPAWNER";
                d.prepareAfter=t+3;
                d.wait=TextNoc("Ожидание спавнера EFT","Waiting for EFT spawner");
                return;
            }
            _=Prepare(d,sp);
        }
        async Task Prepare(Deployment d, BotSpawner sp)
        {
            d.wait=null;
            d.loading=true;
            d.tries++;
            var attempt=d.attempt=CancellationTokenSource.CreateLinkedTokenSource(d.stop.Token);
            bool Owns() => mission==d && d.attempt==attempt && !d.ended;
            try
            {
                Phase(d,"SPAWNER",15);
                using(var cancel=CancellationTokenSource.CreateLinkedTokenSource(attempt.Token,sp.GetCancelToken()))
                {
                    var token=cancel.Token;
                    void RequireCurrent()
                    {
                        token.ThrowIfCancellationRequested();
                        if (!Owns() || !Current(d)) throw new OperationCanceledException();
                        if (!ReferenceEquals(sp,Spawner())) throw new InvalidOperationException("BotSpawner changed");
                        if (Time.unscaledTime-d.preparingSince>=PrepareBudget) throw new TimeoutException("150s");
                    }
                    RequireCurrent();
                    if (!ReferenceEquals(d.spawner,sp))
                    {
                        d.spawner=sp;
                        d.profiles.Clear();
                        d.data=null;
                        d.groupId=null;
                        d.kitted=0;
                        d.urgent=false;
                    }
                    if (d.data==null)
                    {
                        // Keep every accepted ID. Retry only the unfinished slot, never a whole wave.
                        while (d.profiles.Count<4)
                        {
                            Phase(d,"PROFILE "+(d.profiles.Count+1)+"/4",45);
                            var creator=BotFactory.GetValue(sp) as IBotCreator ?? throw new InvalidOperationException("Bot creator unavailable");
                            var job=creator.GenerateProfile(NewRequest(d,1),token,true);
                            d.pendingJob=job;
                            var profile=await job;
                            RequireCurrent();
                            d.pendingJob=null;
                            if (profile==null || string.IsNullOrWhiteSpace(profile.Id) || profile.Id==local.ProfileId ||
                                d.previousProfiles?.Contains(profile.Id)==true || d.profiles.Any(p=>p.Id==profile.Id))
                                throw new InvalidOperationException("Need four unique profiles");
                            d.profiles.Add(profile);
                        }
                        d.groupId ??= Singleton<ItemFactory>.Instance.NextId.ToString();
                        while (d.kitted<4)
                        {
                            Phase(d,"KIT "+(d.kitted+1)+"/4",30);
                            Fixtures.Apply(d.profiles[d.kitted],d.kitted,d.groupId,d.difficulty);
                            d.kitted++;
                        }
                        // Only the final data set is passed to the spawner, as one squad.
                        var group=NewRequest(d,4);
                        group.AddProfiles(new List<Profile>(d.profiles));
                        if (group.Profiles?.Count!=4 || group.Profiles.Select(p=>p.Id).Distinct().Count()!=4)
                            throw new InvalidOperationException("Invalid group roster");
                        d.data=group;
                    }
                    var batch=d.data;
                    Phase(d,"RESOURCES",30);
                    var resources=batch.Profiles.SelectMany(p=>p.GetAllPrefabPaths(false)).Distinct().ToArray();
                    var factory=Singleton<ObjectsFactory>.Instance ?? throw new InvalidOperationException("No ObjectsFactory");
                    Phase(d,"POOL "+resources.Length+(d.urgent?" Immediate":" General"),65);
                    var load=factory.LoadBundlesAndCreatePools(ObjectsFactory.PoolsCategory.Raid,
                        ObjectsFactory.AssemblyType.Local,resources,
                        d.urgent ? Diz.Jobs.JobYieldPriority.Immediate : Diz.Jobs.JobYieldPriority.General,null,token);
                    d.pendingJob=load;
                    await load;
                    RequireCurrent();
                    d.pendingJob=null;
                    d.state.Roster.UnionWith(batch.Profiles.Select(x=>x.Id));
                    for(int i=0;i<4;i++) d.roles[batch.Profiles[i].Id]=i;
                    d.ready=true;
                    d.profiles.Clear();
                    Trace(d,"READY 4/4");
                    Logger.LogInfo($"NOC ready: four profiles, four kits, 40 grenades / T+{Time.time-d.start:F1}s / prepared in {Time.unscaledTime-d.preparingSince:F1}s");
                }
            }
            catch(Exception e)
            {
                if (Owns())
                {
                    if (d.data!=null) d.urgent=true;
                    PreparationFailed(d,e.GetBaseException().Message,Time.unscaledTime-d.preparingSince>=PrepareBudget);
                    Logger.LogWarning("NOC prepare: "+e);
                }
            }
            finally
            {
                if (d.attempt==attempt)
                {
                    d.attempt=null;
                    d.pendingJob=null;
                    d.loading=false;
                    attempt.Dispose();
                }
            }
        }
        void TickOperation()
        {
            TickTest();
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
                SkipDispatch("Cancelled / player or squad unavailable");
                LeaveOperation();
                return;
            }

            float t = Time.time - d.start;
            if (!d.manual && !d.state.Revenge && !d.announced)
            {
                d.spawn = times[d.map].Value * 60;
                if (d.spawn <= 0)
                {
                    SkipDispatch("Timer off");
                    LeaveOperation();
                    return;
                }
            }
            if (d.ready && !ReferenceEquals(d.spawner,Spawner()))
            {
                // A cached group must never be submitted to a retired spawner.
                d.ready=false;
                d.data=null;
                d.preview=null;
                d.previewZone=null;
                d.state.Roster.Clear();
                d.roles.Clear();
                d.preparingSince=-1;
                d.spawner=null;
                PreparationFailed(d,"BotSpawner changed");
            }
            CheckPreparation(d,t);
            bool requested=announcement.Value && loudness.Value>0;
            float ahead=requested ? Math.Max(lead.Value,d.voice!=null ? d.voice.Duration+.4f : 14f) : 0;
            if (!d.suspended && !d.ready && !d.loading && t>=Math.Max(d.prepareAfter,d.spawn-ahead-PrepareAhead))
                StartPreparation(d,t);

            // The warning has its own clock. Profile, pool and placement waits cannot
            // starve it. Do not announce an already abandoned automatic request.
            if (!d.announced && !d.suspended && t>=d.spawn-ahead)
            {
                d.intendedExit=PlanExit();
                d.alertAt=t;
                d.lastAlert=Math.Max(d.spawn,t);
                if (d.ready)
                {
                    try
                    {
                        if (Pick(d,out d.previewZone,out d.preview))
                        {
                            d.anchor=d.preview[0].Position;
                            d.anchorSet=true;
                            Trace(d,"PLANNED / "+(d.intendedExit??"native"));
                        }
                        else
                        {
                            d.nextPlacement=t+5;
                            AwaitPositions(d);
                        }
                    }
                    catch(Exception e)
                    {
                        d.preview=null;
                        Logger.LogWarning("NOC preview: "+e.Message);
                    }
                }
                d.announced=true;
                if (requested) StartWarning(d,t);
                else
                {
                    StopTest();
                    AlertNote(d,announcement.Value?"MUTED":"OFF",true);
                }
            }
            if (!d.announced) return;
            MonitorAlert(d,t);
            if (!d.ready || d.suspended || d.audio.checking || t<d.nextPlacement || t<d.lastAlert ||
                (paTest==null && pa && pa.isPlaying && t<d.lastAlert+3)) return;
            var zone = d.previewZone;
            var points = d.preview;
            d.previewZone = null;
            d.preview = null;
            bool lostRoute = d.intendedExit != null && !RouteAvailable(d.intendedExit);
            if (lostRoute) d.intendedExit = PlanExit();
            bool reuse = !lostRoute && ValidPlan(d, zone, points);
            if (!reuse && !Pick(d, out zone, out points))
            {
                d.nextPlacement = t + 5;
                AwaitPositions(d);
                return;
            }
            // One group through the game's normal spawner, never four independent waves.
            d.wait = null;
            d.anchor = points[0].Position;
            d.launchedAt = Time.time;
            d.spawned = true;
            Trace(d, reuse ? "DISPATCH / cached" : "DISPATCH / reselected");
            // Once submitted, a delayed callback may still register a bot. Never resubmit the batch.
            try { d.spawner.SpawnBotsInZoneOnPositions(points, zone, d.data, bot => Joined(d, bot)); }
            catch (Exception e) { d.wait = "SPAWNER ERROR / " + e.Message; Trace(d, d.wait); throw; }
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
            if (zones == null || zones.Length == 0) { d.search = "zones=0"; return false; }
            int eligible = 0, anchors = 0, navigable = 0;
            Vector3? route = null;
            try
            {
                route = ExitPosition(d.intendedExit);
            }
            catch (Exception e) { Logger.LogWarning("NOC anchor " + e.Message); }
            foreach (var z in zones)
            {
                if (!z || !Operation.MaySpawn(d.map, z.NameZone, d.state.Revenge || d.manual) || z.SpawnPoints == null)
                    continue;
                eligible++;
                foreach (var point in z.SpawnPoints)
                {
                    if (point == null || point.IsSnipeZone || point.SpawnBlocked)
                        continue;
                    anchors++;
                    float dist = Vector3.Distance(local.Position, point.Position);
                    if (dist < 15 || !NavMesh.SamplePosition(point.Position, out var near, 2f, NavMesh.AllAreas))
                        continue;
                    navigable++;
                    float cost = Math.Abs(dist - (d.state.Revenge ? 48 : 78)) + (float)dice.NextDouble() * 18;
                    if (route.HasValue)
                        cost = Vector3.Distance(near.position, route.Value) + (float)dice.NextDouble() * 16 + cost * .12f;
                    if (d.announced && d.anchorSet)
                        cost += .65f * Vector3.Distance(near.position, d.anchor);
                    if (cost >= best) continue;
                    if (!Physics.Linecast(local.Position + Vector3.up * 1.5f, near.position + Vector3.up, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                        cost += 80;
                    if (cost >= best)
                        continue;
                    var candidates = new List<ISpawnPoint> { point };
                    // Include a second, tighter fan for narrow corridors (Labs).
                    for (int i = 0; i < 32 && candidates.Count < 4; i++)
                    {
                        float phi = i * 2.399963f;
                        float r = i < 16 ? 2f + .25f * i : 1.5f + .55f * (i % 5);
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
            if (selected == null)
                d.search = $"zones={eligible}/{zones.Length} anchors={anchors} nav={navigable}";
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
                // Death can arrive before the spawner's join callback.
                if (d.registered.Add(id)) app.ConfirmSweep(d);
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
