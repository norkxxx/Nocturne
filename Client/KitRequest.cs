using System;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

namespace Nocturne
{
    public partial class Plugin
    {
        partial void WardrobeChanged();
        partial void VerifyClothes();
        int closetAvailable=-1;
        bool closetChecking=false;
        Task<string> kitRequest;
        float kitNext,kitDeadline;
        string kitClick,kitNotice;
        // The server identifies the character from the SPT session. The menu may
        // have no local IProfileSession yet, including during a hideout transition.
        void KitStatus(Desk d)
        {
            d.KitPending=kitRequest!=null;
            d.Raid=Active;
            d.Verifying=closetChecking;
            d.KitAvailable=!d.Raid && !d.KitPending && !d.Verifying && Time.unscaledTime>=kitNext;
            string Mark(int flag)=>closetAvailable<0?"?":(closetAvailable&flag)!=0?"+":"–";
            d.Uniform=d.L("Куртка  |Jacket  ")+Mark(1)+"     "+d.L("Брюки  |Trousers  ")+Mark(2);
            if(kitNotice!=null){d.Feedback=d.L(kitNotice);kitNotice=null;}
        }
        // Use SPT's authenticated session. The payload cannot choose a profile or supply item IDs.
        static Task<string> PostKit(bool ru,string click)
        {
            var body="{\"click\":\""+click+"\",\"ru\":"+(ru?"true":"false")+"}";
            return PostNocturne("/nocturne/kit",body);
        }
        static Task<string> PostNocturne(string url,string body)
        {
            foreach(var assembly in AppDomain.CurrentDomain.GetAssemblies()){
                var handler=assembly.GetType("SPT.Common.Http.RequestHandler",false);
                if(handler==null)continue;
                var method=handler.GetMethod("PostJsonAsync",BindingFlags.Static|BindingFlags.Public,
                    null,new[]{typeof(string),typeof(string)},null);
                if(method==null || method.ReturnType!=typeof(Task<string>))continue;
                return (Task<string>)method.Invoke(null,new object[]{url,body});
            }
            throw new MissingMethodException("SPT.Common.Http.RequestHandler.PostJsonAsync");
        }
        void GiveKit()
        {
            if(desk==null)return;
            KitStatus(desk);
            if(!desk.KitAvailable)return;
            try {
                if(kitClick==null)kitClick=Guid.NewGuid().ToString("N");
                kitDeadline=Time.unscaledTime+20f;
                kitRequest=PostKit(desk.Ru,kitClick)??throw new InvalidOperationException("No kit request task");
                desk.Feedback=desk.L("Отправляем комплект на игровую почту…|Sending your kit to Messages…");
                KitStatus(desk);
            } catch(Exception e){KitError(e);}
            InvalidatePanel();
        }
        void KitError(Exception e)
        {
            Logger.LogWarning("NOCTURNE / kit "+e.GetBaseException().Message);
            NoticeKit("Нет подтверждения. Проверь почту и серверную часть NOCTURNE.|No confirmation. Check Messages and the NOCTURNE server plugin.");
        }
        void NoticeKit(string message)
        {
            if(desk!=null){desk.Feedback=desk.L(message);InvalidatePanel();}
            else kitNotice=message;
        }
        static async Task ObserveLateKit(Task<string> request)
        {
            try{await request;}catch(Exception){/* The next click reuses this receipt. */}
        }
        void TickKit()
        {
            if(kitRequest==null)return;
            if(!kitRequest.IsCompleted){
                if(Time.unscaledTime<kitDeadline)return;
                // Do not automatically resend a delivery. A manual retry with the
                // same click ID lets the server return its previous receipt.
                _=ObserveLateKit(kitRequest);
                kitRequest=null;
                NoticeKit("Сервер не ответил за 20 с. Проверь почту или повтори запрос.|No reply in 20 s. Check Messages or retry.");
                if(desk!=null)KitStatus(desk);
                return;
            }
            var done=kitRequest;kitRequest=null;
            kitNext=Time.unscaledTime+2;
            try {
                string response=done.GetAwaiter().GetResult()??"";
                string msg=response.Contains("noc-ok-")?"Комплект на почте. Проверяю форму…|Check Messages. Verifying your uniform…":
                    response.Contains("noc-no-profile")?"Профиль ещё не загружен. Повтори в главном меню.|Profile not ready. Retry in the main menu.":
                    response.Contains("noc-failed")?"Выдача не удалась. Проверь журнал сервера SPT.|Delivery failed. Check the SPT server log.":
                    response.Contains("noc-busy")?"Выдача уже запрошена. Проверь почту.|Kit already requested. Check Messages.":
                    response.Contains("noc-check-mail")?"Проверь почту. Сервер не подтвердил сохранение.|Check Messages. Profile save unconfirmed.":
                    throw new InvalidOperationException("Unexpected delivery response");
                if(!response.Contains("noc-busy"))kitClick=null;
                if(response.Contains("noc-ok-"))VerifyClothes();
                else if(response.Contains("noc-check-mail"))WardrobeChanged();
                NoticeKit(msg);
            }catch(Exception e){KitError(e);}
            if(desk!=null){KitStatus(desk);InvalidatePanel();}
        }
    }
}
