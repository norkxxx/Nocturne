using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Comfort.Common;
using EFT;
using EFT.Customization;
using EFT.UI;
using UnityEngine;

namespace Nocturne
{
    public partial class Plugin
    {
        sealed class WardrobeView
        {
            internal InventoryClothingSelectionPanel Panel;
            internal List<CustomizationSuite> Upper, Lower;
            internal CustomizationSuite Top, Pants;
            internal Action<CustomizationSuite> Select;
        }
        WardrobeView closetView;
        CustomizationSolver closetSolver;
        Task<string> closetRead;
        float nextCloset,closetTimeout,checkUntil;
        string closetOwner;
        int closetMask;
        bool closetDirty=true,closetBlocked;
        EPlayerSide? closetSide;
        void InitWardrobe()
        {
            Hook(typeof(OverallScreen),"Show",nameof(OpeningOverall));
            Hook(typeof(InventoryClothingSelectionPanel),"Show",nameof(OpeningClothes));
            Hook(typeof(CustomizationSolver),"GetAvailableSuites",nameof(AvailableSuits),true);
        }
        static bool Pmc(EPlayerSide side)=>side==EPlayerSide.Bear || side==EPlayerSide.Usec;
        static void OpeningOverall(Profile __0)
        {
            if(app==null)return;
            app.closetView=null;
            app.closetBlocked=__0==null || !Pmc(__0.Side);
            if(app.closetBlocked || !Rack.Key(__0.Id))return;
            app.ChangeClosetOwner(__0.Id);
            app.closetSide=__0.Side;
            app.WardrobeChanged();
        }
        void ChangeClosetOwner(string id)
        {
            if(!Rack.Key(id)||closetOwner==id)return;
            if(closetOwner!=null && closetRead!=null){
                _=ObserveLateKit(closetRead);closetRead=null;
                closetChecking=false;
            }
            closetOwner=id;closetMask=0;closetAvailable=-1;closetView=null;
            closetDirty=true;nextCloset=0;closetSide=null;
        }
        partial void WardrobeChanged(){closetDirty=true;nextCloset=0;}
        partial void VerifyClothes()
        {
            if(Active || closetChecking || kitRequest!=null)return;
            if(closetRead!=null){_=ObserveLateKit(closetRead);closetRead=null;}
            closetChecking=true;closetAvailable=-1;checkUntil=Time.unscaledTime+20;
            WardrobeChanged();
            NoticeKit("Проверяю форму в профиле и гардеробе…|Checking profile and wardrobe…");
        }
        void CheckedNotice(string message)
        {
            if(!closetChecking)return;
            closetChecking=false;
            NoticeKit(message);
        }
        static bool Has(IEnumerable<CustomizationSuite> list,MongoID id)
            =>list!=null && list.Any(s=>s!=null && s.Id.Equals(id));
        static CustomizationSuite FindSuit(CustomizationSolver solver,int i)
        {
            MongoID id=Kit.Id(80+i),part=Kit.Id(82+i);
            var suit=solver.GetSuite(id);
            if(suit==null || !suit.Id.Equals(id) || !suit.MainBodyPartItem.Equals(part))return null;
            var item=solver.GetItem(part);
            var expected=i==0?EBodyModelPart.Body:EBodyModelPart.Feet;
            return item!=null && item.Id.Equals(part) && item.BodyPart==expected &&
                suit.MainBodyPart==expected ? suit:null;
        }
        // Some screens obtain the available suits before building the dropdown.
        // Add only server-confirmed entries for this PMC and the current solver.
        static void AvailableSuits(CustomizationSolver __instance,EPlayerSide __0,ref IEnumerable<CustomizationSuite> __result)
        {
            if(app==null || app.closetBlocked || !Pmc(__0) || app.closetSide!=__0 ||
               app.closetMask==0 || !ReferenceEquals(app.closetSolver,__instance))return;
            try{
                var result=__result?.ToList()??new List<CustomizationSuite>();
                for(int i=0;i<2;i++){
                    MongoID id=Kit.Id(80+i);
                    if((app.closetMask&(1<<i))==0 || Has(result,id) || !__instance.IsCustomizationAvailable(id))continue;
                    var suit=FindSuit(__instance,i);
                    if(suit!=null)result.Add(suit);
                }
                __result=result;
            }catch(Exception e){app.Logger.LogWarning("NOCTURNE / wardrobe list "+e.Message);}
        }
        static void OpeningClothes(InventoryClothingSelectionPanel __instance,
            ref List<CustomizationSuite> __0,CustomizationSuite __1,
            ref List<CustomizationSuite> __2,CustomizationSuite __3,bool __4,Action<CustomizationSuite> __5)
        {
            if(app==null || __4 || app.closetBlocked || __0==null || __2==null)return;
            try{
                var solver=Singleton<CustomizationSolver>.Instance;
                if(solver==null)return;
                __0=new List<CustomizationSuite>(__0);
                __2=new List<CustomizationSuite>(__2);
                var view=new WardrobeView{Panel=__instance,Upper=__0,Lower=__2,Top=__1,Pants=__3,Select=__5};
                app.closetView=view;
                app.MergeClothes(solver,view);
            }catch(Exception e){app.Logger.LogWarning("NOCTURNE / wardrobe panel "+e.Message);}
        }
        bool MergeClothes(CustomizationSolver solver,WardrobeView view)
        {
            bool changed=false;
            if(!ReferenceEquals(closetSolver,solver))return false;
            for(int i=0;i<2;i++){
                if((closetMask&(1<<i))==0)continue;
                MongoID id=Kit.Id(80+i);
                try{
                    var suite=FindSuit(solver,i);
                    if(suite==null){Logger.LogInfo("NOCTURNE / invalid clothing template "+id);continue;}
                    if(!solver.IsCustomizationAvailable(id))solver.SetAvailableCustomizations(new[]{
                        new AvailableCustomization(id,ECustomizationType.Suite,ECustomizationSource.UnlockedInGame)},false);
                    if(!solver.IsCustomizationAvailable(id) || view==null)continue;
                    var list=i==0?view.Upper:view.Lower;
                    if(Has(list,id))continue;
                    list.Add(suite);
                    changed=true;
                }catch(Exception e){Logger.LogWarning("NOCTURNE / wardrobe part "+id+" "+e.Message);}
            }
            return changed;
        }
        int ClientMask(CustomizationSolver solver)
        {
            if(!closetSide.HasValue || !Pmc(closetSide.Value))return -1;
            var options=solver.GetAvailableSuites(closetSide.Value)?.ToList();
            int mask=0;
            for(int i=0;i<2;i++){
                MongoID id=Kit.Id(80+i);
                if((closetMask&(1<<i))==0 || !solver.IsCustomizationAvailable(id) || !Has(options,id))continue;
                if(closetView!=null && !Has(i==0?closetView.Upper:closetView.Lower,id))continue;
                try{if(FindSuit(solver,i)!=null)mask|=1<<i;}
                catch(Exception e){Logger.LogWarning("NOCTURNE / clothing lookup "+e.Message);}
            }
            return mask;
        }
        static int ReadDigit(string reply,string key){
            int n=reply.IndexOf(key,StringComparison.Ordinal);
            if(n<0 || (n+=key.Length)>=reply.Length)return -1;
            int value=reply[n]-'0';
            return value>=0 && value<=3?value:-1;
        }
        bool AcceptClothes(string reply,CustomizationSolver solver)
        {
            const string owner="\"pmc\":\"";
            int start=reply.IndexOf(owner,StringComparison.Ordinal);
            int granted=ReadDigit(reply,"noc-outfit-");
            if(start<0||reply.Length<start+owner.Length+24||granted<0)return false;
            string id=reply.Substring(start+owner.Length,24);
            if(!Rack.Key(id) || (closetOwner!=null && closetOwner!=id))return false;
            int disk=ReadDigit(reply,"\"disk\":");
            int repaired=ReadDigit(reply,"\"repaired\":");
            closetOwner=id;closetMask=granted;
            if(reply.Contains("\"side\":\"bear\""))closetSide=EPlayerSide.Bear;
            if(reply.Contains("\"side\":\"usec\""))closetSide=EPlayerSide.Usec;
            var view=closetView;
            if(view!=null && (!view.Panel || !view.Panel.gameObject.activeInHierarchy || closetBlocked))
                view=closetView=null;
            if(MergeClothes(solver,view) && view!=null){
                var tops=new List<CustomizationSuite>(view.Upper);
                var pants=new List<CustomizationSuite>(view.Lower);
                view.Panel.Close();
                view.Panel.Show(tops,view.Top,pants,view.Pants,false,view.Select);
            }
            closetAvailable=ClientMask(solver);
            Logger.LogInfo("NOCTURNE / wardrobe confirmed "+granted+" / disk "+disk+" / selectable "+closetAvailable+" / repaired "+repaired);
            if(closetChecking)CheckedNotice(
                disk<0 || disk!=granted?"Сохранение формы на диске не подтверждено. Проверь журнал SPT.|Uniform save unconfirmed. Check SPT logs.":
                closetAvailable<0?"Открой Персонаж → Общее и повтори проверку.|Open Character → Overall and check again.":
                closetAvailable!=granted?"Профиль и гардероб расходятся. Открой «Общее» и проверь журнал BepInEx.|Wardrobe mismatch. Reopen Overall and check BepInEx.":
                closetAvailable==3?(repaired>0?"Форма восстановлена. Куртка и брюки доступны.|Uniform restored. Both pieces available.":
                    "Куртка и брюки сохранены и доступны в гардеробе.|Jacket and trousers saved and available."):
                closetAvailable==1?"Доступна только куртка. Брюки не выданы.|Only the jacket is available. Trousers not granted.":
                closetAvailable==2?"Доступны только брюки. Куртка не выдана.|Only the trousers are available. Jacket not granted.":
                "В профиле нет формы и подтверждения выдачи.|No uniform or grant receipt for this character.");
            return true;
        }
        void SyncClothes(){
            if(Active)return;
            var now=Time.unscaledTime;
            if(closetChecking && now>=checkUntil){
                if(closetRead!=null){_=ObserveLateKit(closetRead);closetRead=null;}
                CheckedNotice("Проверка формы не завершена. Повтори в главном меню.|Uniform check timed out. Retry in the main menu.");
                closetDirty=true;nextCloset=now+3;return;
            }
            if(closetRead==null && now<nextCloset)return;
            try{
                var solver=Singleton<CustomizationSolver>.Instance;
                if(solver==null){nextCloset=now+2;return;}
                if(!ReferenceEquals(closetSolver,solver)){
                    closetSolver=solver;closetMask=0;closetAvailable=-1;closetDirty=true;
                }
                if(closetRead!=null || closetDirty){
                    var current=PanelProfile();
                    if(current!=null && Pmc(current.Side)){
                        ChangeClosetOwner(current.Id);closetSide=current.Side;
                    }
                }
                if(closetRead!=null){
                    if(!closetRead.IsCompleted){
                        if(now<closetTimeout)return;
                        _=ObserveLateKit(closetRead);closetRead=null;closetDirty=true;nextCloset=now+5;
                        CheckedNotice("Сервер не ответил. Проверь серверный мод.|No reply. Check the server plugin.");return;
                    }
                    var task=closetRead;closetRead=null;
                    if(!AcceptClothes(task.GetAwaiter().GetResult()??"",solver)){
                        nextCloset=now+3;closetDirty=true;
                        CheckedNotice("Нет подтверждения для текущего ЧВК. Повтори проверку.|No confirmation for this PMC. Try again.");return;
                    }
                }
                nextCloset=now+2;
                if(!closetDirty)return;
                if(closetOwner==null){
                    var game=Singleton<TarkovApplication>.Instance;
                    if(!game || game.GetClientBackEndSession()==null)return;
                }
                closetDirty=false;
                closetTimeout=now+15;
                closetRead=closetChecking?PostNocturne("/nocturne/wardrobe/verify","{\"click\":\"verify\"}"):
                    PostNocturne("/nocturne/wardrobe","{}");
            }catch(Exception e){
                nextCloset=now+10;closetDirty=true;
                CheckedNotice("Ошибка проверки формы. Смотри журнал BepInEx.|Uniform check failed. See BepInEx log.");
                Logger.LogWarning("NOCTURNE / wardrobe refresh "+e.Message);
            }
        }
    }
}
