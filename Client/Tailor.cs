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
                else if (Tailor.Selection(__instance) != 0 || Tailor.First(__instance) || Shell.HasKit(__instance))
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

    [DefaultExecutionOrder(18000)]
    public sealed partial class Tailor : MonoBehaviour
    {
        static readonly string top = Kit.Id(82), lower = Kit.Id(83);
        readonly GearDetail detail = new GearDetail();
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
            // A pooled raider skin may report its donor customization after spawn.
            // Keep the NOCTURNE top and pants on confirmed third-person squad bodies.
            if (!first && Plugin.SquadBody(b)) return JointNames.Outfit(false, true, true, false);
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
        void Anchor(string name, Transform t, Vector3 center, Quaternion rotation, int layer, Vector3 size)
        {
            Add(Gallery.Add(name, t, t.InverseTransformPoint(center), Quaternion.Inverse(t.rotation) * rotation, size, layer));
        }
        void Clear()
        {
            RestoreLining();
            foreach (var p in pieces)
            if (p)
            {
                p.SetActive(false);
                Destroy(p);
            }
            pieces.Clear();
            detail.Reset();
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
            foreach (var r in lining) if (r) r.forceRenderingOff = value;
            shown = value;
        }
        bool reportedViewError;
        void SyncGear()
        {
            try { Shell.Reconcile(body); reportedViewError=false; }
            catch(Exception e)
            {
                if(!reportedViewError) Debug.LogWarning("NOC gear slot view " + e.Message);
                reportedViewError=true;
            }
        }
        void LateUpdate()
        {
            if (!body || !Gallery.Get("glove"))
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
                    if (!first) SyncGear();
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
                if (!first) detail.Update(body,pieces,null);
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
        // A base skin can be shared by multiple suits. Suppress only this character's
        // live renderers, and only after the corresponding clothing pieces are present.
        readonly List<Renderer> lining = new List<Renderer>();
        void RestoreLining()
        {
            foreach (var r in lining) if (r) r.forceRenderingOff = false;
            lining.Clear();
        }
        void Cover(EBodyModelPart part)
        {
            if (body.BodySkins == null || !body.BodySkins.TryGetValue(part, out var skin) || !skin) return;
            foreach (var r in skin.GetRenderers())
            {
                if (!r || r.forceRenderingOff || r.name.StartsWith("NOC / ",StringComparison.Ordinal) ||
                    !(r is SkinnedMeshRenderer || r is MeshRenderer)) continue;
                // Keep hand-only submeshes on lower detail or partial NPC rigs.
                // A missing finger must not leave the entire old jacket visible.
                if(part==EBodyModelPart.Body && incomplete && r is SkinnedMeshRenderer sr){
                    bool hands=false;
                    foreach(var bone in sr.bones){
                        if(!bone)continue;
                        var key=JointNames.Key(bone.name);
                        if(key=="lpalm" || key=="rpalm"){hands=true;break;}
                    }
                    if(hands)continue;
                }
                lining.Add(r);
                r.forceRenderingOff = true;
            }
        }
        void Build(int worn,bool first)
        {
            var skeleton = new JointMap(body, first ? EBodyModelPart.Hands : EBodyModelPart.Body);
            if ((worn & 1)!=0 || first)
            {
                nativeHands=skeleton.Owner;
                originalWrist=skeleton.Get("lpalm");
                AttachHand(skeleton,true,first,worn);
                AttachHand(skeleton,false,first,worn);
            }
            if (first) return;
            JointMap legs = (worn & 2)!=0 ? new JointMap(body,EBodyModelPart.Feet) : null;
            if (!Fit.Frame(body,skeleton,out var frame) && (legs==null || !Fit.Frame(body,legs,out frame)))
            { incomplete=true;return; }
            if ((worn & 1)!=0)
            {
                int start=pieces.Count;
                Anchor("jacket",frame.Spine,frame.Center,frame.Rotation,skeleton.Layer,new Vector3(1.05f,1.12f,1.04f));
                foreach (int zone in Fit.Zones)
                    if (zone < 10) Add(Fit.Piece(body,skeleton,frame,zone,false,skeleton.Layer));
                if(pieces.Count-start==5)Cover(EBodyModelPart.Body);
                else incomplete=true;
            }
            if (legs != null)
            {
                int start=pieces.Count;
                Anchor("waist",frame.Pelvis,frame.Belt+frame.HipRotation*Vector3.up*.018f,frame.HipRotation,legs.Layer,new Vector3(1.025f,1.11f,1.03f));
                Boot(legs,true,frame.Rotation);
                Boot(legs,false,frame.Rotation);
                foreach (int zone in Fit.Zones)
                    if (zone >= 10) Add(Fit.Piece(body,legs,frame,zone,false,legs.Layer));
                if (pieces.Count-start == 7) Cover(EBodyModelPart.Feet);
                else incomplete=true;
            }
        }
    }
}
