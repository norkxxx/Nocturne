using System;
using System.Collections.Generic;
using EFT;
using UnityEngine;
namespace Nocturne
{
    // Prefer the actual skin bones of the correct point of view. Names are indexed once per rebind.
    internal sealed class JointMap
    {
        readonly Dictionary<string, Transform> map = new Dictionary<string, Transform>();
        public int Layer { get; private set; }
        public Renderer Owner { get; private set; }
        public Transform Get(string key) => map.TryGetValue(key, out var t) && t ? t : null;
        void Record(string name, Transform bone)
        {
            if (!bone) return;
            var id = JointNames.Key(name);
            if (id.Length > 0 && !map.ContainsKey(id)) map.Add(id, bone);
        }
        public JointMap(PlayerBody body, EBodyModelPart part)
        {
            bool first = part == EBodyModelPart.Hands;
            var sk = first ? body.SkeletonHands : body.SkeletonRootJoint;
            Layer = body.MeshTransform ? body.MeshTransform.gameObject.layer : body.gameObject.layer;
            if (body.BodySkins != null && body.BodySkins.TryGetValue(part, out var skin) && skin)
            {
                foreach (var r in skin.GetRenderers())
                {
                    if (!r || r.name.StartsWith("NOC / ", StringComparison.Ordinal)) continue;
                    if (!Owner || !Owner.enabled && r.enabled) Owner = r;
                    if (r is SkinnedMeshRenderer sr)
                        foreach (var t in sr.bones) if (t) Record(t.name,t);
                }
            }
            if (sk && sk.Bones != null)
                foreach (var kv in sk.Bones)
                    if (kv.Value)
                    {
                        Record(kv.Key, kv.Value);
                        Record(kv.Value.name, kv.Value);
                    }
            if (Owner) Layer = Owner.gameObject.layer;
            else if (sk) Layer = sk.gameObject.layer;
        }
        public void AddFingers(Transform root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t && !t.name.StartsWith("NOC / ", StringComparison.Ordinal)) Record(t.name,t);
        }
        public Transform[] Chain(string id)
        {
            int offset = JointNames.FirstJoint(Get(id+"0"),Get(id+"3"));
            return new[] { Get(id+offset),Get(id+(offset+1)),Get(id+(offset+2)),Get(id+(offset+3)) };
        }
    }

    internal sealed class ArmMount
    {
        internal Transform wrist, elbow, index, little;
        internal Transform sleeve, shell;
        internal int sign;
        internal Quaternion relative;
        internal bool IsValid => wrist && elbow;
        internal static Vector3 Dorsal(Transform wrist, Transform i, Transform p, int sign)
        {
            if (!i || !p) return Vector3.zero;
            Vector3 outward = (p.position - i.position) * sign;
            Vector3 proximal = wrist.position - (i.position + p.position) * .5f;
            return Vector3.Cross(outward, proximal).normalized;
        }
        internal void Place()
        {
            if (!IsValid) return;
            Vector3 axis = elbow.position - wrist.position;
            if (axis.sqrMagnitude < .004f) return;
            var up = axis.normalized;
            Vector3 front = Dorsal(wrist,index,little,sign);
            front = Vector3.ProjectOnPlane(front,up);
            Quaternion rot = front.sqrMagnitude > .025f
                ? Quaternion.LookRotation(front,up)
                : elbow.rotation * relative;
            var pos = wrist.position + axis * .497f;
            if (shell) shell.SetPositionAndRotation(pos,rot);
            if (sleeve) sleeve.SetPositionAndRotation(pos,rot);
        }
    }

    public sealed partial class Tailor
    {
        readonly List<ArmMount> arms = new List<ArmMount>(2);
        static readonly float[] lengths = { .036f,.031f,.028f,.039f,.025f,.023f };
        static readonly float[] sizes = { 1,1,1,.97f,.88f };
        static bool ValidTip(Transform from, Transform to)
        {
            if (!from || !to) return false;
            float m = (from.position - to.position).sqrMagnitude;
            return m > .000030f && m < .0064f;
        }
        // Joint-local matrices keep the fingers in the game animation, even if bound while gripping a gun.
        static Matrix4x4 Joint(Transform pivot, Quaternion q, Vector3 scale)
            => Matrix4x4.TRS(Vector3.zero, Quaternion.Inverse(pivot.rotation) * q, scale);
        bool Glove(JointMap map, string key, Transform palm, int sign, bool first)
        {
            var fingers = new Transform[5][];
            for (int d=0; d<5; d++) fingers[d]=map.Chain(key+JointNames.Fingers[d]);
            var i = fingers[1][0]; var p = fingers[4][0];
            if (!i || !p) return false;
            Vector3 lateral = (p.position-i.position)*sign;
            Vector3 proximal = palm.position - (i.position+p.position)*.5f;
            var dorsal = Vector3.Cross(lateral,proximal).normalized;
            if (dorsal.sqrMagnitude < .9f || proximal.magnitude < .023f || proximal.magnitude > .18f) return false;
            var rot = Quaternion.LookRotation(dorsal,proximal);
            float width=Mathf.Clamp(lateral.magnitude/.068f,.89f,1.22f);
            float size=Mathf.Clamp(proximal.magnitude/.087f,.78f,1.24f);
            Vector3 scale=new Vector3(width,size,Mathf.Clamp(width,.98f,1.15f));
            var bones=new Transform[16];
            var bind=new Matrix4x4[16];
            bones[0]=palm; bind[0]=Joint(palm,rot,scale);
            int missing = 0;
            for (int digit=0;digit<5;digit++)
            {
                var chain=fingers[digit];
                if (!ValidTip(chain[0],chain[1]) || !ValidTip(chain[1],chain[2]))
                {
                    // Leave just this digit to the native skin on a partial skeleton.
                    missing |= 1 << digit;
                    for (int k=1+3*digit;k<4+3*digit;k++)
                    {
                        bones[k]=palm;
                        bind[k]=bind[0];
                    }
                    continue;
                }
                for (int part=0;part<3;part++)
                {
                    int j=1+3*digit+part;
                    Transform pivot=chain[part];
                    bones[j]=pivot;
                    float nominal=lengths[(digit==0?0:3)+part];
                    bool known=ValidTip(pivot,chain[part+1]);
                    // Some skins expose no distal endpoint. Continue the previous segment at bind time.
                    Vector3 axis=known?pivot.position-chain[part+1].position:chain[part-1].position-pivot.position;
                    float ratio=known?Mathf.Clamp(axis.magnitude/nominal,.64f,1.45f):sizes[digit]*width;
                    Vector3 face=Vector3.Cross(lateral.normalized,axis.normalized);
                    if (digit==0 || face.sqrMagnitude < .05f)
                        face=Vector3.ProjectOnPlane((digit==0?(rot*Vector3.right)*(-sign):dorsal),axis);
                    if (face.sqrMagnitude < .01f) face=Vector3.ProjectOnPlane(rot*Vector3.up,axis);
                    if (face.sqrMagnitude < .01f) face=Vector3.ProjectOnPlane(rot*Vector3.forward,axis);
                    float radius=width*sizes[digit];
                    bind[j]=Joint(pivot,Quaternion.LookRotation(face,axis),new Vector3(radius,ratio,radius));
                }
            }
            Add(Gallery.Hand(palm,bones,bind,map.Layer,first,missing));
            return missing == 0;
        }
        Transform Elbow(JointMap map,string key,Transform wrist)
        {
            var found=map.Get(key+"elbow");
            if (found && (found.position-wrist.position).sqrMagnitude>.018f && (found.position-wrist.position).sqrMagnitude<.21f) return found;
            // Palm helpers and twist bones may sit between wrist and forearm.
            Transform best=null;
            float gap=.115f;
            var t=wrist.parent;
            for (int depth=0;depth<6 && t;depth++,t=t.parent)
            {
                float err=Mathf.Abs((t.position-wrist.position).magnitude-.28f);
                if (err<gap) { gap=err;best=t; }
            }
            if (!best && body.PlayerBones && body.PlayerBones.Forearms != null)
                foreach (var arm in body.PlayerBones.Forearms)
                {
                    if (!arm) continue;
                    float err = Mathf.Abs((arm.position-wrist.position).magnitude-.28f);
                    if (err<gap && arm.name.IndexOf(key+"forearm",StringComparison.OrdinalIgnoreCase)>=0)
                    { gap=err;best=arm; }
                }
            return best;
        }
        void AttachHand(JointMap map,bool left,bool first,int worn)
        {
            string key=left?"l":"r";
            int sign=left?-1:1;
            var bones=body.PlayerBones;
            Transform palm=map.Get(key+"palm");
            if (!palm && bones) palm=left?bones.LeftPalm:bones.RightPalm;
            if (!palm) { incomplete=true; return; }
            map.AddFingers(palm);
            if ((worn&1)!=0 && !Glove(map,key,palm,sign,first)) incomplete=true;
            if (!first) return;
            var elbow=Elbow(map,key,palm);
            if (!elbow) { incomplete=true;return; }
            var arm=new ArmMount{wrist=palm,elbow=elbow,index=map.Chain(key+"index")[0],
                little=map.Chain(key+"little")[0],sign=sign};
            var dir=elbow.position-palm.position;
            float length=dir.magnitude;
            if (length<.125f || length>.46f) { incomplete=true;return; }
            var refDir=Vector3.ProjectOnPlane(palm.up,dir);
            if (refDir.sqrMagnitude<.01f) refDir=Vector3.ProjectOnPlane(palm.forward,dir);
            arm.relative=Quaternion.Inverse(elbow.rotation)*Quaternion.LookRotation(refDir,dir);
            Transform Layer(string id,float width)
            {
                var go=Gallery.Add(id,elbow,Vector3.zero,Quaternion.identity,
                    new Vector3(sign*width,Mathf.Clamp(length/.29f,.72f,1.18f),width),map.Layer);
                if (!go) return null;
                Add(go);
                go.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                return go.transform;
            }
            if ((worn&1)!=0) arm.sleeve=Layer("cuff",.91f);
            if ((worn&4)!=0) arm.shell=Layer("brace",.94f);
            arm.Place();
            arms.Add(arm);
        }
        void Boot(JointMap map,bool left,Quaternion pose)
        {
            var side=left?"l":"r";
            var ankle=map.Get(side+"foot");
            var toe=map.Get(side+"toe");
            var shin=map.Get(side+"calf");
            if (!ankle) { incomplete=true; return; }
            Vector3 up=shin?(shin.position-ankle.position).normalized:pose*Vector3.up;
            Quaternion frame=pose;
            float size=1;
            if (toe)
            {
                var span=toe.position-ankle.position;
                var right=Vector3.Cross(up,span).normalized;
                if (right.sqrMagnitude>.8f && span.magnitude>.04f)
                {
                    Vector3 forward=Quaternion.AngleAxis(-18,right)*span.normalized;
                    frame=Quaternion.LookRotation(forward,Vector3.Cross(forward,right));
                    size=Mathf.Clamp(span.magnitude/.155f,.9f,1.12f);
                }
            }
            var pos=ankle.position+frame*Vector3.up*(.045f*size);
            Add(Gallery.Add("boot",ankle,ankle.InverseTransformPoint(pos),Quaternion.Inverse(ankle.rotation)*frame,
                new Vector3(left?-size:size,size*.89f,size),map.Layer));
        }
    }
}
