using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
namespace Nocturne
{
    internal enum Dial
    {
        Health, Weight, Food, Stamina, Bonus, Shield, Wear, WearRate, Workshop, Fx,
        Heat, Distance, Gain, Bright, Signal, Bots, Chance, Skill, Regroup, Gate,
        Interchange, Sandbox, High, Resort, Lab, Day, Night, Reserve,
        Revenge, Length, Early, Late, PA, Volume, Echo, Lead, Rays, Auto, Fps, Patrol
    }
    internal sealed class Setting
    {
        public Dial id;
        public int tab;
        public string label,tip,unit;
        public float min,max,step,initial;
        public bool Flag => min==0 && max==1 && step==1;
        public Setting(Dial key,int page,string name,string detail,float value=1,float lo=0,float hi=1,float inc=1,string suffix="")
        { id=key;tab=page;label=name;tip=detail;initial=value;min=lo;max=hi;step=inc;unit=suffix; }
        public float Clip(float n) => float.IsNaN(n)||float.IsInfinity(n)?initial:Math.Max(min,Math.Min(max,n));
        public float Snap(float n) => Clip((float)Math.Round(min+Math.Round((Clip(n)-min)/step,MidpointRounding.AwayFromZero)*step,3));
    }

    internal sealed class Desk
    {
        public static readonly string[] Maps={"interchange","sandbox","sandbox_high","shoreline","laboratory","factory4_day","factory4_night","rezervbase"};
        public static readonly Setting[] Specs=Make();
        static Setting[] Make()
        {
            var a=new List<Setting>{
                new Setting(Dial.Health,0,"Бессмертие|Invulnerability","Защита здоровья и конечностей своего персонажа|Protect your health and limbs",0),
                new Setting(Dial.Weight,0,"Без перегруза|Ignore encumbrance","Вес предметов в инвентаре остаётся прежним|Item weights in the inventory stay unchanged",0),
                new Setting(Dial.Food,0,"Питание и вода|Energy and hydration","Восполнить запасы и отключить расход|Refill both reserves and stop consumption",0),
                new Setting(Dial.Stamina,0,"Выносливость|Endurance","Бег, удержание оружия и запас дыхания|Running, weapon handling and breath",0),
                new Setting(Dial.Bonus,1,"Бонусы формы|Uniform bonuses","Куртка питает, брюки снимают перегруз. Обе вещи дают выносливость|Jacket sustains arms and energy. Pants aid running and carry weight",0),
                new Setting(Dial.Shield,1,"Защита ткани БР2+|Class 2+ fabric","Куртка и брюки своего персонажа|Your N.O.C. jacket and trousers",0),
                new Setting(Dial.Wear,1,"Особый износ|Custom wear","Для всех элементов брони N.O.C.|Applies to N.O.C. armour components",0),
                new Setting(Dial.WearRate,1,"Доля износа|Wear rate","0% сохраняет прочность, 100% даёт обычный износ|0% prevents wear, 100% uses normal wear",1,0,100,1,"%"),
                new Setting(Dial.Workshop,2,"Twisted Weapmod","ПКМ по оружию открывает родную сборку EFT|Right-click a weapon to open the EFT editor",0),
                new Setting(Dial.Fx,2,"Эффекты эксперимента|Experiment effects","Только для отдельной виртуальной мастерской|Only in the separate experimental workshop"),
                new Setting(Dial.Heat,3,"Q4 Fusion","Подсветка целей, рамка и дальномер|Target assist, frame and rangefinder"),
                new Setting(Dial.Distance,3,"Дальность|Range","Только загруженные игрой цели|Only targets loaded by the game",1200,25,2500,25," м| m"),
                new Setting(Dial.Gain,3,"Автоэкспозиция|Adaptive gain","Снижает усиление на ярком свету|Reduce gain in bright light"),
                new Setting(Dial.Bright,3,"Яркость|Brightness","Усиление изображения прибора|Image intensity",1,.25f,2,.05f,"×"),
                new Setting(Dial.Signal,3,"Чувствительность|Sensitivity","Уровень видимого теплового сигнала|Visible thermal signal strength",1,.25f,2,.05f,"×"),
                new Setting(Dial.Bots,4,"Группа N.O.C.|N.O.C. squad","Отключение отменяет будущий выход|Disable upcoming deployments"),
                new Setting(Dial.Chance,4,"Шанс появления|Spawn chance","Для обычных рейдов, со следующего входа|Applies to the next normal raid",100,0,100,1,"%"),
                new Setting(Dial.Skill,4,"Сложность|Difficulty","Для всех четырёх бойцов в следующем рейде|All four operators on next deployment",3,0,3),
                new Setting(Dial.Regroup,4,"Перегруппировка|Regroup","Собирать отставших вне боя|Bring stragglers back outside combat"),
                new Setting(Dial.Gate,4,"Контроль выходов|Exit control","Один выход и переходы до гибели всей группы|One exit plus transits until all four die"),
            };
            string[] labels={"Развязка|Interchange","Эпицентр|Ground Zero","Эпицентр 21+|Ground Zero 21+","Берег  /  Санаторий|Shoreline  /  Resort","Лаборатория|The Lab","Завод  /  день|Factory  /  Day","Завод  /  ночь|Factory  /  Night","Резерв|Reserve"};
            for(int i=0;i<Maps.Length;i++)a.Add(new Setting(Dial.Interchange+i,4,labels[i],"",Operation.Normal[Maps[i]],0,180,1," мин| min"));
            a.AddRange(new[]{
                new Setting(Dial.Revenge,5,"Ответная зачистка|Retaliation","После четырёх личных убийств в обычном рейде|Triggered by four personal kills in a normal raid"),
                new Setting(Dial.Length,5,"Длительность|Duration","Для следующего цикла на всех боевых картах|Next cycle, across all combat maps",3,1,12,1),
                new Setting(Dial.Early,5,"Самый ранний выход|Earliest arrival","От начала рейда|Elapsed raid time",300,10,3600,5),
                new Setting(Dial.Late,5,"Самый поздний выход|Latest arrival","Случайный момент в этом интервале|Random time within this window",480,10,3600,5),
                new Setting(Dial.PA,6,"Оповещения|Announcements","Три гудка и голос перед появлением группы|Three tones and a voice warning"),
                new Setting(Dial.Volume,6,"Громкость|Volume","Только громкоговорители N.O.C.|N.O.C. broadcasts only",.65f,0,1,.01f,"%vol"),
                new Setting(Dial.Echo,6,"Отражение звука|Spatial echo","Второй сигнал со стороны отряда|Secondary signal from the deployment area"),
                new Setting(Dial.Lead,6,"Опережение|Warning lead","Запись всегда успеет прозвучать целиком|The recording always has time to finish",12,2,90,1," с| s"),
                new Setting(Dial.Rays,7,"Лучи Q4 за кадр|Q4 rays per frame","Выше лимит — точнее границы укрытий|More rays improve cover boundaries",960,128,4096,32),
                new Setting(Dial.Auto,7,"Адаптивный лимит|Adaptive budget","Снижает нагрузку Q4 при падении FPS|Reduce Q4 work when frame rate drops",0),
                new Setting(Dial.Fps,7,"Целевая частота|Target frame rate","Ориентир для автоматики, без ограничения кадров|Budget target only, no frame cap",60,30,165,5," FPS"),
                new Setting(Dial.Patrol,7,"Интервал проверки|Squad interval","Проверка целей группы после сбора четвёрки|Hostility checks once all four have arrived",1.25f,.5f,3,.25f," с| s")
            });
            return a.ToArray();
        }
        public bool KitAvailable, KitPending, Verifying;
        public string Uniform="", Shortcut="";
        public bool Ru, Raid, Allowed, CanReset, Confirm, MapsOpen, PlatesOpen, AudioOn;
        public string Key="Insert", WeaponName="", Status="", Feedback="", Buttons="T  /  ]";
        public int Page, WeaponIndex, WeaponCount, CurrentFPS, Memory, Cap, Used, Remaining;
        public readonly int[] Condition=new int[35];
        public readonly float[] V=new float[Specs.Length], Saved=new float[Specs.Length];
        public string L(string a){int p=a.IndexOf('|');return p<0?a:Ru?a.Substring(0,p):a.Substring(p+1);}
        public Desk(bool ru){
            Ru=ru;
            foreach(var d in Specs)V[(int)d.id]=Saved[(int)d.id]=d.initial;
            for(int i=0;i<35;i++)Condition[i]=-3;
        }
        public float Get(Dial id)=>V[(int)id];
        public bool On(Dial id)=>Get(id)>.5f;
        public int Changes{
            get{int n=0;for(int i=0;i<V.Length;i++)if(V[i]!=Saved[i])n++;return n;}
        }
        public void Set(Dial id,float value){
            Feedback="";
            V[(int)id]=Specs[(int)id].Snap(value);
            if(Get(Dial.Early)>Get(Dial.Late)){
                if(id==Dial.Early)V[(int)Dial.Late]=Get(id);
                else V[(int)Dial.Early]=Get(Dial.Late);
            }
        }
        public void Defaults(){
            foreach(var s in Specs)if(s.tab==Page)V[(int)s.id]=s.initial;
            Feedback="";
        }
        public void Revert(){Array.Copy(Saved,V,V.Length);Feedback="";}
        public void Accept(){Array.Copy(V,Saved,V.Length);}
        public string Format(Dial id){
            float n=Get(id);
            if(id==Dial.Skill)return L(new[]{"Лёгкая|Easy","Обычная|Normal","Сложная|Hard","Невозможная|Impossible"}[(int)n]);
            if(id==Dial.Volume)return Math.Round(n*100)+"%";
            if(id==Dial.Early||id==Dial.Late)return ((int)n/60).ToString("00")+":"+((int)n%60).ToString("00");
            if(id>=Dial.Interchange&&id<=Dial.Reserve&&n==0)return L("Выкл.|Off");
            return n.ToString("0.##",CultureInfo.InvariantCulture)+L(Specs[(int)id].unit);
        }
        public static int Budget(int limit,bool auto,float rate,int goal){
            limit=Math.Max(128,Math.Min(4096,limit));
            if(!auto||rate<=0||float.IsNaN(rate)||goal<=0||rate>=goal)return limit;
            return Math.Max(128,(int)(limit*Math.Max(.25f,rate/goal)));
        }
    }
}
