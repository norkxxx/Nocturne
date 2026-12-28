using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Comfort.Common;
using EFT;
using EFT.UI;
using EFT.Customization;
namespace UnityEngine{static class Time{public static float unscaledTime=1f;}}
namespace EFT.Customization{public record CustomizationClothing(MongoID Id,EBodyModelPart BodyPart);
    public record CustomizationSuite(MongoID Id,MongoID MainBodyPartItem){
        public EBodyModelPart MainBodyPart=>Id.Id==Nocturne.Kit.Id(80)?EBodyModelPart.Body:EBodyModelPart.Feet;
    }}
namespace EFT{
    public enum EBodyModelPart{Body,Feet}
    public enum EPlayerSide{Bear,Usec,Savage}
    public enum ECustomizationType{Suite}
    public enum ECustomizationSource{UnlockedInGame}
    public record AvailableCustomization(MongoID Id,ECustomizationType Type,ECustomizationSource Source);
    public class Profile{public string Id;public EPlayerSide Side;}
    public class TarkovApplication{
        public static bool operator !(TarkovApplication game)=>game==null;
        public object GetClientBackEndSession()=>this;
    }
    public class CustomizationSolver{
        public readonly HashSet<MongoID> Available=new();
        public string missing;
        public bool ignoreGrant;
        public CustomizationClothing GetItem(MongoID id)=>id.Id==missing?null:new(id,id.Id==Nocturne.Kit.Id(82)?EBodyModelPart.Body:EBodyModelPart.Feet);
        [MethodImpl(MethodImplOptions.NoInlining)]
        public IEnumerable<CustomizationSuite> GetAvailableSuites(EPlayerSide side)=>Array.Empty<CustomizationSuite>();
        public bool IsCustomizationAvailable(MongoID id)=>Available.Contains(id);
        public CustomizationSuite GetSuite(MongoID id){
            for(int i=0;i<2;i++)if(id.Id==Nocturne.Kit.Id(80+i))return new(id,Nocturne.Kit.Id(82+i));
            return null;
        }
        public void SetAvailableCustomizations(IEnumerable<AvailableCustomization> add,bool replace){
            if(ignoreGrant)return;
            if(replace)throw new Exception("do not replace base unlocks");
            foreach(var x in add)if(!Available.Add(x.Id))throw new Exception("duplicate grant");
        }
    }
}
namespace EFT.UI{
    public class OverallScreen{
        [MethodImpl(MethodImplOptions.NoInlining)]public void Show(Profile profile){}
    }
    public class InventoryClothingSelectionPanel{
        public static bool operator !(InventoryClothingSelectionPanel panel)=>panel==null;
        public InventoryClothingSelectionPanel gameObject=>this;
        public bool activeInHierarchy;
        public List<CustomizationSuite> Upper,Lower;
        public void Close(){activeInHierarchy=false;}
        [MethodImpl(MethodImplOptions.NoInlining)]public void Show(List<CustomizationSuite> upper,CustomizationSuite top,
            List<CustomizationSuite> lower,CustomizationSuite pants,bool matching,Action<CustomizationSuite> select){
            activeInHierarchy=true;Upper=upper;Lower=lower;
        }
    }
}
namespace Nocturne{
    public partial class Plugin{
        static Plugin app;
        bool Active=>false;
        internal class Desk{
            public string Feedback="",Uniform="";
            public bool KitAvailable,Verifying,KitPending,Raid;
            public bool Ru=>false;
            public string L(string message)=>message.Split('|').Last();
        }
        readonly Desk desk=new();
        void InvalidatePanel(){}
        string notice=>desk.Feedback;
        Profile profile;
        Profile PanelProfile()=>profile;
        static string reply{set=>SPT.Common.Http.RequestHandler.Outfit=value;}
        void CheckCloset(){
            app=this;InitWardrobe();
            var overall=new OverallScreen();var panel=new InventoryClothingSelectionPanel();
            var basic=new CustomizationSuite("basic","item");
            var list=new List<CustomizationSuite>{basic};
            void Open(bool matching=false)=>panel.Show(list,basic,list,basic,matching,null);
            void Receive(int mask,string id){
                reply="{\"result\":\"noc-outfit-"+mask+"\",\"pmc\":\""+id+"\"}";
                WardrobeChanged();SyncClothes();SyncClothes();
            }
            foreach(var side in new[]{EPlayerSide.Bear,EPlayerSide.Usec}){
                profile=new Profile{Id=new string(side==EPlayerSide.Bear?'b':'c',24),Side=side};
                var solver=Singleton<CustomizationSolver>.Instance=new();
                solver.Available.Add("basic");
                overall.Show(profile);Open();
                Receive(3,new string('d',24));
                Check(solver.Available.Count==1,"wrong profile ignored");
                Receive(0,profile.Id);
                Check(panel.Upper.Count==1&&panel.Lower.Count==1,"no free outfit");
                int first=side==EPlayerSide.Bear?1:2;
                Receive(first,profile.Id);
                Check(panel.Upper.Count==1+(first&1)&&panel.Lower.Count==1+(first>>1),"single voucher");
                Receive(3,profile.Id);
                Open();Open();
                Check(panel.Upper.Count==2&&panel.Lower.Count==2&&list.Count==1&&solver.Available.Count==3,"full kit, no duplicate");
                Open(true);Check(panel.Upper.Count==1&&panel.Lower.Count==1,"matching UI unchanged");
                Singleton<CustomizationSolver>.Instance=new();
                overall.Show(profile);Open();Receive(3,profile.Id);
                Check(panel.Upper.Count==2&&panel.Lower.Count==2,"returning player unlocks");
                void Verify(int mask,int disk,int repaired=0){
                    reply="{\"result\":\"noc-outfit-"+mask+"\",\"pmc\":\""+profile.Id+"\",\"disk\":"+disk+",\"repaired\":"+repaired+"}";
                    VerifyClothes();VerifyClothes();SyncClothes();SyncClothes();
                    Check(!closetChecking,"verification completed");
                }
                solver=Singleton<CustomizationSolver>.Instance;
                Verify(3,3,2);
                Check(closetAvailable==3 && notice.Contains("restored") && solver.GetAvailableSuites(side).Count()==2,"typed templates, merged solver and restored status");
                Check(!solver.GetAvailableSuites(EPlayerSide.Savage).Any(),"no scav slots");
                solver.missing=Kit.Id(82);Verify(3,3);
                Check(closetAvailable==2 && notice.Contains("mismatch"),"missing jacket template cannot confirm both");
                solver.missing=null;Verify(3,1);
                Check(notice.Contains("unconfirmed"),"stale disk copy");
                solver.Available.Remove(Kit.Id(81));solver.ignoreGrant=true;
                Verify(3,3);Check(closetAvailable==1&&notice.Contains("mismatch"),"solver ignored grant");
                solver.ignoreGrant=false;Verify(3,3);
                Check(closetAvailable==3 && notice.Contains("saved and available"),"confirmed only after readback and native selection");
                UnityEngine.Time.unscaledTime+=3;
                GiveKit();TickKit();
                Check(closetChecking && notice.Contains("Verifying") && !notice.Contains("available"),"no false confirmation on mail response");
                SyncClothes();SyncClothes();KitStatus(desk);
                Check(!desk.Verifying && notice.Contains("saved and available") && desk.Uniform.Count(x=>x=='+')==2,"post-kit auto check and menu status");
                Verify(1,1);Check(closetAvailable==1&&notice.Contains("Only the jacket"),"per-piece report");
                overall.Show(new Profile{Side=EPlayerSide.Savage});Open();
                Check(panel.Upper.Count==1&&panel.Lower.Count==1,"scav skipped");
            }
            Console.WriteLine("Wardrobe Harmony checks passed on simulated BEAR and USEC, separate unlocks, duplicate kit, delayed profile, new session, Scav, missing templates, ignored grants and explicit readback.");
        }
    }
}

namespace SPT.Common.Http{
    public static class RequestHandler{
        public static string Outfit;
        public static Task<string> PostJsonAsync(string path,string body){
            if(path=="/nocturne/kit" && body.Contains("\"click\":"))return Task.FromResult("{\"result\":\"noc-ok-2\"}");
            if(path=="/nocturne/wardrobe" && body=="{}" ||
               path=="/nocturne/wardrobe/verify" && body=="{\"click\":\"verify\"}")return Task.FromResult(Outfit);
            throw new Exception("unrecognized route");
        }
    }
}
