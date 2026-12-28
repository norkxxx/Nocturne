// Minimal client boundary for running the production live update without Unity.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using EFT;
using EFT.InventoryLogic;
using EFT.HandBook;
using EFT.UI.DragAndDrop;
using JsonType;
namespace UnityEngine{
    static class Resources{
        internal static GridItemView[] Views;
        public static T[] FindObjectsOfTypeAll<T>()=>Views.Cast<T>().ToArray();
    }
}
namespace Comfort.Common{static class Singleton<T> where T:new(){internal static T Instance=new T();}}
namespace JsonType{
    public class FlatItem{public MongoID _id,_tpl;public MongoID? parentId;public string slotId;}
    public class ItemPreset{
        public string Id,Parent,Name,Encyclopedia;public NodeType Type;
        public Item Item;public MongoID[] Children;public bool ChangeWeaponName;
    }
}
namespace EFT{
    public readonly record struct MongoID(string Id){
        public static implicit operator MongoID(string s)=>new MongoID(s);
        public static implicit operator string(MongoID m)=>m.Id;
        public override string ToString()=>Id;
    }
    public class Locale:Dictionary<string,string>{}
    public class LocalizationManager{
        public static LocalizationManager Instance=new();
        public Dictionary<string,Locale> _locales=new(){{"ru",new()},{"en",new()}};
        public bool HasValidLocalization(string id)=>_locales["ru"].ContainsKey(id);
        public string LocalizedValue(string id)=>_locales["ru"][id];
    }
    public static class LocalizationExtensions{
        [MethodImpl(MethodImplOptions.NoInlining)]public static string LocalizedName(Item item)=>"stock";
        [MethodImpl(MethodImplOptions.NoInlining)]public static string LocalizedShortName(Item item)=>"stock";
    }
    public class ItemFactory{
        public Dictionary<MongoID,ItemTemplate> ItemTemplates=new();
        public ItemPreset[] _savedPresets={new ItemPreset{Id="factory"}};
        public ItemPreset[] SavedPresets=>_savedPresets;
        public Dictionary<MongoID,Item> _itemPresets=new();
        public Item CreateItem(string id,string tpl,object data)=>new Weapon(id,ItemTemplates[tpl]);
        public IEnumerable<Item> CreateManyItems(FlatItem[] flat){
            if(flat.Length!=3||flat[2].parentId!=flat[1]._id)throw new Exception("missing nested item");
            yield return CreateItem(flat[0]._id,flat[0]._tpl,null);
        }
        [MethodImpl(MethodImplOptions.NoInlining)]public string BriefItemName(Item item,string text)=>"stock";
    }
}
namespace EFT.InventoryLogic{
    public enum NodeType{Preset}
    public class ItemTemplate{
        public MongoID _id{get;set;}public string _name{get;set;}
        public string Name,ShortName,Description;
        public string StringId=>_id;
        public bool CanSellOnRagfair,ExaminedByDefault;
        public List<ItemTemplate> _children=new();
        public ItemTemplate Parent;
        public void AddChild(ItemTemplate t)=>_children.Add(t);
    }
    public class Slot{public string ID;public ItemFilter[] Filters{get;set;}}
    public class AmmoTemplate:ItemTemplate{}
    public class ItemFilter{public MongoID[] Filter,ExcludedFilter;}
    public class WeaponTemplate:ItemTemplate{
        public Slot[] Slots,Chambers;
        public string ammoCaliber,defAmmo;
        public AmmoTemplate _defAmmoTemplate;
    }
    public class Item(string id,ItemTemplate tpl){
        public string Id=id;public object Owner;
        public ItemTemplate Template{get;}=tpl;
        public string _toStringCache="cached";
        public string StringTemplateId=>Template.StringId;
        public List<Item> Contents=new();
    }
    public class Weapon(string id,ItemTemplate tpl):Item(id,tpl){}
    public class Inventory{public Item Stash=new Item("stash",null),Equipment=new Item("gear",null);}
    public class InventoryController{public Inventory Inventory=new();}
    public static class ItemExtensions{public static IEnumerable<Item> GetAllItems(Item it)=>it.Contents;}
}
namespace EFT.HandBook{
    public class HandbookData{
        public string Id,ParentId,Name;
        public Item Item;
        public HandbookData Clone()=>(HandbookData)MemberwiseClone();
    }
    public class HandbookNode{public HandbookNode Parent;public HandbookData Data;}
    public class Handbook{
        public HandbookData[] Items;
        public string Examined;
        public Dictionary<string,HandbookNode> AllNodes=new(),StructuredItems=new(),StructuredKnownItems=new(),
            WeaponNodesWithParent=new(),EncyclopediaNodes=new();
        public void InsertInParent(HandbookNode entry,HandbookNode parent)=>entry.Parent=parent;
        public void ExamineItem(string id)=>Examined=id;
    }
}
namespace EFT.UI{
    public class ItemUiContext{
        public static ItemUiContext Instance=new();
        public InventoryController _inventoryController=new();
        public Handbook Handbook=new();
    }
    public class Caption{public string text{get;set;}}
    public class EditBuildScreen{public Caption _weaponName=new();public Item Item;}
}
namespace EFT.UI.DragAndDrop{
    public class GridItemView{
        public Item Item;
        public string name;
        public GridItemView gameObject=>this;
        public bool activeInHierarchy=true;
        public static bool operator !(GridItemView view)=>view==null;
        [MethodImpl(MethodImplOptions.NoInlining)]public string GetItemName()=>"stock + old preset";
        public void UpdateItemName()=>name=GetItemName();
    }
}
