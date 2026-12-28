using System;
using System.Collections.Generic;
using EFT;
using UnityEngine;

namespace Nocturne
{
    internal sealed partial class Fusion
    {
        sealed class Stand
        {
            public SkinnedMeshRenderer Skin;
            public Player Owner;
            public PlayerBones Bones;
            public Transform Hip, Chest, Head;
            public readonly List<(Transform a,Transform b,float radius)> Segments=new List<(Transform,Transform,float)>();
            public void Link(Transform a,Transform b,float radius)
            {
                if(a && b) Segments.Add((a,b,radius));
            }
        }
        readonly List<PlayerBones> rangeBodies=new List<PlayerBones>();
        readonly List<Stand> stands=new List<Stand>();
        float nextSurvey;
        GameWorld rangeWorld;
        void ClearRange()
        {
            stands.Clear();
            rangeBodies.Clear();
            rangeWorld=null;
            nextSurvey=0;
        }
        static bool HasShapes(PlayerBones b)
        {
            if(!b || b.BodyPartColliders==null)return false;
            foreach(var part in b.BodyPartColliders)
                if(part && part.Collider && part.Collider.enabled && part.Collider.gameObject.activeInHierarchy)return true;
            return false;
        }
        // Test-range mods may construct PlayerBones without registering an EFT.Player,
        // or use only a skinned character. Never run this scene query in a normal raid.
        void Survey(GameWorld game,Player self)
        {
            if(game==rangeWorld && Time.unscaledTime<nextSurvey)return;
            ClearRange();
            rangeWorld=game;
            nextSurvey=Time.unscaledTime+1.25f;
            foreach(var bones in UnityEngine.Object.FindObjectsByType<PlayerBones>(FindObjectsSortMode.None))
            {
                if(!bones || bones==self.PlayerBones ||
                    bones.BodyPartColliders==null || bones.transform.IsChildOf(((Component)self).transform))continue;
                rangeBodies.Add(bones);
            }
            foreach(var skin in UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))
            {
                if(!skin || !skin.enabled || skin.forceRenderingOff ||
                    !skin.rootBone || skin.transform.IsChildOf(((Component)self).transform) || skin.rootBone.IsChildOf(((Component)self).transform) ||
                    skin.name.StartsWith("NOC / ",StringComparison.Ordinal) ||
                    (camera.cullingMask & (1<<skin.gameObject.layer))==0)continue;
                var owner=skin.GetComponentInParent<Player>();
                var bones=owner?owner.PlayerBones:skin.GetComponentInParent<PlayerBones>();
                if(bones==self.PlayerBones && bones || HasShapes(bones) ||
                   (owner && (owner==self || owner.IsYourPlayer || owner.HealthController?.IsAlive==false)))continue;
                var map=new Dictionary<string,Transform>();
                foreach(var t in skin.bones)
                    if(t){
                        var id=JointNames.Key(t.name);
                        if(id.Length!=0)map[id]=t;
                    }
                Transform Get(string key)=>map.TryGetValue(key,out var t)?t:null;
                var hip=Get("pelvis");
                var chest=Get("spine3")??Get("chest");
                if(!hip || !chest || !Get("larm") || !Get("rarm")) continue;
                bool duplicate=false;
                foreach(var known in stands)if(known.Hip==hip){duplicate=true;break;}
                if(duplicate)continue;
                var stand=new Stand{Skin=skin,Owner=owner,Bones=bones,Hip=hip,Chest=chest,Head=Get("head")};
                stand.Link(hip,chest,.154f);
                stand.Link(chest,stand.Head,.085f);
                stand.Link(stand.Head,stand.Head,.108f);
                foreach(var side in new[]{"l","r"}){
                    stand.Link(Get(side+"arm"),Get(side+"elbow"),.065f);
                    stand.Link(Get(side+"elbow"),Get(side+"palm"),.058f);
                    stand.Link(Get(side+"thigh"),Get(side+"calf"),.088f);
                    stand.Link(Get(side+"calf"),Get(side+"foot"),.061f);
                }
                stands.Add(stand);
            }
        }
        void AddTarget(Candidate candidate,Vector3 aim,float range)
        {
            float d=(aim-start).sqrMagnitude;
            if(!(d>.01f && d<=range*range))return;
            var s=Project(aim);
            float edge=2.15f*focal/Mathf.Max(.12f,s.z-1.6f);
            if(s.z< -1.65f || s.x< -edge || s.y< -edge || s.x>width+edge || s.y>height+edge)return;
            candidate.distance=Mathf.Sqrt(d);
            queue.Add(candidate);
        }
        void RangeCandidates(GameWorld game,Player self,float range)
        {
            Survey(game,self);
            foreach(var b in rangeBodies){
                if(!b || !b.gameObject.activeInHierarchy || b==self.PlayerBones || b.BodyPartColliders==null) continue;
                var owner=b.GetComponentInParent<Player>();
                if(owner && (owner==self || owner.IsYourPlayer || owner.HealthController?.IsAlive==false))continue;
                bool queued=false;
                foreach(var entry in queue)if(entry.bones==b){queued=true;break;}
                if(queued)continue;
                foreach(var part in b.BodyPartColliders){
                    if(!part || !part.Collider || !part.Collider.enabled || !part.Collider.gameObject.activeInHierarchy)continue;
                    float limit=b.gameObject.scene==self.gameObject.scene?range:Mathf.Min(50f,range);
                    AddTarget(new Candidate{target=owner?(Component)owner:b,bones=b,practice=true},part.Collider.bounds.center,limit);
                    break;
                }
            }
            foreach(var d in stands){
                if(!d.Skin || !d.Skin.enabled || d.Skin.forceRenderingOff || !d.Skin.gameObject.activeInHierarchy ||
                   !d.Hip || !d.Chest || (camera.cullingMask & (1<<d.Skin.gameObject.layer))==0)continue;
                if(HasShapes(d.Bones) || (d.Owner && (d.Owner.IsYourPlayer || d.Owner.HealthController?.IsAlive==false)))continue;
                float limit=d.Skin.gameObject.scene==self.gameObject.scene?range:Mathf.Min(50f,range);
                AddTarget(new Candidate{target=d.Owner?(Component)d.Owner:d.Skin,dummy=d,practice=true},d.Chest.position,limit);
            }
        }
    }
}
