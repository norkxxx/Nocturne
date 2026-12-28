using SPTarkov.Server.Core.Models.Spt.Mod;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using SPTarkov.DI.Annotations;
using SPTarkov.Common.Models.Logging;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Profile;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Modding.Custom;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Utils;
using Path=System.IO.Path;

namespace Nocturne;

public sealed record ModelRequest([property:JsonPropertyName("gun")]string? Gun,
    [property:JsonPropertyName("name")]string? Encoded,
    [property:JsonPropertyName("layout")]string? Layout) : SPTarkov.Server.Core.Models.Utils.IRequestData;

[Injectable(TypePriority=OnLoadOrder.Routers)]
public sealed class ModelRouter(JsonUtil json, LiveModels models,
    IReadOnlyList<SPTarkov.Server.Core.Models.Spt.Mod.SptMod> mods)
    : StaticRouter(json,[new RouteAction<ModelRequest>("/nocturne/model",(_,req,session,_,_)=>
        ServerAccess.Solo(mods) ? models.Submit(req,session) : ServerAccess.Denied())]);

internal sealed record ModelPart(string Key,string Template,int Parent,string Socket);
internal sealed record NamedModel(string Id,string DefaultBuild,string Root,string Source,string Name,string Pmc,
    string Gun,string Original,ModelPart[] Parts,ModelFeed? Feed=null);

internal static class ModelBook
{
    internal static string Folder=>Path.Combine(Market.Root,"Models");
    internal const string Error="{\"result\":\"model-error\"}";
    internal const string Changed="{\"result\":\"model-layout\"}";
    internal const string Taken="{\"result\":\"model-taken\"}";
    static readonly object Sync=new();
    static readonly UTF8Encoding Utf=new(false,true);
    static string Decode(string? b64,int max){
        if(string.IsNullOrEmpty(b64)||b64.Length>max)return "";
        return Utf.GetString(Convert.FromBase64String(b64));
    }
    static string NewKey()=>new MongoId().ToString();
    static bool ValidId(string? key)=>key?.Length==24&&key.All(Uri.IsHexDigit);
    internal static bool ValidLabel(string? s)=>s is {Length:>0 and <=36} &&
        s.Any(char.IsLetterOrDigit) && s.All(c=>char.IsLetterOrDigit(c)||" ._-+/#()[]'".Contains(c));
    static bool IsGun(TemplateTable db,string source)=>ValidId(source) &&
        db.Items.TryGetValue(source,out var item) && !string.IsNullOrWhiteSpace(item.Properties?.WeapClass);
    // Only traverse mounted slots of the server-owned weapon. No inventory contents,
    // chamber cartridges, consumable state or player-provided item IDs are cloned.
    internal static ModelPart[] Parts(Item root,List<Item> inventory,TemplateTable db){
        var byParent=inventory.Where(x=>!string.IsNullOrEmpty(x.ParentId)).ToLookup(x=>x.ParentId);
        List<ModelPart> parts=[];
        var seen=new HashSet<MongoId>{root.Id};
        void Walk(Item node,int parent,int depth){
            if(depth>32||parts.Count>256)throw new InvalidDataException("Model too deep");
            var slots=db.Items[node.Template].Properties?.Slots?.Select(s=>s.Name).ToHashSet();
            foreach(var x in byParent[node.Id.ToString()].OrderBy(x=>x.SlotId,StringComparer.Ordinal)){
                if(string.IsNullOrEmpty(x.SlotId)||slots?.Contains(x.SlotId)!=true)continue;
                if(!seen.Add(x.Id)||!db.Items.ContainsKey(x.Template))throw new InvalidDataException("Invalid attachment");
                parts.Add(new ModelPart(NewKey(),x.Template.ToString(),parent,x.SlotId));
                Walk(x,parts.Count-1,depth+1);
            }
        }
        Walk(root,-1,0);return parts.ToArray();
    }
    internal static string Layout(ModelPart[] parts){
        var keys=new List<string>();
        foreach(var p in parts){
            if(p.Parent< -1||p.Parent>=keys.Count)throw new InvalidDataException("Model parent");
            keys.Add((p.Parent<0?"":keys[p.Parent]+"/")+Uri.EscapeDataString(p.Socket)+":"+p.Template);
        }
        keys.Sort(StringComparer.Ordinal);return string.Join("\n",keys);
    }
    internal static NamedModel Read(string file){
        if(new FileInfo(file).Length>262144)throw new InvalidDataException("Model too large");
        var m=JsonSerializer.Deserialize<NamedModel>(File.ReadAllBytes(file))??throw new InvalidDataException();
        if(!ValidId(m.Id)||!m.Id.StartsWith("6e6f6331",StringComparison.Ordinal)||
           m.Id!=Path.GetFileNameWithoutExtension(file)||!ValidId(m.Root)||!ValidId(m.DefaultBuild)||!ValidId(m.Source)||
           !ValidId(m.Gun)||!ValidId(m.Original)||!ValidId(m.Pmc)||!ValidLabel(m.Name)||m.Parts.Length>256)
            throw new InvalidDataException("Model header");
        var slots=new HashSet<(int,string)>();var ids=new HashSet<string>{m.Id,m.DefaultBuild,m.Root};
        if(ids.Count!=3 || ids.Contains(m.Source) || m.Original!=m.Source)throw new InvalidDataException("Model IDs");
        foreach(var p in m.Parts)
            if(!ValidId(p.Key)||!ValidId(p.Template)||!ids.Add(p.Key)||string.IsNullOrEmpty(p.Socket)||
               p.Socket.Length>96||!slots.Add((p.Parent,p.Socket)))throw new InvalidDataException("Model slot");
        Layout(m.Parts);return m;
    }
    internal static string Queue(ModelRequest? req,string? pmc,List<Item>? inventory,TemplateTable db,string dir,Action<NamedModel,Item>? publish=null){
        if(req==null || !ValidId(req.Gun)||!ValidId(pmc)||inventory==null)return Error;
        string label=Decode(req.Encoded,256).Trim();
        if(!ValidLabel(label))return Error;
        var gun=inventory.FirstOrDefault(x=>x.Id.ToString()==req.Gun);
        if(gun==null||!IsGun(db,gun.Template.ToString()))return Error;
        var parts=Parts(gun,inventory,db);
        if(Layout(parts)!=Decode(req.Layout,131072))return Changed;
        lock(Sync){
            Directory.CreateDirectory(dir);
            var all=Directory.GetFiles(dir,"*.json").Select(Read).ToArray();
            string source=gun.Template.ToString();
            var existing=all.FirstOrDefault(x=>x.Id==source)??all.FirstOrDefault(x=>
                x.Pmc==pmc && x.Gun==req.Gun && x.Original==source);
            if(existing!=null && existing.Pmc!=pmc)return Error;
            if(all.Any(x=>x.Id!=existing?.Id&&string.Equals(x.Name,label,StringComparison.OrdinalIgnoreCase)))return Taken;
            if(existing!=null&&Layout(existing.Parts)!=Layout(parts))return Changed;
            string id=existing?.Id??("6e6f6331"+Guid.NewGuid().ToString("N").Substring(0,16));
            var model=existing!=null?existing with{Name=label}:
                new NamedModel(id,NewKey(),NewKey(),source,label,pmc!,req.Gun!,source,parts);
            model=model with{Feed=ModelFeed.Resolve(model,db,gun,inventory)};
            var file=Path.Combine(dir,id+".json");
            Write(file,model);
            if(publish!=null){
                publish(model,gun);
                return LiveModels.Reply(model);
            }
            return "{\"result\":\"model-ok\",\"id\":\""+id+"\"}";
        }
    }
    static void Write(string file,NamedModel model){
        string tmp=file+".tmp";
        try{
            File.WriteAllBytes(tmp,JsonSerializer.SerializeToUtf8Bytes(model));
            File.Move(tmp,file,true);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    internal static NamedModel LoadWithFeed(string file,TemplateTable db){
        var stored=Read(file);
        if(!db.Items.ContainsKey(stored.Source)||stored.Parts.Any(p=>!db.Items.ContainsKey(p.Template)))return stored;
        var resolved=ModelFeed.Resolve(stored,db);
        if(stored.Feed?.Wire()==resolved?.Wire())return stored;
        var updated=stored with{Feed=resolved};
        Write(file,updated);
        return updated;
    }
    // A real global preset gives the handbook and the native market the assembled tree.
    internal static Preset Standard(NamedModel m){
        var root=new MongoId(m.Root);
        List<Item> items=[new Item{Id=root,Template=m.Id}];
        foreach(var p in m.Parts)
            items.Add(new Item{Id=p.Key,Template=p.Template,SlotId=p.Socket,
                ParentId=p.Parent<0?root.ToString():m.Parts[p.Parent].Key});
        return new Preset{Id=m.DefaultBuild,Parent=root,Name=m.Name,Type="Preset",Items=items,Encyclopedia=m.Id,ChangeWeaponName=false};
    }
    internal static string Description(NamedModel m,string lang)=>lang=="ru"
        ? m.Name+" · Именная сборка NOCTURNE. Установлено деталей — "+m.Parts.Length+"."
        : m.Name+" · NOCTURNE custom build. "+m.Parts.Length+" fitted parts.";
    internal static NewItemFromCloneDetails Definition(NamedModel m,TemplateTable db){
        if(!IsGun(db,m.Source)||db.Items.ContainsKey(m.Id))throw new InvalidDataException("Missing source or duplicate model");
        var stock=db.Items[m.Source];
        var book=db.Handbook.Items.First(x=>x.Id==new MongoId(m.Source));
        var price=Math.Max(1,book.Price??1);
        LocaleDetails Details(string note)=>new(){Name=m.Name,ShortName=m.Name,Description=note};
        return new NewItemFromCloneDetails{
            NewId=m.Id,NewItemName="nocturne_model_"+m.Id,ItemTplToClone=m.Source,ParentId=stock.Parent,
            HandbookParentId=book.ParentId.ToString(),HandbookPriceRoubles=price,
            AddToHandbook=true,AddToWeaponShelf=true,AddToFleaPriceDb=false,
            Locales=new Dictionary<string,LocaleDetails>{
              ["en"]=Details(Description(m,"en")),
              ["ru"]=Details(Description(m,"ru"))},
            OverrideProperties=new TemplateItemProperties{ExaminedByDefault=true}
        };
    }
    internal static bool Bind(NamedModel m,string? pmc,List<Item>? inventory,TemplateTable db){
        if(pmc!=m.Pmc||inventory==null||!db.Items.ContainsKey(m.Id))return false;
        var gun=inventory.FirstOrDefault(x=>x.Id.ToString()==m.Gun);
        if(gun==null||gun.Template.ToString()!=m.Original||Layout(Parts(gun,inventory,db))!=Layout(m.Parts))return false;
        gun.Template=m.Id;return true;
    }
    internal static readonly List<NamedModel> Loaded=[];
    // CustomItemService's lazy locale transformers retain these exact references.
    // Updating them preserves one transformer per language across repeated renames.
    internal static readonly Dictionary<string,Dictionary<string,LocaleDetails>> Labels=[];
    internal static ModelOffer? Install(NamedModel m,TemplateTable db,GlobalTable globals,
        CustomItemService custom,IReadOnlyDictionary<MongoId,double> handbook)
    {
        if(db.Items.ContainsKey(m.Id)){
            if(!Labels.TryGetValue(m.Id,out var labels) ||
               !ModelOffers.ById.TryGetValue(m.Id,out var current) ||
               current.Model.DefaultBuild!=m.DefaultBuild || current.Model.Source!=m.Source ||
               current.Model.Pmc!=m.Pmc || Layout(current.Model.Parts)!=Layout(m.Parts) ||
               !globals.ItemPresets.TryGetValue(m.DefaultBuild,out var preset))
                throw new InvalidDataException("Model collision or missing part");
            var changed=current.Model with {Name=m.Name,Feed=m.Feed};
            changed.Feed?.Apply(db.Items[m.Id].Properties!);
            var next=new ModelOffer(changed,db,handbook);
            foreach(var (lang,label) in labels){
                label.Name=m.Name;
                label.ShortName=m.Name;
                label.Description=Description(m,lang);
            }
            preset.Name=m.Name;
            Loaded[Loaded.FindIndex(x=>x.Id==m.Id)]=changed;
            ModelOffers.ById[m.Id]=next;
            return next;
        }
        var def=Definition(m,db);
        if(globals.ItemPresets.ContainsKey(m.DefaultBuild))throw new InvalidDataException("Preset ID already registered");
        var added=custom.CreateItemFromClone(def);
        if(!added.Success)throw new InvalidOperationException(string.Join(", ",added.Errors));
        ModelOffers.Registered.TryAdd(m.Id,0);
        Labels.Add(m.Id,def.Locales!);
        var props=db.Items[m.Id].Properties!;
        props.CanSellOnRagfair=false;
        m.Feed?.Apply(props);
        foreach(var slot in (props.Slots??[]).Concat(props.Chambers??[])){
            slot.Id=new MongoId();slot.Parent=m.Id;
        }
        if(db.Prices.TryGetValue(m.Source,out var price))db.Prices[m.Id]=price;
        if(m.Parts.Any(p=>!db.Items.ContainsKey(p.Template)))return null;
        var listing=new ModelOffer(m,db,handbook);
        globals.ItemPresets[m.DefaultBuild]=Standard(m);
        Loaded.Add(m);
        ModelOffers.ById[m.Id]=listing;
        props.CanSellOnRagfair=true;
        return listing;
    }
}

// Register after stock/modded weapons but before the handbook, saves and market initialize.
[Injectable(TypePriority=OnLoadOrder.HandbookCallbacks-10)]
public sealed class RegisterModels(TemplateTable db,GlobalTable globals,CustomItemService custom,ISptLogger<RegisterModels> log):IOnLoad
{
    public Task OnLoadAsync(CancellationToken token){
        ModelBook.Loaded.Clear();ModelBook.Labels.Clear();ModelOffers.Reset();
        if(!Directory.Exists(ModelBook.Folder))return Task.CompletedTask;
        var handbook=new Dictionary<MongoId,double>();
        foreach(var row in db.Handbook.Items)if(row.Price>0)handbook.TryAdd(row.Id,row.Price.Value);
        foreach(var file in Directory.GetFiles(ModelBook.Folder,"*.json")){
            try{
                var m=ModelBook.LoadWithFeed(file,db);
                var listing=ModelBook.Install(m,db,globals,custom,handbook);
                if(listing==null){
                    log.Warning("[NOCTURNE] Missing mod parts for "+m.Name+". Keeping the base template only.");
                    continue;
                }
                var (min,max)=Flea.Bounds(listing.Basis);
                log.Info($"[NOCTURNE] Model {m.Name} / {m.Id} / {m.Feed?.Summary()??"no magazine"} / flea {Flea.Target} x {min}-{max} RUB");
            }catch(Exception e){log.Warning("[NOCTURNE] "+Path.GetFileName(file)+" / "+e.Message);}
        }
        return Task.CompletedTask;
    }
}

// SaveCallbacks has already loaded profiles and started the native backup system.
// Preserve ID, position, durability, insurance links and every existing attachment.
[Injectable(TypePriority=OnLoadOrder.SaveCallbacks+20)]
public sealed class BindModels(SaveServer saves,TemplateTable db,ISptLogger<BindModels> log):IOnLoad
{
    public async Task OnLoadAsync(CancellationToken token){
        if(ModelBook.Loaded.Count==0)return;
        foreach(var (session,profile) in saves.GetProfiles()){
            var pmc=profile.CharacterData?.PmcData;
            bool changed=false;
            foreach(var m in ModelBook.Loaded){
                try{changed|=ModelBook.Bind(m,pmc?.Id?.ToString(),pmc?.Inventory?.Items,db);}
                catch(Exception e){log.Warning("[NOCTURNE] Could not bind "+m.Name+" / "+e.Message);}
            }
            if(changed){
                try{await saves.SaveProfileAsync(session,token);}
                catch(Exception e) when(e is not OperationCanceledException){
                    log.Warning("[NOCTURNE] Named weapon pending profile save / "+e.Message);
                }
            }
        }
    }
}
