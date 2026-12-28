using EFT.InventoryLogic;
using UnityEngine;
using Capture = IconCreatorBase<EFT.InventoryLogic.Item,ItemIcon>.SpriteFactory;

namespace Nocturne
{
    public partial class Plugin
    {
        async Task CheckInventory()
        {
            Active=false;Ready=true;
            var folder=Path.Combine(Folder,"Twisted");
            File.Delete(Path.Combine(folder,"alignment.tsv"));
            InitFit();
            var gun=new Model(ID,"CQR");
            var clone=new Model("different-render-id","CQR");
            var other=new Model("111111111111111111111111","CQR");
            var wrong=new Model("wrong-stock","AXMC");
            int normal=13579;
            Show(gun);FitOwner(gun.w);nativeIds.Add(other.w.Id);
            Check(FitIconKey(normal,gun.w)==normal,"unchanged icon without fit");
            Select(gun,gun.stock);PanelActionFit(3);Nudge(4);Nudge(1);PanelActionFit(4);Nudge(1);
            Check(FitIconKey(normal,gun.w)==normal,"draft never cached");
            PanelActionFit(6);TickFit();
            int first=FitIconKey(normal,gun.w);
            Check(first!=normal && FitIconKey(normal,other.w)==normal,"separate key per gun");
            Check(gun.w.RefreshCount==1,"native icon invalidation");
            Ready=false;Check(FitIconKey(normal,gun.w)==normal,"disabled");Ready=true;
            Capture untouched=(model,pivot)=>Task.FromResult(new Sprite());
            var cb=untouched;WrapFitIcon(other.w,ref cb);Check(ReferenceEquals(cb,untouched),"unrelated callback");
            var finish=new TaskCompletionSource<Sprite>();var request=new Sprite();
            Capture render=(model,pivot)=>finish.Task;
            WrapFitIcon(gun.w,ref render);
            var shot=render(clone.go,null);
            Near(clone.target.localPosition.x,-.0005f,"CQR x while drawing");
            Near(clone.target.localPosition.y,.0005f,"CQR y while drawing");
            Near(clone.root.localPosition.sqrMagnitude,0,"inventory silhouette remains centered");
            Near(gun.target.localPosition.sqrMagnitude,0,"real gun untouched");
            Select(gun,gun.stock);PanelActionFit(3);Nudge(1);PanelActionFit(6);TickFit();
            int next=FitIconKey(normal,gun.w);Check(first!=next&&next!=normal,"changed offsets invalidate cached icon");
            Near(clone.target.localPosition.y,.0005f,"old render snapshot");
            finish.SetResult(request);
            Check(ReferenceEquals(await shot,request),"native sprite");
            Near(clone.target.localPosition.sqrMagnitude,0,"asynchronous restore");
            Capture fail=(model,pivot)=>throw new IOException("test");
            WrapFitIcon(gun.w,ref fail);
            try{await fail(clone.go,null);Check(false,"capture exception lost");}catch(IOException){}
            Near(clone.target.localPosition.sqrMagnitude,0,"restore failed render");
            Capture cancel=(model,pivot)=>Task.FromCanceled<Sprite>(new CancellationToken(true));
            WrapFitIcon(gun.w,ref cancel);
            try{await cancel(clone.go,null);Check(false,"lost cancel");}catch(OperationCanceledException){}
            Near(clone.target.localPosition.sqrMagnitude,0,"restore cancelled render");
            Capture reject=(model,pivot)=>{Near(wrong.target.localPosition.sqrMagnitude,0,"wrong stock not moved");return Task.FromResult(request);};
            WrapFitIcon(gun.w,ref reject);await reject(wrong.go,null);
            var disk=IconOffsets.Read(new FitData(Path.Combine(folder,"alignment.tsv")),ID);
            Check(disk.CacheKey(normal)==next,"stable after restart");
            Select(gun,gun.mag);Nudge(3);PanelActionFit(6);TickFit();
            Capture both=(model,pivot)=>{
                Near(clone.target.localPosition.y,.001f,"same nested CQR as inspection");
                Near(clone.map.ContainerBones[clone.mag].ItemView.localPosition.y,-.0005f,"magazine adjusted");
                return Task.FromResult(request);
            };
            WrapFitIcon(gun.w,ref both);await both(clone.go,null);
            Near(clone.map.ContainerBones[clone.mag].ItemView.localPosition.y,0,"mag restored");
            Select(gun,gun.mag);PanelActionFit(5);PanelActionFit(6);
            Select(gun,gun.stock);PanelActionFit(3);PanelActionFit(5);PanelActionFit(6);TickFit();
            Check(FitIconKey(normal,gun.w)==normal,"reset last part uses original cache key");
            ShutdownFit();
        }
    }
}
