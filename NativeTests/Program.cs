using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using Comfort.Common;

namespace UnityEngine { static class Time { public static float unscaledTime; } }
namespace HarmonyLib {
    class HarmonyMethod { public HarmonyMethod(Type t,string id){} }
    static class AccessTools {
        public static System.Reflection.MethodInfo[] GetDeclaredMethods(Type t)=>t.GetMethods();
        public static System.Reflection.PropertyInfo Property(Type t,string n)=>t.GetProperty(n);
    }
}
namespace Comfort.Common { static class Singleton<T> { public static T Instance; } }
namespace EFT {
    record struct MongoID(int value);
    class ItemFactory {
        public Dictionary<MongoID,ItemTemplate> ItemTemplates=new();
        public Item[] parts;
        public Item[] CreateAllModsEver()=>parts;
    }
}
namespace EFT.InventoryLogic {
    class EditBuildManipulation {}
    class ItemTemplate { public bool QuestItem; }
    class ModTemplate:ItemTemplate {}
    class AmmoTemplate:ItemTemplate {}
    class ItemFilter { public MongoID[] Filter,ExcludedFilter; }
    class ItemAddress { public Slot Container; }
    class Item {
        public string Id=Guid.NewGuid().ToString("N").Substring(0,24),StringTemplateId="regular";
        public ItemTemplate Template=new();
        public bool QuestItem=>Template.QuestItem;
        public ItemAddress CurrentAddress;
    }
    class Ammo:Item {
        public string Caliber;
        public bool IsUsed;
        public Ammo(string caliber){Caliber=caliber;Template=new AmmoTemplate();}
    }
    class Slot {
        public string ID; public bool Locked,Deleted;
        public Item ParentItem,ContainedItem;
        public Slot(CompoundItem p,string slot,Item x=null) {
            ID=slot;ParentItem=p;ContainedItem=x;
            if(x!=null)x.CurrentAddress=new ItemAddress{Container=this};
            p.Slots=p.Slots.Append(this).ToArray();
        }
    }
    class CompoundItem:Item { public Slot[] Slots=Array.Empty<Slot>(); }
    class Mod:CompoundItem { public Mod(){Template=new ModTemplate();} }
    class Launcher:Mod{}
    class Stack { public ItemFilter[] Filters={new()}; }
    class Magazine:Mod {
        public Stack Cartridges=new();
        public Queue<Ammo> rounds=new();
        public int Count=>rounds.Count;
        public Ammo FirstRealAmmo()=>rounds.Peek();
        public bool CheckCompatibility(Ammo a)=>a.Caliber=="556" || a.Caliber=="300";
    }
    class Weapon:CompoundItem {
        public Slot[] Chambers=Array.Empty<Slot>();
        public IEnumerable<Slot> AllSlots=>Slots.Concat(Slots.SelectMany(s=>s.ContainedItem is Mod m?m.Slots:Array.Empty<Slot>()));
        public Magazine GetCurrentMagazine()=>Nocturne.Plugin.Mag(this);
    }
}
namespace EFT.UI {
    class EditBuildScreen {}
    class ItemUiContext {
        public static ItemUiContext Instance=new();
        public Weapon requested;
        public void EditWeaponBuild(Weapon w){Nocturne.Plugin.NativeCall();requested=w;}
    }
}

namespace Nocturne {
    public partial class Plugin {
        static Plugin app;
        bool enabled=true;
        class Flag { public bool Value=true; }
        Flag twisted=new();
        static string Folder=Path.Combine(Path.GetTempPath(),"Nocturne-native-"+Guid.NewGuid().ToString("N"));
        Weapon current=null;
        HashSet<string> mounts=new(),brokenHooks=new();
        class Log {
            public void LogError(Exception e)=>throw e;
            public void LogWarning(string s){}
            public void LogInfo(string s){}
            public void Patch(object m,HarmonyLib.HarmonyMethod prefix){}
        }
        Log Logger=new(),patches=new();
        void Hook(Type t,string target,string method,bool post=false){}
        void ClearModel()=>current=null;
        Weapon owned;
        bool Own(object ctx, Weapon w)=>ReferenceEquals(owned,w);
        internal static void NativeCall()=>OtherRequest();
        internal static Magazine Mag(Weapon w) {
            Magazine m=null;FindFeed(w,ref m);return m;
        }
        static int tests;
        static void Assert(bool ok,string s) { tests++;if(!ok)throw new Exception(s); }
        sealed class Controller { public Item Item{get;set;} }
        static void Main(){
            try {Run();Console.WriteLine($"{tests} native editor checks passed. Simulated EFT UI, slots and ammunition.");}
            finally{if(Directory.Exists(Folder))Directory.Delete(Folder,true);}
        }
        static void Run(){
            var p=app=new Plugin();
            var ui=ItemUiContext.Instance;
            var w=p.owned=new Weapon();
            var menu=new EditBuildScreen();
            var alt=new Weapon();
            p.RequestBuild(ui,alt);Assert(ui.requested==null,"foreign weapon");
            p.RequestBuild(ui,w);Assert(ui.requested==w && p.requested==w,"stock open");
            EnteringBuild(menu,new object[]{alt});Assert(!p.InBuilder,"unrelated editor");
            p.RequestBuild(ui,w);UnityEngine.Time.unscaledTime=11;p.CheckHandoff();
            EnteringBuild(menu,new object[]{w});Assert(!p.InBuilder,"timeout");
            p.RequestBuild(ui,w);OtherRequest();EnteringBuild(menu,new object[]{w});Assert(!p.InBuilder,"normal editor");
            p.RequestBuild(ui,w);EnteringBuild(menu,new object[]{new Controller{Item=w}});
            Assert(p.InBuilder&&p.nativeIds.Contains(w.Id),"matching controller");
            var scope=new Slot(w,"mod_scope");
            var stock=new Slot(w,"mod_stock");
            var nested=new Mod();
            new Slot(w,"mod_mount",nested);
            var side=new Slot(nested,"third_party_slot");
            var gl=new Launcher{StringTemplateId="gl"};
            var mag=new Magazine{StringTemplateId="mag"};
            var quest=new Mod{StringTemplateId="quest"};quest.Template.QuestItem=true;
            var factory=Singleton<ItemFactory>.Instance=new ItemFactory {parts=new Item[]{gl,mag,new Mod{StringTemplateId="gl"},quest,new Item()}};
            for(int i=0;i<factory.parts.Length;i++)factory.ItemTemplates[new MongoID(i)]=factory.parts[i].Template;
            bool r=false;
            foreach(var s in new[]{scope,stock,side}){
                foreach(var part in new Mod[]{gl,mag,new Mod()})Assert(!AllowPart(s,part,ref r)&&r,"cross mount");
                Assert(!AllowPart(s,quest,ref r)&&!r,"quest");
                Assert(AllowPart(s,new Item(),ref r),"non mod");
                ItemFilter[] filters=null;ActualFilters(s,ref filters);
                Assert(filters[0].Filter.Length==3,"third party mods");
                IEnumerable<Item> pool=new[]{gl};ExpandChoices(s,ref pool);
                Assert(pool.SequenceEqual(new Item[]{gl,mag}),"merge and dedup");
            }
            Assert(!AllowPart(side,nested,ref r)&&!r,"cycle");
            foreach(var bad in new[]{new Slot(new CompoundItem(),"mod_scope"),new Slot(w,"mod_locked"){Locked=true},
                new Slot(w,"mod_deleted"){Deleted=true},new Slot(new Mod(),"unmounted")}){
                Assert(!PartSlot(bad)&&AllowPart(bad,gl,ref r),"unrelated slot");
            }
            scope.ContainedItem=gl;Launcher found=null;
            Assert(!FindGL(w,ref found)&&ReferenceEquals(found,gl),"GL instead of sight");
            stock.ContainedItem=mag;
            var chamber=new Slot(w,"patron_in_weapon");w.Chambers=new[]{chamber};
            Assert(!PartSlot(chamber),"no mounts in chamber");
            var first=new Ammo("762");chamber.ContainedItem=first;
            var a=new Ammo("556");var b=new Ammo("300");mag.rounds.Enqueue(a);mag.rounds.Enqueue(b);
            string cal=""; ActualCaliber(w,ref cal);Assert(cal=="762","existing chamber first");
            first.IsUsed=true;ActualCaliber(w,ref cal);Assert(cal=="556","spent casing");
            chamber.ContainedItem=null;
            AmmoTemplate tip=null;ActualRound(w,ref tip);Assert(ReferenceEquals(a.Template,tip),"live template");
            Assert(!MagFits(mag,w.Chambers,ref r)&&r,"foreign loaded magazine");
            Assert(!AllowPart(chamber,a,ref r)&&r,"different barrel");
            ItemFilter[] data=null; ActualFilters(chamber,ref data);
            Assert(ReferenceEquals(data,mag.Cartridges.Filters),"feed filters");
            mag.rounds.Dequeue();ActualCaliber(w,ref cal);Assert(cal=="300","mixed feed");
            LeavingBuild(menu);Assert(!p.InBuilder && p.previewParts==null,"release cache");
            Assert(AllowPart(side,gl,ref r),"normal editor restored");
            Assert(NextRound(w)==b && NextRound(alt)==null,"scoped runtime");
            mag.rounds.Clear();Assert(NextRound(w)==null,"empty native feed");
            var preferred=new Magazine();new Slot(w,"mod_magazine",preferred);
            Assert(Mag(w)==preferred,"normal mag first");
            app=p=new Plugin();p.NativeHooks();Assert(p.nativeIds.Contains(w.Id),"reload native IDs");
            p.ChooseExperiment(w);Assert(!Managed(w)&&p.experimentalIds.Contains(w.Id),"switch isolates feed");
            app=p=new Plugin();p.NativeHooks();Assert(!p.nativeIds.Contains(w.Id)&&p.experimentalIds.Contains(w.Id),"reload experimental IDs");
            p.RememberNative(w);Assert(!p.experimentalIds.Contains(w.Id),"switch isolates virtual effects");
            p.twisted.Value=false;Assert(!Managed(w)&&AllowPart(scope,gl,ref r),"global off");
            for(int cycle=0;cycle<100;cycle++){
                p.owned=w;p.twisted.Value=true;p.RequestBuild(ui,w);EnteringBuild(menu,new object[]{w,null,null,null});
                Assert(p.InBuilder,"direct overload");
                LeavingBuild(menu);Assert(!p.InBuilder && p.requested==null,"no state leak");
            }
        }
    }
}
