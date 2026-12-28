using System.Text;
using System.Text.Json;
using EFT.InventoryLogic;
using EFT.UI;
using UnityEngine;
namespace EFT.UI{public class ItemUiContext{public static ItemUiContext Instance=new();}}
namespace Nocturne
{
    internal class ModelPanel(EditBuildScreen edit,bool ru,Action<string> callback,string current)
    {
        public void Status(string text,bool busy){_=edit;_=ru;_=callback;_=current;}
        public void Dispose(){}
    }
    public partial class Plugin
    {
        Weapon buildBody;
        const string ModelId="6e6f6331aaaabbbbccccdddd";
        const string Donor="333333333333333333333333";
        string submitted,lastName;
        TaskCompletionSource<string> awaiting;
        string LiveReply(){
            string tree=Convert.ToBase64String(Encoding.UTF8.GetBytes("111111111111111111111111|222222222222222222222222|-1|mod_stock\n555555555555555555555555|777777777777777777777777|0|mod_stock"));
            return JsonSerializer.Serialize(new{result="model-live",id=ModelId,source=Donor,preset="888888888888888888888888",root="aaaaaaaaaaaaaaaaaaaaaaaa",tree});
        }
        bool ApplyLiveModel(Weapon target,ModelReceipt receipt,string name){
            Check(receipt.Source==Donor && receipt.Parts[0].parent==receipt.Root && receipt.Parts[1].parent==receipt.Parts[0].key,"receipt hierarchy");
            lastName=name;
            target.StringTemplateId=receipt.Id;
            return true;
        }
        bool Own(object ctx, Weapon w)=>ReferenceEquals(w,buildBody);
        Task<string> PostNocturne(string path,string body){
            Check(path=="/nocturne/model","model route");
            submitted=body;
            return awaiting?.Task??Task.FromResult(LiveReply());
        }
        void CheckNames(){
            Active=false;Ready=true;
            File.Delete(Path.Combine(Folder,"Twisted","alignment.tsv"));
            InitFit();
            var gun=new Model(ID,"CQR");gun.w.StringTemplateId=Donor;Show(gun);FitOwner(gun.w);buildBody=gun.w;
            TickModels();SubmitModel("<size>");Check(submitted==null,"name validation");
            Select(gun,gun.stock);Nudge(1);PanelActionFit(3);Nudge(4);PanelActionFit(6);
            Select(gun,gun.mag);Nudge(2);Nudge(1);PanelActionFit(6);
            var modified=new Model("preview","AXMC");
            editor._weaponPreview._currentItem=modified.w;
            SubmitModel("Rook 2");Check(submitted==null,"must assemble first");
            editor._weaponPreview._currentItem=gun.w;SubmitModel("Гром-50");TickModels();
            var data=JsonDocument.Parse(submitted).RootElement;
            string Read(string k)=>Encoding.UTF8.GetString(Convert.FromBase64String(data.GetProperty(k).GetString()));
            Check(Read("name")=="Гром-50"&&Read("layout")=="mod_magazine:STANAG\nmod_stock:Carbine\nmod_stock:Carbine/mod_stock:CQR","UTF-8 and portable layout");
            Check(data.GetProperty("gun").GetString()==ID,"register actual root");
            Check(gun.w.StringTemplateId==ModelId && lastName=="Гром-50" && modelNotice.Contains(lastName),"apply on ack");
            FitOwner(gun.w);
            awaiting=new TaskCompletionSource<string>();SubmitModel("Rook 2");TickModels();
            Check(lastName=="Гром-50","pending does not rename");
            var other=new Model("different","CQR");buildBody=other.w;
            awaiting.SetResult(LiveReply());TickModels();
            Check(lastName=="Rook 2" && other.w.StringTemplateId=="M4","late reply after switching editor");
            bool bad=false;
            try{new ModelReceipt(LiveReply(),"123412341234123412341234");}catch(FormatException){bad=true;}
            Check(bad,"mismatched model");
            CloseModelPanel();ShutdownFit();
            // The original weapon has been lost, with no owner offsets or local ID left to consult.
            File.Delete(Path.Combine(Folder,"Twisted","alignment.tsv"));
            nativeIds.Clear();InitFit();
            var second=new Model("abababababababababababab","CQR");second.w.StringTemplateId=ModelId;
            var w=second.w;
            second.mag.ContainedItem.StringTemplateId="Compatible50";
            string spareKey=FitRig.Key(second.mag,second.mag.ContainedItem,out _);
            Near(fits.Get(FitData.For(w.Id,spareKey)).Y,.5f,"new magazine inherits registered socket");
            Near(fits.Get(FitData.For(w.Id,spareKey.Replace("mod_magazine","mod_magazine_001"))).Y,0,"different numbered socket ignored");
            Near(fits.Get(FitData.For(w.Id,spareKey.Replace("mod_magazine","mod_stock:box/mod_magazine"))).Y,0,"other receiver ignored");
            Near(fits.Get(FitData.For(w.Id,spareKey.Replace(ModelId,Donor))).Y,0,"donor ignored");
            var key=FitRig.Key(second.stock,second.stock.ContainedItem,out _);
            Near(fits.Get(FitData.For(w.Id,key)).X,-.5f,"new model inherits stock");
            var pool=new Model("clone","CQR");pool.w.StringTemplateId=ModelId;
            pool.mag.ContainedItem.StringTemplateId="Compatible50";
            var view=new EFT.UI.WeaponModding.WeaponPreview();
            OpenFitInspection(view,second.go,w);
            view.WeaponPreviewCamera.Begin();
            Near(second.map.ContainerBones[second.mag].ItemView.localPosition.y,.0005f,"spare inspection");
            Near(second.root.localPosition.y,.0005f,"grip shift follows new model");
            Near(second.target.localPosition.x,-.0005f,"inspection follows new model");
            view.WeaponPreviewCamera.End();
            IconCreatorBase<Item,ItemIcon>.SpriteFactory render=(model,pivot)=>{
                Near(pool.map.ContainerBones[pool.mag].ItemView.localPosition.x,.0005f,"spare icon");
                Near(pool.target.localPosition.x,-.0005f,"named model icon has adjustment");
                return Task.FromResult(new Sprite());};
            WrapFitIcon(w,ref render);render(pool.go,null).GetAwaiter().GetResult();
            Check(!nativeIds.Contains(w.Id)&&FittedWeapon(w),"newly purchased ID uses model-level alignment");
            var bought=new Model("121212121212121212121212","CQR");
            bought.w.StringTemplateId=ModelId;
            bought.mag.ContainedItem.StringTemplateId="Compatible50";
            Active=true;local=new EFT.Player();
            local.HandsController=new EFT.Player.FirearmController{CCV=bought.map,Weapon=bought.w,WeaponRoot=bought.root};
            var camera=new Camera();Time.unscaledTime+=1;TickFit();camera.Begin();
            Near(bought.root.localPosition.y,.0005f,"flea copy gun offset");
            Near(bought.target.localPosition.x,-.0005f,"flea copy CQR offset");
            var mag=bought.map.ContainerBones[bought.mag].ItemView;
            Near(mag.localPosition.x,.0005f,"flea copy magazine x");
            Near(mag.localPosition.y,.0005f,"flea copy magazine y");
            Near(local.PlayerBones.LeftPalm.localPosition.sqrMagnitude+local.PlayerBones.RightPalm.localPosition.sqrMagnitude,0,"flea copy palms");
            camera.End();
            var magView=bought.map.ContainerBones[bought.mag];
            bought.mag.ContainedItem=null;magView.Item=null;magView.ItemView=null;
            TickFit();camera.Begin();Near(mag.localPosition.x,0,"ejected mesh released");camera.End();
            var fresh=new Mod{StringTemplateId="BrandNew50",CurrentAddress=new Address{Container=bought.mag}};
            bought.mag.ContainedItem=fresh;TickFit();
            magView.Item=fresh;magView.ItemView=new GameObject(magView.Bone).transform;
            TickFit();camera.Begin();
            Near(magView.ItemView.localPosition.x,.0005f,"reload picks up spare mesh before rescan timer");
            Near(magView.ItemView.localPosition.y,.0005f,"vertical fit on fresh mesh");
            camera.End();Active=false;local=null;
            Show(second);FitOwner(w);Select(second,second.stock);PanelActionFit(3);PanelActionFit(5);PanelActionFit(6);
            ShutdownFit();InitFit();
            Near(fits.Get(FitData.For(w.Id,key)).X,0,"per-copy override persists");
            string localKey=FitData.For(w.Id,spareKey);
            fits.Commit(new Dictionary<string,FitOffset>{{localKey,new FitOffset(2,3,4)}});
            ShutdownFit();InitFit();
            Near(fits.Get(localKey).Y,3,"tuned spare overrides inherited y after restart");
            Near(fits.Get(localKey.Replace("Compatible50","Another50")).Y,.5f,"another mag keeps primary value");
            fits.Commit(new Dictionary<string,FitOffset>{{localKey,default}});
            ShutdownFit();InitFit();
            Near(fits.Get(localKey).X,0,"explicit zero override remains after restart");
            var snapshot=IconOffsets.Read(fits,w.Id,ModelId);
            var pass=new FitPass();
            snapshot.Place(pool.go,w,pass);
            Near(pool.map.ContainerBones[pool.mag].ItemView.localPosition.x,0,"icon respects explicit zero");
            Near(fits.Get(FitData.For("cccccccccccccccccccccccc",key)).X,-.5f,"other copies retain model fit");
            ShutdownFit();
        }
    }
}
