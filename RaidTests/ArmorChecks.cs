using EFT;
using EFT.InventoryLogic;
using EFT.Ballistics;
using UnityEngine;
namespace Nocturne
{
    public partial class Plugin
    {
        static void Dress(Player player)
        {
            foreach(bool head in new[]{true,false})
            {
                var item=new Item{StringTemplateId=head?Condition.Helmet:Condition.Chest};
                player.Equipment.GetSlot(head?EquipmentSlot.Headwear:EquipmentSlot.ArmorVest).ContainedItem=item;
                for(int i=0;i<(head?5:15);i++)
                    for(int j=0;j<(head?1:2);j++)
                    {
                        var section=new Item{StringTemplateId=Kit.Id(Protection.Number(head,i,j>0))};
                        section.Components.Add(new ArmorComponent());
                        item.Slots.Add(Protection.Socket(head,i,j>0),new Slot{ContainedItem=section});
                    }
            }
        }
        static float Hit(Player bot,EBodyPart part,EBodyPartColliderType zone,float damage=195,
            EDamageType type=EDamageType.Bullet,bool spill=false)
        {
            DamageInfo raw=new(){DamageType=type,Damage=damage,PenetrationPower=88,BodyPartColliderType=zone,
                SourceId="test-Mk211",OverDamageFrom=spill?EBodyPart.LeftLeg:null};
            float before=damage;
            GuardHit(bot.ActiveHealthController,part,ref damage,ref raw);
            Check(damage>=0 && damage<=before && raw.Damage==damage,"bounded health damage");
            if(before==damage) Check(!raw.BleedBlock,"untouched hit bleed flags");
            return damage;
        }
        static void ArmorChecks()
        {
            var a=New();a.Announce();a.Launch();
            foreach(var bot in a.team)Dress(bot.GetPlayer);
            a.Join();
            var p=a.team[0].GetPlayer;
            EBodyPart chest=EBodyPart.Chest,head=EBodyPart.Head;
            EBodyPartColliderType front=EBodyPartColliderType.RibcageUp,eyes=EBodyPartColliderType.Eyes;
            int zones=0;
            foreach(var zone in Enum.GetValues<EBodyPartColliderType>())
            {
                if(zone==EBodyPartColliderType.None)continue;
                EBodyPart target=zone switch
                {
                    EBodyPartColliderType.HeadCommon or EBodyPartColliderType.BackHead or EBodyPartColliderType.ParietalHead or
                        EBodyPartColliderType.Jaw or EBodyPartColliderType.Ears or EBodyPartColliderType.Eyes=>head,
                    EBodyPartColliderType.Pelvis or EBodyPartColliderType.PelvisBack=>EBodyPart.Stomach,
                    EBodyPartColliderType.LeftForearm or EBodyPartColliderType.LeftUpperArm=>EBodyPart.LeftArm,
                    EBodyPartColliderType.RightForearm or EBodyPartColliderType.RightUpperArm=>EBodyPart.RightArm,
                    EBodyPartColliderType.LeftThigh or EBodyPartColliderType.LeftCalf=>EBodyPart.LeftLeg,
                    EBodyPartColliderType.RightThigh or EBodyPartColliderType.RightCalf=>EBodyPart.RightLeg,
                    _=>chest
                };
                Time.time+=1;
                float max=p.ActiveHealthController.GetBodyPartHealth(target,false).Maximum;
                float taken=0;
                for(int i=0;i<3;i++){taken+=Hit(p,target,zone);Time.time+=.02f;}
                Check(Math.Abs(taken/max-.45)<.0001,"triple 195/88, zone "+zone);
                foreach(var kind in new[]{EDamageType.Explosion,EDamageType.GrenadeFragment,EDamageType.Flame})
                    taken+=Hit(p,target,zone,72,kind);
                Check(taken<=max*.451f,"cumulative impact and follow-up");
                zones++;
            }
            Check(zones==26,"all colliders");
            Time.time+=1;
            var maxChest=p.ActiveHealthController.GetBodyPartHealth(chest,false).Maximum;
            float body=Hit(p,chest,front)+Hit(p,chest,EBodyPartColliderType.SpineTop)+Hit(p,chest,front);
            Check(Math.Abs(body-maxChest*.45f)<.001f,"same pool combined");
            Check(Hit(p,head,eyes)>0 && Hit(a.team[1].GetPlayer,chest,front)>0,"separate actors and pools");
            Check(Hit(p,chest,front,195,EDamageType.HeavyBleeding)==195 && Hit(p,chest,front,195,EDamageType.Fall)==195,"unrelated damage");
            Check(Hit(p,chest,front,195,spill:true)==195,"no second mitigation on overflow");
            for(int i=0;i<3;i++){Time.time+=.1f;Check(Hit(p,chest,front)<.001f,"fixed time window");}
            Time.time+=.1f;
            Check(Hit(p,chest,front)>0,"continuous fire cannot keep a window open");
            Time.time+=1;
            Check(Hit(p,chest,front,72,EDamageType.Explosion)==72,"standalone explosion");
            Check(Hit(p,chest,front,3)==3,"small residual damage");
            Check(Hit(p,chest,EBodyPartColliderType.None)<195,"whole armor for unspecified area");
            var suit=p.Equipment.GetSlot(EquipmentSlot.ArmorVest).ContainedItem;
            var slot=Condition.Zone(suit,0,false);
            var original=slot.ContainedItem;
            slot.ContainedItem=null;
            Check(Hit(p,chest,front)==195 && Hit(p,chest,EBodyPartColliderType.None)==195,"missing outer plate");
            slot.ContainedItem=new Item{StringTemplateId=original.StringTemplateId};
            Check(Hit(p,chest,front)==195,"missing armor component");
            slot.ContainedItem=original;
            var repair=((ArmorComponent)original.Components[0]).Repairable;
            repair.Durability=0;
            Check(Hit(p,chest,front)==195,"broken plate");
            repair.Durability=1000;Time.time+=1;
            float worn=Hit(p,chest,front);
            Check(worn>50 && worn<195,"partial protection");
            repair.Durability=2500;
            Condition.Zone(suit,0,true).ContainedItem.StringTemplateId=Kit.Id(23);
            Check(Hit(p,chest,front)==195,"wrong liner");
            Condition.Zone(Coverage.Carrier(p,true),2,false).ContainedItem=null;
            Check(Hit(p,head,eyes)==195,"missing visor");
            Dress(p);
            a.squadGuard.Value=false;
            Check(Hit(p,chest,front)==195,"F12 switch disabled");
            a.squadGuard.Value=true;
            var foreign=new Player{IsAI=true,Profile=new(){Id="other"}};Dress(foreign);Dress(local);
            Check(Hit(foreign,chest,front)==195 && Hit(local,chest,front)==195,"no player or scav boost");
            Check(a.DispatchStatus().Contains("защита ") && a.mission.guarded>0,"status");
            for(int i=0;i<4;i++)a.Kill(i,i<3);
            Check(a.mission.state.Remaining==0,"fourth taken by someone else");
            a.DifferentTeam(2);a.RequestDispatch();
            Check(Hit(p,chest,front)==195 && a.mission.guarded==0,"stale team unprotected");
            a=New();a.sp.data.Profiles.Clear();a.RequestDispatch();a.Tick(1);
            for(int i=6;i<=121;i+=5)a.Tick(i);
            Check(a.mission.suspended && a.DispatchStatus().Contains("3/3") && a.mission.tries==3 && a.mission.announced && !a.mission.cordon.Closed,"total budget across repeated errors");
            a.DifferentTeam(1);a.sp._botCreator.index=0;a.RequestDispatch();a.Tick(122);
            Check(a.mission.announced && a.mission.preparingSince==122,"resume starts a fresh budget");
            DisposeWorld(world);
            Console.WriteLine("Guard OK, 26 colliders, simulated 3 x 195/88, blast and fragments, worn and missing pieces, independent squads, bounded preparation retries.");
        }
    }
}
