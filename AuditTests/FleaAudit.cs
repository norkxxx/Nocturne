using HarmonyLib;
using Nocturne;
using SPTarkov.Server.Core.Generators.Ragfair;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Profile;
using SPTarkov.Server.Core.Models.Eft.Ragfair;
using SPTarkov.Server.Core.Models.Eft.Trade;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Utils;

internal static class FleaAudit
{
    internal static void Run(Action<bool,string> check)
    {
        check(Flea.Catalog.Count==45 && !Flea.Catalog.ContainsKey(Kit.Tag),"45 saleable entries and no tag");
        int[] bases=[2,3,3000,70_501,3_200_000,3_000_000,int.MaxValue/2];
        foreach(var basis in bases){
            var (lo,hi)=Flea.Bounds(basis);
            check(lo==Math.Ceiling(1.4322m*basis) && hi==Math.Floor(1.8659m*basis),"round inward");
            check(lo<=Flea.Reference(basis)&&Flea.Reference(basis)<=hi,"reference");
        }
        check(Flea.Bounds(3200000)==(4583040,5970880),"jacket bounds");
        check(Flea.Bounds(3000000)==(4296600,5597700),"trouser bounds");
        List<Item> foreign=[new Item{Id=new MongoId(),Template=new MongoId()}];
        List<Item> duplicate=[new Item{Id=new MongoId(),Template=Kit.Id(6)}];
        check(Flea.Standard(foreign)&&!Flea.Standard(duplicate),"leave foreign generation intact");
        check(Flea.Missing([]).Count()==135,"three lots per root");
        var sample=new RagfairOffer{Id=new MongoId(),Items=duplicate,User=new(){Id=new MongoId()},CreatedBy=OfferCreator.FakePlayer,Quantity=1};
        check(Flea.Missing([sample,sample,sample]).Count(n=>n==6)==0,"no excess restock");
        check(Flea.Missing([sample,sample with{Quantity=0},sample with{CreatedBy=OfferCreator.Player}]).Count(n=>n==6)==2,"ignore player listings, replace sold offer");
        var ids=new HashSet<MongoId>();
        foreach(var (id,n) in Flea.Catalog){
            int basis=Market.Defaults[Market.Code(n)][0];
            var rolls=new HashSet<double>();
            for(int i=0;i<64;i++){
                var d=Flea.Make(n,basis,100+i);
                var req=d.BarterScheme.Single();
                var cash=req.Count!.Value;
                rolls.Add(cash);
                check(req.Template==new MongoId(Offers.Rub) && cash==Math.Truncate(cash) &&
                      cash*10000>=basis*14322L && cash*10000<=basis*18659L,"RUB per item "+n);
                check(d.Creator==OfferCreator.FakePlayer&&!d.SellInOnePiece&&d.Quantity==(n>=60?30:1),"seller/quantity");
                var root=d.Items[0];
                check(root.Template==id&&root.Upd!.BuyRestrictionMax==null&&d.Items.All(x=>ids.Add(x.Id)),"fresh stock "+n);
                check(d.Items.Count==(n==1?6:n==2?31:1) && d.Items.Skip(1).All(x=>x.ParentId==root.Id.ToString()
                     && x.Upd!.Repairable!.Durability==2500) && d.Items.Select(x=>x.SlotId).Distinct().Count()==d.Items.Count,"full inserts");
                check((root.Upd!.Repairable!=null)==(n>=10 && n<60),"condition "+n);
            }
            check(rolls.Count>1,"variable price "+n);
        }
        var p=new SptProfile();
        foreach(int n in new[]{6,7}){
            var d=Flea.Make(n,3210123,222);
            var offer=new RagfairOffer{Id=new MongoId(),Items=d.Items,Root=d.Items[0].Id,User=new(){Id=d.UserId},CreatedBy=d.Creator};
            var request=new ProcessBuyTradeRequestData{ItemId=offer.Id,TransactionId=d.UserId,Count=1,Type="buy_from_ragfair_pmc"};
            check(Wardrobe.Voucher(request,offer)==n&&Wardrobe.Voucher(request,null)==0,"flea voucher resolution");
            check(Wardrobe.Voucher(request,offer with {Id=new MongoId()})==0,"other offer");
            check(Wardrobe.Voucher(request,offer with {Root=new MongoId()})==0,"unrelated root");
            check(Flea.Visible(offer),"generated lot visible");
            foreach(bool gp in new[]{true,false}){
                var seller=gp?Traders.REF:Traders.PEACEKEEPER;
                var direct=new ProcessBuyTradeRequestData{ItemId=Offers.Key(gp,n),TransactionId=seller,Count=1,Type="buy_from_trader"};
                check(Wardrobe.Voucher(direct,null)==n,"shop voucher");
                var mirror=offer with {CreatedBy=OfferCreator.Trader,User=new(){Id=seller}};
                check(!Flea.Visible(mirror) && Flea.Visible(mirror with{Items=foreign}),"only suppress shop mirrors");
            }
            check(Wardrobe.CanBuy(p,n,1)&&!Wardrobe.CanBuy(p,n,2)&&!Wardrobe.CanBuy(p,n,0),"one unlock");
            var existing=new Item{Id=new MongoId(),Template=Kit.Id(n)};
            List<Item> inventory=[existing,..d.Items],result=[..d.Items];
            check(Redeem.Apply(p,n,inventory,result)&&inventory.Single().Id==existing.Id&&result.Count==0,"only traded voucher consumed");
            check(!Wardrobe.CanBuy(p,n,1),"repeat rejected");
        }
        try{
            Flea.Install(null!);
            foreach(var method in new[]{AccessTools.Method(typeof(RagfairOfferGenerator),"CreateOffersFromAssort"),
                AccessTools.Method(typeof(RagfairOfferGenerator),"GenerateDynamicOffers"),
                AccessTools.Method(typeof(RagfairOfferHolder),"AddOffer")})
                check(Harmony.GetPatchInfo(method).Owners.Contains(Flea.Owner),"installed "+method.Name);
        }finally{new Harmony(Flea.Owner).UnpatchSelf();}
        Console.WriteLine("Flea / 45 templates, 2880 lots, retail and custom prices, assemblies, clothing and SPT hooks OK.");
    }
}
