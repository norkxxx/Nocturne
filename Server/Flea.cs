using HarmonyLib;
using SPTarkov.Server.Core.Generators.Ragfair;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Ragfair;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Ragfair;
using SPTarkov.Server.Core.Utils;
using SPTarkov.Server.Core.Services.Ragfair;

namespace Nocturne;

internal static class Flea
{
    internal const string Owner="nork.nocturne.flea";
    // A strict allow-list keeps the commander's tag, clothing models and future
    // quest items out of both the assortment and the generated offers.
    internal static readonly Dictionary<MongoId,int> Catalog =
        Offers.Roots.Concat(new[]{60,61,62}).ToDictionary(n=>new MongoId(Kit.Id(n)));
    internal static (int min,int max) Bounds(int rubles)
    {
        long lo=(rubles*14322L+9999)/10000;
        long hi=rubles*18659L/10000;
        if(lo<1 || hi<lo || hi>=int.MaxValue)throw new InvalidDataException("Invalid NOCTURNE rouble price");
        return ((int)lo,(int)hi);
    }
    internal static int Reference(int rubles)
    {
        var (min,max)=Bounds(rubles);
        return min+(max-min)/2;
    }
    internal static List<Item> Equipment(int n)
    {
        var root=new MongoId();
        var state=n>=60 ? new Upd() : Offers.Condition(n);
        state.StackObjectsCount=1;
        state.UnlimitedCount=false;
        List<Item> items=[new Item{Id=root,Template=Kit.Id(n),Upd=state}];
        void Insert(bool head,int zone,bool soft)
        {
            int id=Protection.Number(head,zone,soft);
            items.Add(new Item{Id=new MongoId(),Template=Kit.Id(id),ParentId=root.ToString(),
                SlotId=Protection.Socket(head,zone,soft),Upd=Offers.Condition(id)});
        }
        if(n==Kit.Helmet)
            for(int z=0;z<Protection.Head.Length;z++)Insert(true,z,false);
        if(n==Kit.Armor)
            for(int z=0;z<Protection.Soft.Length;z++){
                Insert(false,z,false);
                Insert(false,z,true);
            }
        return items;
    }

    internal static CreateFleaOfferDetails Make(int n,int rubles,long now)
    {
        var (min,max)=Bounds(rubles);
        var price=Random.Shared.Next(min,max+1);
        var items=Equipment(n);
        return new CreateFleaOfferDetails{
            UserId=new MongoId(),Time=now,Items=items,Creator=OfferCreator.FakePlayer,
            BarterScheme=[new BarterScheme{Template=Offers.Rub,Count=price}],
            Quantity=n>=60 ? 30 : 1, LoyalLevel=1,SellInOnePiece=false
        };
    }

    static readonly int StockSize=Catalog.Values.Max()+1;
    static RagfairOfferService service = null!;
    internal const int Target=3;
    // Do not run generic random barters, plate removal or pack pricing for these
    // templates. Inserts can be absent from the source assortment entirely.
    internal static bool Standard(List<Item> __0) =>
        __0.Count==0 || (!Catalog.ContainsKey(__0[0].Template) && !ModelOffers.Registered.ContainsKey(__0[0].Template));

    // In Core 4.1 sold offers can disappear from the expiry queue before the
    // replacement batch. Reconcile the remaining stock after each SPT batch.
    // One snapshot here, not a scan of all offers for every template or search.
    internal static IEnumerable<int> Missing(IEnumerable<RagfairOffer> snapshot)
    {
        var stock=new int[StockSize];
        foreach(var lot in snapshot)
            if(lot.CreatedBy==OfferCreator.FakePlayer && lot.Quantity>0 &&
               lot.Items is {Count:>0} && Catalog.TryGetValue(lot.Items[0].Template,out int n))stock[n]++;
        foreach(var n in Catalog.Values)
            for(int i=stock[n];i<Target;i++)yield return n;
    }
    static void Restock(RagfairOfferGenerator __instance)
    {
        var now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        lock(ModelOffers.StockLock){
            var snapshot=service.GetOffers();
            foreach(var n in Missing(snapshot))
                __instance.CreateAndAddFleaOffer(Make(n,Market.Current[Market.Code(n)][0],now));
            foreach(var listing in ModelOffers.Missing(snapshot,now))
                __instance.CreateAndAddFleaOffer(listing.Make(now));
        }
    }

    // A mirrored trader offer is still billed by the shop. Exclude these mirrors
    // only, so flea searches cannot show the cheaper direct prices as market lots.
    internal static bool Visible(RagfairOffer __0) =>
        __0.CreatedBy!=OfferCreator.Trader ||
        (__0.User.Id!=Traders.PEACEKEEPER && __0.User.Id!=Traders.REF) ||
        __0.Items is not {Count:>0} || !Catalog.ContainsKey(__0.Items[0].Template);

    internal static void Install(RagfairOfferService offers)
    {
        service=offers;
        var h=new Harmony(Owner);
        try{
            h.Patch(AccessTools.Method(typeof(RagfairOfferGenerator),nameof(RagfairOfferGenerator.GenerateDynamicOffers)),
                postfix:new HarmonyMethod(typeof(Flea),nameof(Restock)));
            h.Patch(AccessTools.Method(typeof(RagfairOfferGenerator),"CreateOffersFromAssort", [typeof(List<Item>),typeof(bool),typeof(SPTarkov.Server.Core.Models.Spt.Config.Dynamic)]),
                prefix:new HarmonyMethod(typeof(Flea),nameof(Standard)));
            h.Patch(AccessTools.Method(typeof(RagfairOfferHolder),nameof(RagfairOfferHolder.AddOffer)),
                prefix:new HarmonyMethod(typeof(Flea),nameof(Visible)));
        }catch{h.UnpatchSelf();throw;}
    }
}
