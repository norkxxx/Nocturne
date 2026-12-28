using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.DI;
using SPTarkov.DI.Annotations;
using SPTarkov.Common.Models.Logging;
using SPTarkov.Server.Core.Helpers.Commerce;
using SPTarkov.Server.Core.Services.Ragfair;
using HarmonyLib;
using System.Text;
using System.Globalization;
using Path=System.IO.Path;

namespace Nocturne;

internal static class ModInventory
{
    // Exact server GUIDs and versions in Nork's supplied load log. This is a comparison list, never a dependency list.
    internal static readonly Dictionary<string,string> Reference=new(StringComparer.OrdinalIgnoreCase) {
        ["com.blackdiv.tacticaltoaster"]="1.3.1",["com.chazut.comet"]="1.3.0",["com.dewardiandev.moar"]="4.0.3",
        ["com.eco.mrad"]="1.0.1",["com.grifm0le.interface11backport"]="1.0.4",["com.lennoxp90.coti.server"]="3.7.1",
        ["com.manimal.csgas"]="2.1.0",["com.manimal.icebreaker"]="1.2.6",["com.manimal.interchange"]="1.0.10",
        ["com.manimal.labsboiler"]="1.0.1",["com.manimal.lighthouse"]="1.0.8",["com.morebotsapi.tacticaltoaster"]="2.1.2",
        ["com.pappysmokepole.fieldtablet"]="1.4.1",["com.refringe.customraidtimes"]="2.1.0",["com.sora.visitapi.server"]="1.3.7",
        ["com.szonszczyk.definitiveweaponvariants"]="5.0.1",["com.turbodestroyer.couturier"]="2.0.4",["com.tyfon.uifixes"]="6.0.5",
        ["com.untargh.tacticaltoaster"]="3.2.1",["com.wtt.armory"]="2.0.5",["com.wtt.cag"]="1.2.0",
        ["com.wtt.commonlib"]="3.0.8",["com.wtt.contentbackport"]="2.0.7",["com.wtt.packnstrap"]="2.1.1",
        ["fika.ghostfenixx.svm"]="2.2.3",["itsripper.dynamicdestruction"]="1.1.1",["me.sol.sain"]="4.5.1",
        ["nork.gpod.nana7"]="1.0.1",["xyz.drakia.livefleaprices"]="2.1.0",["xyz.pit.fireteam"]="1.1.4"
    };
    public static string Clean(string value)=>new((value??"").Where(c=>char.IsLetterOrDigit(c)||"._-+".Contains(c)).Take(128).ToArray());
    internal static string Compare(IEnumerable<(string guid,string version)> input)
    {
        var list=input.GroupBy(z=>z.guid,StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g=>g.Key,g=>g.Select(i=>Clean(i.version)).ToList(),StringComparer.OrdinalIgnoreCase);
        var b=new StringBuilder("GUID comparison only. Missing optional mods are allowed. A match does not test behavior.\n");
        int found=0,same=0;
        foreach(var (id,expected) in Reference){
            var v=list.GetValueOrDefault(id);
            if(v!=null)found++;
            bool match=v?.Count==1&&v[0]==expected;
            if(match)same++;
            string label=v==null?"ABSENT":v.Count>1?"DUPLICATE":match?"MATCH":"CHANGED";
            b.AppendLine($"{label}  {id}  expected {expected}  actual {(v==null?"-":string.Join(",",v))}");
        }
        foreach(var z in list.Where(z=>!Reference.ContainsKey(z.Key)).OrderBy(z=>z.Key,StringComparer.Ordinal))
            b.AppendLine($"EXTRA  {Clean(z.Key)}  {string.Join(",",z.Value)}");
        b.AppendLine($"Found {found}/{Reference.Count}, same version {same}/{Reference.Count}");
        return b.ToString();
    }
}

internal static class Offers
{
    internal const string Rub="5449016a4bdc2d6f028b456f", Coin="5d235b4d86f7742e017bc88a";
    internal static readonly int[] Roots=Enumerable.Range(1,7).Concat(Enumerable.Range(10,5)).Concat(Enumerable.Range(20,30)).ToArray();
    internal static int Limit(int n)=>n is 6 or 7?1:2;
    internal static MongoId Key(bool gp,int n)=>new(Kit.Id((gp?768:512)+n));
    internal static Upd Condition(int n){
        var u=new Upd();
        if(n==5)u.Togglable=new UpdTogglable{On=false};
        if(n>=10)u.Repairable=new UpdRepairable{Durability=Kit.Strength,MaxDurability=Kit.Strength};
        return u;
    }
    internal static void Add(Trader owner,bool gp,int n,int[] price,List<(string slot,int part)>? children,ref int serial)
    {
        var shop=owner.Assort!;
        var key=Key(gp,n);
        var levels=owner.Base!.LoyaltyLevels!.Count;
        int cost=price[gp?1:0];
        if(levels<=0||cost<=0||shop.Items!.Any(i=>i.Id==key)||shop.BarterScheme!.ContainsKey(key)||shop.LoyalLevelItems!.ContainsKey(key))
            throw new InvalidDataException("NOCTURNE invalid or duplicate trader row "+key);
        var u=Condition(n);
        u.StackObjectsCount=Limit(n);u.UnlimitedCount=false;u.BuyRestrictionMax=Limit(n);u.BuyRestrictionCurrent=0;
        shop.BarterScheme[key]=[[new BarterScheme{Template=gp?Coin:Rub,Count=cost}]];
        shop.LoyalLevelItems[key]=levels;
        shop.Items.Add(new Item{Id=key,Template=new MongoId(Kit.Id(n)),ParentId="hideout",SlotId="hideout",Upd=u});
        foreach(var (slot,part) in children??[])
            shop.Items.Add(new Item{Id=new MongoId(Kit.Id(serial++)),Template=new MongoId(Kit.Id(part)),ParentId=key.ToString(),SlotId=slot,Upd=Condition(part)});
    }
    // Read-only, after third-party modifications. Never undo others' prices or refresh their stocks.
    internal static List<string> Inspect(Trader trader,bool gp,Dictionary<string,int[]> prices)
    {
        var issues=new List<string>();
        var a=trader?.Assort;
        var levels=trader?.Base?.LoyaltyLevels?.Count??0;
        if(a?.Items==null||a.BarterScheme==null||a.LoyalLevelItems==null||levels==0)return ["missing trader data"];
        var all=a.Items.ToLookup(x=>x.Id);
        var children=a.Items.ToLookup(x=>x.ParentId);
        foreach(int n in Roots){
            MongoId key=Key(gp,n);
            var rows=all[key].ToList();
            void Flag(string what)=>issues.Add($"{n} {Market.Code(n)} {what}");
            if(rows.Count!=1){Flag("row count "+rows.Count);continue;}
            var r=rows[0];var state=r.Upd;
            if(r.Template!=new MongoId(Kit.Id(n))||r.ParentId!="hideout"||r.SlotId!="hideout")Flag("identity");
            if(a.LoyalLevelItems.GetValueOrDefault(key)!=levels)Flag("loyalty");
            if(state?.BuyRestrictionMax!=Limit(n)||state.BuyRestrictionCurrent!=0)Flag("buy limit");
            if(state?.UnlimitedCount!=false||state.StackObjectsCount!=Limit(n))Flag("stock");
            int price=prices[Market.Code(n)][gp?1:0];
            if(!a.BarterScheme.TryGetValue(key,out var terms)||terms?.Count!=1||terms[0]?.Count!=1||
                terms[0][0]?.Template!=new MongoId(gp?Coin:Rub)||terms[0][0].Count!=price)Flag($"price or currency, expected {price} {(gp?"GP":"RUB")}");
            if(n>=10&&(state?.Repairable?.Durability!=Kit.Strength||state.Repairable.MaxDurability!=Kit.Strength))Flag("spare durability");
            if(n is not (1 or 2))continue;
            var parts=children[key.ToString()].ToList();
            if(parts.Count!=(n==1?5:30))Flag("installed part count");
            for(int i=0;i<(n==1?5:30);i++){
                bool head=n==1,liner=!head&&i%2==1;int zone=head?i:i/2;
                var slot=Protection.Socket(head,zone,liner);
                var tpl=new MongoId(Kit.Id(Protection.Number(head,zone,liner)));
                if(parts.Count(x=>x.SlotId==slot&&x.Template==tpl&&x.Upd?.Repairable?.Durability==Kit.Strength&&
                    x.Upd.Repairable.MaxDurability==Kit.Strength&&all[x.Id].Count()==1)!=1)Flag("installed "+slot);
            }
        }
        if(a.Items.Count(i=>i.ParentId=="hideout"&&i.Template.ToString().StartsWith(Kit.Prefix,StringComparison.Ordinal))!=Roots.Length)
            issues.Add("unexpected offer count");
        return issues;
    }
}

[Injectable(TypePriority=OnLoadOrder.PostLoad+9999)]
public sealed class Compatibility(IReadOnlyList<SptMod> mods,TradersTable traders,TemplateTable db,RagfairOfferService market,ISptLogger<Compatibility> log):IOnLoad
{
    public Task OnLoadAsync(CancellationToken token)
    {
        try {
            var sb=new StringBuilder("NOCTURNE 1.0.0   /   SERVER   /   "+DateTime.UtcNow.ToString("u",CultureInfo.InvariantCulture)+"\n");
            var access = ServerAccess.Solo(mods) ? "standalone SPT" : "locked (Fika or unknown host)";
            log.Info("[NOCTURNE] Solo controls: " + access);
            sb.AppendLine("Solo controls: " + access);
            sb.AppendLine("Core "+typeof(SptMod).Assembly.GetName().Version);
            sb.AppendLine(ModInventory.Compare(mods.Where(m=>m.ModMetadata!=null).Select(m=>(m.ModMetadata.ModGuid,m.ModMetadata.Version.ToString()))));
            int warnings=0;
            foreach(var who in new[]{Traders.PEACEKEEPER,Traders.REF}){
                bool gp=who==Traders.REF;var trader=traders.GetTrader(who);
                var issues=trader==null?new List<string>{"missing trader"}:Offers.Inspect(trader,gp,Market.Current);
                string name=gp?"Ref":"Peacekeeper";
                sb.AppendLine($"{name} / {Offers.Roots.Length} expected offers / {issues.Count} issue(s)");
                foreach(var msg in issues)sb.AppendLine("WARN "+name+" "+msg);
                warnings+=issues.Count;
            }
            foreach(int n in Offers.Roots.Concat(new[]{8,60,61,62})){
                if(!db.Items.TryGetValue(Kit.Id(n),out var t)||t.Properties?.CanSellOnRagfair!=Flea.Catalog.ContainsKey(Kit.Id(n))){
                    sb.AppendLine("WARN template missing or flea flag changed "+n);warnings++;
                }
            }
            var active=new HashSet<MongoId>();
            int listings=0;
            foreach(var lot in market.GetOffers()){
                if(lot.CreatedBy!=OfferCreator.FakePlayer || lot.Items is not {Count:>0} || lot.Quantity<=0)continue;
                var id=lot.Items[0].Template;
                if(!Flea.Catalog.TryGetValue(id,out var n))continue;
                active.Add(id);
                listings++;
                var (min,max)=Flea.Bounds(Market.Current[Market.Code(n)][0]);
                var first=lot.Requirements?.FirstOrDefault();
                if(first?.TemplateId!=new MongoId(Offers.Rub) || first.Count is not double cash ||
                   cash<min || cash>max || lot.RequirementsCost!=cash || lot.SummaryCost!=cash ||
                   lot.SellInOnePiece==true || lot.Requirements!.Count()!=1){
                    sb.AppendLine($"WARN flea price or currency / template {n}");warnings++;
                }
            }
            sb.AppendLine($"Flea / {active.Count}/{Flea.Catalog.Count} templates / {listings} generated lots");
            foreach(var (id,n) in Flea.Catalog)if(!active.Contains(id)){
                sb.AppendLine($"WARN missing flea offer / template {n}");warnings++;
            }
            var method=AccessTools.Method(typeof(TradeHelper),nameof(TradeHelper.BuyItem));
            var info=method==null?null:Harmony.GetPatchInfo(method);
            var owners=info?.Owners.Select(ModInventory.Clean).ToArray()??[];
            sb.AppendLine("TradeHelper.BuyItem / Harmony owners: "+string.Join(", ",owners));
            if(!owners.Contains("nork.nocturne.wardrobe")){warnings++;sb.AppendLine("WARN wardrobe hook missing");}
            sb.AppendLine("Total flags: "+warnings);
            var path=Path.Combine(Market.Root,"Diagnostics");Directory.CreateDirectory(path);
            File.WriteAllText(Path.Combine(path,"server.txt.tmp"),sb.ToString());
            File.Move(Path.Combine(path,"server.txt.tmp"),Path.Combine(path,"server.txt"),true);
            log.Info($"[NOCTURNE] 1.0.0 server check / {warnings} flags / Nocturne/Diagnostics/server.txt");
        }catch(Exception e){log.Warning("[NOCTURNE] server check incomplete: "+e.Message);}
        return Task.CompletedTask;
    }
}
