// Console doubles for the game / Unity / BepInEx boundary of the actual DeskRuntime.cs.
using BepInEx.Configuration;
using EFT;
using EFT.InputSystem;
using EFT.InventoryLogic;
using UnityEngine;
namespace BepInEx.Configuration
{
    class ConfigDescription(string text,object range) {public object Range=range;public string Text=text;}
    class AcceptableValueRange<T>(T min,T max){public T Min=min,Max=max;}
    abstract class ConfigEntryBase{public abstract object BoxedValue{get;set;}}
    class ConfigEntry<T>(T initial):ConfigEntryBase{
        public T Value=initial;
        public override object BoxedValue{get=>Value;set=>Value=(T)value;}
    }
    class Configuration{
        public bool Fail,SaveOnConfigSet=true;
        public int Count;
        public ConfigEntry<T> Bind<T>(string group,string key,T val,object hint)=>new(val);
        public void Save(){if(Fail)throw new IOException();Count++;}
    }
}
namespace UnityEngine
{
    public class Obj{public static void Destroy(Obj value){} public static implicit operator bool(Obj o)=>o!=null;}
    class GameObject:Obj{public bool live;public T AddComponent<T>() where T:new()=>new T();public void SetActive(bool v)=>live=v;}
    class AudioClip:Obj{public AudioClip CreateClip()=>this;}
    class AudioSource:Obj{
        public float volume,spatialBlend; public bool playOnAwake,isPlaying;
        public AudioClip clip;
        public void Play()=>isPlaying=true;
        public void Stop()=>isPlaying=false;
    }
    enum KeyCode{None,Insert,Escape,T,RightBracket}
    enum CursorLockMode{None,Locked}
    static class Cursor{public static bool visible;public static CursorLockMode lockState;}
    static class Time{public static float unscaledTime;}
    static class Input{public static KeyCode next;public static bool GetKeyDown(KeyCode k)=>k==next;}
}
namespace Comfort.Common{static class Singleton<T> where T:new(){public static T Instance=new T();}}
namespace EFT.InputSystem{
    class InputNode{}
    enum ECursorResult{ShowCursor,Lock}
    enum ECommand{Shoot,EndShooting,StopTalk,ReleaseTactical,Move,Interact}
}
namespace EFT.Trading{interface IProfileSession{Profile Profile{get;}}}
namespace EFT.UI{class TarkovApplication:Trading.IProfileSession{public Profile Profile{get;set;}=new();public object GetClientBackEndSession()=>this;}}
namespace EFT.InventoryLogic{
    enum EquipmentSlot{Headwear,ArmorVest}
    class Item{
        public string Id="",StringTemplateId="";
        public Dictionary<EquipmentSlot,Slot> Slots=new();
        public List<Item> Contents=new();
        public Slot GetSlot(EquipmentSlot slot)=>Slots.GetValueOrDefault(slot);
    }
    class Slot(Item item){public Item ContainedItem=item;}
    class Inventory{public Item Stash=new(),Equipment=new();}
    static class ItemExtensions{
        public static IEnumerable<Item> GetAllItems(Item it)=>it.Contents;
        public static string Localized(this string s)=>s;
    }
    class Weapon:Item{public Weapon Template=>this;public string ShortNameLocalizationKey=>Id;}
}
namespace EFT{
    class PlayerOwner{}
    class Profile{public Inventory Inventory=new();public string AccountId="one";}
    class Player:Obj{
        public Profile Profile=new();
        public Inventory Inventory=>Profile.Inventory;
        public bool IsInventoryOpened=false;
        public class FirearmController{
            public bool Pressed=true;
            public void SetTriggerPressed(bool v)=>Pressed=v;
        }
        public object HandsController=new FirearmController();
    }
}
enum BotDifficulty{easy,normal,hard,impossible}
namespace Nocturne{
    static class Condition{
        public static string Helmet="helmet",Chest="chest";
        public static int Read(Item part)=>int.Parse(part.Id);
        public static Slot Zone(Item carrier,int zone,bool liner)=>new(new Item{Id=(zone+(liner?100:0)).ToString()});
    }
    static class Rack{public static bool Key(string k)=>k.Length>0;}
    static class Logger{public static void LogWarning(string s){}public static void LogError(Exception e)=>throw e;}
    public partial class Plugin:Obj
    {
        static Plugin app;
        static Player local;
        static bool Active=>local;
        static bool Russian=true,Top=false,Legs=false;
        readonly GameObject gameObject=new();
        GameObject veil;
        public void EnsureVeil()=>veil??=new();
        AudioSource pa=new(),horn=new();
        AudioClip broadcast=new();
        AudioClip[] sweepVoice={new()};
        readonly Configuration Config=new();
        ConfigEntry<bool> god=new(false),thermal=new(true),wear=new(false),manual=new(true),effects=new(true),
            squad=new(true),regroup=new(true),lockExits=new(true),revenge=new(true),announcement=new(true),spatial=new(true),twisted=new(false);
        ConfigEntry<float> lead=new(12),loudness=new(.65f),chance=new(100),range=new(1200);
        ConfigEntry<int> early=new(300),late=new(480),rayBudget=new(960);
        ConfigEntry<KeyCode> lightKey=new(KeyCode.T),opticKey=new(KeyCode.RightBracket);
        Dictionary<string,ConfigEntry<float>> times=Operation.Normal.ToDictionary(p=>p.Key,p=>new ConfigEntry<float>(p.Value));
        class Mission{public string file;public Operation state;}
        Mission mission;
        class MockFusion{public int UsedRays=>31;}
        readonly MockFusion fusion=new();
        public string folder;
        string ProgressPath(Profile profile)=>profile==null?null:Path.Combine(folder,profile.AccountId+".txt");
        Weapon editing;
        bool ru;
        bool testExperimental;
        void OpenExperiment(Weapon w){testExperimental=true;editing=w;}
        void Open(Weapon w){testExperimental=false;editing=w;}
        void Close()=>editing=null;
        void ClearPanel(){}
        void InvalidatePanel(){}
        void Hook(Type t,string name,string method){}
    }
}

namespace SPT.Common.Http{
    public static class RequestHandler{
        public static int Calls;
        public static TaskCompletionSource<string> Result;
        public static Task<string> PostJsonAsync(string path,string json){
            if(path!="/nocturne/kit" || !Guid.TryParseExact(System.Text.Json.JsonDocument.Parse(json).RootElement.GetProperty("click").GetString(),"N",out _))throw new Exception("payload");
            Calls++;Result=new();return Result.Task;
        }
    }
}
