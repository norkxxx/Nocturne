using System;
using System.Collections.Generic;
using System.Linq;
using EFT;
using EFT.InventoryLogic;

namespace Nocturne
{
    // One immutable index per Twisted edit session. Never mutate the game's template slots.
    internal sealed class SocketCatalog
    {
        internal sealed class Family
        {
            readonly HashSet<MongoID> allowed = new HashSet<MongoID>();
            internal ItemFilter[] Filters;
            internal bool Accepts(Item item) => item is Mod && item.Template is ModTemplate t &&
                !t.QuestItem && allowed.Contains(t._id);
            internal void Add(MongoID id) => allowed.Add(id);
            internal void Finish() => Filters=new[]{new ItemFilter {
                Filter=allowed.ToArray(), ExcludedFilter=Array.Empty<MongoID>()
            }};
        }

        readonly Dictionary<string,Family> groups=new Dictionary<string,Family>(StringComparer.Ordinal);
        readonly Dictionary<string,Family> cache=new Dictionary<string,Family>(StringComparer.Ordinal);
        internal Family For(string id)
        {
            if(string.IsNullOrEmpty(id))return null;
            if(!cache.TryGetValue(id,out var family)){
                groups.TryGetValue(Key(id),out family);
                cache[id]=family;
            }
            return family;
        }
        // Normalize numbered rail positions, but keep front/rear sights and auxiliary
        // controls separate. EFT spells the receiver socket both ways.
        internal static string Key(string id)
        {
            string s=(id??"").ToLowerInvariant();
            if(!s.StartsWith("mod_",StringComparison.Ordinal))return s;
            int k=s.Length;
            while(k>4 && s[k-1]>='0' && s[k-1]<='9')k--;
            if(k!=s.Length && k>4 && (s[k-1]=='_' || s.StartsWith("mod_tactical",StringComparison.Ordinal)))
                s=s.Substring(0,s[k-1]=='_'?k-1:k);
            switch(s){
                case "mod_pistolgrip":case "mod_pistol_grip_akms":return "mod_pistol_grip";
                case "mod_reciever":return "mod_receiver";
                case "mod_stock_akms":return "mod_stock";
                case "mod_gasblock":return "mod_gas_block";
                case "mod_underbarrel_launcher":return "mod_launcher";
                default:return s;
            }
        }
        // Only classes with an unambiguous role get an automatic cross-platform fit.
        // Mounts, iron sights, NV devices and auxiliary controls use their declared sockets.
        static string Role(ModTemplate t)
        {
            if(t is BarrelTemplate)return "mod_barrel";
            if(t is StockTemplate)return "mod_stock";
            if(t is MagazineTemplate)return "mod_magazine";
            if(t is LauncherTemplate)return "mod_launcher";
            if(t is MuzzleModTemplate)return "mod_muzzle";
            if(t is PistolGripTemplate)return "mod_pistol_grip";
            if(t is ForegripTemplate)return "mod_foregrip";
            if(t is HandguardTemplate)return "mod_handguard";
            if(t is ReceiverTemplate)return "mod_receiver";
            if(t is GasblockTemplate)return "mod_gas_block";
            if(t is ChargeTemplate)return "mod_charge";
            if(t is BipodTemplate)return "mod_bipod";
            if(t is TacticalComboTemplate || t is LightLaserTemplate || t is FlashlightTemplate)return "mod_tactical";
            if(t is SightModTemplate && !(t is IronSightTemplate || t is NightVisionTemplate || t is ThermalVisionTemplate))
                return "mod_scope";
            return null;
        }
        static bool Dedicated(string key) => key is "mod_barrel" or "mod_stock" or "mod_magazine" or
            "mod_launcher" or "mod_muzzle" or "mod_pistol_grip" or "mod_foregrip" or "mod_handguard" or
            "mod_receiver" or "mod_gas_block" or "mod_charge" or "mod_bipod" or "mod_scope" or
            "mod_sight_front" or "mod_sight_rear" or "mod_tactical" or "mod_mount";

        void Add(string key,MongoID id)
        {
            if(!groups.TryGetValue(key,out var f))groups[key]=f=new Family();
            f.Add(id);
        }

        internal SocketCatalog(IEnumerable<KeyValuePair<MongoID,ItemTemplate>> templates)
        {
            var mods=new Dictionary<MongoID,ModTemplate>();
            var byParent=new Dictionary<MongoID,List<MongoID>>();
            var slots=new List<Slot>();
            foreach(var pair in templates){
                var t=pair.Value;
                if(t==null || t.QuestItem || !(t is WeaponTemplate || t is ModTemplate))continue;
                var list=((CompoundItemTemplate)t).Slots;
                if(list!=null)slots.AddRange(list);
                if(!(t is ModTemplate m))continue;
                mods[pair.Key]=m;
                string role=Role(m);
                if(role!=null)Add(role,pair.Key);
                // ItemFilter accepts both template and parent-category IDs.
                var p=(ItemTemplate)m;
                for(int depth=0;depth<32 && p?.ParentId!=null;depth++,p=p.Parent){
                    var parent=p.ParentId.Value;
                    if(!byParent.TryGetValue(parent,out var bucket))byParent[parent]=bucket=new List<MongoID>();
                    bucket.Add(pair.Key);
                }
            }
            foreach(var slot in slots){
                if(slot==null || slot.Deleted || slot.Locked || string.IsNullOrEmpty(slot.ID))continue;
                var key=Key(slot.ID);
                if(key.StartsWith("camora",StringComparison.Ordinal) || key.StartsWith("patron",StringComparison.Ordinal))continue;
                foreach(var f in slot.Filters??Array.Empty<ItemFilter>()){
                    if(f?.Filter==null)continue;
                    HashSet<MongoID> excluded=null;
                    if(f.ExcludedFilter!=null && f.ExcludedFilter.Length>0){
                        excluded=new HashSet<MongoID>(f.ExcludedFilter);
                        foreach(var e in f.ExcludedFilter)if(byParent.TryGetValue(e,out var children))excluded.UnionWith(children);
                    }
                    void Register(MongoID id){
                        if(!mods.TryGetValue(id,out var mod) || excluded?.Contains(id)==true)return;
                        var role=Role(mod);
                        if(role!=null && role!=key && Dedicated(key))return;
                        Add(key,id);
                    }
                    foreach(var id in f.Filter){
                        if(mods.ContainsKey(id))Register(id);
                        else if(byParent.TryGetValue(id,out var children))foreach(var child in children)Register(child);
                    }
                }
            }
            foreach(var f in groups.Values)f.Finish();
        }
    }
}
