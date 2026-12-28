using UnityEngine;
using UnityEngine.UI;
using EFT.UI;
using EFT.UI.WeaponModding;

namespace Nocturne {
    public partial class Plugin:Behaviour {
        static Plugin app;
        bool InBuilder = true;
        static bool Russian = true;
        static bool Ready => app && app.enabled;
        EditBuildScreen editor;
        partial void ReleasePicker();
        partial void DisablePicker();
        readonly List<string> hooks=new();
        void Hook(Type type,string method,string handler,bool post=false)=>hooks.Add(handler);
        sealed class Log { public void LogWarning(string s)=>throw new Exception(s); }
        readonly Log Logger=new();
        static int checks;
        static void Check(bool ok,string s) {checks++; if(!ok) throw new Exception(s);}
        static void Main(){
            CheckLayout();
            CheckNames();
            app=new Plugin();
            app.Simulate();
            Console.WriteLine($"{checks} part picker checks passed. Simulated UI and input, no renderer.");
        }
        static void CheckNames(){
            string index=PartSearch.Index("Магазин АК-74 чёрный 5,45х39 на 30 патронов", "GEN M3");
            foreach(string q in new[]{"ак74","АК-74","Gen","gEn m3","GENm3","M3","545x39",
                  "5.45×39","5,45х39","30 черный","пАтРоН  АК","  ",""})
                Check(PartSearch.Matches(index,PartSearch.Terms(q)),q);
            foreach(string q in new[]{"АК-103","GEN 99","красный","EVO","5.56x45"})
                Check(!PartSearch.Matches(index,PartSearch.Terms(q)),q);
            Check(PartSearch.Index(null,null).Trim()=="","null labels");
            var list=new PartWindow(5000,1920,1080,1100,900,66,66,true);
            for(int i=0;i<=list.Count;i++){
                var filtered=new PartWindow(list,i);
                Check(filtered.Left==list.Left && filtered.Top==list.Top && filtered.Width==list.Width && filtered.Height==list.Height,"stable typing");
                Check(filtered.LastRow>=0 && filtered.End(filtered.LastRow)==i,"filtered end");
                Check(filtered.FromThumb(1)==filtered.LastRow && filtered.Clamp(-1)==0,"filtered range");
            }
        }
        static void CheckLayout(){
            var std=new PartWindow(317,1920,1080,505,510,66,66,true);
            Check(std.Columns==8 && std.VisibleRows==5 && std.First(0)==0 && std.End(0)==40,"1080p first");
            Check(std.First(std.LastRow)==280 && std.End(std.LastRow)==317,"partial last");
            float f=0;
            Check(std.Wheel(2,-1,ref f)==3 && std.Wheel(3,1,ref f)==2,"single notch");
            Check(std.Wheel(2,-.25f,ref f)==2 && std.Wheel(2,-.75f,ref f)==3,"touchpad");
            Check(std.Wheel(0,1,ref f)==0 && std.Wheel(std.LastRow,-10,ref f)==std.LastRow,"limits");
            foreach(var (width,height) in new[]{(1920,1080),(1280,720),(1366,768),(2560,1440),(3440,1440),(3840,2160),(1024,600),(800,450)})
            foreach(float scale in new[]{.8f,1f,1.25f,1.5f,2f})
            foreach(bool empty in new[]{false,true})
            foreach(int count in new[]{1,7,8,9,38,39,40,41,300,317,1001,5000})
            foreach(var (x,y) in new[]{(0f,0f),(1f,1f),(.5f,.5f),(.97f,.1f),(.04f,.96f)}) {
                float w=width/scale, h=height/scale;
                var g=new PartWindow(count,w,h,x*w,y*h,66,66,empty);
                Check(g.Top>=h*.14f-.001f && g.Top+g.Height<=h*.89f+.001f,"overlaps controls");
                Check(g.Left>0 && g.Left+g.Width<w,"overflow");
                Check(g.Columns>=1 && g.Columns<=8 && g.VisibleRows>=1 && g.VisibleRows<=5,"limits");
                Check(g.First(0)==0 && g.End(g.LastRow)==count,"endpoints");
                int prev=0;
                for(int r=0;r<=g.LastRow;r++){
                    int start=g.First(r),end=g.End(r);
                    Check(start<=prev && end>prev && end<=count && end-start<=40,"gap or duplicate page");
                    Check(g.FromThumb(g.Thumb(r))==r,"thumb");
                    prev=end;
                }
            }
        }
        static RectTransform Add(string name,Transform p) {
            var t=new GameObject("native "+name).transform;t.SetParent(p,false);return t;
        }
        void Simulate(){
            PickerHooks();Check(hooks.Count==5,"hook count");
            var screen=Add("screen",null);
            screen.gameObject.AddComponent<Canvas>();
            editor=screen.gameObject.AddComponent<EditBuildScreen>();
            var preview=editor._weaponPreview=Add("preview",screen).gameObject.AddComponent<WeaponPreview>();
            var slot=Add("slot",screen).gameObject.AddComponent<ModdingScreenSlotView>();
            slot.transform.localPosition=new(420,420,0);
            var menu=Add("dropdown",screen);
            var d=editor._menu=menu.gameObject.AddComponent<DropDownMenu>();
            var group=menu.gameObject.AddComponent<GridLayoutGroup>();
            var empty=Add("empty",menu);Add("remove",empty);
            var items=Add("items",menu);
            var grid=items.gameObject.AddComponent<GridLayoutGroup>();
            for(int i=0;i<317;i++) {
                var cell=Add(i.ToString(),items);
                var view=(i==200?Add("wrapper",cell):cell).gameObject.AddComponent<EFT.UI.DragAndDrop.ItemView>();
                view.Item=new EFT.InventoryLogic.Item {
                    Full=i%3==0?"Магазин чёрный 7,62х39":"Mag "+i, Brief="Label-"+i
                };
                if(i==200) view.Item.Brief="PMAG D-60";
                if(i==109) {view.Item.BadLocale=true;view.Item.Name="Fallback";view.Item.ShortName="tiny";view.Item.Brief=null;}
                if(i==316) view.Item=null;
            }
            var initial=items.Descendants().ToArray();
            void Open(){ClosePartList(d); OpenPartList(d,slot,items,empty);TickPicker();}
            T Find<T>() where T:class=>menu.Descendants().Select(a=>a.transform.GetComponent<T>()).First(x=>x!=null);
            void Restored() {
                Check(PositionPartList(d) && !menu.Descendants().Any(o=>o.name.StartsWith("NOC ")),"leak");
                Check(grid.enabled && group.enabled && menu.childCount==2 && menu.GetChild(0)==empty && menu.GetChild(1)==items,"layout restore");
                Check(items.Descendants().SequenceEqual(initial) && initial.All(a=>a.transform.sizeDelta==new Vector2(99,99) && a.transform.localScale==Vector3.one),"EFT view identity and sizes");
            }
            InBuilder=false;Open();Restored();InBuilder=true;
            Open();Check(!PositionPartList(d) && !grid.enabled && !group.enabled,"menu mounted");
            var label=Find<Text>();var bar=Find<Scrollbar>();
            Check(label.text=="1 – 40  /  317" && bar.value==0,"header");
            var emptyPos=empty.localPosition;
            var top=items.localPosition;
            Input.mouseScrollDelta=new(0,-1);
            TickPicker();Check(items.localPosition==top && AllowPreviewZoom(preview),"outside");
            RectTransformUtility.inside=true;
            Check(!AllowPreviewZoom(preview),"preview zoom");
            TickPicker();
            Check(items.localPosition.y-top.y==69 && label.text=="9 – 48  /  317","wheel");
            Check(empty.localPosition==emptyPos,"empty moved");
            Input.mouseScrollDelta=default;
            bar.onValueChanged.Send(1);
            Check(label.text=="281 – 317  /  317" && bar.value==1,"drag to end");
            var input=Find<InputField>();var clear=Find<Button>();
            var priorWidth=menu.sizeDelta;
            int Visible()=>Enumerable.Range(0,items.childCount).Count(i=>items.GetChild(i).localScale.x!=0);
            void Search(string query){input.text=query;TickPicker();}
            Check(input.text=="" && input.placeholder.text.Contains("Название") && EFT.LocalizationExtensions.calls==0,"lazy lookup");
            Check(!clear.gameObject.activeSelf && !input.isFocused,"no auto focus");
            Search("Pmag d60");
            Check(Visible()==1 && items.GetChild(200).localScale.x==1 && items.GetChild(200).localPosition.x==33,"nested native view");
            Check(label.text=="1 – 1  /  1" && !bar.gameObject.activeSelf && clear.gameObject.activeSelf,"one result");
            Check(EFT.LocalizationExtensions.calls==316,"each item indexed once");
            Search("черный 762x39");
            Check(Visible()==106 && label.text=="1 – 40  /  106" && bar.gameObject.activeSelf,"localized full names");
            bar.onValueChanged.Send(1);
            Check(label.text=="73 – 106  /  106" && items.GetChild(315).localScale.x==1,"last filtered page");
            Search("Fallback tiny");Check(Visible()==1 && items.GetChild(109).localScale.x==1,"modded label fallback");
            Search("не существует");
            Check(Visible()==0 && label.text=="0  /  317" && !bar.gameObject.activeSelf,"empty results");
            Check(empty.localPosition==emptyPos && menu.sizeDelta==priorWidth,"header stayed put");
            Check(EFT.LocalizationExtensions.calls==316,"no repeated lookups");
            clear.onClick.Invoke(); TickPicker();
            Check(input.text=="" && input.isFocused && Visible()==317 && bar.value==1,"clear restores original scroll");
            Search("PMAG");
            Screen.width=960;Screen.height=540;TickPicker();
            Check(Find<InputField>().text=="PMAG" && Visible()==1,"resize search");
            Find<Button>().onClick.Invoke();TickPicker();
            input.text="old listener";TickPicker();
            Check(Visible()==317 && Find<InputField>().text=="","old input disconnected");
            Check(Find<Text>().text.EndsWith("/  317"),"resize");
            bar.onValueChanged.Send(0);
            Check(!PositionPartList(d),"stale listener");
            ClosePartList(d);Restored();
            Screen.width=1920;Screen.height=1080;
            for(int i=0;i<8;i++){
                Open();Check(Find<Scrollbar>().value==0,"reopen starts at top");
                Find<Scrollbar>().onValueChanged.Send(.8f);
                if(i%2==0)DisablePicker();else {InBuilder=false;TickPicker();InBuilder=true;}
                Restored();
            }
            Russian=false;
            empty.gameObject.SetActive(false);Open();
            Check(Find<InputField>().placeholder.text=="Part name…","english");
            Find<InputField>().text="pmag";TickPicker();
            Check(Visible()==1 && !empty.gameObject.activeSelf,"mandatory slot");
            ClosePartList(d);Restored();Open();
            Check(Find<InputField>().text=="" && Visible()==317,"no residual query");
            Check(empty.parent==menu && !empty.gameObject.activeSelf && !PositionPartList(d),"no empty");
            ClosePartList(d);Restored();
            var other=Add("another",menu).gameObject.AddComponent<ModdingScreenSlotView>();
            OpenPartList(d,other,items,empty);TickPicker();
            while(items.childCount>8)items.GetChild(8).SetParent(null,false);
            TickPicker();Check(PositionPartList(d) && grid.enabled && items.parent==menu,"short list");
            Add("ninth",items);TickPicker();
            Check(!PositionPartList(d) && !Find<Scrollbar>().gameObject.activeSelf,"reflow 9");
            ClosePartList(d);Check(grid.enabled && group.enabled && items.childCount==9,"rebuild close");
            for(int i=9;i<5000;i++){
                var cell=Add("extra"+i,items);
                cell.gameObject.AddComponent<EFT.UI.DragAndDrop.ItemView>().Item=new EFT.InventoryLogic.Item {
                    Full=(i%2==0?"Large":"Compact")+" magazine "+i, Brief="Batch "+i
                };
            }
            Open();
            var big=Find<InputField>();var track=Find<Scrollbar>();
            big.text="large";TickPicker();
            Check(Visible()==2495 && track.gameObject.activeSelf,"large list filter");
            track.onValueChanged.Send(1);
            Check(Find<Text>().text.EndsWith("/  2495") && items.GetChild(4998).localScale.x>0,"filtered last result");
            big.text="compact 4999";TickPicker();
            Check(Visible()==1 && items.GetChild(4999).localScale.x>0 && !track.gameObject.activeSelf,"single last result");
            big.text="";TickPicker();
            Check(Visible()==5000 && items.childCount==5000,"clear large list");
            ClosePartList(d);
            Check(Visible()==5000 && items.parent==menu,"large menu restore");
        }
    }
}
