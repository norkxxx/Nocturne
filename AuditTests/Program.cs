using Nocturne;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Helpers.Commerce;
using SPTarkov.Server.Core.Utils;
using SPTarkov.Server.Core.Utils.Json;
using SPTarkov.Common.Semver.Implementations;
using HarmonyLib;

int checks=0;
void Check(bool ok,string what){if(!ok)throw new Exception(what);checks++;}
KitAudit.Run(Check);
ModelAudit.Run(Check);
var core=typeof(Trader).Assembly.GetName().Version;
var metadata=new Nocturne.ModMetadata();
var sem=new SemanticVersioningSemVer();
foreach(var patch in new[]{"4.1.0","4.1.1","4.1.2","4.1.3","4.1.4","4.1.5","4.1.6","4.1.7","4.1.99999999","4.2.0","4.0.99"})
    Check(sem.Satisfies(new SemanticVersioning.Version(patch),metadata.SptVersion)==patch.StartsWith("4.1."),"SPT version "+patch);
Check(metadata.Version.ToString()=="1.0.0","metadata");
var roster=ModInventory.Reference.Select(x=>(guid:x.Key,version:x.Value)).ToArray();
Check(roster.Length==30,"roster size");
Check(ModInventory.Compare(roster).Contains("same version 30/30"),"exact match");
foreach(var mod in roster){
    var rest=roster.Where(x=>x.guid!=mod.guid);
    Check(ModInventory.Compare(rest).Contains("ABSENT  "+mod.guid+" "),"missing");
    Check(ModInventory.Compare(rest.Append((mod.guid.ToUpperInvariant(),"99.0.0"))).Contains("CHANGED  "+mod.guid+" "),"changed");
    Check(ModInventory.Compare(roster.Append(mod)).Contains("DUPLICATE  "+mod.guid+" "),"duplicate");
}
Check(ModInventory.Compare([("other\nbad\tmod","1.2.3")]).Contains("EXTRA  otherbadmod"),"report data");
Console.WriteLine("Roster comparison / 30 supplied GUIDs, simulated matched, missing, changed, duplicate and extra records. No third-party mods loaded.");
var inputPrices=Market.Defaults;
var bad=new List<string>();
Market.ApplyPrices("""{"Helmet":[3100000,551],"Rig":[10],"Plate":[0,1],"Pack":[1,-2],"Jacket":[2147483647,3],"Other":[3,4]}""",inputPrices,bad.Add);
Check(bad.Count==5&&inputPrices["Helmet"].SequenceEqual(new[]{3100000,551}),"price parsing");
foreach(var k in new[]{"Rig","Plate","Pack","Jacket"})Check(inputPrices[k].SequenceEqual(Market.Defaults[k]),"fallback");
var ser=new JsonUtil([new SptJsonConverterRegistrator()]);
{
    var broad=new SlotFilter{Filter=[Mount.Gpnvg,Mount.ThermalBase]};
    Slot Part(string key)=>new Slot{Name=key,Properties=new(){Filters=[broad,new SlotFilter{Filter=[Mount.ThermalBase]}]}};
    var helmet=new TemplateItemProperties{Slots=[Part("mod_tactical"),Part("mod_nvg"),Part("mod_scope"),Part("mod_equipment"),.. Protection.Head.Select(Part)]};
    Mount.HelmetSockets(helmet);
    Mount.HelmetSockets(helmet);
    Check(helmet.Slots.Select(x=>x.Name).SequenceEqual(Protection.Head.Append("mod_nvg")),"five zones, no accessory rails");
    Check(helmet.Slots.Last().Properties!.Filters!.Count()==1 && Mount.Socket(helmet)!.Filter!.SetEquals([Mount.Gpnvg,Mount.Tatm,Kit.Thermal]),"no broad slot or second fallback");
    Check(broad.Filter!.SetEquals([Mount.Gpnvg,Mount.ThermalBase]),"other filters unchanged");
    var t7=new TemplateItemProperties{Width=1,Height=1,DepthFade=.005,HeatMin=.55,ColdMax=.25,Mask="Thermal",
        IsGlitch=true,IsNoisy=true,IsPixelated=true,IsFpsStuck=true,IsMotionBlurred=true,NoiseIntensity=.42,RampPalette="BlackHot"};
    var nvg=new TemplateItemProperties{Width=2,Height=2,Intensity=1};
    var q4=t7 with{};
    Mount.TuneThermal(q4,nvg);
    Check(Mount.ThermalBase.ToString().Length==24 && Mount.ThermalBase.ToString()!=Mount.Gpnvg,"thermal donor");
    Check(q4.Width==2&&q4.Height==2&&q4.RaidModdable==true,"retain original footprint");
    Check(q4.RampPalette=="WhiteHot" && q4.Mask=="Thermal" && q4.MaskSize==5 && q4.HeatMin==.55 && q4.ColdMax==.25,"native thermal fields");
    Check(q4.DepthFade==.00015 && q4.IsGlitch==false && q4.IsPixelated==false && q4.IsNoisy==false && q4.IsFpsStuck==false &&
        q4.NoiseIntensity==0 && q4.IsMotionBlurred==false,"clean thermal mode");
    Check(t7.RampPalette=="BlackHot" && t7.NoiseIntensity==.42 && nvg.Intensity==1 && t7.DepthFade==.005,"donor properties isolated");
    var file=System.IO.Path.Combine(System.IO.Path.GetTempPath(),Guid.NewGuid()+".json");
    try{
        var item=new TemplateItem{Id=Kit.Thermal,Properties=q4};
        File.WriteAllText(file,ser.Serialize(item));
        var back=ser.DeserializeFromFile<TemplateItem>(file)!;
        Check(back.Id.ToString()==Kit.Thermal && back.Properties!.RampPalette=="WhiteHot" &&
            back.Properties.IsFpsStuck==false && back.Properties.DepthFade==.00015,"SPT thermal serialization");
    }finally{File.Delete(file);}
    Console.WriteLine("Q4 / T-7 "+Mount.ThermalBase+" / WhiteHot template and original grid size, synthetic properties.");
}
await KitRouteAudit.Run(ser,Check);
int serial=1024;
Trader Create(bool gp,Dictionary<string,int[]> prices){
    Trader trader=new(){Dialogue=new(),QuestAssort=new(),Base=new(){LoyaltyLevels=[new(),new(),new(),new()]},Assort=new(){Items=[],BarterScheme=[],LoyalLevelItems=[]}};
    foreach(int n in Offers.Roots){
        List<(string,int)> parts=[];
        if(n==1)for(int z=0;z<5;z++)parts.Add((Protection.Socket(true,z,false),10+z));
        if(n==2)for(int z=0;z<15;z++)foreach(bool liner in new[]{false,true})
            parts.Add((Protection.Socket(false,z,liner),Protection.Number(false,z,liner)));
        Offers.Add(trader,gp,n,prices[Market.Code(n)],parts,ref serial);
    }
    return trader;
}
foreach(var gp in new[]{false,true}){
    var prices=Market.Defaults;
    var tr=Create(gp,prices);
    var a=tr.Assort!;
    Check(a.Items!.Count==77,"42 roots + 35 installed parts");
    Check(a.Items.Select(x=>x.Id).Distinct().Count()==77,"distinct instances");
    Check(Offers.Inspect(tr,gp,prices).Count==0,"initial table");
    foreach(int n in Offers.Roots){
        var key=Offers.Key(gp,n);
        var item=a.Items.Single(i=>i.Id==key);
        var scheme=a.BarterScheme![key].Single().Single();
        int max=n is 6 or 7?1:2;
        Check(item.Upd!.BuyRestrictionCurrent==0&&item.Upd.BuyRestrictionMax==max&&item.Upd.StackObjectsCount==max&&item.Upd.UnlimitedCount==false,"limits");
        Check(a.LoyalLevelItems![key]==4,"loyalty");
        int[] expected=n switch{1=>[2500000,500],2=>[9000000,1800],3=>[2900000,560],4=>[3600000,700],5=>[6000000,1200],6=>[3200000,650],7=>[3000000,600],>=20 when n%2==1=>[1500000,300],_=>[2300000,400]};
        Check(scheme.Count==expected[gp?1:0],"price "+n);
        Check(scheme.Template==new MongoId(gp?"5d235b4d86f7742e017bc88a":"5449016a4bdc2d6f028b456f"),"currency");
        var before=scheme.Count;scheme.Count=1;
        Check(Offers.Inspect(tr,gp,prices).Any(s=>s.Contains("currency"))&&scheme.Count==1,"read-only cost detection");
        scheme.Count=before;
        item.Upd.BuyRestrictionMax=17;Check(Offers.Inspect(tr,gp,prices).Any(s=>s.Contains("buy limit")),"limit change");item.Upd.BuyRestrictionMax=max;
        a.LoyalLevelItems[key]=1;Check(Offers.Inspect(tr,gp,prices).Any(s=>s.Contains("loyalty")),"loyalty change");a.LoyalLevelItems[key]=4;
    }
    var tmp=System.IO.Path.Combine(System.IO.Path.GetTempPath(),Guid.NewGuid()+".json");
    try{
        File.WriteAllText(tmp,ser.Serialize(tr));
        var back=ser.DeserializeFromFile<Trader>(tmp)!;
        Check(Offers.Inspect(back,gp,prices).Count==0,"SPT JSON roundtrip");
    }finally{File.Delete(tmp);}
    var child=a.Items.First(i=>i.ParentId!="hideout");
    a.Items.Remove(child);Check(Offers.Inspect(tr,gp,prices).Any(s=>s.Contains("installed")),"lost plate");
    a.Items.Add(child);
    bool duplicate=false;try{Offers.Add(tr,gp,1,prices["Helmet"],null,ref serial);}catch(InvalidDataException){duplicate=true;}
    Check(duplicate&&a.Items.Count==77,"duplicate refused");
    prices["Helmet"]=[3300000,799];Check(Offers.Inspect(Create(gp,prices),gp,prices).Count==0,"custom economy");
}
Console.WriteLine($"Official SPT Core {core}, synthetic assorts / 84 offers, 70 installed modules, prices, limits, currency, max loyalty, custom prices and serialization OK.");
// Serialize the actual DTO format and round-trip the exported clean copy through SPT's converters.
var profileFile=System.IO.Path.Combine(System.IO.Path.GetTempPath(),Guid.NewGuid()+".json");
try{
    var stash="111111111111111111111111";
    var source=System.Text.Encoding.UTF8.GetBytes("""{"characters":{"pmc":{"Inventory":{"stash":"111111111111111111111111","items":[{"_id":"111111111111111111111111","_tpl":"222222222222222222222222"},{"_id":"333333333333333333333333","_tpl":"694ecc00aaf0b9a700000004","parentId":"111111111111111111111111","slotId":"hideout"}]}}},"customisationUnlocks":[{"id":"694ecc00aaf0b9a700000050","source":"unlockedInGame","type":"suite"}]}""");
    File.WriteAllBytes(profileFile,source);
    var raw=ser.DeserializeFromFile<SPTarkov.Server.Core.Models.Eft.Profile.SptProfile>(profileFile)!;
    Check(raw.CharacterData!.PmcData!.Inventory!.Items!.Count==2&&raw.CustomisationUnlocks!.Count==1,"SPT raw");
    var copy=Nocturne.Recovery.ProfileCopy.Prepare(source,out int removed);
    File.WriteAllBytes(profileFile,copy);
    var back=ser.DeserializeFromFile<SPTarkov.Server.Core.Models.Eft.Profile.SptProfile>(profileFile)!;
    Check(removed==2&&back.CharacterData!.PmcData!.Inventory!.Items!.Single().Id.ToString()==stash&&back.CustomisationUnlocks!.Count==0,"SPT sanitized copy");
    Console.WriteLine("Synthetic profile with item and suite / original and cleaned copy read with SPT JsonUtil.");
}finally{File.Delete(profileFile);}
FleaAudit.Run(Check);
var target=AccessTools.Method(typeof(TradeHelper),nameof(TradeHelper.BuyItem));
var other=new Harmony("noc.audit.simulated");
try{
    Wardrobe.Install(null!,null!,null!); // registration only. No live purchase invoked.
    other.Patch(target,prefix:new HarmonyMethod(typeof(OtherShop),nameof(OtherShop.Observe)));
    var info=Harmony.GetPatchInfo(target);
    Check(info.Prefixes.Count(x=>x.owner=="nork.nocturne.wardrobe")==1&&info.Postfixes.Count(x=>x.owner=="nork.nocturne.wardrobe")==1,"actual wardrobe hooks");
    Check(info.Owners.Contains("noc.audit.simulated"),"shared hook detection");
    other.UnpatchSelf();
    Check(Harmony.GetPatchInfo(target).Owners.Contains("nork.nocturne.wardrobe"),"other owner removal");
}finally{
    other.UnpatchSelf();new Harmony("nork.nocturne.wardrobe").UnpatchSelf();
}
Console.WriteLine("TradeHelper.BuyItem / actual Harmony installation + simulated second owner. No checkout or EFT.");
var report=new RaidReport();
for(int n=0;n<100;n++)report.Frame(.01f,40,4);
report.Reset();
report.Frame(0,0,0);report.Frame(float.NaN,0,0);report.Frame(float.PositiveInfinity,0,0);
Check(report.Total.Count==0,"invalid sample");
for(int n=0;n<1000;n++)report.Frame(n<985?.01f:.12f,n,4);
Check(report.Total.Quantile(.99)==120&&report.Total.Quantile(.95)==10&&report.Total.Over100==15&&report.Total.PeakRays==999,"percentiles");
report.Reset();
[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
static long Batch(RaidReport series,int size){
    var before=GC.GetAllocatedBytesForCurrentThread();
    for(int frame=0;frame<size;frame++)series.Frame(1f/60,960,27);
    return GC.GetAllocatedBytesForCurrentThread()-before;
}
long startCost=Batch(report,100000);
report.Reset();
var allocated=Batch(report,1000000);
Check(Math.Abs(report.Total.Average-60)<.01&&report.Total.Count==1000000&&allocated==0,"frame path allocated "+allocated+" warmup "+startCost);
for(int n=0;n<500;n++){report.Frame(.012f,27,17);report.Sample(n,30,4,0,true);}
Check(report.Table().Split('\n',StringSplitOptions.RemoveEmptyEntries).Length==361,"window bound");
report.Reset();Check(report.Total.Count==0&&report.Table().Trim().Split('\n').Length==1,"release");
Console.WriteLine($"Synthetic stats / 1,000,000 frame samples, {allocated} heap bytes in warmed Frame() loop, bounded history. No game FPS measurements.");
Console.WriteLine(checks+" audit checks passed.");
public static class OtherShop{public static void Observe(){}}

