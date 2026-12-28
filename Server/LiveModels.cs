using System.Text;
using System.Text.Json;
using SPTarkov.DI.Annotations;
using SPTarkov.Common.Models.Logging;
using SPTarkov.Server.Core.Controllers;
using SPTarkov.Server.Core.Helpers.Items;
using SPTarkov.Server.Core.Helpers.Profile;
using SPTarkov.Server.Core.Generators.Ragfair;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Services.Modding.Custom;
using SPTarkov.Server.Core.Services.Ragfair;

namespace Nocturne;

[Injectable]
public sealed class LiveModels(SaveServer saves,TemplateTable db,GlobalTable globals,CustomItemService custom,
    PresetController controller,PresetHelper presets,HandbookHelper book,RagfairPriceService prices,
    RagfairOfferService offers,RagfairOfferGenerator generator,ISptLogger<LiveModels> log)
{
    static readonly SemaphoreSlim Writes=new(1,1);
    // Send only the canonical server-side preset, never a copy of the user's inventory.
    internal static string Reply(NamedModel m){
        string tree=string.Join("\n",m.Parts.Select(p=>p.Key+"|"+p.Template+"|"+
            p.Parent.ToString(System.Globalization.CultureInfo.InvariantCulture)+"|"+Uri.EscapeDataString(p.Socket)));
        return JsonSerializer.Serialize(new{result="model-live",id=m.Id,source=m.Source,preset=m.DefaultBuild,
            root=m.Root,feed=m.Feed?.Wire()??"",tree=Convert.ToBase64String(Encoding.UTF8.GetBytes(tree)).Replace('+','-').Replace('/','_')});
    }
    internal async ValueTask<string> Submit(ModelRequest req,MongoId session){
        await Writes.WaitAsync();
        try{
            var pmc=saves.GetProfile(session)?.CharacterData?.PmcData;
            if(pmc?.Inventory?.Items==null || saves.IsProfileInvalidOrUnloadable(session))return ModelBook.Error;
            return await Publish(req,pmc.Id?.ToString()??"",pmc.Inventory.Items,ModelBook.Folder,
                ()=>saves.SaveProfileAsync(session,CancellationToken.None));
        }catch(Exception e){
            log.Warning("[NOCTURNE] Live registration "+e);
            return ModelBook.Error;
        }finally{Writes.Release();}
    }
    internal async ValueTask<string> Publish(ModelRequest req,string pmc,
        List<SPTarkov.Server.Core.Models.Eft.Common.Tables.Item> items,string folder,Func<Task> persist)
    {
        NamedModel? applied=null;
        string result=ModelBook.Queue(req,pmc,items,db,folder,(m,gun)=>{
            lock(ModelOffers.StockLock){
                var handbook=new Dictionary<MongoId,double>();
                foreach(var row in db.Handbook.Items)if(row.Price>0)handbook.TryAdd(row.Id,row.Price.Value);
                var listing=ModelBook.Install(m,db,globals,custom,handbook)
                    ??throw new InvalidDataException("Unavailable parts");
                var rowId=db.Handbook.Items.First(x=>x.Id==new MongoId(m.Id)).ParentId;
                var siblings=book.TemplatesWithParent(rowId);
                if(!siblings.Contains(m.Id))siblings.Add(m.Id);
                prices.GetAllStaticPrices()[m.Id]=book.GetTemplatePrice(m.Id);
                controller.Initialize();
                presets.GetDefaultWeaponPresets()[m.DefaultBuild]=globals.ItemPresets[m.DefaultBuild];
                gun.Template=m.Id;
                applied=listing.Model;
            }
        });
        if(applied==null)return result;
        // The atomic Models file is already durable and the live template is in use.
        // Never tell the client to keep the old template if the profile writer fails.
        // A retry is idempotent and BindModels can also recover the original gun on load.
        try{await persist();}
        catch(Exception e){
            log?.Warning("[NOCTURNE] Model active, profile save pending "+e.Message);
            return result.Replace("model-live","model-pending",StringComparison.Ordinal);
        }
        try{
            lock(ModelOffers.StockLock){
                long now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                foreach(var listing in ModelOffers.Missing((offers.GetOffersOfType(applied.Id)??[]).ToArray(),now)
                    .Where(x=>x.Model.Id==applied.Id))
                    generator.CreateAndAddFleaOffer(listing.Make(now));
            }
        }catch(Exception e){
            log?.Warning("[NOCTURNE] Flea restock deferred "+e.Message);
            return result.Replace("model-live","model-deferred",StringComparison.Ordinal);
        }
        log?.Info("[NOCTURNE] Live model "+applied.Id+" / "+applied.Name+" / "+(applied.Feed?.Summary()??"no magazine"));
        return result;
    }
}
