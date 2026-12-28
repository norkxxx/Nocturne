using System;
using System.Collections.Generic;

namespace Nocturne
{
    internal enum ActionId {
        None, Tab, Toggle, Slide, Less, More, Flip, Apply, Undo, Defaults, Close,
        Previous, Next, Edit, Experiment, Catalog, Reset, Alert, Sweep, Stop, Report, GiveKit, VerifyClothes
    }
    internal struct Region
    {
        public int x,y,w,h,key;
        public ActionId action;
        public bool Contains(float px,float py)=>px>=x&&px<x+w&&py>=y&&py<y+h;
        public void Drag(Desk d,float px){
            var s=Desk.Specs[key];
            d.Set(s.id,s.min+(px-x)/w*(s.max-s.min));
        }
        // Only confirmed, external actions reach Unity. Everything else is a draft.
        public ActionId Press(Desk d,float px)
        {
            bool confirm=d.Confirm;
            d.Confirm=false; d.Feedback="";
            switch(action){
                case ActionId.Tab:d.Page=key;return action;
                case ActionId.Flip:
                    if(d.Page==1)d.PlatesOpen=!d.PlatesOpen;
                    if(d.Page==4)d.MapsOpen=!d.MapsOpen;
                    return action;
                case ActionId.Slide:Drag(d,px);break;
                case ActionId.More:case ActionId.Less:
                    d.Set((Dial)key,d.V[key]+(action==ActionId.More?1:-1)*Desk.Specs[key].step);break;
                case ActionId.Toggle:d.Set((Dial)key,1-d.V[key]);break;
                case ActionId.Defaults:d.Defaults();break;
                case ActionId.Undo:d.Revert();break;
                case ActionId.Reset:
                    if(d.CanReset&&confirm)return action;
                    d.Confirm=d.CanReset;break;
                default:return action;
            }
            return ActionId.None;
        }
    }
    internal struct Stroke
    {
        public int x,y,w,h,color,size,align;
        public bool bold;
        public string text;
    }
    // IMGUI and the offline layout tests consume the exact same draw list and hit boxes.
    internal sealed class DeskCanvas
    {
        public const int Width=1200,Height=756;
        const int Gold=0xe5bd73,Paper=0xe9edf0,Soft=0xa7b0b8,Gray=0x818c96,Ink=0x101316,
            Surface=0x161a1e,Tile=0x1d2328,Edge=0x30373d,Hover=0x3c444b,Dim=0x252c31,Red=0xfa947e;
        const int X=282,W=886;
        static readonly string[] Names={"GOD MODE","ARMORY","TWISTED WEAPMOD","Q4 FUSION","N.O.C.","CLEANUP","AUDIO","PERFORMANCE"};
        static readonly string[] Titles={
            "Защита персонажа|Character protection","Экипировка|Armory","Twisted Weapmod","Q4 Fusion",
            "Отряд N.O.C.|N.O.C. squad","Зачистка|Cleanup","Оповещения|Audio","Производительность|Performance"};
        static readonly string[] Info={
            "Четыре независимых режима для своего персонажа|Four independent options for your character",
            "Параметры комплекта N.O.C.|N.O.C. equipment settings",
            "Сборка EFT  /  Обвесы по типу слота|EFT build editor  /  Attachments by socket type",
            "Работает с опущенным прибором Q4|Active with the Q4 visor down",
            "Время отсчитывается от начала рейда|Timing starts at raid entry",
            "Рейд засчитывается после прибытия всех четверых|A sweep counts once all four have arrived",
            "Сигнал и голос группы до её появления|Tones and voice before deployment",
            "Число ботов остаётся прежним|Bot counts stay unchanged"};
        public readonly List<Stroke> Draw=new List<Stroke>(200);
        public readonly List<Region> Hits=new List<Region>(40);
        Desk d;
        int hover;
        string L(string a)=>d.L(a);
        void Rect(int x,int y,int w,int h,int color){
            if(w>0&&h>0)Draw.Add(new Stroke{x=x,y=y,w=w,h=h,color=color});
        }
        void Text(int x,int y,int w,int h,string t,int size,int color=Paper,int align=0,bool bold=false){
            if(!string.IsNullOrEmpty(t))Draw.Add(new Stroke{x=x,y=y,w=w,h=h,color=color,text=t,size=size,align=align,bold=bold});
        }
        bool Hit(int x,int y,int w,int h,ActionId a,int key=0){
            Hits.Add(new Region{x=x,y=y,w=w,h=h,action=a,key=key});return hover==Hits.Count-1;
        }
        public int At(float x,float y){
            for(int i=Hits.Count-1;i>=0;i--)if(Hits[i].Contains(x,y))return i;
            return -1;
        }
        void Button(int x,int y,int w,string label,ActionId a,bool active=true,bool accent=false,int h=38,int key=0){
            bool hot=active&&Hit(x,y,w,h,a,key);
            bool warn=a==ActionId.Reset&&d.Confirm;
            Rect(x,y,w,h,!active?Tile:warn?Red:accent?hot?0xffdb94:Gold:hot?Hover:Edge);
            Text(x,y,w,h,label,a==ActionId.GiveKit?12:14,!active?Gray:warn||accent?Ink:Paper,1,true);
        }
        void Rail()
        {
            Rect(0,0,Width,Height,Surface);Rect(0,0,250,Height,Ink);
            Rect(249,0,1,Height,Edge);Rect(0,0,250,3,Gold);
            for(int i=0;i<14;i++){
                Rect(33-i,37+2*i,7,2,Gold); Rect(45-i,37+2*i,7,2,Gold);
            }
            Text(64,29,183,42,"NOCTURNE",24,Paper,0,true);
            Text(65,70,166,19,"SPT    /    1.0.0",13,Gold,0,true);
            Rect(20,114,208,1,Edge);
            for(int i=0;i<8;i++){
                int y=140+i*58;
                bool selected=d.Page==i,hot=Hit(10,y,229,50,ActionId.Tab,i);
                if(selected||hot)Rect(10,y,229,50,selected?0x302a20:Tile);
                if(selected)Rect(10,y,3,50,Gold);
                Text(25,y,29,50,"0"+(i+1),13,selected?Gold:Gray);
                Text(61,y,171,50,Names[i],14,selected?Gold:hot?Paper:Soft,0,true);
                foreach(var s in Desk.Specs)if(s.tab==i&&d.Get(s.id)!=d.Saved[(int)s.id]){
                    Rect(226,y+23,5,5,Gold);break;
                }
            }
            Button(10,605,229,d.KitPending?L("Отправка…|Sending…"):
                d.Raid?L("Выдача вне рейда|Available out of raid"):
                !d.KitAvailable?L("Подожди пару секунд|Please wait"):
                L("Выдать весь комплект NOCTURNE|Get full NOCTURNE kit"),ActionId.GiveKit,d.KitAvailable&&!d.Raid&&!d.KitPending,true,42);
            if(!d.Raid){
                Button(10,653,229,d.Verifying?L("Проверка…|Checking…"):L("Проверить форму|Check uniform"),
                    ActionId.VerifyClothes,!d.Verifying&&!d.KitPending,false,34);
                Text(10,691,229,22,d.Uniform,13,Soft,1,true);
            }else Text(10,670,229,30,L("РЕЙД  /  БЕЗ ПАУЗЫ|RAID  /  LIVE"),13,Red,1,true);
            Text(10,718,229,23,L("Язык игры    /    RU|Game language    /    EN"),13,Soft,1);
        }
        void Header(){
            Text(X,23,580,22,L("НАСТРОЙКИ    /    0|SETTINGS    /    0")+(d.Page+1)+"     "+Names[d.Page],13,Gold,0,true);
            Text(X,48,660,46,L(Titles[d.Page]),31,Paper,0,true);
            Text(X,96,610,24,d.Page==3 && d.Shortcut.Length>0?d.Shortcut:L(Info[d.Page]),15,Soft);
            Text(967,30,143,36,d.Key.ToUpperInvariant()+"   /   ESC",13,Soft,2,true);
            Button(1130,30,38,"×",ActionId.Close,true,false,36);
            if(d.Page==7)Button(936,84,232,L("Сохранить отчёт|Save report"),ActionId.Report);
            if(d.Page==4||d.Page==1){
                bool second=d.Page==4?d.MapsOpen:d.PlatesOpen;
                Button(936,84,232,second?L("‹   Параметры|‹   Settings"):
                    d.Page==4?L("Карты и время   ›|Maps and timing   ›"):L("Прочность   ›|Condition   ›"),ActionId.Flip);
            }
            Rect(X,137,W,1,Edge);
        }
        void Row(Setting s,int y,bool compact)
        {
            int k=(int)s.id,h=compact?53:84,cy=y+h/2;
            float v=d.V[k];
            bool toggle=s.Flag;
            bool hot=toggle&&Hit(X,y,W,h,ActionId.Toggle,k);
            Rect(X,y,W,h,hot?Dim:Tile);
            if(v!=d.Saved[k])Rect(X,y,3,h,Gold);
            Text(304,cy-(compact?14:27),485,28,L(s.label),18,Paper,0,true);
            if(!compact)Text(304,cy+3,toggle?650:484,23,L(s.tip),14,Soft);
            if(toggle){
                bool on=d.On(s.id);
                Text(941,cy-16,122,32,on?L("ВКЛ|ON"):L("ВЫКЛ|OFF"),13,on?Gold:Soft,2,true);
                Rect(1082,cy-14,62,28,on?Gold:Hover);
                Rect(on?1117:1086,cy-10,23,20,on?Ink:Soft);
            }else{
                bool skill=s.id==Dial.Skill;
                int left=skill?848:796;
                Button(left,cy-17,34,"−",ActionId.Less,v>s.min,false,34,k);
                Button(1110,cy-17,34,"+",ActionId.More,v<s.max,false,34,k);
                if(!skill){
                    int len=154,pos=(int)Math.Round(len*(v-s.min)/(s.max-s.min));
                    bool over=Hit(844,cy-19,len,38,ActionId.Slide,k);
                    Rect(844,cy-2,len,4,Hover);
                    Rect(844,cy-2,pos,4,Gold);
                    Rect(840+pos,cy-10,8,20,over?Paper:Gold);
                }
                Text(skill?886:1006,cy-16,skill?218:97,32,d.Format(s.id),16,Gold,1,true);
            }
        }
        void Plates(){
            for(int j=0;j<2;j++){
                int x=X+451*j;
                Text(x+13,151,226,32,j==0?L("БРОНЯ|ARMOUR"):L("БРОНЯ  /  ШЛЕМ|ARMOUR  /  HELMET"),13,Gold,0,true);
                Text(x+241,151,88,32,L("БР6|CLASS 6"),13,Soft,1,true);
                Text(x+335,151,88,32,L("БР4|CLASS 4"),13,Soft,1,true);
                for(int i=0;i<10;i++){
                    int y=187+42*i,n=j*10+i;
                    bool head=n>=15;int zone=head?n-15:n;
                    Rect(x,y,435,39,i%2==0?Tile:Dim);
                    string prefix=head?L("Шлем   /   |Helmet   /   "):"";
                    Text(x+13,y,224,39,prefix+Protection.Part(head,zone,d.Ru),15,Paper);
                    for(int t=0;t<(head?1:2);t++){
                        int value=d.Condition[head?zone:5+2*zone+t];
                        Text(x+241+t*94,y,88,39,value==-3?"—":Protection.Value(value,d.Ru),15,
                            value<0?Gray:value<=Kit.Strength/2?Red:value<Kit.Strength?Gold:Paper,1,true);
                    }
                }
            }
            Text(X,613,W,27,L("Надетая экипировка N.O.C.     /     максимум 2 500     /     прочерк — нет данных|Equipped N.O.C. gear     /     maximum 2,500     /     dash means unavailable"),14,Soft);
        }
        void Extra()
        {
            switch(d.Page){
            case 0:
                Rect(X,538,W,87,Dim);Rect(X,538,3,87,Gold);
                Text(304,547,841,29,L("Бонусы формы N.O.C.|N.O.C. uniform bonuses")+(d.Status.Length>0?"    /    "+d.Status:""),16,Gold,0,true);
                Text(304,579,842,30,L("Форма может сохранять эти эффекты. Отдельный переключатель в ARMORY.|Uniform bonuses can keep these effects active. Toggle them separately in ARMORY."),15,Paper);
                break;
            case 1:
                Text(X,541,W,32,L("Состояние пяти зон шлема, пятнадцати плит и пятнадцати пакетов — в разделе «Прочность».|Open Condition to inspect five helmet zones, fifteen plates and fifteen soft inserts."),15,Soft);break;
            case 2:
                Text(X,357,W,27,L("МОЁ ОРУЖИЕ|MY WEAPONS"),13,Gold,0,true);
                bool has=d.WeaponCount>0;
                Rect(X,395,W,71,Tile);
                Button(298,411,43,"‹",ActionId.Previous,d.WeaponCount>1);
                Text(362,407,436,47,d.WeaponName,18,Paper,0,true);
                Text(797,407,89,47,has?(d.WeaponIndex+1)+" / "+d.WeaponCount:"—",15,Soft,2);
                Button(901,411,43,"›",ActionId.Next,d.WeaponCount>1);
                Button(959,411,192,L("Сборка EFT|EFT editor"),ActionId.Edit,has&&d.Allowed&&d.On(Dial.Workshop)&&d.Changes==0,true);
                Text(X,476,W,30,!d.Allowed?L("В рейде открой инвентарь перед вызовом меню.|In raid, open inventory before opening this menu."):
                    !d.On(Dial.Workshop)?L("Включи Twisted Weapmod и примени настройки.|Enable Twisted Weapmod and apply settings."):
                    d.Changes>0?L("Сначала примени или отмени изменения.|Apply or revert changes first."):
                    L("Калибр задают патроны в магазине. Сначала выстрелит патрон из патронника.|Loaded magazines set caliber. Chambered rounds fire first."),15,Soft);
                Button(X,547,264,L("Каталог обвесов   /   TSV|Attachment list   /   TSV"),ActionId.Catalog);
                Button(576,547,575,L("Экспериментальная мастерская   /   отдельное окно|Experimental workshop   /   separate window"),ActionId.Experiment,has&&d.Allowed&&d.On(Dial.Workshop)&&d.Changes==0);break;
            case 4:
                if(d.MapsOpen)Text(X,616,W,26,L("0 мин отключает обычный выход на карте. Зачистка работает отдельно.|0 min disables normal spawns on this map. Cleanup is independent."),14,Soft);break;
            case 5:
                Rect(X,535,W,95,Dim);
                Text(304,543,567,34,d.Status,17,Gold,0,true);
                Text(304,578,549,33,d.Confirm?L("Ещё раз для сброса. Esc отменяет действие.|Click again to reset. Esc cancels."):
                    L("Осталось рейдов зачистки    /    |Sweep raids remaining    /    ")+d.Remaining,15,d.Confirm?Red:Paper);
                Button(888,563,259,d.Confirm?L("Подтвердить сброс|Confirm reset"):L("Сбросить очередь|Reset queue"),ActionId.Reset,d.CanReset);break;
            case 6:
                Text(X,533,W,28,L("ПРОСЛУШИВАНИЕ|PREVIEW"),13,Gold,0,true);
                Button(X,572,227,L("Появление отряда|Deployment"),ActionId.Alert);
                Button(X+239,572,227,L("Протокол зачистки|Cleanup protocol"),ActionId.Sweep);
                Button(X+478,572,140,L("Стоп|Stop"),ActionId.Stop,d.AudioOn);break;
            case 7:
                string[] labels={"FPS",L("Память .NET|Managed memory"),L("Лучи Q4   /   лимит|Q4 rays   /   budget")};
                string[] nums={d.CurrentFPS==0?"—":d.CurrentFPS.ToString(),d.Memory+" MiB",d.Used+"   /   "+d.Cap};
                for(int i=0;i<3;i++){
                    int x=X+299*i;Rect(x,536,288,91,Dim);
                    Text(x+18,543,253,27,labels[i],14,Soft);
                    Text(x+18,571,253,43,nums[i],24,Gold,0,true);
                }break;
            }
        }
        void Footer(){
            Rect(250,666,950,90,Ink);
            int n=d.Changes;
            Text(X,637,W,25,d.Feedback,14,Gold);
            Button(X,690,237,L("По умолчанию в разделе|Section defaults"),ActionId.Defaults);
            Text(533,690,269,38,n==0?L("Изменений нет|No pending changes"):L("Изменено    /    |Pending    /    ")+n+L("     Esc отменит|     Esc discards"),14,n>0?Gold:Gray,1);
            Button(824,690,150,L("Отменить|Revert"),ActionId.Undo,n!=0);
            Button(987,690,181,L("Применить|Apply"),ActionId.Apply,n!=0,true);
        }
        public void Release(){d=null;Draw.Clear();Hits.Clear();}
        public void Build(Desk model,int hoverIndex=-1)
        {
            d=model;hover=hoverIndex;Hits.Clear();Draw.Clear();
            Rail();Header();
            if(d.Page==1&&d.PlatesOpen)Plates();
            else{
                bool maps=d.Page==4&&d.MapsOpen;
                int y=155;
                foreach(var s in Desk.Specs){
                    if(s.tab!=d.Page||maps!=(s.id>=Dial.Interchange&&s.id<=Dial.Reserve))continue;
                    Row(s,y,maps);y+=maps?57:94;
                }
                Extra();
            }
            Footer();
        }
    }
}
