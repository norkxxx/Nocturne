using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using EFT;
using EFT.Ballistics;
using EFT.HealthSystem;
using EFT.InventoryLogic;
using UnityEngine;

namespace Nocturne
{
    public partial class Plugin
    {
        ConfigEntry<bool> squadGuard, armorLog;
        sealed partial class Deployment
        {
            public readonly HitRecord[] protection = new HitRecord[4];
            public int guarded;
        }
        // Per spawned profile, per health pool. The fixed interval never slides with incoming fire.
        sealed class HitRecord
        {
            public readonly float[] until = new float[7], spent = new float[7];
            public float projectileUntil = -1;
            public int lines;
            public float Limit(int pool,float hp,float damage,int points,float now)
            {
                if (now >= until[pool])
                {
                    until[pool] = now + .35f;
                    spent[pool] = 0;
                }
                float cap = Math.Min(.15f * hp, Math.Max(0, .45f * hp - spent[pool]));
                float intact = Math.Min(1, points / (.8f * Kit.Strength));
                float amount = Math.Min(damage,cap);
                float result = amount + (damage-amount)*(1-intact);
                spent[pool] += result;
                return result;
            }
        }
        static class Coverage
        {
            // Derive the mapping from exactly the same masks used to construct the items.
            static readonly Dictionary<EBodyPartColliderType,int> map = Build();
            static Dictionary<EBodyPartColliderType,int> Build()
            {
                var zones = new Dictionary<EBodyPartColliderType,int>();
                void Add(string[] keys, int start)
                {
                    for(int i=0;i<keys.Length;i++)
                        foreach(var name in keys[i].Split(' '))
                            if (Enum.TryParse(name,out EBodyPartColliderType key)) zones.Add(key,start+i);
                }
                Add(Protection.BodyHits,0);
                Add(Protection.HeadHits,15);
                return zones;
            }
            // No collider supplied by the game. Require every section covering that health pool.
            static readonly int[][] regions = {
                new[]{15,16,17,18,19},new[]{0,1,2,3,4},new[]{0,1,2,3,7,14},
                new[]{5,8},new[]{6,9},new[]{10,12},new[]{11,13}
            };
            public static int Layer(Item carrier,int zone,bool soft)
            {
                bool head=zone>=15;
                int index=head?zone-15:zone;
                var item=Condition.Zone(carrier,index,soft)?.ContainedItem;
                if(item==null || item.StringTemplateId!=ids[zone+(soft?20:0)] || item.Components==null) return 0;
                foreach(var c in item.Components)
                    if(c is ArmorComponent armor && armor.Repairable!=null)
                        return Math.Max(0,Protection.Points(armor.Repairable.Durability));
                return 0;
            }
            static readonly string[] ids = Ids();
            static string[] Ids()
            {
                var all=new string[35];
                for(int i=0;i<15;i++)
                {
                    all[i]=Kit.Id(Protection.Number(false,i,false));
                    all[i+20]=Kit.Id(Protection.Number(false,i,true));
                }
                for(int i=0;i<5;i++) all[15+i]=Kit.Id(Protection.Number(true,i,false));
                return all;
            }
            public static Item Carrier(Player p,bool head)
            {
                Item c=p.Equipment?.GetSlot(head?EquipmentSlot.Headwear:EquipmentSlot.ArmorVest)?.ContainedItem;
                return c?.StringTemplateId==(head?Condition.Helmet:Condition.Chest)?c:null;
            }
            static int Zone(Player player,int zone)
            {
                var item=Carrier(player,zone>=15);
                if(item==null) return 0;
                int plate=Layer(item,zone,false);
                return zone>=15 || plate<=0 ? plate : Math.Min(plate,Layer(item,zone,true));
            }
            public static int Points(Player player,EBodyPart part,EBodyPartColliderType collider)
            {
                if((uint)part>=regions.Length) return 0;
                // Zero-initialized DamageInfo has HeadCommon even for generic body damage.
                if(collider!=EBodyPartColliderType.None && (collider!=EBodyPartColliderType.HeadCommon || part==EBodyPart.Head))
                {
                    if(!map.TryGetValue(collider,out int zone)) return 0;
                    if (zone==4 && part==EBodyPart.Head) return Zone(player,zone);
                    if (Array.IndexOf(regions[(int)part],zone)<0) return 0;
                    return Zone(player,zone);
                }
                int weakest=Kit.Strength;
                foreach(var section in regions[(int)part]) weakest=Math.Min(weakest,Zone(player,section));
                return weakest;
            }
        }
        void ReportKit(Deployment d, Player p)
        {
            int helmet=0,plate=0,liner=0;
            var h=Coverage.Carrier(p,true);
            var b=Coverage.Carrier(p,false);
            if(h!=null)for(int i=15;i<20;i++) if(Coverage.Layer(h,i,false)>0)helmet++;
            if(b!=null)for(int i=0;i<15;i++)
            {
                if(Coverage.Layer(b,i,false)>0)plate++;
                if(Coverage.Layer(b,i,true)>0)liner++;
            }
            var msg=$"NOC ARMOR / #{d.wave} {p.Profile.Nickname} / N-01 {helmet}/5 / N-02 {plate}/15 + {liner}/15 / guard={squadGuard.Value}";
            if(helmet==5 && plate==15 && liner==15)Logger.LogInfo(msg);
            else Logger.LogWarning(msg);
            Trace(d,msg);
        }
        static bool Member(Deployment d,Player p,out int role)
        {
            role=-1;
            return d!=null && d.spawned && !d.ended && p && !ReferenceEquals(p,local) &&
                p.ProfileId!=null && d.registered.Contains(p.ProfileId) &&
                d.roles.TryGetValue(p.ProfileId,out role) && (uint)role<4;
        }
        // Leave the native penetration and durability computation intact. Report its result separately.
        static void NativeHit(Player __instance,ref DamageInfo __0,EBodyPartColliderType __1,EArmorPlateCollider __2,List<ArmorComponent> __result)
        {
            try
            {
                var d=app?.mission;
                if(!Active || !app.armorLog.Value || !Member(d,__instance,out int role))return;
                var rec=d.protection[role]??(d.protection[role]=new HitRecord());
                if (rec.lines++>=80)return;
                app.Logger.LogInfo($"NOC ARMOR / #{d.wave} NOC-0{role+1} / t={Time.time-d.start:F3} / {__1} plate={__2} / returned={__result?.Count??0} / blocked={__0.BlockedBy.HasValue} deflected={__0.DeflectedBy.HasValue} / damage={__0.Damage:F2} pen={__0.PenetrationPower:F2} / ammo={__0.SourceId}");
            }
            catch(Exception e){app?.Logger.LogWarning("NOC armor trace / "+e.Message);}
        }
        // Health entry after native armor. No writes to templates, rounds, HP or gear durability.
        static void GuardHit(ActiveHealthController __instance,EBodyPart __0,ref float __1,ref DamageInfo __2)
        {
            try
            {
                var d=app?.mission;
                if(!Active || d==null || !d.spawned || d.ended || (uint)__0>=7 || !(__1>0) ||
                    float.IsInfinity(__1) || __2.OverDamageFrom.HasValue || OurHealth(__instance)) return;
                var type=__2.DamageType;
                bool direct=type==EDamageType.Bullet || type==EDamageType.Blunt;
                if(!direct && type!=EDamageType.Explosion && type!=EDamageType.GrenadeFragment && type!=EDamageType.Flame)return;
                foreach(var bot in d.team)
                {
                    Player p=bot ? bot.GetPlayer : null;
                    if(!p || !ReferenceEquals(p.ActiveHealthController,__instance) || !Member(d,p,out int role))continue;
                    var record=d.protection[role]??(d.protection[role]=new HitRecord());
                    float now=Time.time;
                    if(direct) record.projectileUntil=now+.35f;
                    int points=Coverage.Points(p,__0,__2.BodyPartColliderType);
                    float input=__1;
                    if(app.squadGuard.Value && points>0 && (direct || now<record.projectileUntil))
                    {
                        float max=__instance.GetBodyPartHealth(__0,false).Maximum;
                        if(max>0 && !float.IsInfinity(max))
                        {
                            float amount=record.Limit((int)__0,max,input,points,now);
                            if(amount<input)
                            {
                                __1=amount;
                                if(__2.Damage>amount)__2.Damage=amount;
                                if(points>=.8f*Kit.Strength)
                                {
                                    __2.BleedBlock=true;
                                    __2.HeavyBleedingDelta=__2.LightBleedingDelta=-1;
                                }
                                d.guarded++;
                            }
                        }
                    }
                    if(app.armorLog.Value && record.lines++<80)
                    {
                        var text=$"NOC GUARD / #{d.wave} NOC-0{role+1} / {type} {__0} {__2.BodyPartColliderType} / section={points} / {input:F2} -> {__1:F2}";
                        app.Trace(d,text);
                        app.Logger.LogInfo(text+$" / t={now-d.start:F3} / ammo={__2.SourceId}");
                    }
                    break;
                }
            }
            catch(Exception e){app?.Logger.LogWarning("NOC guard / "+e.Message);}
        }
    }
}
