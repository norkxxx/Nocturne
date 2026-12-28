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
            if (!first && (!Get("pelvis") || !Get("spine3") || !Get("larm") || !Get("rarm") ||
                !Get("lthigh") || !Get("rthigh") || !Get("lfoot") || !Get("rfoot")))
                IndexChildren(sk ? sk.transform : body.transform);
            if (Owner) Layer = Owner.gameObject.layer;
            else if (sk) Layer = sk.gameObject.layer;
        }
        public void IndexChildren(Transform root)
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

}
