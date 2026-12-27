using System;
using EFT;
using EFT.InventoryLogic;
using UnityEngine;
namespace Nocturne
{
    public partial class Plugin
    {
        static bool Match(Player.FirearmController fc,IWeapon item)=>!secondary&&Active&&ReferenceEquals(fc,local.HandsController)&&
            ReferenceEquals(item,app.current)&&Mine(fc.Weapon)&&!fc.IsInLauncherMode();
        static void Round(Player.FirearmController __instance,IWeapon __0,ref Ammo __1,out bool __state){
            __state=false;
            try{
                if(!Match(__instance,__0)||__1==null||app.cycle==null)return;
                var w=app.current;var mag=w.GetCurrentMagazine();
                if(!app.cycle.Available(app.equipped,app.Capacity,mag?.Id??w.Id,mag?.Cartridges?.Count??0))return;
                if(!string.IsNullOrEmpty(app.cycle.Main)){
                    if(!(Virtual(app.cycle.Main) is Ammo a))return;
                    __1=a;
                }
                __state=true;
            }catch(Exception e){app?.Logger.LogWarning("Twisted / base "+e.Message);}
        }
        int Capacity(string id)=>catalog[id].capacity;
        static void Salvo(Player.FirearmController __instance,IWeapon __0,Ammo __1,Vector3 __3,bool __state,bool __runOriginal){
            if(!__state||!__runOriginal||secondary||!app||!app.rack||__1==null)return;
            try{
                if(!Match(__instance,__0))return;
                var offset=Quaternion.FromToRotation(app.rack.transform.forward,__3.normalized);
                int n=app.cycle.Plan(app.equipped,app.schedule);
                for(int s=0;s<n;s++){
                    int i=app.schedule[s];var t=app.ports[i];if(t==null||!t.tip)continue;
                    try{
                        string tpl=Cycle.Load(app.equipped.parts[i],__1.StringTemplateId);
                        if(!(Virtual(tpl) is Ammo ammo))continue;
                        var pos=t.tip.position;var dir=(offset*t.tip.forward).normalized;
                        secondary=true;
                        // Use the ordinary game path for hit registration, fragmentation and multi-projectile rounds.
                        // A nested call from our own port must not schedule another salvo.
                        native.Invoke(__instance,new object[]{t.source,ammo,pos,dir,pos,0,0f});
                        if(!t.quiet && app.effects.Value){
                            if(t.pulse==null)t.pulse=app.NewPulse(t.tip,app.equipped.parts[i].kind==7);
                            t.pulse.Fire(n);
                        }
                    }catch(Exception e){if(!app.reportedPort){app.Logger.LogWarning("Twisted / port #"+(i+1)+" "+e.GetBaseException());app.reportedPort=true;}}
                    finally{secondary=false;}
                }
            }catch(Exception e){app?.Logger.LogWarning("Twisted / salvo "+e.GetBaseException());}
        }
    }
}
