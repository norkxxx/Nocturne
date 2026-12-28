using HarmonyLib;
using Nocturne;
using System.Runtime.CompilerServices;
using SPTarkov.Server.Core.Generators.Ragfair;
using SPTarkov.Server.Core.Helpers.Profile;
using SPTarkov.Server.Core.Helpers.Items;
using SPTarkov.Server.Core.Helpers.Ragfair;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Ragfair;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Ragfair;
using SPTarkov.Server.Core.Utils;

internal static class ModelStockAudit
{
    // Do not generate the rest of the world. The mod postfix, offer generator,
    // offer service, index by template and offer removal run in SPT Core.
    static bool SkipWorld()=>false;
    static bool StubLimit(ref int __result){__result=10;return false;}
    static bool StubPrice(ref double __result){__result=25000;return false;}
    static bool Rubles(IEnumerable<OfferRequirement> __0,ref double __result){__result=Convert.ToDouble(__0.Single().Count);return false;}
    static bool Expiry(long __2,ref long __result){__result=__2+600;return false;}
    static bool Seller(MongoId __0,ref RagfairOfferUser __result){__result=new(){Id=__0,Nickname="Vendor"};return false;}
    static T Construct<T>(params object[] inputs) where T:class{
        var ctor=typeof(T).GetConstructors().Single();
        return (T)ctor.Invoke(ctor.GetParameters().Select(p=>inputs.FirstOrDefault(v=>p.ParameterType.IsInstanceOfType(v))).ToArray());
    }
    static T Stub<T>() where T:class=>(T)RuntimeHelpers.GetUninitializedObject(typeof(T));
    internal static void Run(Action<bool,string> check,ModelOffer model,TemplateTable db){
        var harmony=new Harmony("noc.audit.model.market");
        var added=Flea.Catalog.Keys.Where(id=>!db.Items.ContainsKey(id)).ToArray();
        try{
            foreach(var id in added)db.Items[id]=db.Items[model.Model.Id] with{Id=id};
            var items=Construct<ItemHelper>(db);
            var helper=Stub<RagfairServerHelper>();
            var holder=new RagfairOfferHolder(null!,helper,null!,items);
            var offers=Construct<RagfairOfferService>(holder);
            var generator=Construct<RagfairOfferGenerator>(db,helper,items,Stub<HandbookHelper>(),offers);
            void Patch<T>(string method,string name)=>harmony.Patch(AccessTools.Method(typeof(T),method),
                prefix:new HarmonyMethod(typeof(ModelStockAudit),name));
            Patch<RagfairOfferGenerator>("GenerateDynamicOffers",nameof(SkipWorld));
            Patch<RagfairOfferGenerator>("CreateUserDataForFleaOffer",nameof(Seller));
            Patch<RagfairOfferGenerator>("ConvertOfferRequirementsIntoRoubles",nameof(Rubles));
            Patch<RagfairOfferGenerator>("GetOfferEndTime",nameof(Expiry));
            Patch<RagfairServerHelper>("GetOfferCountByBaseType",nameof(StubLimit));
            Patch<HandbookHelper>("GetTemplatePrice",nameof(StubPrice));
            Patch<ItemHelper>("IsOfBaseclass",nameof(SkipWorld));
            Flea.Install(offers);
            List<RagfairOffer> ByName()=>holder.GetOffersByTemplate(model.Model.Id)?.ToList()??[];
            generator.GenerateDynamicOffers();
            var live=ByName();
            check(live.Count==3&&live.All(x=>model.Complete(x.Items!)),"three searchable intact offers");
            check(live.All(x=>x.Quantity==1&&x.SummaryCost==x.RequirementsCost&&x.SummaryCost>model.Basis&&x.User.Nickname=="Vendor"),"priced NPC offers");
            check(offers.GetOffers().Count==3*(Flea.Catalog.Count+1),"gear and weapon stock coexist");
            generator.GenerateDynamicOffers();
            check(ByName().Count==3,"second run stable");
            var gone=live[0];
            holder.RemoveOffer(gone.Id);
            check(ByName().Count==2,"purchase removes one index entry");
            generator.GenerateDynamicOffers();
            check(ByName().Count==3&&ByName().All(x=>x.Id!=gone.Id)&&ByName().Count(x=>live.Any(old=>old.Id==x.Id))==2,"only sold weapon replaced");
            harmony.Unpatch(AccessTools.Method(typeof(HandbookHelper),"GetTemplatePrice"),HarmonyPatchType.Prefix,harmony.Id);
            LiveAudit.Check(check,model,db,items,offers,generator,harmony);
            Console.WriteLine("SPT Core market / real generation postfix, offer creation, template index, removal and replenishment passed with test providers.");
        }finally{
            new Harmony(Flea.Owner).UnpatchSelf();harmony.UnpatchSelf();
            foreach(var id in added)db.Items.Remove(id);
        }
    }
}
