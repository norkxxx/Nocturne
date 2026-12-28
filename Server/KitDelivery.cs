using System.Collections.Concurrent;
using System.Text.Json.Serialization;
using SPTarkov.DI.Annotations;
using SPTarkov.Common.Models.Logging;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Extensions;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Profile;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Services.Commerce;
using SPTarkov.Server.Core.Utils;

namespace Nocturne;

public sealed record KitClick([property:JsonPropertyName("click")] string? Click,
                             [property:JsonPropertyName("ru")] bool Russian) : SPTarkov.Server.Core.Models.Utils.IRequestData;

[Injectable(TypePriority = OnLoadOrder.Routers)]
public sealed class KitRouter(JsonUtil json, SaveServer saves, MailSendService mail, ISptLogger<KitRouter> log,
    IReadOnlyList<SPTarkov.Server.Core.Models.Spt.Mod.SptMod> mods)
    : StaticRouter(json, [
        new RouteAction<KitClick>("/nocturne/access", (_,_,_,_,_) =>
            ValueTask.FromResult(ServerAccess.Solo(mods) ? SessionPolicy.Solo : SessionPolicy.Locked)),
        new RouteAction<KitClick>("/nocturne/kit", (_,request,session,_,_) =>
            ServerAccess.Solo(mods) ? KitDelivery.Send(request,session,saves,mail,log) : ServerAccess.Denied()),
        new RouteAction<KitClick>("/nocturne/wardrobe/verify", (_,request,session,_,_) =>
            ServerAccess.Solo(mods) ? KitDelivery.Verify(request,session,saves,log) : ServerAccess.Denied()),
        new RouteAction<KitClick>("/nocturne/wardrobe", (_,_,session,_,_) =>
            ValueTask.FromResult(KitDelivery.WardrobeState(saves,session)))
    ]);

internal static partial class KitDelivery
{
    // Read only. The session selects the profile even when EFT is still building the menu.
    internal static string WardrobeState(SaveServer saves,MongoId session){
        const string unavailable="{\"result\":\"noc-no-profile\"}";
        try{
            var profile=saves.GetProfile(session);
            var id=profile?.CharacterData?.PmcData?.Id?.ToString();
            if(profile==null||id?.Length!=24||!id.All(Uri.IsHexDigit))return unavailable;
            return Report(profile,id);
        }catch(KeyNotFoundException){return unavailable;}
    }

    internal static List<Item> Gear() =>
        new[]{Kit.Helmet,Kit.Armor,Kit.Rig,Kit.Pack,Kit.Quad}.SelectMany(Flea.Equipment).ToList();

    // Unlock the same permanent suit IDs as a purchase. No voucher enters the stash or the parcel.
    internal static int Dress(SptProfile profile)=>EnsureParts(profile,3);

    internal sealed class Requests
    {
        internal readonly SemaphoreSlim Write=new(1,1);
        readonly Dictionary<Guid,string> receipts=new();
        long next;
        bool sending;
        internal bool Start(Guid id,long now,out string response)
        {
            lock(receipts){
                if(receipts.TryGetValue(id,out var cached)){response=cached;return false;}
                response=Busy;
                if(sending||now<next)return false;
                sending=true;
                next=now+2000;
                return true;
            }
        }
        internal void End(Guid id,string result)
        {
            lock(receipts){
                if(receipts.Count>=64)receipts.Remove(receipts.Keys.First());
                receipts[id]=result;
                sending=false;
            }
        }
    }

    static readonly ConcurrentDictionary<MongoId,Requests> Sessions=new();
    const string Failed="{\"result\":\"noc-failed\"}", Busy="{\"result\":\"noc-busy\"}";
    internal static async ValueTask<string> Send(KitClick? request,MongoId session,SaveServer saves,
        MailSendService mail, ISptLogger<KitRouter> log)
    {
        if(request==null || !Guid.TryParseExact(request.Click,"N",out var id) || id==Guid.Empty)return Failed;
        SptProfile? profile;
        const string notReady="{\"result\":\"noc-no-profile\"}";
        try{profile=saves.GetProfile(session);}
        catch(KeyNotFoundException){return notReady;}
        var pmc=profile?.CharacterData?.PmcData;
        if(profile==null||pmc?.Inventory?.Items==null)return notReady;
        var gate=Sessions.GetOrAdd(session,_=>new Requests());
        if(!gate.Start(id,Environment.TickCount64,out var existing))return existing;
        var result=Failed;
        await gate.Write.WaitAsync();
        try {
            var gear=Gear();
            int added=Dress(profile);
            Wardrobe.Notify(profile,pmc.Id.ToString());
            mail.SendSystemMessageToPlayer(session,request.Russian?KitRu:KitEn,
                gear, 7*24*3600);
            result="{\"result\":\"noc-check-mail\"}";
            await saves.SaveProfileAsync(session,CancellationToken.None);
            result="{\"result\":\"noc-ok-"+added+"\"}";
        }
        catch(Exception e){log.Warning("[NOCTURNE] Kit delivery "+e);}
        finally{gate.Write.Release();gate.End(id,result);}
        return result;
    }
}
