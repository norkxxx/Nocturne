// Engine boundary only. The production hooks, scheduler, route selection and patrol are linked unchanged.
using System.Reflection;
using BepInEx.Configuration;
using EFT;
using EFT.Game.Spawning;
using EFT.Interactive;
using UnityEngine;
using Comfort.Common;
namespace BepInEx.Configuration { public class ConfigEntry<T>(T value){ public T Value = value; } }
namespace Comfort.Common { public static class Singleton<T> { public static T Instance; } }
namespace HarmonyLib {
    public static class AccessTools {
        public static FieldInfo Field(Type t,string name)=>t.GetField(name);
        public static PropertyInfo Property(Type t,string name)=>t.GetProperty(name);
    }
}
namespace UnityEngine {
    public class Object {
        public static implicit operator bool(Object o)=>o!=null && !o.destroyed;
        public bool destroyed;
        public static void Destroy(Object o){o.destroyed=true;}
        public static void Destroy(GameObject o){o.activeInHierarchy=false;}
        public static T FindObjectOfType<T>()=>Singleton<T>.Instance;
        public Transform transform=new();
        public GameObject gameObject=new();
    }
    public class Transform {public Vector3 position; public void SetParent(Transform parent,bool world){}}
    public class GameObject {
        public bool activeInHierarchy=true;
        public Transform transform=new();
        public GameObject(string name=""){}
        public T AddComponent<T>() where T:new()=>new T();
    }
    public static class AudioListener {public static float volume=1;public static bool pause=false;}
    public class Collider:Object {public bool enabled=true;public Bounds bounds=new();}
    public class Bounds {public Vector3 center;public float SqrDistance(Vector3 p)=>MathF.Pow(Vector3.Distance(center,p),2);}
    public static class Time {public static float time;public static float unscaledTime=>time;}
    public class AudioClip:Object {
        public static int invalidCreates;
        public int samples,channels,frequency;
        public float[] data;
        public float length=>frequency>0?(float)samples/frequency:0;
        public static AudioClip Create(string name,int count,int channels,int hz,bool stream){
            var clip=new AudioClip{samples=count,channels=channels,frequency=hz};
            if(invalidCreates>0){invalidCreates--;clip.samples=0;}
            return clip;
        }
        public bool SetData(float[] buffer,int offset){data=buffer;return true;}
    }
    public class AudioSource:Object {
        public bool isPlaying,enabled=true,mute,loop,playOnAwake,bypassEffects,bypassReverbZones,isVirtual=false;
        public int priority;
        public float pitch,spatialBlend,dopplerLevel;
        float start;
        public bool stalled=false;
        public int timeSamples=>isPlaying && !stalled?(int)((Time.time-start)*24000):0;
        public float volume;
        public int played;
        public AudioClip clip;
        public void Stop()=>isPlaying=false;
        public void Play(){played++;start=Time.time;isPlaying=true;}
        public void PlayDelayed(float delay)=>Play();
    }
    public record struct Vector3(float x,float y,float z){
        public static Vector3 up=>new(0,1,0);
        public static Vector3 operator-(Vector3 a,Vector3 b)=>new(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator+(Vector3 a,Vector3 b)=>new(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator*(Vector3 a,float f)=>new(a.x*f,a.y*f,a.z*f);
        public static float Distance(Vector3 a,Vector3 b){var v=a-b;return MathF.Sqrt(v.x*v.x+v.y*v.y+v.z*v.z);}
        public static Vector3 ClampMagnitude(Vector3 a,float f)=>Distance(a,default)>f?a*(f/Distance(a,default)):a;
    }
    public static class Mathf {public static float Cos(float t)=>MathF.Cos(t);public static float Sin(float t)=>MathF.Sin(t);public static float Abs(float x)=>MathF.Abs(x);}
    public enum QueryTriggerInteraction{Ignore}
    public static class Physics{
        public const int DefaultRaycastLayers=1;
        public static int calls;
        public static bool Linecast(Vector3 a,Vector3 b,int c,QueryTriggerInteraction d){calls++;return true;}
    }
}
namespace UnityEngine.AI {
    public struct NavMeshHit {public Vector3 position;}
    public static class NavMesh {
        public const int AllAreas=-1;
        public static bool accessible=true;
        public static int samples;
        public static bool SamplePosition(Vector3 p,out NavMeshHit hit,float d,int flags){samples++;hit=new(){position=p};return accessible;}
        public static bool Raycast(Vector3 a,Vector3 b,out NavMeshHit hit,int flags){hit=default;return false;}
    }
}
namespace EFT.Game.Spawning {
    public interface ISpawnPoint {
        string Id {get;} Vector3 Position {get;} bool SpawnBlocked {get;} bool IsSnipeZone {get;}
        int Rotation {get;} int Sides {get;} int Categories {get;} int CorePointId {get;} string Infiltration {get;} Collider Collider {get;}
    }
    public class SpawnPoint:ISpawnPoint {
        public string Id {get;set;} public Vector3 Position {get;set;} public bool SpawnBlocked {get;set;} public bool IsSnipeZone {get;set;}
        public int Rotation {get;set;} public int Sides {get;set;} public int Categories {get;set;} public int CorePointId {get;set;}
        public string Infiltration {get;set;} public Collider Collider {get;set;}
        public string Name; public BotZone BotZone;
    }
}
namespace Diz.Jobs {
    public delegate void YieldDelegate();
    public static class JobYieldPriority {
        public static YieldDelegate General {get;} = () => {};
        public static YieldDelegate Immediate {get;} = () => {};
        public static void Priority(YieldDelegate priority) {
            if (priority != General && priority != Immediate) throw new NotImplementedException("JobYieldPriority.Priority");
        }
    }
}
namespace EFT {
    public interface IPlayer {string ProfileId {get;}}
    public class PlayerBody:UnityEngine.Object {}
    public class Player:UnityEngine.Object,IPlayer {
        public bool IsYourPlayer,IsAI;
        public HealthSystem.ActiveHealthController ActiveHealthController=new();
        public InventoryLogic.InventoryEquipment Equipment=new();
        public Profile Profile=new();
        public string ProfileId=>Profile.Id;
        public string Location,KillerId;
        public Health HealthController=new();
        public Vector3 Position;
        public ExfiltrationPoint ExfiltrationPoint;
        public PlayerBody PlayerBody=new();
        public AI AIData;
    }
    public class AI { public BotOwner BotOwner; }
    public class Health {public bool IsAlive=true;}
    public class Profile {
        public string Id,Nickname;
        public string[] GetAllPrefabPaths(bool flag)=>["kit"];
    }
    public class HideoutPlayer:Player{}
    public class HideoutGameWorld:GameWorld{}
    public class GameWorld:UnityEngine.Object {
        public Player MainPlayer;
        public string LocationId;
        public Controller ExfiltrationController=new();
        public List<Player> AllAlivePlayersList=new();
    }
    public class Controller {
        public ExfiltrationPoint[] points=[];
        public int cancelled;
        public void CancelExtractionForPlayer(Player p)=>cancelled++;
        public Func<ExfiltrationPoint,bool> filter;
        public ExfiltrationPoint[] EligiblePoints(Profile p)=>filter==null?points:points.Where(filter).ToArray();
    }
    public class BotZone:UnityEngine.Object {
        public string NameZone;
        public List<ISpawnPoint> SpawnPoints=new();
    }
    public enum BotDifficulty {hard}
    public enum EPlayerSide {Savage}
    public enum WildSpawnType {pmcBot}
    public enum EBotEnemyCause {initial}
    public interface ITokenGetter {CancellationToken GetCancelToken();}
    public class IBotCreator {
        public BotSpawner owner;
        public int attempts, individual, index;
        public Func<int,Task<Profile>> provider;
        public CancellationToken token;
        public TaskCompletionSource<Profile> stuck=null;
        public Task<Profile> GenerateProfile(BotCreationData data,CancellationToken cancel,bool take) {
            if (!take) throw new Exception("consume profiles");
            token=cancel;
            if(data.request.group.ShallBeGroup.size!=1)throw new Exception("Expect one profile per request");
            individual++;
            if(provider!=null)return provider(individual);
            if(stuck!=null)return stuck.Task;
            return Task.FromResult(owner.data.Profiles[index++%4]);
        }
    }
    public class IBotGame {public BotsController BotsController=new();}
    public class BotsController {public BotSpawner BotSpawner;}
    public class BotSpawnParams {public ShallBeGroupParams ShallBeGroup;}
    public record ShallBeGroupParams(bool a,bool b,int size);
    public record GetProfileDataParams(EPlayerSide side,WildSpawnType type,BotDifficulty level,float spawn,BotSpawnParams group,bool flag);
    public class ItemFactory {public int NextId=>10;}
    public class ObjectsFactory {
        public enum PoolsCategory {Raid}
        public enum AssemblyType {Local}
        public int Loads;
        public CancellationToken token;
        public bool urgent;
        public TaskCompletionSource stuck=null;
        public Task LoadBundlesAndCreatePools(PoolsCategory a, AssemblyType b,string[] paths,Diz.Jobs.YieldDelegate yield,object progress,CancellationToken cancel) {
            cancel.ThrowIfCancellationRequested();
            Diz.Jobs.JobYieldPriority.Priority(yield);
            token=cancel;
            urgent=yield==Diz.Jobs.JobYieldPriority.Immediate;
            Loads++;
            if(stuck!=null)return stuck.Task;
            return Task.CompletedTask;
        }
    }
    public class BotCreationData {
        public List<Profile> Profiles=new();
        public BotCreationData() {}
        public GetProfileDataParams request;
        public BotCreationData(GetProfileDataParams req) {request=req;}
        public void AddProfiles(List<Profile> list){Profiles.AddRange(list);}
        public static Task<BotCreationData> Create(GetProfileDataParams req,IBotCreator creator,int n,ITokenGetter gate){
            creator.attempts++;
            creator.token=gate.GetCancelToken();
            var sp=creator.owner;
            if (n!=4 || !req.group.ShallBeGroup.a || req.group.ShallBeGroup.size!=4) throw new Exception("batch");
            return sp.pending?.Task??Task.FromResult(sp.data);
        }
    }
    public class BotSpawner {
        public BotZone[] _openedZones=[],_allBotZones=[];
        public IBotCreator _botCreator=new();
        public BotSpawner(){_botCreator.owner=this;}
        public TaskCompletionSource<BotCreationData> pending;
        public BotCreationData data=new();
        public int calls;
        public Action<BotOwner> callback;
        public List<ISpawnPoint> points;
        public CancellationToken GetCancelToken()=>CancellationToken.None;
        public void SpawnBotsInZoneOnPositions(List<ISpawnPoint> p,BotZone z,BotCreationData d,Action<BotOwner> onJoin){
            if (!d.request.group.ShallBeGroup.a || d.request.group.ShallBeGroup.size!=4 || !d.Profiles.SequenceEqual(data.Profiles) || p.Count!=4) throw new Exception("dispatch");
            points=p;callback=onJoin;calls++;
        }
    }
    public class BotsGroup {
        public List<BotOwner> members=new();
        public int MembersCount=>members.Count;
        public BotOwner Member(int i)=>members[i];
        public bool Locked;
        public void Lock()=>Locked=true;
        public HashSet<Player> enemies=new(),friends=new();
        public int checks;
        public bool IsEnemy(Player p){checks++;return enemies.Contains(p);}
        public bool IsAlly(Player p)=>friends.Contains(p);
        public void AddEnemy(Player p,EBotEnemyCause c)=>enemies.Add(p);
        public void RemoveEnemy(Player p,EBotEnemyCause c)=>enemies.Remove(p);
        public void RemoveAlly(BotOwner b)=>friends.Remove(b.GetPlayer);
        public void AddAlly(Player p)=>friends.Add(p);
    }
    public class Light {public bool IsEnable=true;public void TurnOff(bool a,bool b)=>IsEnable=false;}
    public class Movement {public bool Pause,IsMoving;public Vector3 RealDestPoint;}
    public class Memory {public bool IsUnderFire;public Goal GoalEnemy;}
    public class Goal {public bool IsVisible;}
    public class BotOwner:UnityEngine.Object {
        public Profile Profile=>GetPlayer.Profile;
        public Player GetPlayer;
        public BotsGroup BotsGroup;
        public Light BotLight=new();
        public bool IsDead;
        public Movement Mover=new();
        public Memory Memory=new();
        public Vector3 Position=>GetPlayer.Position;
        public void GoToPoint(Vector3 p,bool a,float f,bool b,bool c,bool d,bool e,bool g){Mover.RealDestPoint=p;Mover.IsMoving=true;}
    }
}
namespace EFT.Interactive {
    public enum EExfiltrationType{Individual,Shared}
    public enum EExfiltrationStatus {RegularMode,Hidden,NotPresent,Countdown,UncompleteRequirements}
    public enum ERequirementState {None,WorldEvent,Empty,EmptyOrSize,Payment}
    public class Settings {public string Name;public EExfiltrationType ExfiltrationType;}
    public class RequirementType {public ERequirementState Requirement;}
    public class ExfiltrationPoint:UnityEngine.Object {
        public Settings Settings=new();
        public EExfiltrationStatus Status;
        public RequirementType[] Requirements;
        public Collider box=new();
        public T GetComponent<T>() where T:class=>box as T;
        public int enter,exit;
        public void OnPlayerEnter(Player actor)=>enter++;
        public void OnPlayerExit(Player actor)=>exit++;
    }
}
namespace EFT.Interactive.SecretExfiltrations {public class SecretExfiltrationPoint:ExfiltrationPoint{}}
namespace EFT.Communications {public enum ENotificationDurationType{Default,Long}}
namespace EFT.UI {
    public static class NotificationManager {
        public static int calls;
        public static void DisplayWarningNotification(string msg,Communications.ENotificationDurationType duration)=>calls++;
    }
}
namespace EFT.UI.BattleTimer {
    public class Label {public string text {get;set;}}
    public class ExitTimerPanel:UnityEngine.Object {
        public ExfiltrationPoint _point;
        public Label _pointName=new(),_pointStatusLabel=new();
        public bool _visited;
        public void ForceLockedStatus()=>_visited=true;
        public void UpdateVisitedStatus(){}
        public void RedrawCurrentVisitedStatus(){}
    }
    public class ExtractionTimersPanel:UnityEngine.Object {
        public ExitTimerPanel[] rows=[];
        public T[] GetComponentsInChildren<T>(bool hidden)=>rows.Cast<T>().ToArray();
        public void ShowTimer(bool a,bool b){}
    }
}
namespace Nocturne {
    public static class Fixtures {
        public static Action<int> Before;
        public static void Apply(Profile p,int slot,string group,BotDifficulty difficulty){Before?.Invoke(slot);}
    }
    public class Sink {
        public int errors;
        public void LogError(object m){errors++;}
        public void LogWarning(object m){}
        public void LogInfo(object m){}
        public void Dispose(){}
    }
    public partial class Plugin:UnityEngine.Object {
        string Media(string name)=>Path.Combine(root,name);
        void StopAudition(){}
        static readonly PaRecording testVoice=new PaRecording(new float[9*8000],1,8000);
        static Plugin app;
        static Player local;
        static GameWorld world;
        static bool Active=>app && local && local.IsYourPlayer;
        const bool Russian=true;
        readonly Sink Logger=new(),fusion=new();
        readonly List<int> cycles=new();
        readonly ConfigEntry<float> patrolSeconds=new(.5f);
        readonly ConfigEntry<int> sweepLength=new(3);
        bool protect,shirtOn,before,recording,failModel;
        float retry,operationRetry,modelRetry;
        int runs,ends;
        static string root;
        static string ProgressPath(Profile profile)=>Path.Combine(root,profile.Id+".txt");
        BotDifficulty SelectedDifficulty()=>BotDifficulty.hard;
        static void Refit(object body){}
        void HideDesk(){}
        void ResetMetrics(){}
        void BeginRun(){runs++;timeline.Reset();}
        void EndRun(){ends++;}
        void ClearModel(){if(failModel)throw new IOException();}
        void Close(){}
        void ClearDrawings(){}
        bool Cleared=>!protect&&!shirtOn&&!recording&&!before&&retry==0&&operationRetry==0&&modelRetry==0;
    }
}
namespace EFT.UI {
    public static class ConsoleScreen {
        public class TestProcessor {
            public Dictionary<string,Action> Commands = new();
            public Action RegisterCommand(string name, Action fn, string description) {
                Commands.Add(name,fn);
                return () => Commands.Remove(name);
            }
        }
        public static TestProcessor Processor;
        public static string Last;
        public static void Log(string message) => Last=message;
    }
}
