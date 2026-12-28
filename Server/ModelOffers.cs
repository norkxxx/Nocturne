using System.Collections.Concurrent;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Ragfair;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Ragfair;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace Nocturne;

// Registered before the initial flea batch. Store the saved topology, never a
// live player's Item/Upd or the mutable contents of the default preset.
internal sealed class ModelOffer
{
    internal readonly NamedModel Model;
    internal readonly int Basis;
    readonly double[] durability;
    internal ModelOffer(NamedModel model,TemplateTable db,IReadOnlyDictionary<MongoId,double> handbook)
    {
        Model=model;
        durability=new double[model.Parts.Length+1];
        double total=0;
        for(int i=0;i<durability.Length;i++){
            // The receiver price is the source price. Do not price the full preset twice.
            MongoId template=i==0?model.Source:model.Parts[i-1].Template;
            if(!db.Items.TryGetValue(template,out var t)||t.Properties==null)
                throw new InvalidDataException("Missing template "+template);
            if(i>0){
                var p=model.Parts[i-1];
                var parent=p.Parent<0?model.Id:model.Parts[p.Parent].Template;
                if(db.Items[parent].Properties?.Slots?.Any(x=>x.Name==p.Socket)!=true)
                    throw new InvalidDataException("Missing socket "+p.Socket);
            }
            if(!handbook.TryGetValue(template,out var price)||!double.IsFinite(price)||price<=0){
                if(!db.Prices.TryGetValue(template,out price)||!double.IsFinite(price)||price<0)price=0;
            }
            total+=price;
            var max=t.Properties.MaxDurability.GetValueOrDefault();
            if(max<=0)max=t.Properties.Durability.GetValueOrDefault();
            if(max>0&&double.IsFinite(max))durability[i]=max;
        }
        // Keep the entire inclusive markup interval representable by SPT's integer prices.
        Basis=(int)Math.Clamp(Math.Round(total,MidpointRounding.AwayFromZero),2,1_150_000_000);
    }
    internal CreateFleaOfferDetails Make(long now)
    {
        var (min,max)=Flea.Bounds(Basis);
        int price=Random.Shared.Next(min,max+1);
        Upd State(int i){
            var value=new Upd{StackObjectsCount=1,UnlimitedCount=false};
            if(durability[i]>0)value.Repairable=new UpdRepairable{Durability=durability[i],MaxDurability=durability[i]};
            return value;
        }
        var root=new Item{Id=new MongoId(),Template=Model.Id,Upd=State(0)};
        root.Upd.SptPresetId=Model.DefaultBuild;
        List<Item> tree=[root];
        for(int i=0;i<Model.Parts.Length;i++){
            var p=Model.Parts[i];
            tree.Add(new Item{Id=new MongoId(),Template=p.Template,SlotId=p.Socket,
                ParentId=tree[p.Parent+1].Id.ToString(),Upd=State(i+1)});
        }
        // In SPT a single modded gun is one root with children. SellInOnePiece
        // controls bulk packs of multiple units and is false for a single weapon.
        return new CreateFleaOfferDetails{
            UserId=new MongoId(),Time=now,Items=tree,Creator=OfferCreator.FakePlayer,
            BarterScheme=[new BarterScheme{Template=Offers.Rub,Count=price}],
            Quantity=1,LoyalLevel=1,SellInOnePiece=false
        };
    }

    internal bool Complete(List<Item> items)
    {
        if(items.Count!=durability.Length||items[0].Template!=new MongoId(Model.Id))return false;
        for(int i=0;i<Model.Parts.Length;i++){
            var p=Model.Parts[i];var part=items[i+1];
            if(part.Template!=new MongoId(p.Template)||part.SlotId!=p.Socket||
               part.ParentId!=items[p.Parent+1].Id.ToString())return false;
        }
        return true;
    }
}

internal static class ModelOffers
{
    internal static readonly object StockLock=new();
    internal static readonly ConcurrentDictionary<MongoId,ModelOffer> ById=new();
    internal static readonly ConcurrentDictionary<MongoId,byte> Registered=new();
    internal static void Reset(){ById.Clear();Registered.Clear();}
    internal static IEnumerable<ModelOffer> Missing(IEnumerable<RagfairOffer> snapshot,long now)
    {
        if(ById.Count==0)yield break;
        var count=new Dictionary<MongoId,int>();
        foreach(var lot in snapshot){
            if(lot.CreatedBy!=OfferCreator.FakePlayer||lot.Quantity<=0||lot.EndTime<=now||lot.Locked==true||
               lot.Items is not {Count:>0} items||lot.Root!=items[0].Id)continue;
            var tpl=items[0].Template;
            if(ById.TryGetValue(tpl,out var listing)&&listing.Complete(items))
                count[tpl]=count.GetValueOrDefault(tpl)+1;
        }
        foreach(var (id,model) in ById)
            for(int i=count.GetValueOrDefault(id);i<Flea.Target;i++)yield return model;
    }
}
