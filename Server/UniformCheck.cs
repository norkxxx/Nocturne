using System.Text.Json;
using SPTarkov.Server.Core.Extensions;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Profile;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Common.Models.Logging;
using Path=System.IO.Path;

namespace Nocturne;

internal static partial class KitDelivery
{
    static int Part(string? id)=>id==Kit.Id(80)?1:id==Kit.Id(81)?2:0;
    internal static int Granted(SptProfile profile)
    {
        int mask=0;
        foreach(var c in profile.CustomisationUnlocks??[])
            if(c!=null && c.Type=="suite" && !string.IsNullOrEmpty(c.Source))mask|=Part(c.Id.ToString());
        return mask;
    }
    // A previous kit or voucher receipt is scoped to the PMC, not the account.
    // Unknown files, other characters and equipment in the stash confer no rights.
    internal static int Receipt(string pmc)
    {
        if(pmc.Length!=24 || !pmc.All(Uri.IsHexDigit))return 0;
        var path=Path.Combine(Market.Root,$"closet-{pmc}.txt");
        try{
            if(!File.Exists(path) || new FileInfo(path).Length>32)return 0;
            return File.ReadAllText(path).Trim() switch {"80"=>1,"81"=>2,"80,81"=>3,_=>0};
        }catch(IOException){return 0;}catch(UnauthorizedAccessException){return 0;}
    }
    internal const string KitRu="N.O.C. / Комплект NOCTURNE. Броня укомплектована. Проверить форму можно в меню Insert.";
    internal const string KitEn="N.O.C. / NOCTURNE kit. Armor inserts fitted. Check your uniform in the Insert menu.";
    // If the user replaced the mod directory, the original delivery may
    // still be in system mail even after all attachments were claimed.
    static bool HasKitMail(SptProfile profile)
    {
        if(profile.DialogueRecords==null)return false;
        foreach(var dialogue in profile.DialogueRecords.Values){
            if(dialogue?.Messages==null)continue;
            foreach(var m in dialogue.Messages)
                if(m?.MessageType==MessageType.SystemMessage && (m.Text is KitRu or KitEn or
                    "N.O.C. / Комплект NOCTURNE. Броня укомплектована. Форма доступна в гардеробе." or
                    "N.O.C. / NOCTURNE kit. Armor inserts fitted. Uniform available in your wardrobe."))return true;
        }
        return false;
    }
    // Only SaveServer writes a profile. Explicit verification also reads the
    // serialized account back; a successful Task does not prove a disk write.
    internal static async Task<int> SavedMask(MongoId session,string pmc)
    {
        var file=Path.Combine("user","profiles",session+".json");
        if(!File.Exists(file))file=Path.Combine(AppContext.BaseDirectory,file);
        if(!File.Exists(file))return -1;
        try{
            await using var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete,65536,true);
            using var doc=await JsonDocument.ParseAsync(stream);
            var root=doc.RootElement;
            if(!root.TryGetProperty("characters",out var chars)||!chars.TryGetProperty("pmc",out var player)||
               !player.TryGetProperty("_id",out var id)||id.GetString()!=pmc)return -2;
            if(!root.TryGetProperty("customisationUnlocks",out var list) || list.ValueKind!=JsonValueKind.Array)return 0;
            int mask=0;
            foreach(var row in list.EnumerateArray()){
                if(row.ValueKind==JsonValueKind.Object && row.TryGetProperty("id",out var key) &&
                    row.TryGetProperty("type",out var type) && type.GetString()=="suite" &&
                    row.TryGetProperty("source",out var source) && !string.IsNullOrEmpty(source.GetString()))
                    mask|=Part(key.GetString());
            }
            return mask;
        }catch(Exception e) when(e is IOException or JsonException or InvalidOperationException or UnauthorizedAccessException){return -1;}
    }
    internal static int EnsureParts(SptProfile profile,int expected)
    {
        int added=0;
        for(int i=0;i<2;i++){
            if((expected&(1<<i))==0)continue;
            var id=new MongoId(Kit.Id(80+i));
            var existing=profile.CustomisationUnlocks?.Where(c=>c!=null && c.Id==id).ToArray()??[];
            if(existing.Length==1 && existing[0].Type=="suite" && !string.IsNullOrEmpty(existing[0].Source))continue;
            profile.CustomisationUnlocks?.RemoveAll(c=>c!=null && c.Id==id);
            profile.AddSuitsToProfile([id]);
            if((Granted(profile)&(1<<i))==0)throw new InvalidOperationException("Suit unavailable "+id);
            added++;
        }
        return added;
    }
    static string Report(SptProfile profile,string id,int disk=-1,int repaired=0)
    {
        var side=profile.CharacterData?.PmcData?.Info?.Side?.ToLowerInvariant();
        return JsonSerializer.Serialize(new{result="noc-outfit-"+Granted(profile),pmc=id,
            side=side is "bear" or "usec"?side:"",disk,repaired});
    }
    internal static async ValueTask<string> Verify(KitClick? request,MongoId session,SaveServer saves,ISptLogger<KitRouter> log)
    {
        if(request?.Click!="verify")return Failed;
        var gate=Sessions.GetOrAdd(session,_=>new Requests());
        if(!await gate.Write.WaitAsync(0))return Busy;
        const string noProfile="{\"result\":\"noc-no-profile\"}";
        try{
            var profile=saves.GetProfile(session);
            var pmc=profile?.CharacterData?.PmcData?.Id?.ToString();
            if(profile==null||pmc?.Length!=24||!pmc.All(Uri.IsHexDigit))return noProfile;
            int disk=await SavedMask(session,pmc);
            if(disk==-2)return noProfile;
            if(!ReferenceEquals(profile,saves.GetProfile(session)) || profile.CharacterData?.PmcData?.Id?.ToString()!=pmc)return noProfile;
            int expected=Granted(profile)|Receipt(pmc)|Math.Max(0,disk);
            if(expected!=3 && HasKitMail(profile))expected=3;
            // Keep the previous unlock when repairing an incomplete record.
            foreach(var row in profile.CustomisationUnlocks??[])if(row!=null)expected|=Part(row.Id.ToString());
            int repaired=EnsureParts(profile,expected);
            if(repaired>0 || (disk>=0 && disk!=expected)){
                await saves.SaveProfileAsync(session,CancellationToken.None);
                disk=await SavedMask(session,pmc);
            }
            var current=saves.GetProfile(session);
            if(current?.CharacterData?.PmcData?.Id?.ToString()!=pmc)return noProfile;
            if(repaired>0 && disk==expected && Granted(current)==expected)Wardrobe.Notify(current,pmc);
            log?.Info($"[NOCTURNE] Uniform / profile {Granted(current)}, disk {disk}, repaired {repaired}");
            return Report(current,pmc,disk,repaired);
        }catch(KeyNotFoundException){return noProfile;}
        catch(Exception e){log?.Warning("[NOCTURNE] Uniform check "+e.Message);return Failed;}
        finally{gate.Write.Release();}
    }
}
