using Nocturne;
using System.Runtime.CompilerServices;
using SPTarkov.Server.Core.Extensions;
using SPTarkov.Server.Core.Helpers.Items;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Ragfair;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Tables;

internal static class ModelOfferAudit
{
    internal static void Run(Action<bool,string> check,NamedModel m,TemplateTable db,Item source,List<Item> inventory)
    {
        var stock=db.Items[m.Source].Properties!;
        stock.Durability=95;
        stock.MaxDurability=100;
        db.Prices[m.Parts[2].Template]=18000;
        var book=new Dictionary<MongoId,double>{{m.Source,25000},{m.Parts[0].Template,14000},{m.Parts[1].Template,3000}};
        var listing=new ModelOffer(m,db,book);
        check(listing.Basis==60000,"receiver plus every part, market fallback");
        var (lo,hi)=Flea.Bounds(60000);
        var helper=(ItemHelper)RuntimeHelpers.GetUninitializedObject(typeof(ItemHelper));
        try{
            ModelOffers.Reset();
            ModelOffers.Registered.TryAdd(m.Id,0);
            ModelOffers.ById[m.Id]=listing;
            ModelStockAudit.Run(check,listing,db);
            check(!Flea.Standard([new Item{Id=new MongoId(),Template=m.Id}])&&Flea.Standard([source]),"block stripped model only");
            var reserved=new HashSet<MongoId>(inventory.Select(x=>x.Id)){m.Root,m.DefaultBuild};
            foreach(var p in m.Parts)reserved.Add(p.Key);
            var active=new List<RagfairOffer>();
            check(ModelOffers.Missing(active,100).Count()==3,"stock target");
            for(int i=0;i<64;i++){
                var d=listing.Make(100);
                var items=d.Items;
                var root=items[0];
                var sale=d.BarterScheme.Single();
                check(root.Template==new MongoId(m.Id)&&root.Upd!.SptPresetId==new MongoId(m.DefaultBuild),"unique model and matching preset");
                check(d.Creator==OfferCreator.FakePlayer&&d.Quantity==1&&!d.SellInOnePiece,"one weapon per offer");
                check(sale.Template==new MongoId(Offers.Rub)&&sale.Count>=lo&&sale.Count<=hi,"full assembly price");
                check(items.Count==4&&items.All(t=>reserved.Add(t.Id)&&t.Upd!.StackObjectsCount==1),"all parts fresh, no cartridges or shared IDs");
                check(root.Upd!.Repairable!.Durability==100&&root.Upd.Repairable.MaxDurability==100,"factory condition");
                check(ModelBook.Layout(ModelBook.Parts(root,items,db))==ModelBook.Layout(m.Parts),"complete assembly");
                // Run the two SPT operations used by TradeHelper.BuyItem for
                // purchased weapons. Each part should resolve after IDs change.
                var old=items.Select(x=>x.Id).ToHashSet();
                items.RemapRootItemId();
                helper.ReparentItemAndChildren(items[0],items);
                check(items.All(x=>!old.Contains(x.Id))&&listing.Complete(items),"purchase remap preserves attachment chain");
                check(ModelBook.Layout(ModelBook.Parts(items[0],items,db))==ModelBook.Layout(m.Parts),"same fit paths after checkout remap");
                if(i<3)active.Add(new RagfairOffer{Id=new MongoId(),User=new(){Id=d.UserId},Items=items,Root=items[0].Id,
                    Quantity=1,CreatedBy=d.Creator,StartTime=100,EndTime=200});
            }
            check(!ModelOffers.Missing(active,150).Any(),"no duplicates");
            check(ModelOffers.Missing(active,201).Count()==3,"expired stock");
            active[0].Quantity=0;
            check(ModelOffers.Missing(active,150).Count()==1,"replenish one sold weapon");
            active[1].Items!.RemoveAt(2);
            check(ModelOffers.Missing(active,150).Count()==2,"partial lot doesn't count");
            active[2].CreatedBy=OfferCreator.Player;
            check(ModelOffers.Missing(active,150).Count()==3,"player sales independent");
            var removed=db.Items[m.Parts[2].Template];
            db.Items.Remove(m.Parts[2].Template);
            try{_ = new ModelOffer(m,db,book);check(false,"missing part");}
            catch(InvalidDataException){check(true,"missing item never sold as stripped gun");}
            finally{db.Items[m.Parts[2].Template]=removed;}
        }finally{ModelOffers.Reset();}
        Console.WriteLine("Named model / 64 offers with CQR, tube and magazine. Core purchase ID remapping, stock control and slot paths passed.");
    }
}
