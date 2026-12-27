using BepInEx;
using BepInEx.Configuration;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.Trading;
using EFT.AssetsManager;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;
namespace Nocturne
{
    public partial class Plugin
    {
        ConfigEntry<bool> twisted;
        GameObject veil;
        static void Menu(object __instance, ItemContext __0)
        {
            if (!app || app.desk!=null || !app.twisted.Value || !(__0?.Item is Weapon w))
                return;
            try
            {
                if (!app.Own(__instance, w))
                    return;
                app.ru = LocalizationManager.Instance?.Culture?.StartsWith("ru", StringComparison.OrdinalIgnoreCase) == true;
                var menu = AccessTools.Property(typeof(ItemUiContext), "ContextMenu").GetValue(__instance);
                var buttons = AccessTools.Field(typeof(SimpleContextMenu), "_interactionButtonsContainer").GetValue(menu);
                Action open = () =>
                {
                    try
                    {
                        AccessTools.Method(typeof(SimpleContextMenu), "Close").Invoke(menu, null);
                        if (app.Own(__instance, w))
                            app.RequestBuild((ItemUiContext)__instance,w);
                    }
                    catch (Exception e) { app.Close(); app.Logger.LogError(e); }
                };
                AccessTools.Method(typeof(InteractionButtonsContainer), "CreateDynamicContextButton").Invoke(buttons, new object[]{
                    new DynamicContextInteraction("Nocturne.Workshop",app.Text("Ебанутые модификации","Twisted Weapmod"),open,null)});
            }
            catch (Exception e) { app.Logger.LogWarning(e.Message); }
        }
        void EnsureVeil()
        {
            if (veil)
                return;
            var img = Type.GetType("UnityEngine.UI.Image, UnityEngine.UI", true);
            var ray = Type.GetType("UnityEngine.UI.GraphicRaycaster, UnityEngine.UI", true);
            veil = new GameObject("NOCTURNE inventory shield", typeof(RectTransform), typeof(Canvas), ray);
            Object.DontDestroyOnLoad(veil);
            var canvas = veil.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32760;
            var overlay = new GameObject("Input shield", typeof(RectTransform), img);
            var tr = (RectTransform)overlay.transform;
            tr.SetParent(veil.transform, false);
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = tr.offsetMax = Vector2.zero;
            img.GetProperty("color").SetValue(overlay.GetComponent(img), new Color(0, 0, 0, .002f));
        }
        Weapon editing;
        Rack draft;
        readonly Dictionary<string,Entry> catalog=new Dictionary<string,Entry>();
        readonly List<Entry> library=new List<Entry>();
        string catalogLanguage;
        sealed class Entry
        {
            public string tpl,name,match;
            public int kind,width,capacity;
            public ModTemplate mod;
            public bool grenade;
            public Solid geometry;
        }
        int index=-1,category,bookmark;
        bool ru,dirty,individual;
        string search="",note="";
        float azimuth,elevation,zoom;
        Vector2 scroll,tree;
        BenchHistory history;
        Rig preview;
        BenchView viewport;
        Texture2D viewTex;
        string Text(string r,string en)=>ru?r:en;
        static readonly string Folder=Path.Combine(BepInEx.Paths.ConfigPath,"Nocturne");
        static string Location(Weapon w)=>Path.Combine(Folder,w.Id+".json");
        string SlotFile=>Path.Combine(Folder,"Twisted","slot-"+(bookmark+1)+".json");
        bool Own(object ctx,Weapon w)
        {
            if(w==null || !Rack.Key(w.Id))return false;
            Inventory inv=local?local.Inventory:((AccessTools.Field(typeof(ItemUiContext),"_inventoryController")?.GetValue(ctx) as InventoryController)??w.Owner as InventoryController)?.Inventory;
            bool Has(Item it)=>it!=null&&ItemExtensions.GetAllItems(it).Any(i=>i.Id==w.Id);
            return Has(inv?.Equipment)||!local&&Has(inv?.Stash);
        }
        static int Kind(ItemTemplate t){
            if(t is BarrelTemplate||t.StringId=="57838c962459774a1651ec63")return 0;
            if(t is StockTemplate)return 1;
            if(t is PistolGripTemplate)return 2;
            if(t is ForegripTemplate)return 3;
            if(t is MagazineTemplate)return 5;
            if(t is HandguardTemplate)return 6;
            if(t is LauncherTemplate)return 7;
            if(t is MuzzleModTemplate)return 8;
            if(t is SightModTemplate)return 9;
            if(t is TacticalComboTemplate||t is FlashlightTemplate||t is LightLaserTemplate)return 10;
            if(t is ModTemplate)return 11;
            if(t is AmmoTemplate a && !string.IsNullOrEmpty(a.Caliber) && a.InitialSpeed>0 &&
              (a.HasGrenaderComponent||a.Damage>0&&a.ProjectileCount>=1))return 4;
            return -1;
        }
        void Index(){
            var language=LocalizationManager.Instance?.Culture??"";
            if(catalog.Count>0 && catalogLanguage==language)return;
            catalogLanguage=language;catalog.Clear();library.Clear();
            foreach(var pair in Singleton<ItemFactory>.Instance.ItemTemplates){
                var t=pair.Value;if(t==null||!Rack.Key(t.StringId))continue;
                int kind=Kind(t);if(kind<0)continue;
                string name=t._name;
                try{name=t.NameLocalizationKey.Localized()??name;}catch{}
                if(string.IsNullOrEmpty(name))name=t.StringId;
                var e=new Entry{tpl=t.StringId,kind=kind,width=t.Width,mod=t as ModTemplate};
                if(t is AmmoTemplate a){
                    e.grenade=a.HasGrenaderComponent||a.StringId==Rack.Vog;
                    name=a.Caliber.Replace("Caliber","")+"  /  "+name;
                }
                if(t is MagazineTemplate m){
                    e.capacity=Math.Max(0,m.Cartridges?.FirstOrDefault()?.MaxCount??0);
                    if(e.capacity==0)try{e.capacity=(Virtual(t.StringId) as Magazine)?.Cartridges?.MaxCount??0;}catch{}
                    if(e.capacity<=0)continue;
                    if(e.capacity>0)name="["+e.capacity+"]  "+name;
                }
                if(t.StringId==Rack.Vss)name+="  /  VSS";
                if(t.StringId==Rack.GP)name+="  /  GP-25";
                e.name=name;e.match=name+" "+t._name+" "+t.StringId;
                catalog[t.StringId]=e;
            }
            library.AddRange(catalog.Values.OrderBy(e=>e.name,StringComparer.CurrentCultureIgnoreCase));
            Logger.LogInfo("Twisted / "+string.Join(", ",library.GroupBy(Device).Select(g=>g.Key+" "+g.Count())));
        }
        static float Span(Weapon w)=>Mathf.Clamp(w.Template.Width*.116f,.19f,.86f);
        Solid Shape(Part p){
            Entry e=catalog[p.tpl];
            if(e.geometry!=null)return e.geometry;
            float size=p.kind==0?Mathf.Clamp(.118f*e.width,.163f,.73f):
                p.kind==1?.28f:p.kind==5?(e.capacity>=60?.143f:.165f):p.kind==6?.235f:
                p.kind==7?.277f:p.kind==8?Mathf.Clamp(.083f*e.width,.078f,.27f):
                p.kind==9?.167f:p.kind>=10?.105f:.114f;
            return e.geometry=Solid.Make(p.kind,size,e.capacity,e.tpl==Rack.Vss);
        }
        string StandardGrenade(Entry e){
            var slots=(e.mod as LauncherTemplate)?.Chambers;
            if(slots!=null)foreach(var slot in slots)foreach(var filter in slot?.Filters??Array.Empty<ItemFilter>())
              foreach(var id in filter.Filter??Array.Empty<MongoID>())
                if(catalog.TryGetValue(id.ToString(),out var a)&&a.kind==4&&a.grenade)return a.tpl;
            if(e.tpl=="6357c98711fb55120211f7e1"&&catalog.ContainsKey("5ede4739e0350d05467f73e8"))return "5ede4739e0350d05467f73e8";
            return catalog.ContainsKey(Rack.Vog)?Rack.Vog:library.FirstOrDefault(x=>x.grenade)?.tpl;
        }
        bool IsRound(string tpl)=>!string.IsNullOrEmpty(tpl)&&catalog.TryGetValue(tpl,out var a)&&a.kind==4;
        bool Known(Rack r){
            if(r==null||!r.Valid() || r.round!=""&&!IsRound(r.round))return false;
            foreach(var p in r.parts){
                if(!catalog.TryGetValue(p.tpl,out var e)||p.kind!=e.kind)return false;
                if((p.kind==7||!string.IsNullOrEmpty(p.ammo))&&!IsRound(p.ammo))return false;
            }
            return true;
        }
        Rack ReadPlan(string path,string tpl,bool adapt){
            if(!File.Exists(path)||new FileInfo(path).Length>Blueprints.Limit)throw new FormatException(Text("Слот пуст или файл слишком большой","Slot empty or file too large"));
            return Decode(File.ReadAllText(path),tpl,adapt);
        }
        Rack Decode(string input,string tpl,bool adapt){
            var r=JsonUtility.FromJson<Rack>(Blueprints.Unpack(input));
            if(!adapt&&r?.parts!=null)foreach(var p in r.parts)
                if(p!=null&&p.kind>=0&&p.kind<=3&&Rack.Key(p.tpl)&&catalog.TryGetValue(p.tpl,out var entry)&&entry.kind!=4&&entry.kind!=7)p.kind=entry.kind;
            if(!Known(r)||!adapt&&tpl!=r.source)throw new FormatException(Text("Нет шаблона или нарушено крепление","Missing template or invalid link"));
            r.source=tpl;return r;
        }
        Rack Load(Weapon w,bool previewSaved=false){
            if((previewSaved || (experimentalIds.Contains(w.Id) && !nativeIds.Contains(w.Id))) && Rack.Key(w.Id)&&File.Exists(Location(w)))try{
                Index();return ReadPlan(Location(w),w.StringTemplateId,false);
            }catch(Exception e){Logger.LogWarning("Twisted / "+e.Message);}
            return new Rack{source=w.StringTemplateId};
        }
        void Save(){
            try{
                if(!Known(draft)||!new Rig().Build(draft,Span(editing),Shape))throw new FormatException(Text("Проверь крепления","Check anchors"));
                var dest=Location(editing);
                if(File.Exists(dest)){
                    try{ReadPlan(dest,editing.StringTemplateId,false);}
                    catch{File.Copy(dest,dest+"."+DateTime.UtcNow.Ticks+".backup",false);}
                }
                if(draft.Empty){if(File.Exists(dest))File.Delete(dest);}
                else Blueprints.Write(dest,JsonUtility.ToJson(draft,true));
                var w=editing;ChooseExperiment(w);InvalidateBench(w.Id);ClearModel();Close();
                try{w.RaiseRefreshEvent(true,false);}catch(Exception e){Logger.LogDebug(e.Message);}
            }catch(Exception e){note=e.Message;}
        }
        void Open(Weapon w)=>RequestBuild(ItemUiContext.Instance,w);
        void OpenExperiment(Weapon w){
            Index();draft=Load(w,true);history=new BenchHistory();
            search="";
            note=draft.Empty&&File.Exists(Location(w))?Text("Не все шаблоны доступны. Старая сборка сохранена на диске.","Missing template. Previous build still on disk."):"";category=0;individual=false;tree=scroll=Vector2.zero;
            viewport=new BenchView(710,374);
            viewTex=new Texture2D(710,374,TextureFormat.RGBA32,false){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            EnsureVeil();veil.SetActive(true);editing=w;ResetView();Choose(draft.parts.Count-1);drag=0;
        }
        void Close(){
            editing=null;draft=null;history=null;preview=null;viewport=null;drag=0;
            if(viewTex)Object.Destroy(viewTex);viewTex=null;
            if(veil)veil.SetActive(false);
        }
        static void Shut(){if(app&&app.editing!=null)app.Close();}
        void Choose(int n){index=n;dirty=true;individual=false;}
        void ResetView(){azimuth=25;elevation=16;zoom=1;dirty=true;}
        void ReplacePlan(Rack plan,int select=-99){
            if(!Known(plan)||!new Rig().Build(plan,Span(editing),Shape)){
                note=Text("Не хватает детали или нет контакта","Part unavailable or no contact");return;
            }
            history.Store(draft);draft=plan;
            Choose(select==-99?draft.parts.Count-1:select);tree.y=99999;note="";
        }
        void Select(Entry e){
            var next=draft.Copy();
            if(e.kind==4){
                if(individual&&index>=0&&next.parts[index].CanLoad)next.parts[index].ammo=e.tpl;
                else next.round=e.tpl;
                bool one=individual;ReplacePlan(next,index);individual=one;return;
            }
            if(next.parts.Count>=Rack.Limit){note=Text("До 48 деталей","Up to 48 parts");return;}
            int kind=e.kind;
            float angle=kind==1||kind==2||kind==3||kind==5?180:kind==0||kind==7?90:0;
            bool OnAngle(float a)=>next.parts.Any(x=>x.kind==kind&&x.parent<0&&Math.Abs(Part.Wrap(x.roll-a))<1);
            for(int i=0;i<48&&OnAngle(angle);i++)angle=Part.Wrap(angle+47);
            next.parts.Add(new Part{tpl=e.tpl,kind=kind,slide=kind==1?.01f:kind==0?.91f:kind==2?.09f:kind==5?.39f:kind==7?.71f:kind==8?.99f:.55f,
                roll=angle,spin=kind==7?Part.Wrap(angle+180):0,ammo=kind==7?StandardGrenade(e):null});
            ReplacePlan(next);
        }
    }
}
