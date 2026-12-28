using System;
using System.Collections.Generic;
using System.Linq;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;

namespace Nocturne
{
    internal sealed class FeedSettings
    {
        readonly string socket,caliber,cartridge;
        readonly ItemFilter[] magazines,rounds;
        static ItemFilter[] Filter(string list){
            if(list=="")return Array.Empty<ItemFilter>();
            var ids=list.Split(',');
            if(ids.Any(x=>!Rack.Key(x)))throw new FormatException("Invalid magazine or cartridge ID");
            return new[]{new ItemFilter{Filter=ids.Select(x=>new MongoID(x)).ToArray(),ExcludedFilter=Array.Empty<MongoID>()}};
        }
        internal FeedSettings(string wire){
            var fields=System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(wire.Replace('-','+').Replace('_','/'))).Split('\n');
            if(fields.Length!=6||!fields[0].StartsWith("mod_magazine",StringComparison.Ordinal)||
               !Rack.Key(fields[1]) || !fields[4].Split(',').Contains(fields[1]) ||
               (fields[5].Length!=0&&(!fields[5].Split(',').Contains(fields[3])||fields[2].Length==0)))
                throw new FormatException("Invalid model feed");
            socket=fields[0];caliber=fields[2];cartridge=fields[3];
            magazines=Filter(fields[4]);rounds=Filter(fields[5]);
        }
        // Live templates are shallow copies. Replacing a shared slot would alter
        // every factory gun which uses the same donor.
        static Slot[] Copy(Slot[] slots,string key,ItemFilter[] filters){
            if(slots==null)return null;
            var next=(Slot[])slots.Clone();
            for(int i=0;i<next.Length;i++){
                if(next[i]==null || (key!=null && next[i].ID!=key))continue;
                next[i]=(Slot)AccessTools.Method(typeof(object),"MemberwiseClone").Invoke(next[i],null);
                AccessTools.Field(typeof(Slot),"<Filters>k__BackingField").SetValue(next[i],filters);
            }
            return next;
        }
        internal void Install(ItemFactory factory,WeaponTemplate t){
            t.Slots=Copy(t.Slots,socket,magazines);
            if(rounds.Length==0)return;
            t.Chambers=Copy(t.Chambers,null,rounds);
            t.ammoCaliber=caliber;
            t.defAmmo=cartridge;
            factory.ItemTemplates.TryGetValue(cartridge,out var ammo);
            AccessTools.Field(typeof(WeaponTemplate),"_defAmmoTemplate")?.SetValue(t,ammo as AmmoTemplate);
        }
    }
}
