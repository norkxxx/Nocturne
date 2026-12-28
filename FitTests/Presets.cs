using Comfort.Common;
using EFT;
using EFT.UI.Builds;
using UnityEngine;

namespace Nocturne
{
    public partial class Plugin
    {
        partial void SaveShopFit(ref Action resume);
        record Receipt(bool Succeed):IResult;
        static Task<IResult> Done(bool ok)=>Task.FromResult<IResult>(new Receipt(ok));

        void CheckPresets()
        {
            Active=false;
            InitFit();
            const string second="aaaaaaaa0000000000000001",third="bbbbbbbb0000000000000002";
            var a=new Model("preview");
            Show(a);Select(a,a.stock);Nudge(1);Nudge(2);PanelActionFit(4);Nudge(3);PanelActionFit(6);
            Select(a,a.mag);Nudge(1);PanelActionFit(6);
            var build=new WeaponBuild{Id=new MongoID("000000000000000000000123"),Item=new Model("logical").w};
            SavingFit(build,Done(false));Check(presets.Count==0,"server rejected");
            var pending=new TaskCompletionSource<IResult>();
            SavingFit(build,pending.Task);EndFitting();Check(presets.Count==0,"no speculative write");
            pending.SetResult(new Receipt(true));TickFit();
            Check(presets.Count==4,"keys at save time");
            ShutdownFit();
            InitFit();
            var b=new Model(second);
            Show(b);FitOwner(b.w);editor._itemBody=b.w;
            var key=FitRig.Key(b.stock,b.stock.ContainedItem,out _);
            OpeningFit(editor,build);TickFit();
            var c=editor._weaponPreview.WeaponPreviewCamera;
            c.Begin();Near(b.target.localPosition.y,.0005f,"restored nested part on new gun");
            Near(b.root.localPosition.y,-.0005f,"restored whole pose");c.End();
            Near(fits.Get(FitData.For(second,key)).Y,0,"preview does not change owner");
            var testSpare=new Model("spare-preview");
            testSpare.mag.ContainedItem.StringTemplateId="Compatible50";
            var spareKey=FitRig.Key(testSpare.mag,testSpare.mag.ContainedItem,out _);
            Near(PreviewValue(spareKey).Y,.5f,"active preset inherits magazine correction");
            Action back=null;SaveShopFit(ref back);EndFitting();
            Show(b);FitOwner(b.w);editor._itemBody=b.w;back();TickFit();
            Near(PreviewValue(key).Y,.5f,"restore from shopping");
            AssemblingFit(editor,out var apply);
            AssembledFit(Task.FromCanceled(new CancellationToken(true)),apply);
            Near(fits.Get(FitData.For(second,key)).Y,0,"cancelled assembly");
            var deferred=new TaskCompletionSource();
            AssembledFit(deferred.Task,apply);EndFitting();deferred.SetResult();TickFit();
            Near(fits.Get(FitData.For(second,key)).Y,.5f,"persist after screen close");
            var fresh=new Model("eeeeeeeeeeeeeeeeeeeeeeee");
            fresh.mag.ContainedItem.StringTemplateId="Compatible50";
            Show(fresh);FitOwner(fresh.w);editor._itemBody=fresh.w;OpeningFit(editor,build);TickFit();
            AssemblingFit(editor,out var spareApply);AssembledFit(Task.CompletedTask,spareApply);
            Near(fits.Get(FitData.For(fresh.w.Id,spareKey)).Y,.5f,"assembly transfers saved mag to a different mag");
            ShutdownFit();InitFit();Show(b);FitOwner(b.w);TickFit();
            Select(b,b.stock);Near(partDraft.X,.5f,"new gun persisted");
            Near(wholeDraft.Y,-.5f,"whole persisted");PanelActionFit(2);
            var other=new Model(third,"CQR");Show(other);FitOwner(other.w);editor._itemBody=other.w;
            OpeningFit(editor,build);AssemblingFit(editor,out apply);AssembledFit(Task.CompletedTask,apply);
            Near(fits.Get(FitData.For(third,key)).Y,0,"different stock cannot steal fit");
            Show(b);FitOwner(b.w);editor._itemBody=b.w;editor._selectedBuild=build;OpeningFit(editor,build);
            Select(b,b.stock);PanelActionFit(5);PanelActionFit(4);PanelActionFit(5);PanelActionFit(6);
            Near(presets.ReadPreset(build.Id.ToString())[key].Y,0,"explicit zero in existing build");
            var fork=new WeaponBuild{Id=new MongoID("000000000000000000000124"),Item=b.w};
            editor._selectedBuild=null;
            Select(b,b.stock);Nudge(1);PanelActionFit(6);SavingFit(fork,Done(true));
            Near(presets.ReadPreset(build.Id.ToString())[key].Y,0,"two identical lists, separate ids");
            Near(presets.ReadPreset(fork.Id.ToString())[key].Y,.5f,"save as");
            OpeningFit(editor,build);AssemblingFit(editor,out apply);AssembledFit(Task.CompletedTask,apply);
            Near(fits.Get(FitData.For(second,key)).Y,0,"zero preset clears previous adjustment");
            OpeningFit(editor,fork);DeletingFit(fork.Id,Done(false));Check(activeFit!=null,"failed delete");
            DeletingFit(fork.Id,Done(true));Check(activeFit==null&&presets.Count==4,"remove exact preset");
            Near(fits.Get(FitData.For(ID,key)).Y,.5f,"original gun unchanged");
            build.FromPreset=true;OpeningFit(editor,build);Check(activeFit==null,"skip stock presets");
            ShutdownFit();
        }
    }
}
