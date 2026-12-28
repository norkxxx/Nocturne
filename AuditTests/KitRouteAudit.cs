using SPTarkov.Server.Core.Models.Spt.Mod;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Nocturne;
using SPTarkov.Server.Core.Extensions;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Profile;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Services.Commerce;
using SPTarkov.Server.Core.Utils;

internal static class KitRouteAudit
{
    static readonly MongoId Session=new();
    static readonly MongoId Character=new();
    static readonly SptProfile Profile=new(){CharacterData=new(){PmcData=new(){Id=Character,Inventory=new(){Items=[]}}}};
    static int sent,saved;
    static Action persist=null!;
    static List<Item> payload=[];
    static bool Lookup(MongoId __0,ref SptProfile __result){
        __result=__0==Session?Profile:throw new Exception("session mismatch");
        return false;
    }
    static bool Message(MongoId __0,string __1,List<Item> __2,long? __3){
        if(__0!=Session||!__1.Contains("Броня")||__3!=604800)throw new Exception("wrong parcel");
        sent++;
        payload=__2.AdoptOrphanedItems(new MongoId()).ReplaceIDs().ToList();
        return false;
    }
    static bool Write(MongoId __0,ref Task<long> __result){
        if(__0!=Session)throw new Exception("wrong save");
        saved++;persist();__result=Task.FromResult(1L);
        return false;
    }
    // Exercise StaticRouter, JsonUtil, SPT's item-ID rewriting and wardrobe notification.
    // Replace the three side-effecting service calls. No running server or game profile.
    internal static async Task Run(JsonUtil json,Action<bool,string> check){
        var harmony=new Harmony("noc.audit.kit");
        var path=System.IO.Path.Combine(Market.Root,$"closet-{Character}.txt");
        Directory.CreateDirectory(Market.Root);
        var previous=Directory.GetCurrentDirectory();
        var temp=Directory.CreateTempSubdirectory("noc-wardrobe-");
        Directory.SetCurrentDirectory(temp.FullName);
        Directory.CreateDirectory("user/profiles");
        string file="user/profiles/"+Session+".json";
        persist=()=>File.WriteAllText(file,json.Serialize(Profile));
        try{
            void Stub(Type t,string f,string replacement)=>harmony.Patch(AccessTools.Method(t,f),
                prefix:new HarmonyMethod(typeof(KitRouteAudit),replacement));
            Stub(typeof(SaveServer),nameof(SaveServer.GetProfile),nameof(Lookup));
            Stub(typeof(SaveServer),nameof(SaveServer.SaveProfileAsync),nameof(Write));
            Stub(typeof(MailSendService),nameof(MailSendService.SendSystemMessageToPlayer),nameof(Message));
            SptMod Entry(string id) => new() { Directory="test", Assemblies=[], ModMetadata=new Nocturne.ModMetadata { ModGuid=id } };
            var mods=new List<SptMod>{ Entry("nork.nocturne"), Entry("fika.ghostfenixx.svm") };
            var router=new KitRouter(json,(SaveServer)RuntimeHelpers.GetUninitializedObject(typeof(SaveServer)),
                (MailSendService)RuntimeHelpers.GetUninitializedObject(typeof(MailSendService)),null!,mods);
            async Task<string> Post(string data)=>(string)await router.HandleStaticAsync("/nocturne/kit",data,Session,"");
            async Task<string> Closet()=>(string)await router.HandleStaticAsync("/nocturne/wardrobe","{}",Session,"");
            check((await Closet()).Contains("noc-outfit-0")&&sent==0&&saved==0,"no grant from closet read");
            async Task<string> Verify()=>(string)await router.HandleStaticAsync("/nocturne/wardrobe/verify","{\"click\":\"verify\"}",Session,"");
            async Task<string> Policy()=>(string)await router.HandleStaticAsync("/nocturne/access","{}",Session,"");
            var editor=new ModelRouter(json,null!,mods);
            check(!ServerAccess.Solo([]) && !ServerAccess.Solo([Entry("")]),"unknown host");
            check(!SessionPolicy.Permit(true,await Policy()) && SessionPolicy.Permit(false,await Policy()),"local lock overrides SPT approval");
            foreach(var bad in new[]{"","null",SessionPolicy.Locked,SessionPolicy.Solo+"x","noc-solo-v1","{}"})
                check(!SessionPolicy.Permit(false,bad),"untrusted policy response");
            foreach(var id in new[]{"Fika","FIKA","com.fika.core","com.fika.headless","Fika.Core","Fika.Headless","FikaServer","Fika.Server"}){
                mods.Add(Entry(id));
                check(await Policy()==SessionPolicy.Locked,"deny "+id);
                check(await Post("{\"click\":\""+Guid.NewGuid().ToString("N")+"\",\"ru\":true}")==SessionPolicy.Locked,"deny kit "+id);
                check(await Verify()==SessionPolicy.Locked,"deny wardrobe writes "+id);
                check((string)await editor.HandleStaticAsync("/nocturne/model","{}",Session,"")==SessionPolicy.Locked,"deny model "+id);
                check(sent==0 && saved==0,"no side effects "+id);
                mods.RemoveAt(mods.Count-1);
            }
            check(SessionPolicy.IsHeadless("FIKA.HEADLESS") && SessionPolicy.IsHeadless("com.fika.headless") &&
                  !SessionPolicy.IsFika("DamageableWeapons.Fika") && !SessionPolicy.IsHeadless("com.fika.core"),"exact client identifiers");
            persist();
            check((await Verify()).Contains("noc-outfit-0") && saved==0 && sent==0,"no grant without evidence");
            var body="{\"click\":\""+Guid.NewGuid().ToString("N")+"\",\"ru\":true}";
            check((await Post("{}")).Contains("noc-failed")&&sent==0,"missing click rejected");
            var inventory=Profile.CharacterData!.PmcData!.Inventory;
            Profile.CharacterData.PmcData.Inventory=null;
            check((await Post(body)).Contains("noc-no-profile")&&sent==0&&saved==0,"server not ready");
            Profile.CharacterData.PmcData.Inventory=inventory;
            check((await Post(body)).Contains("noc-ok-2"),"SPT kit request");
            check((await Post(body)).Contains("noc-ok-2")&&sent==1&&saved==1,"idempotent receipt");
            check(File.ReadAllText(path)=="80,81"&&Profile.CustomisationUnlocks!.Count==2,"wardrobe refresh");
            var after=await Closet();
            check(after.Contains("noc-outfit-3")&&after.Contains(Character.ToString())&&sent==1&&saved==1,"wardrobe sync by authenticated PMC");
            check(payload.Count==40&&payload.Select(i=>i.Id).Distinct().Count()==40,"mail remap");
            foreach(int n in new[]{1,2}){
                var root=payload.Single(i=>i.Template==new MongoId(Kit.Id(n)));
                check(payload.Count(i=>i.ParentId==root.Id.ToString())==(n==1?5:30),"mail keeps attached inserts");
            }
            check(await KitDelivery.SavedMask(Session,Character.ToString())==3,"read back actual SPT JsonUtil save");
            check((await Verify()).Contains("\"disk\":3")&&saved==1,"verify is idempotent");
            File.WriteAllText(path,"80,81");
            Profile.CustomisationUnlocks!.Clear();
            persist();
            var restored=await Verify();
            check(restored.Contains("\"repaired\":2") && restored.Contains("\"disk\":3") && saved==2 && sent==1,"restore from kit receipt, no mail");
            check((await Verify()).Contains("\"repaired\":0")&&saved==2,"no duplicate save or grant");
            Profile.CustomisationUnlocks!.RemoveAt(0);
            File.Delete(path);
            check((await Verify()).Contains("\"repaired\":1") && saved==3,"disk proof restores one entry");
            Profile.CustomisationUnlocks!.Clear();
            persist();
            File.WriteAllText(path,"80");
            check((await Verify()).Contains("noc-outfit-1")&&saved==4,"a top voucher does not unlock pants");
            var kept=Profile.CustomisationUnlocks!.Single();
            Profile.CustomisationUnlocks.Add(kept with{Type="bad"});
            Profile.CustomisationUnlocks.Add(new(){Id=new MongoId(),Type="other",Source="prior"});
            persist();
            check((await Verify()).Contains("noc-outfit-1")&&saved==5&&Profile.CustomisationUnlocks.Count==2&&Profile.CustomisationUnlocks.Count(c=>c.Type=="other")==1,"clean only duplicate NOCTURNE grant");
            File.WriteAllText(file,File.ReadAllText(file).Replace(Character.ToString(),new MongoId().ToString()));
            File.WriteAllText(path,"80,81");
            check((await Verify()).Contains("noc-no-profile") && saved==5 && KitDelivery.Granted(Profile)==1,"never change a different PMC save");
            File.WriteAllText(path,"80,81,unknown");Profile.CustomisationUnlocks.Clear();persist();
            check((await Verify()).Contains("noc-outfit-0") && saved==5&&sent==1,"unknown receipt rejected");
            var msg=new Message{Text="N.O.C. / Комплект NOCTURNE. Броня укомплектована. Форма доступна в гардеробе.",
                MessageType=SPTarkov.Server.Core.Models.Enums.MessageType.UserMessage};
            Profile.DialogueRecords=new(){[new MongoId()]=new(){Messages=[msg]}};
            check((await Verify()).Contains("noc-outfit-0") && saved==5,"ordinary chat is not a receipt");
            msg.MessageType=SPTarkov.Server.Core.Models.Enums.MessageType.SystemMessage;
            check((int)msg.MessageType==7 && (await Verify()).Contains("\"disk\":3") && saved==6 && sent==1,"legacy system mail proof without file or unlock");
            Console.WriteLine("Uniform verification / SPT Core JSON save and readback, kit and single voucher recovery, duplicates, wrong PMC and stale receipt passed.");
        }finally{harmony.UnpatchSelf();File.Delete(path);Directory.SetCurrentDirectory(previous);temp.Delete(true);}
    }
}
