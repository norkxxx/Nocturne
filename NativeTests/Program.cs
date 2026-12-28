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
    class ItemTemplate { public bool QuestItem; public MongoID _id; public MongoID? ParentId; public ItemTemplate Parent; }
    class CompoundItemTemplate:ItemTemplate {public Slot[] Slots;}
    class WeaponTemplate:CompoundItemTemplate {public string ammoCaliber="";public Slot[] Chambers=Array.Empty<Slot>();}
    class ModTemplate:CompoundItemTemplate {}
    class IronSightTemplate:SightModTemplate {}
    class NightVisionTemplate:SightModTemplate {}
    class ThermalVisionTemplate:SightModTemplate {}
    class SilencerTemplate:MuzzleModTemplate {}
    class ModdedStockTemplate:StockTemplate {}
    class BarrelTemplate:ModTemplate {}
    class StockTemplate:ModTemplate {}
    class MagazineTemplate:ModTemplate {public Stack[] Cartridges=Array.Empty<Stack>();}
    class LauncherTemplate:ModTemplate {}
    class MuzzleModTemplate:ModTemplate {}
    class PistolGripTemplate:ModTemplate {}
    class ForegripTemplate:ModTemplate {}
    class HandguardTemplate:ModTemplate {}
    class ReceiverTemplate:ModTemplate {}
    class GasblockTemplate:ModTemplate {}
    class ChargeTemplate:ModTemplate {}
    class BipodTemplate:ModTemplate {}
    class TacticalComboTemplate:ModTemplate {}
    class LightLaserTemplate:ModTemplate {}
    class FlashlightTemplate:ModTemplate {}
    class SightModTemplate:ModTemplate {}
    class AmmoTemplate:ItemTemplate {public string Caliber="";}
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
        public string ID; public bool Locked,Deleted; public ItemFilter[] Filters;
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
        public bool CheckCompatibility(Ammo a)=>a.Caliber=="556" || a.Caliber=="300" || a.Caliber=="50";
    }
    class Weapon:CompoundItem {
        public Slot[] Chambers=Array.Empty<Slot>();
        public IEnumerable<Slot> AllSlots=>Slots.Concat(Slots.SelectMany(s=>s.ContainedItem is Mod m?m.Slots:Array.Empty<Slot>()));
        public Magazine GetCurrentMagazine()=>Nocturne.Plugin.Mag(this);
    }
}
namespace EFT.UI.Ragfair{ class RagfairScreen{} }
namespace EFT.UI {
    class EditBuildScreen {}
    class ItemUiContext {
        public static ItemUiContext Instance=new();
        public Weapon requested;
        public void EditWeaponBuild(Weapon w){Nocturne.Plugin.NativeCall(w);requested=w;}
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
        internal static void NativeCall(Weapon w)=>OtherRequest(w);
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
            p.RequestBuild(ui,w);OtherRequest(w);EnteringBuild(menu,new object[]{w});Assert(!p.InBuilder,"normal editor");
            p.RequestBuild(ui,w);EnteringBuild(menu,new object[]{new Controller{Item=w}});
            Assert(p.InBuilder&&p.nativeIds.Contains(w.Id),"matching controller");
            var scope=new Slot(w,"mod_scope");
            var stock=new Slot(w,"mod_stock_001");
            var nested=new Mod();
            new Slot(w,"mod_mount",nested);
            var side=new Slot(nested,"third_party_slot");
            var gl=new Launcher{StringTemplateId="gl",Template=new LauncherTemplate()};
            var mag=new Magazine{StringTemplateId="mag",Template=new MagazineTemplate()};
            var quest=new Mod{StringTemplateId="quest",Template=new StockTemplate{QuestItem=true}};
            var factory=Singleton<ItemFactory>.Instance=new ItemFactory();
            var parts=new List<Mod>();
            Mod Add(ModTemplate t,string name){
                var x=new Mod{StringTemplateId=name,Template=t};
                parts.Add(x);return x;
            }
            parts.AddRange(new Mod[]{gl,mag,quest,nested});
            var sight=Add(new SightModTemplate(),"optic");
            var foreign=Add(new ModdedStockTemplate(),"modded");
            var front=Add(new IronSightTemplate(),"front");
            var rear=Add(new IronSightTemplate(),"rear");
            var adapter=Add(new ModTemplate{ParentId=new MongoID(500),Parent=new ItemTemplate()},"side");
            var ignored=Add(new ModTemplate{ParentId=new MongoID(500)},"ignored");
            (string key,Mod x)[] cases={
                ("mod_stock",foreign),("mod_stock_123",foreign),("mod_stock_akms",foreign),
                ("mod_magazine",mag),("mod_launcher",gl),("mod_scope_001",sight),
                ("mod_pistolgrip_000",Add(new PistolGripTemplate(),"grip")),
                ("mod_barrel",Add(new BarrelTemplate(),"barrel")),
                ("mod_muzzle",Add(new SilencerTemplate(),"suppressor")),
                ("mod_foregrip",Add(new ForegripTemplate(),"vertical")),
                ("mod_handguard",Add(new HandguardTemplate(),"handguard")),
                ("mod_reciever",Add(new ReceiverTemplate(),"receiver")),
                ("mod_gas_block",Add(new GasblockTemplate(),"gas")),
                ("mod_bipod",Add(new BipodTemplate(),"bipod")),
                ("mod_charge",Add(new ChargeTemplate(),"charge")),
                ("mod_tactical002",Add(new FlashlightTemplate(),"lamp")),
                ("mod_sight_front",front),("mod_sight_rear",rear),("third_party_slot",adapter)
            };
            for(int i=0;i<parts.Count;i++){
                var t=parts[i].Template;
                t._id=new MongoID(i+1);factory.ItemTemplates[t._id]=t;
            }
            var donor=new Weapon();
            Slot Declare(string id,MongoID accepted,params MongoID[] denied)=>new Slot(donor,id){
                Filters=new[]{new ItemFilter{Filter=new[]{accepted},ExcludedFilter=denied}}};
            var donorTemplate=new WeaponTemplate{Slots=new[]{
                Declare("mod_sight_front",front.Template._id),Declare("mod_sight_rear",rear.Template._id),
                Declare("mod_scope",gl.Template._id),Declare("mod_stock",mag.Template._id),
                Declare("third_party_slot",new MongoID(500),ignored.Template._id),Declare("mod_mount",nested.Template._id)}};
            factory.ItemTemplates[new MongoID(600)]=donorTemplate;
            factory.parts=parts.Concat(new[]{sight}).Cast<Item>().Append(new Item()).ToArray();
            bool r=false;
            foreach(var pair in cases){
                var slot=new Slot(new Weapon(),pair.key);
                foreach(var part in parts)Assert(!AllowPart(slot,part,ref r) && r==(pair.x==part),"type gate "+pair.key+" "+part.StringTemplateId);
                Assert(AllowPart(slot,new Item(),ref r),"non mod");
                ItemFilter[] filters=null;ActualFilters(slot,ref filters);
                Assert(filters[0].Filter.SequenceEqual(new[]{pair.x.Template._id}),"exact family "+pair.key);
                IEnumerable<Item> pool=new Item[]{gl,mag,quest,pair.x};ExpandChoices(slot,ref pool);
                Assert(pool.SequenceEqual(new Item[]{pair.x}),"menu "+pair.key);
            }
            Assert(!AllowPart(scope,gl,ref r)&&!r,"launcher rejected in optic");
            Assert(!AllowPart(stock,mag,ref r)&&!r,"mag rejected in stock");
            Assert(!AllowPart(side,adapter,ref r)&&r,"registered extra slot");
            Assert(!AllowPart(new Slot(nested,"mod_mount"),nested,ref r)&&!r,"cycle");
            Assert(AllowPart(new Slot(w,"unknown"),gl,ref r),"unknown delegates");
            Assert(!Suitable(w,foreign,ref r)&&r,"suitable role");
            Assert(Suitable(w,gl,ref r),"missing launcher slot");
            foreach(var bad in new[]{new Slot(new CompoundItem(),"mod_scope"),new Slot(w,"mod_scope"){Locked=true},
                new Slot(w,"mod_scope"){Deleted=true},new Slot(new Mod(),"mod_stock")}){
                Assert(!PartSlot(bad)&&AllowPart(bad,gl,ref r),"unrelated slot");
            }
            new Slot(w,"mod_launcher",gl);Launcher found=null;
            Assert(!FindGL(w,ref found)&&ReferenceEquals(found,gl),"GL native");
            new Slot(nested,"mod_magazine_001",mag);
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
            GoingShopping(menu);
            LeavingBuild(menu);Assert(!p.InBuilder && p.previewParts==null&&p.sockets==null,"release cache");
            Assert(AllowPart(side,gl,ref r),"normal editor restored");
            UnityEngine.Time.unscaledTime+=180;
            EnteringBuild(menu=new EditBuildScreen(),new object[]{new Controller{Item=w}});
            Assert(p.InBuilder && p.buildBody==w && p.shopping==null,"return from parts after 3 minutes");
            GoingShopping(menu);LeavingBuild(menu);
            EnteringBuild(menu,new object[]{w,null,null,null});
            Assert(p.InBuilder,"direct return from parts");
            GoingShopping(menu);LeavingBuild(menu);
            EnteringBuild(menu,new object[]{alt,null,null,null});
            Assert(!p.InBuilder && p.shopping==null,"do not adopt unrelated build");
            p.RequestBuild(ui,w);EnteringBuild(menu,new object[]{w,null,null,null});
            GoingShopping(menu);LeavingBuild(menu);OtherRequest(w);EnteringBuild(menu,new object[]{w,null,null,null});
            Assert(!p.InBuilder,"explicit ordinary edit cancels market ticket");
            p.RequestBuild(ui,w);EnteringBuild(menu,new object[]{w,null,null,null});
            GoingShopping(menu);LeavingBuild(menu);p.twisted.Value=false;p.CheckHandoff();p.twisted.Value=true;
            EnteringBuild(menu,new object[]{w,null,null,null});
            Assert(!p.InBuilder,"toggle off cancels market ticket");
            p.RequestBuild(ui,w);EnteringBuild(menu,new object[]{w,null,null,null});
            GoingShopping(menu);LeavingBuild(menu);ShopShown();
            UnityEngine.Time.unscaledTime+=3600;p.CheckHandoff();ShopClosed();
            ui.EditWeaponBuild(w);EnteringBuild(menu,new object[]{w,null,null,null});
            Assert(p.InBuilder,"reissued request from market restores Twisted after long purchase");
            GoingShopping(menu);LeavingBuild(menu);ShopShown();ShopClosed();
            UnityEngine.Time.unscaledTime+=2;ui.EditWeaponBuild(w);EnteringBuild(menu,new object[]{w,null,null,null});
            Assert(!p.InBuilder,"later inventory edit is ordinary");
            Assert(NextRound(w)==b && NextRound(alt)==null,"scoped runtime");
            mag.rounds.Clear();Assert(NextRound(w)==null,"empty native feed");
            var preferred=new Magazine();new Slot(w,"mod_magazine",preferred);
            Assert(Mag(w)==preferred,"normal mag first");
            app=p=new Plugin();p.NativeHooks();Assert(p.nativeIds.Contains(w.Id),"reload native IDs");
            p.ChooseExperiment(w);Assert(!Managed(w)&&p.experimentalIds.Contains(w.Id),"switch isolates feed");
            app=p=new Plugin();p.NativeHooks();Assert(!p.nativeIds.Contains(w.Id)&&p.experimentalIds.Contains(w.Id),"reload experimental IDs");
            p.RememberNative(w);Assert(!p.experimentalIds.Contains(w.Id),"switch isolates virtual effects");
            const string modelId="6e6f6331abcdef0123456789";
            var named=new Weapon{StringTemplateId=modelId};
            var local=new FitData(Path.Combine(Folder,"alignment.tsv")){Models=new FitData(Path.Combine(Folder,"model-alignment.tsv"),true)};
            Assert(Managed(named)&&!Managed(alt)&&local.Count==0,"named model opts in even without a local ID");
            Magazine Detachable(int number){
                var mt=new MagazineTemplate{_id=new MongoID(number)};
                factory.ItemTemplates[mt._id]=mt;
                return new Magazine{Template=mt,StringTemplateId="mag-"+number};
            }
            var p2=Detachable(901);var spare50=Detachable(902);var incorrect=Detachable(903);
            var socket=new Slot(named,"mod_magazine");
            var breech=new Slot(named,"patron_in_weapon");
            named.Chambers=new[]{breech};
            var feedTemplate=new WeaponTemplate{ammoCaliber="50",Slots=new[]{Declare("mod_magazine",p2.Template._id)},
                Chambers=new[]{Declare("patron_in_weapon",new MongoID(910))}};
            feedTemplate.Slots[0].Filters[0].Filter=new[]{p2.Template._id,spare50.Template._id};
            named.Template=feedTemplate;
            string display="556";ActualCaliber(named,ref display);Assert(display=="50","empty named gun keeps caliber");
            Slot destination=null;
            Assert(!FindFeedSlot(named,ref destination)&&destination==socket,"empty slot found after detach");
            ItemFilter[] allow=null;ActualFilters(socket,ref allow);
            Assert(allow.Single().Filter.ToHashSet().SetEquals(feedTemplate.Slots[0].Filters[0].Filter),"named slot exposes spares");
            ActualFilters(breech,ref allow);
            Assert(allow[0].Filter.Single().value==910,"empty live gun uses registered chamber");
            foreach(var next in new[]{p2,spare50}){
                Assert(!AllowPart(socket,next,ref r)&&r&&!Suitable(named,next,ref r)&&r,"drag after detach");
                Assert(!MagFits(next,named.Chambers,ref r)&&r,"empty replacement compatible");
                next.rounds.Enqueue(new Ammo("50"));
                Assert(!MagFits(next,named.Chambers,ref r)&&r,"loaded replacement compatible");
                socket.ContainedItem=next;
                Assert(Mag(named)==next&&NextRound(named).Caliber=="50","read inserted rounds");
                socket.ContainedItem=null;
                display="556";ActualCaliber(named,ref display);
                Assert(display=="50"&&NextRound(named)==null,"no phantom rounds after removal");
            }
            Assert(!AllowPart(socket,incorrect,ref r)&&!r&&!Suitable(named,incorrect,ref r)&&!r,"foreign magazine rejected");
            Assert(!MagFits(incorrect,named.Chambers,ref r)&&!r,"foreign reload rejected");
            socket.Locked=true;Assert(AllowPart(socket,p2,ref r),"locked slot is EFT-owned");socket.Locked=false;
            Assert(AllowPart(new Slot(alt,"mod_magazine"),p2,ref r),"ordinary gun unaffected");
            p.twisted.Value=false;Assert(!Managed(named),"named model obeys global switch");
            Assert(!Managed(w)&&AllowPart(scope,gl,ref r),"global off");
            for(int cycle=0;cycle<100;cycle++){
                p.owned=w;p.twisted.Value=true;p.RequestBuild(ui,w);EnteringBuild(menu,new object[]{w,null,null,null});
                Assert(p.InBuilder,"direct overload");
                LeavingBuild(menu);Assert(!p.InBuilder && p.requested==null,"no state leak");
            }
        }
    }
}
