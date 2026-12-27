// Stand-ins for the boundaries only. Round and Salvo compile directly from Client/PortHooks.cs.
using Nocturne;
using EFT.InventoryLogic;
using EFT;
using UnityEngine;
using V=System.Numerics.Vector3;
namespace UnityEngine
{
    public record struct Vector3(V v){
        public Vector3 normalized=>new(V.Normalize(v));
    }
    public struct Quaternion{
        public static Quaternion FromToRotation(Vector3 a,Vector3 b){
            if(V.Distance(a.v,b.v)>.0001f)throw new NotSupportedException("Fixture base direction");
            return default;
        }
        public static Vector3 operator*(Quaternion q,Vector3 v)=>v;
    }
    public class Transform {
        public Vector3 forward=new(V.UnitZ),position;
        public Transform transform=>this;
        public static implicit operator bool(Transform p)=>p!=null;
    }
}
namespace EFT.InventoryLogic
{
    public interface IWeapon{}
    public sealed class Weapon:IWeapon{
        public string Id="fixture";
        public Magazine mag=new();
        public Magazine GetCurrentMagazine()=>mag;
    }
    public sealed class Launcher:IWeapon{}
    public sealed class Magazine{
        public string Id="fixtureMag";
        public Magazine Cartridges=>this;
        public int Count=700;
    }
    public record Ammo(string StringTemplateId);
}
namespace EFT
{
    public class Player
    {
        public FirearmController HandsController=new();
        public class FirearmController
        {
            public Weapon Weapon=new();
            public bool LauncherMode;
            public bool IsInLauncherMode()=>LauncherMode;
            public List<(IWeapon w,Ammo a,V pos,V dir)> events=new();
            public void InitiateShot(IWeapon weapon,Ammo ammo,Vector3 position,Vector3 direction,Vector3 muzzle,int chamber,float heat){
                if(events.Count>55)throw new Exception("recursive salvo");
                Plugin.Before(this,weapon,ref ammo,out bool state);
                events.Add((weapon,ammo,position.v,direction.v));
                Plugin.After(this,weapon,ammo,direction,state,true);
            }
        }
    }
}
namespace Nocturne
{
    public partial class Plugin
    {
        public static bool Active=true;
        static Player local=new();
        public static Plugin app;
        public static implicit operator bool(Plugin o)=>o!=null;
        static bool Mine(Weapon w)=>Active&&app.current==w;
        [ThreadStatic] static bool secondary;
        public Weapon current=>local.HandsController.Weapon;
        public static Player.FirearmController Fc=>local.HandsController;
        public Rack equipped;
        public Cycle cycle=new();
        class Port{public IWeapon source;public Transform tip;public Pulse pulse;public bool quiet=false;}
        class Pulse{public void Fire(int n){app.fx++;}}
        public int fx,warnings;
        Pulse NewPulse(Transform t,bool gl)=>new Pulse();
        public void LogWarning(string message){warnings++;}
        public Plugin Logger=>this;
        public bool Value=>true;
        public Plugin effects=>this;
        public bool reportedPort;
        class Entry{public int capacity=3;}
        Dictionary<string,Entry> catalog=new();
        int[] schedule=new int[Rack.Limit];
        public Transform rack=new();
        Port[] ports=new Port[Rack.Limit];
        static readonly System.Reflection.MethodInfo native=typeof(Player.FirearmController).GetMethod("InitiateShot");
        static object Virtual(string tpl)=>tpl==new string('f',24)?throw new ArgumentException():new Ammo(tpl);
        public static void Before(Player.FirearmController f,IWeapon w,ref Ammo a,out bool state)=>Round(f,w,ref a,out state);
        public static void After(Player.FirearmController f,IWeapon w,Ammo a,Vector3 d,bool s,bool ran)=>Salvo(f,w,a,d,s,ran);
        public static void Setup(Rack r,Rig rig){
            local=new Player();app=new Plugin{equipped=r};
            for(int i=0;i<r.parts.Count;i++){
                var p=r.parts[i];app.catalog[p.tpl]=new Entry();
                var shape=rig.nodes[i+1];
                if(p.Emits)app.ports[i]=new Port{source=p.kind==7?new Launcher():app.current,tip=new Transform{position=new Vector3(shape.Tip),forward=new Vector3(shape.Direction)}};
            }
        }
        public static void Fire(){
            Fc.events.Clear();app.fx=0;
            Fc.InitiateShot(Fc.Weapon,new Ammo("original"),new Vector3(default),new Vector3(V.UnitZ),new Vector3(default),0,0);
            Fc.Weapon.mag.Count--;
        }
    }
}
