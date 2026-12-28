using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using EFT.HandBook;
using EFT.UI;
using EFT.UI.DragAndDrop;
using HarmonyLib;
using UnityEngine;

namespace Nocturne
{
    internal static class Rack{internal static bool Key(string k)=>k?.Length==24&&k.All(Uri.IsHexDigit);}
    internal static class FitData{internal static bool Model(string k)=>Rack.Key(k)&&k.StartsWith("6e6f6331");}
    public partial class Plugin
    {
        readonly Harmony patches=new("nocturne.check.names");
        void Hook(Type t,string name,string method,bool post=false){
            var hook=new HarmonyMethod(typeof(Plugin),method);
            patches.Patch(AccessTools.Method(t,name),prefix:post?null:hook,postfix:post?hook:null);
        }
        static void ResetFeedIndex(string id){}
        class Log{public void LogInfo(string message){}public void LogWarning(string message)=>throw new Exception(message);}
        readonly Log Logger=new();
        readonly EditBuildScreen editor=new();
        static readonly System.Reflection.FieldInfo EditorItemField=AccessTools.Field(typeof(EditBuildScreen),"Item");
        readonly HashSet<Weapon> refreshed=new();
        Weapon buildBody,originalBody;
        bool InBuilder=true;
        class Rig{internal Weapon Weapon;}
        readonly Rig shownRig=new();
        void RefreshFitIcon(Weapon gun)=>refreshed.Add(gun);
        void FitOwner(Weapon gun)=>Check(gun==buildBody,"owner");
        void ReadPreview(bool force)=>Check(force,"preview refresh");
        static void Check(bool value,string label){if(!value)throw new Exception(label);}
        static void Main()=>new Plugin().Run();
        void Run(){
            InitModelNames();
            const string donor="111111111111111111111111",id="6e6f6331aaaaaaaaaaaaaaaa",root="222222222222222222222222";
            var packed=Convert.ToBase64String(Encoding.UTF8.GetBytes(
                "333333333333333333333333|444444444444444444444444|-1|mod_stock\n555555555555555555555555|666666666666666666666666|0|mod_stock"));
            const string chosen="888888888888888888888888",spare="999999999999999999999999",ammo="abababababababababababab";
            var feed=Convert.ToBase64String(Encoding.UTF8.GetBytes(string.Join("\n","mod_magazine",chosen,"Caliber50",ammo,chosen+","+spare,ammo))).Replace('+','-').Replace('/','_');
            string response=JsonSerializer.Serialize(new{result="model-live",id,root,source=donor,preset="777777777777777777777777",tree=packed,feed});
            var factory=Singleton<ItemFactory>.Instance;
            var parent=new ItemTemplate();
            var weapon=new WeaponTemplate{_id=donor,_name="m4",Parent=parent,Name="M4"};
            weapon.ammoCaliber="Caliber556";
            var oldFilters=new[]{new ItemFilter{Filter=new MongoID[]{donor}}};
            weapon.Slots=new[]{new Slot{ID="mod_magazine",Filters=oldFilters}};
            weapon.Chambers=new[]{new Slot{ID="patron_in_weapon",Filters=oldFilters}};
            factory.ItemTemplates[ammo]=new AmmoTemplate{_id=ammo};
            factory.ItemTemplates[donor]=weapon;
            parent.AddChild(weapon);
            var held=new Weapon("own",weapon);
            buildBody=new Weapon("own",weapon);
            originalBody=held;
            editor.Item=shownRig.Weapon=new Weapon("preview",weapon);
            var other=new Weapon("other",weapon);
            var book=ItemUiContext.Instance.Handbook;
            var inv=ItemUiContext.Instance._inventoryController.Inventory;
            inv.Stash.Contents.AddRange(new[]{held,other});
            var row=new HandbookData{Id=donor,ParentId="rifles",Name="M4"};
            book.Items=new[]{row};
            book.AllNodes["rifles"]=new HandbookNode();
            foreach(var nodes in new[]{book.AllNodes,book.StructuredItems,book.StructuredKnownItems,book.EncyclopediaNodes,book.WeaponNodesWithParent})
                nodes[donor]=new HandbookNode{Data=row,Parent=book.AllNodes["rifles"]};
            var grid=new GridItemView{Item=held};
            Resources.Views=new[]{grid,new GridItemView{Item=other}};
            Check(ApplyLiveModel(buildBody,new ModelReceipt(response,donor),"Гром"),"first activation");
            var clone=(WeaponTemplate)held.Template;
            Check(clone.ammoCaliber=="Caliber50" && clone.defAmmo==ammo && clone._defAmmoTemplate==factory.ItemTemplates[ammo],"hot caliber");
            Check(clone.Slots[0].Filters.Single().Filter.SequenceEqual(new MongoID[]{chosen,spare}) &&
                clone.Chambers[0].Filters.Single().Filter.Single().Id==ammo,"hot compatible spares + chamber");
            Check(weapon.ammoCaliber=="Caliber556" && weapon.Slots[0].Filters==oldFilters &&
                weapon.Chambers[0].Filters==oldFilters,"donor stays factory");
            Check(weapon.Name=="M4" && weapon.StringId==donor && parent._children.Count==2,"no donor mutation");
            Check(grid.name=="Гром" && editor._weaponName.text=="Гром" && shownRig.Weapon.StringTemplateId==id,"grid and editor");
            Check(held.StringTemplateId==id && other.StringTemplateId==donor && refreshed.Contains(held) && !refreshed.Contains(other),"only requested copy");
            Check(held._toStringCache==null && factory.BriefItemName(held,"")=="Гром","old name cache");
            Check(factory._itemPresets[id].Id==root && !ReferenceEquals(held,factory._itemPresets[id]) && factory.SavedPresets.Length==2,"detached preset");
            Check(book.AllNodes[id].Parent==book.AllNodes["rifles"] && book.Examined==id && book.StructuredKnownItems[id].Data.Name=="Гром","catalogue");
            var bought=new Weapon("bought",factory.ItemTemplates[id]);
            inv.Equipment.Contents.Add(bought);
            InBuilder=false;
            editor._weaponName.text="other";
            Check(ApplyLiveModel(held,new ModelReceipt(response,id),"Тень"),"rename");
            Check(refreshed.Contains(bought) && LocalizationExtensions.LocalizedName(bought)=="Тень" && grid.name=="Тень","all copies");
            Check(editor._weaponName.text=="other" && LocalizationExtensions.LocalizedShortName(other)=="stock","unrelated screen and gun");
            Check(book.Items.Length==2 && factory.SavedPresets.Length==2 && factory.SavedPresets.Last().Name=="Тень","idempotent rename");
            Check(LocalizationManager.Instance._locales.Values.All(l=>l[id+" Name"]=="Тень" && l[id+" ShortName"]=="Тень"),"language caches");
            liveNames.Clear();
            Check(grid.GetItemName()=="Тень","locale fallback");
            CheckCloset();
            patches.UnpatchSelf();
            Console.WriteLine("Live client checks passed. Production rename, Harmony names, template, grid, catalogue, editor, delayed ack and owned copies on simulated EFT objects.");
        }
    }
}
