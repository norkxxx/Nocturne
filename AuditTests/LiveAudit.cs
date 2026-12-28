using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using HarmonyLib;
using Nocturne;
using SPTarkov.Server.Core.Controllers;
using SPTarkov.Server.Core.Generators.Ragfair;
using SPTarkov.Server.Core.Helpers.Profile;
using SPTarkov.Server.Core.Helpers.Items;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Items;
using SPTarkov.Server.Core.Services.Modding;
using SPTarkov.Server.Core.Services.Modding.Custom;
using SPTarkov.Server.Core.Services.Ragfair;
using SPTarkov.Server.Core.Utils.Json;
using SPTarkov.Server.Core.Utils.Cloners;
using Path=System.IO.Path;

internal static class LiveAudit
{
    static bool Skip()=>false;
    static T Shell<T>()where T:class=>(T)RuntimeHelpers.GetUninitializedObject(typeof(T));
    static T Make<T>(params object[] deps)where T:class{
        var ctor=typeof(T).GetConstructors().Single();
        return (T)ctor.Invoke(ctor.GetParameters().Select(x=>deps.FirstOrDefault(x.ParameterType.IsInstanceOfType)).ToArray());
    }
    static void Set(object obj,string name,object value)=>AccessTools.Field(obj.GetType(),"<"+name+">k__BackingField").SetValue(obj,value);
    internal static void Check(Action<bool,string> check,ModelOffer listing,TemplateTable db,ItemHelper helper,
        RagfairOfferService offers,RagfairOfferGenerator generator,Harmony h)
    {
        var path=Path.Combine(Path.GetTempPath(),"Nocturne-Hot-"+Guid.NewGuid().ToString("N"));
        var m=listing.Model;
        var parts=ModelBook.Standard(m).Items!;
        parts[0].Template=m.Source;
        var other=new Item{Id=new MongoId(),Template=m.Source};
        parts.Add(other);
        var globals=Shell<GlobalTable>();
        Set(globals,"ItemPresets",new Dictionary<MongoId,Preset>());
        var locales=Shell<LocaleTable>();
        Set(locales,"Languages",new Dictionary<string,string>{{"ru","ru"},{"en","en"},{"de","de"}});
        Set(locales,"Global",locales.Languages.Keys.ToDictionary(k=>k,k=>new LazyLoad<GlobalLocaleDictionary>(()=>new())));
        var pmc=Shell<PmcConfig>();pmc.GlobalLootBlacklist=[];
        var config=Shell<ItemConfig>();config.HandbookPriceOverride=[];
        var cloner=new SPTarkov.Server.Core.Utils.Cloners.FastCloner();
        var book=new HandbookHelper(null!,db,config,cloner);
        AccessTools.Field(typeof(RagfairOfferGenerator),"<handbookHelper>P").SetValue(generator,book);
        var prices=Make<RagfairPriceService>(db,book);
        var presets=new PresetHelper(globals,helper,cloner);
        var controller=new PresetController(null!,globals,presets);
        var custom=Make<CustomItemService>(db,locales,helper,pmc,Shell<ItemBaseClassService>(),Shell<ModItemCacheService>(),cloner);
        var service=new LiveModels(null!,db,globals,custom,controller,presets,book,prices,offers,generator,null!);
        var patch=new HarmonyMethod(typeof(LiveAudit),nameof(Skip));
        h.Patch(AccessTools.Method(typeof(ItemBaseClassService),"AddItemToCache"),prefix:patch);
        h.Patch(AccessTools.Method(typeof(ModItemCacheService),"AddModItem"),prefix:patch);
        var baseCount=db.Items.Count;
        var parent=db.Handbook.Items[0].ParentId;
        check(book.GetTemplatePrice(m.Source)==25000 && presets.GetDefaultWeaponPresets().Count==0,"warm handbook and preset cache");
        int saves=0;
        string Encode(string s)=>Convert.ToBase64String(Encoding.UTF8.GetBytes(s));
        string Send(string name,string? layout=null)=>service.Publish(
            new ModelRequest(parts[0].Id.ToString(),Encode(name),Encode(layout??ModelBook.Layout(m.Parts))),
            m.Pmc,parts,path,()=>{saves++;return Task.CompletedTask;}).AsTask().GetAwaiter().GetResult();
        string? id=null;
        try{
            var response=JsonDocument.Parse(Send("Кедр X")).RootElement;
            id=response.GetProperty("id").GetString()!;
            var preset=response.GetProperty("preset").GetString()!;
            check(response.GetProperty("result").GetString()=="model-live","immediate activation "+response);
            check(db.Items.Count==baseCount+1&&parts[0].Template==id && other.Template==m.Source,"registered without reload");
            var props=db.Items[id].Properties!;
            var saved=ModelBook.Read(Directory.GetFiles(path).Single()).Feed!;
            check(response.GetProperty("feed").GetString()==saved.Wire() && props.AmmoCaliber=="Caliber50" &&
                props.DefAmmo.ToString()==saved.DefaultAmmo,"live feed reply and template");
            check(props.Slots!.First(s=>s.Name=="mod_magazine").Properties!.Filters!.Single().Filter!.Select(t=>t.ToString()).ToHashSet().SetEquals(saved.Magazines) &&
                props.Chambers!.Single().Properties!.Filters!.Single().Filter!.Select(t=>t.ToString()).ToHashSet().SetEquals(saved.Rounds),"live reload and chamber filters");
            check(db.Items[m.Source].Properties!.AmmoCaliber=="Caliber556" &&
                db.Items[m.Source].Properties!.Slots!.First().Properties!.Filters!.Single().Filter!.Count==1,"donor filters intact");
            check(book.TemplatesWithParent(parent).Contains(id)&&book.GetTemplatePrice(id)==25000,"cached handbook");
            check(globals.ItemPresets[preset].Items.Count==4 && presets.GetDefaultPreset(id)?.Name=="Кедр X","cached preset");
            check(locales.Global["ru"].Value![id+" Name"]=="Кедр X","first translation");
            var first=offers.GetOffersOfType(id)!.Select(l=>l.Id).ToHashSet();
            check(first.Count==3,"immediate fresh listings");
            check(Send("Нет","wrong")==ModelBook.Changed&&saves==1,"rejected layout");
            var rename=JsonDocument.Parse(Send("Второе имя")).RootElement;
            check(rename.GetProperty("id").GetString()==id&&rename.GetProperty("preset").GetString()==preset&&
                rename.GetProperty("tree").GetString()==response.GetProperty("tree").GetString(),"same identity and saved tree");
            check(saves==2&&ModelBook.Read(Directory.GetFiles(path).Single()).Name=="Второе имя","persistence");
            check(db.Items.Count==baseCount+1 && book.TemplatesWithParent(parent).Count(x=>x==new MongoId(id))==1,"no duplicate catalogue");
            check(presets.GetDefaultPreset(id)?.Name=="Второе имя"&&globals.ItemPresets.Count==1,"preset immediately renamed");
            foreach(var lazy in locales.Global.Values)
                check(lazy.Value![id+" Name"]=="Второе имя"&&lazy.Value![id+" ShortName"]=="Второе имя","updated locale");
            check(offers.GetOffersOfType(id)!.Select(l=>l.Id).ToHashSet().SetEquals(first),"preserve existing lots on rename");
            check(db.Items[m.Source].Properties!.Slots!.All(x=>x.Parent!=id),"donor unchanged");
            var retry=new ModelRequest(parts[0].Id.ToString(),Encode("После сбоя"),Encode(ModelBook.Layout(m.Parts)));
            var pending=service.Publish(retry,m.Pmc,parts,path,()=>Task.FromException(new IOException("test")))
                .AsTask().GetAwaiter().GetResult();
            check(pending.Contains("model-pending")&&parts[0].Template==id,"failed profile write has no success acknowledgement");
            check(Send("После сбоя").Contains("model-live")&&saves==3&&Directory.GetFiles(path).Length==1&&
                offers.GetOffersOfType(id)!.Count()==3&&db.Items.Count==baseCount+1,"idempotent retry after write error");
            Console.WriteLine("Live SPT model / warm handbook, default preset, three locales, inventory rebinding, initial offers and in-place rename passed. Profile writer simulated.");
        }finally{
            if(id!=null){db.Items.Remove(id);db.Handbook.Items.RemoveAll(x=>x.Id==new MongoId(id));ModelOffers.ById.TryRemove(id,out _);ModelOffers.Registered.TryRemove(id,out _);}
            ModelBook.Loaded.Clear();ModelBook.Labels.Clear();
            if(Directory.Exists(path))Directory.Delete(path,true);
        }
    }
}
