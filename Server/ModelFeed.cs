using System.Text;
using System.Text.Json;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace Nocturne;

// Derived from the installed magazine and the server's item database. Neither the
// client nor the on-disk list can inject an arbitrary ID into a weapon filter.
internal sealed record ModelFeed(string Socket,string Magazine,string Caliber,string DefaultAmmo,
    string[] Magazines,string[] Rounds)
{
    internal string Summary()=>string.IsNullOrEmpty(Caliber) ? "magazine "+Magazine+" / no cartridge metadata" :
        Caliber+" / magazine "+Magazine+" / "+Magazines.Length+" compatible / "+Rounds.Length+" cartridges";
    internal string Wire()=>Convert.ToBase64String(Encoding.UTF8.GetBytes(string.Join("\n",
        Socket,Magazine,Caliber,DefaultAmmo,string.Join(",",Magazines),string.Join(",",Rounds))))
        .Replace('+','-').Replace('/','_');
    static bool IsMagSlot(string name)=>name=="mod_magazine" ||
        (name.StartsWith("mod_magazine_",StringComparison.Ordinal) && name.Length>13 && name.Substring(13).All(char.IsDigit));
    static bool InClass(TemplateTable db,MongoId id,MongoId ancestor){
        for(int i=0;i<32;i++){
            if(id==ancestor)return true;
            if(!db.Items.TryGetValue(id,out var t)||t.Parent==id)break;
            id=t.Parent;
        }
        return false;
    }
    static HashSet<MongoId> Denied(SlotFilter f){
        var ids=new HashSet<MongoId>();
        if(f.ExtensionData==null)return ids;
        foreach(var pair in f.ExtensionData){
            if(!string.Equals(pair.Key,"ExcludedFilter",StringComparison.OrdinalIgnoreCase)||pair.Value==null)continue;
            var raw=JsonSerializer.SerializeToElement(pair.Value);
            if(raw.ValueKind!=JsonValueKind.Array)continue;
            foreach(var value in raw.EnumerateArray())
                if(value.ValueKind==JsonValueKind.String && value.GetString() is {Length:24} id && id.All(Uri.IsHexDigit))ids.Add(id);
        }
        return ids;
    }
    static HashSet<MongoId> Matches(TemplateTable db,TemplateItem mag,Dictionary<MongoId,string> calibers){
        var rounds=new HashSet<MongoId>();
        foreach(var container in mag.Properties?.Cartridges??[])
            foreach(var f in container.Properties?.Filters??[]){
                var denied=Denied(f);
                bool Include(MongoId id)=>!denied.Any(parent=>InClass(db,id,parent));
                foreach(var allowed in f.Filter??[]){
                    if(calibers.ContainsKey(allowed)){
                        if(Include(allowed))rounds.Add(allowed);
                    }else if(allowed==BaseClasses.AMMO || db.Items.TryGetValue(allowed,out var category) && category.Type=="Node"){
                        foreach(var round in calibers.Keys)
                            if(InClass(db,round,allowed)&&Include(round))rounds.Add(round);
                    }
                }
            }
        return rounds;
    }
    static MongoId? Loaded(NamedModel m,ModelPart mag,Item gun,List<Item> inventory,HashSet<MongoId> accept){
        Item? Find(ModelPart p){
            var parent=p.Parent<0?gun:Find(m.Parts[p.Parent]);
            if(parent==null)return null;
            return inventory.FirstOrDefault(x=>x.ParentId==parent.Id.ToString() && x.SlotId==p.Socket && x.Template.ToString()==p.Template);
        }
        var box=Find(mag);
        if(box==null)return null;
        return inventory.FirstOrDefault(i=>i.ParentId==box.Id.ToString()&&i.SlotId=="cartridges"&&accept.Contains(i.Template))?.Template;
    }
    internal static ModelFeed? Resolve(NamedModel m,TemplateTable db,Item? gun=null,List<Item>? inventory=null){
        var mag=m.Parts.Where(x=>IsMagSlot(x.Socket)).OrderBy(x=>x.Parent<0?0:1).FirstOrDefault();
        if(mag==null || !db.Items.TryGetValue(mag.Template,out var source))return null;
        var calibers=new Dictionary<MongoId,string>();
        foreach(var (id,t) in db.Items)
            if(t.Properties?.Caliber is {Length:>0} ammoType && t.Properties.QuestItem!=true && InClass(db,id,BaseClasses.AMMO))
                calibers[id]=ammoType;
        var usable=Matches(db,source,calibers);
        var compatible=new HashSet<string>(StringComparer.Ordinal){mag.Template};
        // A magazine with no ordinary ammo filters can still be removed and reinserted.
        if(usable.Count==0)return new ModelFeed(mag.Socket,mag.Template,"","",[mag.Template],[]);
        var loaded=gun!=null&&inventory!=null?Loaded(m,mag,gun,inventory,usable):null;
        var previous=m.Feed;
        var ordered=usable.OrderBy(x=>x.ToString(),StringComparer.Ordinal).ToArray();
        var original=db.Items[m.Source].Properties;
        var caliber=loaded.HasValue?calibers[loaded.Value]:
            previous!=null && previous.Magazine==mag.Template && ordered.Any(x=>calibers[x]==previous.Caliber)?previous.Caliber:
            original?.AmmoCaliber is { } donor && ordered.Any(x=>calibers[x]==donor)?donor:
            ordered.GroupBy(x=>calibers[x]).OrderByDescending(g=>g.Count()).ThenBy(g=>g.Key,StringComparer.Ordinal).First().Key;
        var defaultId=loaded??ordered.OrderByDescending(x=>x.ToString()==previous?.DefaultAmmo)
            .ThenByDescending(x=>original?.DefAmmo==x).First(x=>calibers[x]==caliber);
        var rounds=usable.Where(x=>calibers[x]==caliber).ToHashSet();
        foreach(var (id,t) in db.Items){
            var p=t.Properties;
            if(p?.QuestItem==true || p?.Cartridges==null || p.IsMagazineForStationaryWeapon==true ||
               !InClass(db,id,BaseClasses.MAGAZINE) || id.ToString()==mag.Template)continue;
            var matching=Matches(db,t,calibers).Where(x=>calibers[x]==caliber).ToArray();
            if(matching.Length==0)continue;
            compatible.Add(id.ToString());
            rounds.UnionWith(matching);
        }
        return new ModelFeed(mag.Socket,mag.Template,caliber,defaultId.ToString(),
            compatible.Order(StringComparer.Ordinal).ToArray(),rounds.Select(x=>x.ToString()).Order(StringComparer.Ordinal).ToArray());
    }
    internal void Apply(TemplateItemProperties props){
        static void Set(Slot s,string[] ids){
            s.Properties??=new SlotProperties();
            s.Properties.Filters=[new SlotFilter{Filter=ids.Select(x=>new MongoId(x)).ToHashSet()}];
        }
        foreach(var slot in props.Slots??[])if(slot.Name==Socket)Set(slot,Magazines);
        if(Rounds.Length==0)return;
        props.AmmoCaliber=Caliber;
        props.DefAmmo=DefaultAmmo;
        foreach(var chamber in props.Chambers??[])Set(chamber,Rounds);
    }
}
