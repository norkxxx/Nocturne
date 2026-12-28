using UnityEngine;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.WeaponModding;

namespace Nocturne {
    public partial class Plugin:Obj {
        static readonly string Folder=Path.Combine(Path.GetTempPath(),"Nocturne-fit-"+Guid.NewGuid().ToString("N"));
        static Plugin app;
        static Player local;
        static bool Ready=true,Active;
        bool InBuilder=>editor!=null;
        bool Russian=true;
        object desk=null,picker=null,editing=null;
        EditBuildScreen editor;
        readonly HashSet<string> nativeIds=new();
        partial void EndFitting();
        partial void DisableFit();
        partial void FitOwner(Weapon w);
        sealed class Log { public void LogInfo(string s){} public void LogWarning(string s)=>throw new Exception(s); }
        readonly Log Logger=new();
        void Hook(Type t,string n,string handler,bool post=false){}
        static int tests;
        static void Check(bool ok,string s) { tests++;if(!ok)throw new Exception(s); }
        static void Near(float actual,float expected,string s)=>Check(Math.Abs(actual-expected)<.000001f,s+" "+actual+" != "+expected);
        const string ID="001122334455667788990011";
        class Model {
            public Weapon w;
            public Slot adapt,stock,mag;
            public GameObject go=new(new GameObject().transform);
            public ContainerCollectionView map=new();
            public Transform root=>go.transform;
            public Transform target=>map.ContainerBones[stock].ItemView;
            Slot Add(Item host,string socket,string tpl,Transform parent) {
                var m=new Mod{StringTemplateId=tpl};m.Template._name=tpl;
                var s=new Slot{ID=socket,ParentItem=host,ContainedItem=m};m.CurrentAddress=new Address{Container=s};
                var bone=new GameObject(parent).transform;
                var visual=new GameObject(bone).transform;
                map.ContainerBones[s]=new(){Item=m,Bone=bone,ItemView=visual};
                return s;
            }
            public Model(string id=ID,string name="AXMC") {
                w=new Weapon{Id=id,StringTemplateId="M4"};
                go.asset=new EFT.AssetsManager.AssetPoolObject{ContainerCollectionView=map};
                adapt=Add(w,"mod_stock","Carbine",root);
                stock=Add(adapt.ContainedItem,"mod_stock",name,map.ContainerBones[adapt].ItemView);
                mag=Add(w,"mod_magazine","STANAG",root);
                w.Slots=[adapt,mag];w.AllSlots=[adapt,stock,mag];
            }
        }
        void Show(Model m){
            editor=new EditBuildScreen();
            editor._weaponPreview._currentItem=m.w;editor._weaponPreview._originalObject=m.go;
            var owner=new Weapon{Id=ID,StringTemplateId="M4"};FitOwner(owner);
            nativeIds.Add(ID);
            TickFit();
        }
        void Select(Model m,Slot s) {
            var v=new ModdingScreenSlotView();
            FitHover(v,s,m.map.ContainerBones[s].Bone,v.transform,editor);
            PanelActionFit(1);
            Check(Moving,"panel opens");
        }
        void Nudge(int dir){FitDown(dir);motion.End();}
        void Edit(){
            InitFit();
            var m=new Model("preview-clone");
            Show(m);
            Select(m,m.stock);Check(!wholeMode,"individual stock");
            var cam=editor._weaponPreview.WeaponPreviewCamera;
            m.root.turn=MathF.PI/2;
            Nudge(2);cam.Begin();
            Near(m.target.localPosition.y,-.0005f,"camera right at 90°");
            Near(m.target.localPosition.x,0,"camera right no drift");
            Near(m.root.localPosition.x,0,"part leaves body");
            cam.End();Near(m.target.localPosition.y,0,"restoration");
            PanelActionFit(2);cam.Begin();Near(m.target.localPosition.y,0,"cancel");cam.End();
            m.root.turn=0;
            Select(m,m.stock);Nudge(1);Nudge(1);Nudge(2);
            PanelActionFit(4);Nudge(4);PanelActionFit(6);
            Check(fits.Count==2,"two offsets persisted");
            cam.Begin();Near(m.root.localPosition.x,-.0005f,"body");Near(m.target.localPosition.y,.001f,"part");cam.End();
            EndFitting();ShutdownFit();
        }
        void Reload(){
            InitFit();nativeIds.Add(ID);
            var held=new Model();
            local=new Player();Active=true;local.HandsController=new Player.FirearmController{CCV=held.map,Weapon=held.w,WeaponRoot=held.root};
            var c=new Camera();
            var left=local.PlayerBones.LeftPalm;var right=local.PlayerBones.RightPalm;
            for(int i=0;i<1200;i++){
                Time.unscaledTime+=.016f;
                float bob=.01f*MathF.Sin(i);
                held.root.localPosition=new(bob,.25f,.03f);
                TickFit();c.Begin();
                Near(held.root.localPosition.x,bob-.0005f,"saved gun pose");
                Near(held.target.localPosition.y,.001f,"part after reload");
                Near(held.target.localPosition.x,.0005f,"side offset");
                Near(left.localPosition.sqrMagnitude+right.localPosition.sqrMagnitude,0,"palms unchanged");
                c.End();Near(held.root.localPosition.x,bob,"animated pose restored");
                Near(held.target.localPosition.y,0,"no accumulation");
            }
            var gun=new Model();
            var inspect=new WeaponPreview{_originalObject=gun.go,_currentItem=gun.w};
            OpenFitInspection(inspect,gun.go,gun.w);
            inspect.WeaponPreviewCamera.Begin();Near(gun.target.localPosition.y,.001f,"inspect");inspect.WeaponPreviewCamera.End();
            CloseFitInspection(inspect);
            var second=new Model("112233445566778899001122");nativeIds.Add(second.w.Id);
            OpenFitInspection(inspect,second.go,second.w);
            inspect.WeaponPreviewCamera.Begin();Near(second.target.localPosition.y,0,"same template different owned gun");inspect.WeaponPreviewCamera.End();
            var other=new Model(ID,"SA58");
            OpenFitInspection(inspect,other.go,other.w);inspect.WeaponPreviewCamera.Begin();
            Near(other.target.localPosition.y,0,"different part");Near(other.root.localPosition.x,0,"stock combination");inspect.WeaponPreviewCamera.End();
            var m=new Model("new-preview");
            Show(m);Select(m,m.stock);Near(partDraft.Y,1,"editor reopen");PanelActionFit(5);PanelActionFit(2);
            Select(m,m.stock);Near(partDraft.Y,1,"cancelled reset");
            PanelActionFit(5);PanelActionFit(4);PanelActionFit(5);PanelActionFit(6);
            Check(new FitData(Path.Combine(Folder,"Twisted","alignment.tsv")).Count==0,"permanent reset");
            m=new Model(ID,"Hera CQR");Show(m);Select(m,m.stock);
            Check(wholeMode,"integrated grip");PanelActionFit(2);
            Check(FitRig.IsGrip(new Slot{ID="mod_foregrip"},new Mod()),"front grip");
            Check(FitRig.IsGrip(new Slot{ID="mod_pistol_grip"},new Mod()),"pistol grip");
            Select(m,m.mag);Check(!wholeMode,"magazine selection");
            Input.down=true;FitDown(3);
            for(int i=1;i<=120;i++){Time.unscaledTime+=1f/60;TickFit();}
            Check(partDraft.Y < -80,"hold moves smoothly");
            var y=partDraft.Y;Input.down=false;Time.unscaledTime+=.03f;TickFit();
            Near(partDraft.Y,y,"stop on release");
            m.mag.ContainedItem=null;TickFit();Check(!Moving,"stale selection cancelled");
            ShutdownFit();
        }
        static void Main(){
            try {
                var axis=new FitMotion();
                Near(axis.Begin(1,0,true),.1f,"fine step");Near(axis.Tick(.05,true,true),0,"tap");
                Near(axis.Tick(.2,true,true),.1f,"delay");
                Near(axis.Tick(5,true,true),.25f,"lag cap");Near(axis.Tick(6,false,false),0,"released");
                var pass=new FitPass();var root=new GameObject(new GameObject().transform).transform;
                pass.Shift(root,root,new FitOffset(1,2,3),new GameObject(root).transform,null,null);
                Near(root.localPosition.sqrMagnitude,0,"reject shared hand hierarchy");
                Check(!new FitOffset(float.NaN,0,0).Valid,"finite");
                Check(!new FitOffset(301,0,0).Valid,"bounded");
                app=new Plugin();app.Edit();app=new Plugin();app.Reload();
                app=new Plugin();app.CheckPresets();
                app=new Plugin();app.CheckInventory().GetAwaiter().GetResult();
                app=new Plugin();app.CheckNames();
                Console.WriteLine($"{tests} fit checks passed. Camera, EFT data, clock and panel simulated. Real file save and reload.");
            } finally { if(Directory.Exists(Folder))Directory.Delete(Folder,true); }
        }
    }
}
