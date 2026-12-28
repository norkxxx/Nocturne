using Nocturne;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Profile;
using SPTarkov.Server.Core.Extensions;

internal static class KitAudit
{
    internal static void Run(Action<bool,string> check)
    {
        foreach(var mask in new[]{0,1,2,3}){
            var p=new SptProfile();
            if((mask&1)!=0)p.AddSuitsToProfile([new MongoId(Kit.Id(80))]);
            if((mask&2)!=0)p.AddSuitsToProfile([new MongoId(Kit.Id(81))]);
            var before=p.CustomisationUnlocks?.ToList()??[];
            check(KitDelivery.Dress(p)==2-before.Count,"unlock only missing clothing");
            check(KitDelivery.Dress(p)==0,"second claim skips both suits");
            check(p.CustomisationUnlocks!.Count==2&&before.All(x=>p.CustomisationUnlocks.Contains(x)),"keep existing wardrobe");
            foreach(int n in new[]{80,81})check(p.CustomisationUnlocks.Count(x=>x.Id==new MongoId(Kit.Id(n)))==1,"one suit per part");
        }
        var a=KitDelivery.Gear();var b=KitDelivery.Gear();
        check(a.Count==40&&b.Count==40&&a.Concat(b).Select(x=>x.Id).Distinct().Count()==80,"two independent kits");
        check(a.Select(x=>x.Template.ToString()).Order().SequenceEqual(Enumerable.Range(1,5).Concat(Enumerable.Range(10,5)).Concat(Enumerable.Range(20,30)).Select(n=>Kit.Id(n)).Order()),"all and only equipment");
        foreach(var root in a.Take(1).Concat(a.Where(x=>x.Template==new MongoId(Kit.Id(2))))){
            var parts=a.Where(x=>x.ParentId==root.Id.ToString()).ToList();
            check(parts.Select(x=>x.SlotId).Distinct().Count()==(root.Template==new MongoId(Kit.Id(1))?5:30),"preinstalled inserts");
        }
        var gate=new KitDelivery.Requests();
        Guid id=Guid.NewGuid();
        check(gate.Start(id,0,out _)&&!gate.Start(Guid.NewGuid(),2100,out _),"no concurrent delivery");
        gate.End(id,"saved");
        check(!gate.Start(Guid.NewGuid(),1500,out _),"debounce");
        check(!gate.Start(id,2100,out var old)&&old=="saved","retry receipt");
        check(gate.Start(Guid.NewGuid(),2100,out _),"next deliberate click");
    }
}
