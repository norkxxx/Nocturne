using EFT;
using EFT.UI;
using EFT.InventoryLogic;
using EFT.Trading;
using Comfort.Common;
using System;
using System.Linq;
using System.IO;
using UnityEngine;
namespace Nocturne
{
    public partial class Plugin
    {
        static readonly string[] BenchRu={"Стволы","Приклады","Рукояти","Передние","Патроны","Магазины","Цевья","Подствол.","Дульные","Прицелы","Свет / ЛЦУ","Другие"};
        static readonly string[] BenchEn={"Barrels","Stocks","Grips","Foregrips","Ammo","Magazines","Guards","Launchers","Muzzles","Optics","Lights","Other"};
        readonly Color amber=new Color(1,.70f,.29f),mutedInk=new Color(.65f,.73f,.78f),plate=new Color(.096f,.121f,.139f);
        GUIStyle caption,sub,title,activeBtn,rowBtn;
        int drag;
        bool editedSlide;
        Vector2 startMouse,lastMouse;
        void Skin(){
            if(caption!=null)return;
            caption=new GUIStyle(GUI.skin.label){fontSize=15,alignment=TextAnchor.MiddleLeft,clipping=TextClipping.Clip,wordWrap=false,richText=false};
            sub=new GUIStyle(caption){fontSize=13};
            title=new GUIStyle(caption){fontSize=22,fontStyle=FontStyle.Bold};
            rowBtn=new GUIStyle(caption){fontSize=14,padding=new RectOffset(9,8,2,2),alignment=TextAnchor.MiddleLeft};
            activeBtn=new GUIStyle(rowBtn){fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};
        }
        void Fill(Rect r,Color color){
            var prev=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=prev;
        }
        void Label(Rect r,string value,GUIStyle style,Color color){
            style.normal.textColor=color;GUI.Label(r,value,style);
        }
        bool KeyButton(Rect r,string value,bool selected=false,bool left=false){
            bool hot=r.Contains(Event.current.mousePosition);
            Fill(r,selected?amber:hot?new Color(.23f,.285f,.31f):new Color(.145f,.18f,.204f));
            var style=left?rowBtn:activeBtn;
            style.normal.textColor=style.hover.textColor=style.active.textColor=selected?Color.black:Color.white;
            return GUI.Button(r,new GUIContent(value,value),style);
        }
        void ModifyPart(Action<Part> change){
            if(index<0)return;
            var next=draft.Copy();change(next.parts[index]);ReplacePlan(next,index);
        }
        void Slide(Rect r,string label,ref float field,bool fraction=false){
            Label(new Rect(r.x,r.y,164,28),label,caption,mutedInk);
            Label(new Rect(r.x+276,r.y,64,28),fraction?(field*100).ToString("0.0")+"%":field.ToString("0.0")+"°",caption,Color.white);
            float next=GUI.HorizontalSlider(new Rect(r.x+122,r.y+8,144,21),field,fraction?0:-180,fraction?1:180);
            if(Math.Abs(next-field)<.00001f)return;
            if(!editedSlide)history.Store(draft);
            editedSlide=true;field=next;dirty=true;
        }
        void RepaintBench(bool moving=false){
            preview=new Rig();
            if(!preview.Build(draft,Span(editing),Shape)){note=Text("Не найдена опора","No contact");return;}
            viewport.Draw(preview,azimuth,elevation,zoom,index,false,moving?index:-1,draft,moving);
            viewTex.LoadRawTextureData(viewport.pixels);viewTex.Apply(false,false);dirty=false;
        }
        void Manipulate(Rect r){
            var e=Event.current;var mouse=e.mousePosition;
            int x=(int)(mouse.x-r.x),y=(int)(mouse.y-r.y);
            if(dirty&&drag!=2)RepaintBench();
            if(r.Contains(mouse)&&e.type==EventType.ScrollWheel){
                zoom=Mathf.Clamp(zoom*Mathf.Pow(.88f,e.delta.y),.5f,4);dirty=true;e.Use();
            }
            if(r.Contains(mouse)&&e.type==EventType.MouseDown){
                lastMouse=startMouse=mouse;
                if(e.button==1&&index>=0){drag=3;history.Store(draft);}
                else if(e.button==0&&viewport.Pick(x,y,out var id,out _)&&id>=0){Choose(id);drag=1;}
                else drag=4;
                e.Use();
            }
            if(drag!=0&&e.type==EventType.MouseDrag){
                Vector2 d=mouse-lastMouse;lastMouse=mouse;
                if(drag==1&&(mouse-startMouse).sqrMagnitude>16){drag=2;RepaintBench(true);}
                if(drag==3){
                    var p=draft.parts[index];p.yaw=Mathf.DeltaAngle(0,p.yaw+d.x*.64f);
                    p.pitch=Mathf.DeltaAngle(0,p.pitch+d.y*.64f);dirty=true;
                }else if(drag==4){
                    azimuth+=d.x*.55f;elevation=Mathf.Clamp(elevation+d.y*.55f,-89,89);dirty=true;
                }
                e.Use();
            }
            if(drag==2&&e.type!=EventType.Layout){
                note=Text("Отпусти на опоре. Пустое место отменит перенос.","Release on a surface. Empty space cancels.");
                int target=-2;var next=draft.Copy();int dst=index;
                bool ok=viewport.Pick(x,y,out target,out var v)&&preview.Snap(next,ref dst,target,v);
                if(e.type==EventType.MouseUp){
                    if(ok)ReplacePlan(next,dst);
                    else note=Text("Нет контакта. Деталь на прежнем месте.","No contact. Position restored.");
                    drag=0;dirty=true;e.Use();
                }else if(e.type==EventType.Repaint){
                    if(ok){
                        var tmp=new Rig();
                        if(tmp.Build(next,Span(editing),Shape)){
                            viewport.Draw(tmp,azimuth,elevation,zoom,dst,false,-1,null,true);
                            viewTex.LoadRawTextureData(viewport.pixels);viewTex.Apply(false,false);
                            viewport.Draw(preview,azimuth,elevation,zoom,index,false,index,draft,true);
                            note=Text("Крепление  /  ","Snap  /  ")+(target<0?Text("корпус","body"):"#"+(target+1));
                        }
                    }else{viewTex.LoadRawTextureData(viewport.pixels);viewTex.Apply(false,false);}
                }
            }
            if(drag!=0&&e.type==EventType.MouseUp){drag=0;dirty=true;e.Use();}
            GUI.DrawTexture(r,viewTex);
            if(drag==2&&r.Contains(mouse))Fill(new Rect(mouse.x-4,mouse.y-4,8,8),amber);
        }
        void Undo(bool forward){
            draft=history.Step(draft,forward);Choose(Math.Min(index,draft.parts.Count-1));note="";
        }
        void CatalogPanel(){
            var opts=ru?BenchRu:BenchEn;
            Label(new Rect(22,79,170,25),Text("01    /    КАТАЛОГ","01    /    CATALOG"),caption,amber);
            if(KeyButton(new Rect(196,77,136,28),Text("Отчёт  /  TSV","Export  /  TSV")))ReportCatalog();
            for(int i=0;i<12;i++)
                if(KeyButton(new Rect(22+i%3*104,112+i/3*33,101,30),opts[i],category==i)){
                    category=i;scroll=Vector2.zero;search="";if(i!=4)individual=false;
                }
            GUI.SetNextControlName("NOC_Search");
            string q=GUI.TextField(new Rect(22,252,268,30),search,64);
            if(search!=q){search=q;scroll.y=0;}
            if(KeyButton(new Rect(294,252,37,30),"×")){search="";scroll.y=0;}
            if(category==4&&index>=0&&draft.parts[index].CanLoad){
                if(KeyButton(new Rect(22,290,151,30),Text("Базовый","Main"),!individual))individual=false;
                if(KeyButton(new Rect(178,290,153,30),"#"+(index+1),individual))individual=true;
            }else Label(new Rect(22,289,309,29),Text("Добавить нажатием на название","Click a name to add"),sub,mutedInk);
            bool Hit(Entry a)=>category==a.kind&&(search==""||a.match.IndexOf(search,StringComparison.OrdinalIgnoreCase)>=0);
            int total=library.Count(Hit);
            scroll=GUI.BeginScrollView(new Rect(22,327,311,474),scroll,new Rect(0,0,289,Math.Max(473,total*34)));
            int n=0;Entry chosen=null;
            foreach(var a in library)if(Hit(a)){
                int y=34*n++;
                if(y+34>=scroll.y&&y<scroll.y+474&&KeyButton(new Rect(0,y,289,31),a.name,false,true))chosen=a;
            }
            GUI.EndScrollView();
            Label(new Rect(22,806,310,25),total+"   /   "+Text("шаблонов","templates"),sub,mutedInk);
            if(chosen!=null)Select(chosen);
        }
        void TreePanel(){
            int x=1090;
            Label(new Rect(x,79,320,26),Text("03    /    СБОРКА","03    /    BUILD")+"     "+draft.parts.Count+" / "+Rack.Limit,caption,amber);
            if(KeyButton(new Rect(x,112,330,32),draft.round==""?Text("Патрон оружия","Weapon ammo"):("×  "+catalog[draft.round].name),false,true)){
                if(draft.round!=""){history.Store(draft);draft.round="";}else category=4;
                individual=false;
            }
            tree=GUI.BeginScrollView(new Rect(x,153,331,295),tree,new Rect(0,0,310,Math.Max(294,draft.parts.Count*34)));
            for(int i=0;i<draft.parts.Count;i++){
                var p=draft.parts[i];string parent=p.parent<0?" • ":" ← "+(p.parent+1)+"  ";
                if(KeyButton(new Rect(0,i*34,310,31),(i+1)+parent+(p.muted?"× ":"")+catalog[p.tpl].name,index==i,true))Choose(i);
            }
            GUI.EndScrollView();
            if(index<0){
                Label(new Rect(x,469,332,34),Text("Выбери деталь в каталоге","Select a catalog entry"),caption,mutedInk);return;
            }
            var part=draft.parts[index];
            Label(new Rect(x,456,325,28),Text("ОПОРА    /    ","ANCHOR    /    ")+(part.parent<0?Text("Корпус","Body"):"#"+(1+part.parent)),caption,amber);
            if(KeyButton(new Rect(x,487,159,30),Text("На корпус","To body")))ModifyPart(p=>p.parent=-1);
            if(KeyButton(new Rect(x+164,487,166,30),Text("Выровнять","Align")))ModifyPart(p=>p.spin=p.pitch=p.yaw=0);
            part=draft.parts[index];
            Slide(new Rect(x,524,0,0),Text("Вдоль","Position"),ref part.slide,true);
            Slide(new Rect(x,556,0,0),Text("По кругу","Around"),ref part.roll);
            Slide(new Rect(x,588,0,0),Text("Наклон","Pitch"),ref part.pitch);
            Slide(new Rect(x,620,0,0),Text("Поворот","Yaw"),ref part.yaw);
            Slide(new Rect(x,652,0,0),Text("Вращение","Spin"),ref part.spin);
            if(part.CanLoad){
                string load=string.IsNullOrEmpty(part.ammo)?Text("Общий патрон","Main round"):catalog[part.ammo].name;
                if(KeyButton(new Rect(x,690,330,31),load,false,true)){category=4;individual=true;search="";scroll=Vector2.zero;}
                if(part.kind==5)Label(new Rect(x,725,155,30),Text("Ёмкость   ","Capacity   ")+catalog[part.tpl].capacity,caption,amber);
                else if(KeyButton(new Rect(x,725,155,30),part.muted?Text("Отключён","Disabled"):Text("Активен","Active"),!part.muted))ModifyPart(p=>p.muted=!p.muted);
                if(KeyButton(new Rect(x+160,725,170,30),Text("Боеприпас ↺","Reset round")))ModifyPart(p=>p.ammo=p.kind==7?StandardGrenade(catalog[p.tpl]):null);
            }else{
                var e=catalog[part.tpl];
                Label(new Rect(x,687,328,30),Text("Эргономика  ","Ergo  ")+e.mod.Ergonomics+"     "+Text("Отдача  ","Recoil  ")+e.mod.Recoil+"%",caption,mutedInk);
                Label(new Rect(x,723,328,30),Device(e)=="Adapter"?Text("Опора  /  особая логика зависит от мода","Anchor  /  custom logic needs its plugin"):Effect(e),sub,amber);
            }
            if(KeyButton(new Rect(x,769,159,37),Text("Копия ветки","Duplicate"))){
                var r=draft.Copy();int i=r.Duplicate(index);if(i>=0)ReplacePlan(r,i);else note=Text("Лимит деталей","Part limit");
            }
            if(KeyButton(new Rect(x+164,769,166,37),Text("Снять ветку","Remove"))){
                var r=draft.Copy();int next=r.Cut(index);ReplacePlan(r,next);
            }
        }
        void CenterPanel(){
            int x=356;
            Label(new Rect(x,79,349,26),Text("02    /    МОНТАЖНАЯ СХЕМА","02    /    MOUNT PREVIEW"),caption,amber);
            if(KeyButton(new Rect(764,77,92,28),Text("Сбоку","Side"))){ResetView();elevation=azimuth=0;}
            if(KeyButton(new Rect(861,77,100,28),Text("Спереди","Front"))){ResetView();azimuth=90;elevation=0;}
            if(KeyButton(new Rect(966,77,100,28),Text("Обзор","Orbit")))ResetView();
            Manipulate(new Rect(x,113,710,374));
            Label(new Rect(x,492,710,30),Text("ЛКМ  перенос   /   ПКМ  поворот детали   /   фон  обзор   /   колесо  масштаб","Drag  mount   /   RMB  rotate part   /   background  orbit   /   wheel  zoom"),sub,mutedInk);
            int feed=draft.parts.Where(p=>p.kind==5).Sum(p=>Math.Min(10000,catalog[p.tpl].capacity));
            string count=Text("Стволы  ","Barrels  ")+(1+draft.parts.Count(p=>p.kind==0&&!p.muted))+"     "+Text("ГП  ","GL  ")+draft.parts.Count(p=>p.kind==7&&!p.muted)+"     "+Text("Подача  ","Feed  ")+(feed==0?"—":feed.ToString());
            Label(new Rect(x,532,427,30),count,caption,Color.white);
            if(KeyButton(new Rect(786,530,280,33),draft.sequence?Text("По очереди","Sequential"):Text("Единый залп","Simultaneous"),true)){
                history.Store(draft);draft.sequence=!draft.sequence;
            }
            if(KeyButton(new Rect(x,576,230,35),"6 × GP-25   /   VOG-25"))ReplacePlan(Rack.Six(draft.source));
            if(KeyButton(new Rect(x+237,576,233,35),"10 ×   /   .50 BMG"))ReplacePlan(Rack.Ten(draft.source));
            if(KeyButton(new Rect(x+477,576,233,35),"CROSS   /   VSS"))ReplacePlan(Rack.Cross(draft.source));
            Label(new Rect(x,628,214,31),Text("ЧЕРТЕЖИ","BLUEPRINTS"),caption,amber);
            for(int i=0;i<6;i++)if(KeyButton(new Rect(x+151+i*43,628,39,30),(i+1).ToString(),bookmark==i))bookmark=i;
            try{
                if(KeyButton(new Rect(x+420,628,140,30),Text("В слот","Save slot"))){
                    Blueprints.Write(SlotFile,JsonUtility.ToJson(draft,true));note=Text("Записан слот ","Saved slot ")+(bookmark+1);}
                if(KeyButton(new Rect(x+566,628,144,30),Text("Из слота","Load slot")))ReplacePlan(ReadPlan(SlotFile,draft.source,true));
                if(KeyButton(new Rect(x,674,227,35),Text("Код в буфер","Copy code"))){
                    GUIUtility.systemCopyBuffer=Blueprints.Pack(JsonUtility.ToJson(draft));note=Text("Код скопирован","Code copied");}
                if(KeyButton(new Rect(x+235,674,227,35),Text("Из буфера","Paste code")))ReplacePlan(Decode(GUIUtility.systemCopyBuffer,draft.source,true));
                if(KeyButton(new Rect(x+470,674,240,35),Text("Снять всё","Clear all")))ReplacePlan(new Rack{source=draft.source});
            }catch(Exception e){note=Text("Не загружено. ","Failed. ")+e.Message;}
            if(KeyButton(new Rect(x,727,151,40),Text("Шаг назад","Undo"))&&history.Undoable)Undo(false);
            if(KeyButton(new Rect(x+157,727,151,40),Text("Повторить","Redo"))&&history.Redoable)Undo(true);
            if(KeyButton(new Rect(x+323,727,174,40),Text("Отмена","Cancel"))){Close();return;}
            if(KeyButton(new Rect(x+504,727,206,40),Text("ПРИМЕНИТЬ","APPLY"),true)){Save();return;}
            Label(new Rect(x,779,710,36),note==""?Text("Один штатный патрон на залп. Сборка привязана к этому экземпляру.","One native cartridge per volley. Saved to this weapon."):note,sub,note==""?mutedInk:amber);
        }
        void DrawWorkshop(){
            if(!twisted.Value||local&&!local.IsInventoryOpened){Close();return;}
            var mat=GUI.matrix;var color=GUI.color;int depth=GUI.depth;
            try{
                float s=Mathf.Min(Screen.width/1472f,Screen.height/875f);
                GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1440*s)/2,(Screen.height-844*s)/2),Quaternion.identity,Vector3.one*s);
                GUI.depth=-510;GUI.color=Color.white;Skin();
                if(Event.current.rawType==EventType.MouseUp)editedSlide=false;
                Fill(new Rect(0,0,1440,844),new Color(.053f,.066f,.078f,.998f));
                Fill(new Rect(0,0,8,62),amber);
                Label(new Rect(23,10,700,44),"N.O.C.    /    "+Text("ЕБАНУТЫЕ МОДИФИКАЦИИ","TWISTED WEAPMOD"),title,Color.white);
                Label(new Rect(789,15,633,37),editing.Template.ShortNameLocalizationKey.Localized()+"     /     1.0.0",caption,mutedInk);
                Fill(new Rect(10,65,335,769),plate);Fill(new Rect(1077,65,353,769),plate);
                CatalogPanel();TreePanel();CenterPanel();
                if(!string.IsNullOrEmpty(GUI.tooltip)&&GUI.tooltip.Length>19){
                    string tip=GUI.tooltip;var pos=Event.current.mousePosition;
                    int width=Math.Min(1180,Math.Max(290,(int)caption.CalcSize(new GUIContent(tip)).x+16));
                    Rect box=new Rect(Mathf.Clamp(pos.x+12,0,1440-width),Mathf.Min(808,pos.y+20),width,32);
                    Fill(box,Color.black);Label(box,"  "+tip,caption,Color.white);
                }
            }finally{GUI.matrix=mat;GUI.color=color;GUI.depth=depth;}
        }
    }
}
