using EFT;
using EFT.InventoryLogic;
using UnityEngine;
using System;
using System.Collections.Generic;
namespace Nocturne
{
    public partial class Plugin
    {
        static void Refit(PlayerBody __instance)
        {
            if (!app || !__instance || !Gallery.Get("jacket"))
                return;
            try
            {
                if (__instance.TryGetComponent<Tailor>(out var old))
                    old.Invalidate();
                else if (Tailor.Selection(__instance) != 0 || Tailor.First(__instance))
                    __instance.gameObject.AddComponent<Tailor>().Bind(__instance);
            }
            catch (Exception e) { app.Logger.LogWarning("NOC clothing: " + e.Message); }
        }
        static void Undress(PlayerBody __instance)
        {
            if (__instance && __instance.TryGetComponent<Tailor>(out var tailor))
                tailor.ResetOutfit();
        }
    }

    // Match each cuff to the animated limb collider rather than projecting the rest pose onto the skeleton.
    internal static class Fit
    {
        internal static bool Frame(PlayerBody body, out Vector3 center, out Quaternion facing)
        {
            var bones = body.PlayerBones;
            center = Vector3.zero;
            facing = Quaternion.identity;
            if (bones?.Ribcage == null || bones.Pelvis == null || bones.Spine3 == null || bones.LeftShoulder == null || bones.RightShoulder == null || !bones.Pelvis.Original || !bones.Spine3.Original)
                return false;
            var up = (bones.Ribcage.position - bones.Pelvis.position).normalized;
            var across = bones.RightShoulder.position - bones.LeftShoulder.position;
            var front = Vector3.Cross(across.normalized, up).normalized;
            if (front.sqrMagnitude < .9f || across.sqrMagnitude < .002f)
                return false;
            center = (bones.RightShoulder.position + bones.LeftShoulder.position) * .5f - up * .148f;
            facing = Quaternion.LookRotation(front, up);
            return true;
        }
        internal static int Limb(string key)
        {
            switch (key)
            {
                case "LeftUpperArm":
                    return 5;
                case "RightUpperArm":
                    return 6;
                case "LeftForearm":
                    return 8;
                case "RightForearm":
                    return 9;
                case "LeftThigh":
                    return 10;
                case "RightThigh":
                    return 11;
                case "LeftCalf":
                    return 12;
                case "RightCalf":
                    return 13;
                default:
                    return -1;
            }
        }
        // A bent elbow can put the hand closer to the torso than the elbow.
        // Resolve proximal end from the adjoining capsule when possible.
        internal static Vector3 Proximal(PlayerBody body, int zone, CapsuleCollider current, Vector3 fallback)
        {
            if (zone < 8 || zone == 10 || zone == 11) return fallback;
            int parent = zone < 10 ? zone - 3 : zone - 2;
            foreach (var b in body.PlayerBones.BodyPartColliders)
            {
                if (!b || !(b.Collider is CapsuleCollider c) || !c || Limb(b.BodyPartColliderType.ToString()) != parent)
                    continue;
                var axis = c.direction == 0 ? Vector3.right : c.direction == 1 ? Vector3.up : Vector3.forward;
                var centre = c.transform.TransformPoint(c.center);
                var extent = c.transform.TransformVector(axis * Mathf.Max(0, c.height * .5f - c.radius));
                var toChild = current.transform.TransformPoint(current.center) - centre;
                return Vector3.Dot(toChild, extent) > 0 ? centre + extent : centre - extent;
            }
            return fallback;
        }
        internal static GameObject Wrap(int zone, CapsuleCollider c, Vector3 proximal, Quaternion pose, bool guard, int layer)
        {
            if (!c || !(c.radius > .008f && c.radius < .25f && c.height > .045f && c.height < 1f))
                return null;
            var t = c.transform;
            var axis = c.direction == 0 ? Vector3.right : c.direction == 1 ? Vector3.up : Vector3.forward;
            if (Vector3.Dot(axis, t.InverseTransformPoint(proximal) - c.center) < 0)
                axis = -axis;
            bool left = zone == 5 || zone == 8 || zone == 10 || zone == 12;
            // Match the four neutral axes used for the studio fitting. Preserve axial roll as the joint bends.
            float degrees = guard ? (zone < 8 ? 76 : zone < 10 ? 47 : zone < 12 ? 34 : 14) : 17;
            float turn = degrees * Mathf.Deg2Rad * (left ? -1 : 1);
            var front = t.InverseTransformDirection(pose * new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn)));
            var face = Vector3.ProjectOnPlane(front, axis);
            if (face.sqrMagnitude < .0001f)
                face = Vector3.ProjectOnPlane(t.InverseTransformDirection(pose * Vector3.up), axis);
            var rot = face.sqrMagnitude > .0001f ? Quaternion.LookRotation(face, axis) : Quaternion.FromToRotation(Vector3.up, axis);
            string label = guard
                ? (zone < 8 ? (left ? "plaincap" : "pauldron") : zone < 10 ? "brace" : zone < 12 ? "tasset" : "greave")
                : (zone < 8 ? "sleeve" : zone < 10 ? "cuff" : zone < 12 ? "thigh" : "shin");
            // Mesh coordinates are in metres, centred on the respective collider.
            float nominalHeight = zone < 8 ? .32f : zone < 10 ? .29f : zone < 12 ? .44f : .41f;
            float nominalRadius = zone < 8 ? .066f : zone < 10 ? .053f : zone < 12 ? .089f : .063f;
            float width = Mathf.Clamp(c.radius / nominalRadius, .89f, 1.13f);
            float length = Mathf.Clamp(c.height / nominalHeight, .86f, 1.15f);
            return Gallery.Add(label, t, c.center, rot, new Vector3(left ? -width : width, length, width), layer);
        }
    }
    [DefaultExecutionOrder(18000)]
    public sealed partial class Tailor : MonoBehaviour
    {
        static readonly string top = Kit.Id(82), lower = Kit.Id(83);
        readonly List<GameObject> pieces = new List<GameObject>();
        PlayerBody body;
        int selection = -1;
        float next;
        bool shown, view, stale, incomplete;
        int failures;
        Renderer nativeHands;
        Transform originalWrist;
        UnityEngine.Object torsoSource, feetSource, boneSource;
        UnityEngine.Object Skin(EBodyModelPart part)
            => body.BodySkins != null && body.BodySkins.TryGetValue(part,out var skin) ? skin : null;
        internal static bool First(PlayerBody b) => b && b.PointOfView != null && b.PointOfView.Value == EPointOfView.FirstPerson;
        static readonly string vest = Kit.Id(2);
        internal static int Selection(PlayerBody b)
        {
            var d = b.BodyCustomization;
            bool first = First(b);
            bool plate = first && b.Equipment?.GetSlot(EquipmentSlot.ArmorVest)?.ContainedItem?.StringTemplateId == vest;
            return JointNames.Outfit(first,
                d != null && d.TryGetValue(EBodyModelPart.Body, out var chest) && chest.ToString() == top,
                !first && d != null && d.TryGetValue(EBodyModelPart.Feet, out var legs) && legs.ToString() == lower, plate);
        }
        internal void Bind(PlayerBody b)
        {
            body = b;
            stale = true;
            Invalidate();
        }
        internal void Invalidate()
        {
            if (!body)
                body = GetComponent<PlayerBody>();
            // UpdatePlayerRenders may run repeatedly with identical skins.
            // Recheck identity next frame without reallocating the skinned mesh.
            next = 0;
        }
        void Add(GameObject part)
        {
            if (part)
                pieces.Add(part);
        }
        void Anchor(string name, Transform t, Vector3 center, Quaternion rotation, int layer)
        {
            Add(Gallery.Add(name, t, t.InverseTransformPoint(center), Quaternion.Inverse(t.rotation) * rotation, Vector3.one, layer));
        }
        void Clear()
        {
            foreach (var p in pieces)
            if (p)
            {
                p.SetActive(false);
                Destroy(p);
            }
            pieces.Clear();
            arms.Clear();
            nativeHands = null;
            originalWrist = null;
            torsoSource = feetSource = boneSource = null;
            shown = false;
            selection = -1;
        }
        public void ResetOutfit()
        {
            Clear();
            body = null;
        }
        void OnDestroy() => ResetOutfit();
        void OnDisable() { Visible(false); stale = true; next = 0; }
        void Visible(bool value)
        {
            if (shown == value)
                return;
            foreach (var p in pieces)
            if (p && p.activeSelf != value)
                p.SetActive(value);
            shown = value;
        }
        void LateUpdate()
        {
            if (!body || body.PointOfView == null || !Gallery.Get("glove"))
            {
                Visible(false);
                return;
            }
            bool first = First(body);
            float now = Time.unscaledTime;
            if (view != first) { stale = true; failures = 0; next = 0; }
            try
            {
                if (now >= next)
                {
                    next = now + (first ? .28f : .65f);
                    int worn = Selection(body);
                    var topSkin = worn == 0 ? null : Skin(first ? EBodyModelPart.Hands : EBodyModelPart.Body);
                    var legSkin = (worn & 2) != 0 ? Skin(EBodyModelPart.Feet) : null;
                    var bones = worn == 0 ? null : (first ? body.SkeletonHands : body.SkeletonRootJoint);
                    if (worn != selection || torsoSource != topSkin || feetSource != legSkin || boneSource != bones)
                    { stale = true; failures = 0; }
                    if (first) for (int a=0;a<arms.Count;a++) if (!arms[a].IsValid) stale=true;
                    if (originalWrist is not null && !originalWrist) stale = true;
                    if (nativeHands is not null && !nativeHands) stale = true;
                    for (int j=0;j<pieces.Count;j++) if (!pieces[j]) { stale=true; break; }
                    if (stale || incomplete && failures < 3)
                    {
                        Clear();
                        stale = false;
                        incomplete = false;
                        torsoSource = topSkin;
                        feetSource = legSkin;
                        boneSource = bones;
                        selection = worn;
                        view = first;
                        if (worn != 0) Build(worn,first);
                        shown = true;
                        if (incomplete)
                        {
                            failures++;
                            next = now + (failures == 1 ? .45f : 1.5f);
                            if (failures == 3)
                                Debug.LogWarning("NOC / incomplete skeleton. Keeping native parts for missing joints. First person = " + first);
                        }
                    }
                }
                if (selection <= 0) return;
                // Hidden native hands (for example during camera swaps) must not leave floating gloves.
                if (first && nativeHands && (!nativeHands.gameObject.activeInHierarchy || !nativeHands.enabled || nativeHands.forceRenderingOff))
                {
                    Visible(false);
                    return;
                }
                Visible(true);
                if (first)
                    for (int j=0; j<arms.Count; ++j) arms[j].Place();
            }
            catch (Exception e)
            {
                Clear();
                view=first;
                stale=true;
                next=now+5;
                Debug.LogWarning("NOC outfit " + e.Message);
            }
        }
        void Build(int worn,bool first)
        {
            if ((worn & 1)!=0 || first)
            {
                var skeleton=new JointMap(body, first ? EBodyModelPart.Hands : EBodyModelPart.Body);
                nativeHands=skeleton.Owner;
                originalWrist=skeleton.Get("lpalm");
                AttachHand(skeleton,true,first,worn);
                AttachHand(skeleton,false,first,worn);
            }
            if (first) return;
            if (!Fit.Frame(body,out var center,out var pose)) { incomplete=true;return; }
            var b=body.PlayerBones;
            int layer=body.MeshTransform ? body.MeshTransform.gameObject.layer : gameObject.layer;
            if ((worn & 1)!=0) Anchor("jacket",b.Spine3.Original,center,pose,layer);
            if ((worn & 2)!=0)
            {
                Anchor("waist",b.Pelvis.Original,center-pose*Vector3.up*.326f,pose,layer);
                var legs=new JointMap(body,EBodyModelPart.Feet);
                Boot(legs,true,pose);
                Boot(legs,false,pose);
            }
            if (b.BodyPartColliders==null) return;
            foreach (var limb in b.BodyPartColliders)
            {
                if (!limb || !(limb.Collider is CapsuleCollider c) || !c) continue;
                int zone=Fit.Limb(limb.BodyPartColliderType.ToString());
                if (zone < 0 || (worn & (zone<10 ? 1 : 2)) == 0) continue;
                Add(Fit.Wrap(zone,c,Fit.Proximal(body,zone,c,center),pose,false,layer));
            }
        }
    }
}
