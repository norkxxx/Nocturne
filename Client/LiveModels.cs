using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using EFT.HandBook;
using EFT.UI;
using EFT.UI.DragAndDrop;
using HarmonyLib;
using UnityEngine;
using ItemPreset=JsonType.ItemPreset;
using FlatItem=JsonType.FlatItem;

namespace Nocturne
{
    public partial class Plugin
    {
        static readonly Dictionary<string,string> liveNames=new Dictionary<string,string>();
        static readonly FieldInfo bodyTemplate=AccessTools.Field(typeof(Item),"<Template>k__BackingField");
        static readonly FieldInfo stringCache=AccessTools.Field(typeof(Item),"_toStringCache");
        static readonly FieldInfo modelLocales=AccessTools.Field(typeof(LocalizationManager),"_locales");
        static readonly FieldInfo editorTitle=AccessTools.Field(typeof(EditBuildScreen),"_weaponName");

        // Native brief names can append a matching personal preset to a model.
        // Only override for the dedicated Nocturne templates, never their donors.
        static void UseModelName(Item __0,ref string __result)
        {
            if(!(__0 is Weapon w))return;
            string id=w.StringTemplateId;
            if(!FitData.Model(id))return;
            if(liveNames.TryGetValue(id,out var name)){__result=name;return;}
            var manager=LocalizationManager.Instance;
            string key=id+" Name";
            if(manager!=null && manager.HasValidLocalization(key))__result=manager.LocalizedValue(key);
        }
        static void GridModelName(GridItemView __instance,ref string __result)
            =>UseModelName(__instance.Item,ref __result);
        void InitModelNames()
        {
            liveNames.Clear();
            Hook(typeof(ItemFactory),"BriefItemName",nameof(UseModelName),true);
            try{
                foreach(var name in new[]{"LocalizedName","LocalizedShortName"}){
                    var method=AccessTools.Method(typeof(LocalizationExtensions),name,new[]{typeof(Item)});
                    if(method!=null)patches.Patch(method,postfix:new HarmonyMethod(typeof(Plugin),nameof(UseModelName)));
                }
                foreach(var method in AccessTools.GetDeclaredMethods(typeof(GridItemView)).Where(m=>m.Name=="GetItemName" && m.ReturnType==typeof(string)))
                    patches.Patch(method,postfix:new HarmonyMethod(typeof(Plugin),nameof(GridModelName)));
            }catch(Exception e){Logger.LogWarning("Twisted / name display "+e.Message);}
        }
        static void WriteModelLabels(ModelReceipt m,string name)
        {
            liveNames[m.Id]=name;
            if(!(modelLocales?.GetValue(LocalizationManager.Instance) is Dictionary<string,Locale> languages))return;
            foreach(var pair in languages){
                var loc=pair.Value;
                if(loc==null)continue;
                loc[m.Id+" Name"]=loc[m.Id+" ShortName"]=name;
                loc[m.Id+" Description"]=name+(pair.Key=="ru" ?
                    " · Именная сборка NOCTURNE. Установлено деталей — "+m.Parts.Count+"." :
                    " · NOCTURNE custom build. "+m.Parts.Count+" fitted parts.");
            }
        }
        static WeaponTemplate AddTemplate(ItemFactory factory,ModelReceipt m,string name)
        {
            var templates=factory.ItemTemplates;
            if(!templates.TryGetValue(m.Id,out var template)){
                var donor=templates[m.Source] as WeaponTemplate ?? throw new InvalidOperationException("Missing donor");
                // These templates are immutable definitions. Share resource references,
                // never assign the new identity to the original weapon or its children.
                template=(WeaponTemplate)AccessTools.Method(typeof(object),"MemberwiseClone").Invoke(donor,null);
                AccessTools.Field(typeof(ItemTemplate),"<_id>k__BackingField").SetValue(template,new MongoID(m.Id));
                AccessTools.Field(typeof(ItemTemplate),"<_name>k__BackingField").SetValue(template,"nocturne_model_"+m.Id);
                AccessTools.Field(typeof(ItemTemplate),"_children").SetValue(template,new List<ItemTemplate>());
                if(template.StringId!=m.Id)throw new InvalidOperationException("Template identity");
                template.CanSellOnRagfair=true;
                template.ExaminedByDefault=true;
                templates.Add(m.Id,template);
                template.Parent?.AddChild(template);
            }
            if(!(template is WeaponTemplate weapon))throw new InvalidOperationException("Wrong template");
            if(!string.IsNullOrEmpty(m.Feed)){
                new FeedSettings(m.Feed).Install(factory,weapon);
                ResetFeedIndex(m.Id);
            }
            weapon.Name=weapon.ShortName=name;
            weapon.Description=m.Id+" Description";
            WriteModelLabels(m,name);
            return weapon;
        }
        static void BindInstance(Weapon gun,ModelReceipt m,WeaponTemplate template)
        {
            if(gun==null || (gun.StringTemplateId!=m.Source && gun.StringTemplateId!=m.Id))return;
            if(!ReferenceEquals(gun.Template,template))bodyTemplate.SetValue(gun,template);
            stringCache?.SetValue(gun,null);
            if(gun.StringTemplateId!=m.Id)throw new InvalidOperationException("Model swap did not apply");
        }
        static Item InstallPreset(ItemFactory factory,ModelReceipt m,string name)
        {
            var saved=factory.SavedPresets??Array.Empty<ItemPreset>();
            var existing=saved.FirstOrDefault(x=>x!=null && x.Id==m.Build);
            if(existing!=null && existing.Item!=null && existing.Item.StringTemplateId==m.Id){
                existing.Name=name;
                return existing.Item;
            }
            // Rebuild the detached default item using stable server IDs. Never put a
            // live owned Item (or ammo/insurance state) into the factory's preset table.
            var flat=new List<FlatItem>{new FlatItem{_id=m.Root,_tpl=m.Id}};
            foreach(var p in m.Parts)
                flat.Add(new FlatItem{_id=p.key,_tpl=p.template,parentId=p.parent,slotId=p.slot});
            var example=factory.CreateManyItems(flat.ToArray()).First(x=>x.Id==m.Root);
            if(!(example is Weapon))throw new InvalidOperationException("Default gun");
            var row=new ItemPreset{Id=m.Build,Parent=m.Root,Item=example,Name=name,
                Encyclopedia=m.Id,Type=NodeType.Preset,ChangeWeaponName=false,
                Children=m.Parts.Select(p=>new MongoID(p.key)).ToArray()};
            var next=saved.Where(x=>x==null || x.Id!=m.Build).Concat(new[]{row}).ToArray();
            AccessTools.Field(typeof(ItemFactory),"_savedPresets").SetValue(factory,next);
            var lookup=(Dictionary<MongoID,Item>)AccessTools.Field(typeof(ItemFactory),"_itemPresets").GetValue(factory);
            lookup[m.Id]=example;
            return example;
        }
        static void RefreshHandbook(ModelReceipt m,string name,Item example)
        {
            var book=ItemUiContext.Instance?.Handbook;
            if(book?.Items==null)throw new InvalidOperationException("Handbook unavailable");
            var row=book.Items.FirstOrDefault(x=>x.Id==m.Id);
            if(row==null){
                row=book.Items.First(x=>x.Id==m.Source).Clone();
                row.Id=m.Id;
                row.Item=example;
                row.Name=name;
                var expanded=book.Items.Concat(new[]{row}).ToArray();
                AccessTools.Field(typeof(Handbook),"Items").SetValue(book,expanded);
            }
            row.Name=name;
            if(example!=null)row.Item=example;
            var all=book.AllNodes;
            if(!all.TryGetValue(m.Id,out var entry)){
                entry=new HandbookNode{Data=row};
                if(all.TryGetValue(row.ParentId,out var owner))book.InsertInParent(entry,owner);
                all[m.Id]=entry;
            }
            entry.Data.Name=name;
            if(example!=null)entry.Data.Item=example;
            foreach(var nodes in new[]{book.StructuredItems,book.StructuredKnownItems,book.WeaponNodesWithParent,book.EncyclopediaNodes}){
                if(nodes==null || !nodes.ContainsKey(m.Source))continue;
                if(nodes.ContainsKey(m.Id)){nodes[m.Id].Data.Name=name;continue;}
                var peer=nodes[m.Source];
                var parent=peer.Parent;
                var node=entry;
                if(parent!=null && !ReferenceEquals(parent,entry.Parent)){
                    node=new HandbookNode{Data=row};
                    book.InsertInParent(node,parent);
                }
                nodes.Add(m.Id,node);
            }
            book.ExamineItem(m.Id);
        }
        bool ApplyLiveModel(Weapon target,ModelReceipt m,string name)
        {
            bool ok=true;
            void Update(string step,Action op){
                try{op();}catch(Exception e){ok=false;Logger.LogWarning("Twisted / live "+step+" "+e);}
            }
            var factory=Singleton<ItemFactory>.Instance;
            WeaponTemplate template=null;
            Update("template",()=>template=AddTemplate(factory,m,name));
            if(template==null)return false;
            Update("weapon",()=>{
                BindInstance(target,m,template);
                RefreshFitIcon(target);
                var controller=AccessTools.Field(typeof(ItemUiContext),"_inventoryController")?.GetValue(ItemUiContext.Instance) as InventoryController;
                var inv=(controller??target.Owner as InventoryController)?.Inventory;
                void Refresh(Item root){
                    if(root==null)return;
                    foreach(var item in ItemExtensions.GetAllItems(root)){
                        if(!(item is Weapon gun))continue;
                        if(gun.Id==target.Id)BindInstance(gun,m,template);
                        if(gun.StringTemplateId==m.Id){stringCache?.SetValue(gun,null);RefreshFitIcon(gun);}
                    }
                }
                Refresh(inv?.Stash);Refresh(inv?.Equipment);
            });
            Update("editor",()=>{
                if(!InBuilder || buildBody==null || buildBody.Id!=target.Id)return;
                BindInstance(buildBody,m,template);
                if(originalBody?.Id==target.Id)BindInstance(originalBody,m,template);
                BindInstance(shownRig.Weapon,m,template);
                var item=EditorItemField?.GetValue(editor) as Weapon;
                if(item?.Id==target.Id || ReferenceEquals(item,shownRig.Weapon))BindInstance(item,m,template);
                FitOwner(buildBody);
                ReadPreview(true);
                var title=editorTitle?.GetValue(editor);
                if(title!=null)AccessTools.Property(title.GetType(),"text")?.SetValue(title,name,null);
            });
            Item sample=null;
            Update("preset",()=>sample=InstallPreset(factory,m,name));
            Update("handbook",()=>RefreshHandbook(m,name,sample??factory.CreateItem(m.Root,m.Id,null)));
            Update("views",()=>{
                var refresh=AccessTools.Method(typeof(GridItemView),"UpdateItemName");
                foreach(var view in Resources.FindObjectsOfTypeAll<GridItemView>()){
                    if(!view || !view.gameObject.activeInHierarchy || !(view.Item is Weapon gun))continue;
                    if(gun.Id==target.Id)BindInstance(gun,m,template);
                    if(gun.StringTemplateId!=m.Id)continue;
                    refresh?.Invoke(view,null);
                    RefreshFitIcon(gun);
                }
            });
            return ok;
        }
    }
}
