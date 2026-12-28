using EFT;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using EFT.InventoryLogic;
using EFT.UI;

namespace Nocturne
{
    public partial class Plugin
    {
        Task<string> modelCall;
        PresetFit registering;
        Weapon pendingWeapon;
        string pendingName;
        string modelNotice;
        EditBuildScreen modelOwner;
        Weapon namingWeapon;
        ModelPanel modelPanel;
        static string EncodeModel(string s)=>Convert.ToBase64String(Encoding.UTF8.GetBytes(s));
        static string ModelPayload(Weapon w,string label,IEnumerable<string> paths)
        {
            string start="P/"+w.StringTemplateId+"/";
            string layout=string.Join("\n",paths.Where(k=>k.StartsWith(start,StringComparison.Ordinal))
                .Select(k=>k.Substring(start.Length)).OrderBy(k=>k,StringComparer.Ordinal));
            return "{\"gun\":\""+w.Id+"\",\"name\":\""+EncodeModel(label)+"\",\"layout\":\""+EncodeModel(layout)+"\"}";
        }
        string ML(string ru,string en)=>Russian?ru:en;
        void SubmitModel(string text)
        {
            if(modelCall!=null || !InBuilder || !ReferenceEquals(namingWeapon,buildBody))return;
            try {
                string name=text.Trim();
                if(!name.Any(char.IsLetterOrDigit) || name.Length>36 ||
                    !name.All(c=>char.IsLetterOrDigit(c)||" ._-+/#()[]'".Contains(c))){
                    modelNotice=ML("Проверь имя. До 36 знаков, без тегов.","Check the name. Use up to 36 characters, no tags.");return;
                }
                if(Moving){modelNotice=ML("Сначала сохрани подгонку.","Save your adjustments first.");return;}
                ReadPreview(true);
                if(fits?.Models==null || !Own(ItemUiContext.Instance,buildBody) || shownRig.Weapon==null ||
                    buildBody.Id!=fitOwnerId || !FitKeys(buildBody).SetEquals(FitKeys(shownRig.Weapon))){
                    modelNotice=ML("Сначала собери оружие в схроне.","Assemble the weapon in your stash first.");return;
                }
                registering=Snapshot(buildBody);
                pendingWeapon=buildBody;
                pendingName=name;
                modelCall=PostNocturne("/nocturne/model",ModelPayload(buildBody,name,registering.Rows.Keys));
                modelNotice=ML("Запись в каталог…","Registering…");
            }catch(Exception e){ModelProblem(e);}
        }
        void ModelProblem(Exception e){
            Logger.LogWarning("Twisted / model name "+e.Message);
            modelNotice=ML("Проверь журнал и версию серверного мода.","Check the log and the server mod version.");
        }
        void TickModels()
        {
            if(modelCall!=null && modelCall.IsCompleted){
                var operation=modelCall;modelCall=null;
                try {
                    string response=operation.GetAwaiter().GetResult()??"";
                    if(response.Contains("model-live") || response.Contains("model-deferred") || response.Contains("model-pending")){
                        var receipt=new ModelReceipt(response,registering.Template);
                        bool fitOk=true;
                        try{fits.Models.SaveModel(receipt.Id,registering.Template,registering.Rows);}
                        catch(Exception ex){fitOk=false;Logger.LogWarning("Twisted / model fit "+ex);}
                        fittedIcons.Clear();
                        bool updated=ApplyLiveModel(pendingWeapon,receipt,pendingName);
                        modelNotice=receipt.ProfilePending ? ML("Сбой записи профиля. Повтори сохранение.","Profile write failed. Retry save.")
                            : !updated ? ML("Сервер сохранил. Проверь журнал клиента.","Saved on server. Check the client log.")
                            : !fitOk ? ML("Имя сохранено. Ошибка записи подгонки.","Named. Could not write the fit.")
                            : receipt.Deferred ? ML("Сохранено. Лоты при пополнении рынка.","Saved. Listings pending restock.")
                            : ML("Сохранено — ","Saved — ")+pendingName;
                        Logger.LogInfo("Twisted / live model "+receipt.Id+" / "+pendingName);
                    }else if(response.Contains("model-ok")){
                        modelNotice=ML("Обнови серверную DLL Nocturne.","Update the Nocturne server DLL.");
                    }else if(response.Contains("model-taken"))modelNotice=ML("Имя уже занято другой моделью.","Another model already uses this name.");
                    else if(response.Contains("model-layout"))modelNotice=ML("Состав изменился. Проверь сборку в схроне.","Parts changed. Check the assembled gun in your stash.");
                    else throw new InvalidOperationException("Model registration failed");
                }catch(Exception e){ModelProblem(e);}
                registering=null;pendingWeapon=null;pendingName=null;
            }
            if(!InBuilder || buildBody==null || modelOwner!=editor || !ReferenceEquals(namingWeapon,buildBody)){
                CloseModelPanel();
                if(!InBuilder || buildBody==null)return;
                namingWeapon=buildBody;modelOwner=editor;
                try{
                    string current=FitData.Model(buildBody.StringTemplateId)?buildBody.LocalizedShortName():null;
                    modelPanel=new ModelPanel(editor,Russian,SubmitModel,current);
                }catch(Exception e){ModelProblem(e);}
            }
            if(modelPanel!=null)modelPanel.Status(modelNotice,modelCall!=null);
        }
        void CloseModelPanel(){
            modelPanel?.Dispose();modelPanel=null;modelOwner=null;namingWeapon=null;
            if(modelCall==null)modelNotice=null;
        }
    }
}
