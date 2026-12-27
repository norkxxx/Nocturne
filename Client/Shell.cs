using EFT;
using EFT.InventoryLogic;
using EFT.AssetsManager;
using UnityEngine;
using System;
using System.Collections.Generic;
using HarmonyLib;
namespace Nocturne
{
    public partial class Plugin
    {
        static void Dress(object __instance, PlayerBody __0, GameObject __1)
        {
            if (!app || !__0 || !__1)
                return;
            try
            {
                var slot = AccessTools.Field(__instance.GetType(), "_slot")?.GetValue(__instance) as Slot;
                var item = slot?.ContainedItem;
                string id = item?.StringTemplateId;
                if (id == null || !id.StartsWith(Kit.Prefix, StringComparison.Ordinal))
                    return;
                if (id == Condition.Chest && Tailor.First(__0)) Refit(__0);
                var kit = __1.GetComponent<Shell>() ?? __1.AddComponent<Shell>();
                kit.Wear(__0, item);
            }
            catch (Exception e) { app.Logger.LogWarning("Dress " + e.Message); }
        }
        static void Reuse(AssetPoolObject __instance)
        {
            if (__instance && __instance.TryGetComponent<Shell>(out var shell))
                shell.Remove();
        }
    }

    public partial class Plugin
    {
        static void Inspect(Item __0, GameObject __result)
        {
            if (!app || !__result || __0 == null || !__0.StringTemplateId.StartsWith(Kit.Prefix, StringComparison.Ordinal))
                return;
            try
            {
                string name = Shell.Label(__0.StringTemplateId);
                if (!Gallery.Get(name))
                    return;
                var shell = __result.GetComponent<Shell>() ?? __result.AddComponent<Shell>();
                shell.Show(name, __0);
            }
            catch (Exception e) { app.Logger.LogWarning("NOC preview " + e.Message); }
        }
    }
    public sealed partial class Shell : MonoBehaviour
    {
        readonly List<GameObject> pieces = new List<GameObject>();
        readonly List<Renderer> hidden = new List<Renderer>();
        PlayerBody body;
        string preview;
        int layer;
        static bool Attachment(Transform t, Transform root)
        {
            while (t && t != root)
            {
                if (t.name.StartsWith("mod_", StringComparison.OrdinalIgnoreCase) || t.name.StartsWith("NOC / ", StringComparison.Ordinal))
                    return true;
                t = t.parent;
            }
            return false;
        }
        public static string Label(string id)
        {
            if (id == Kit.Tag)
                return "tag";
            if (id == Kit.Id(1))
                return "helmet";
            if (id == Kit.Id(2))
                return "chest";
            if (id == Kit.Id(3))
                return "rig";
            if (id == Kit.Id(4))
                return "pack";
            if (id == Kit.Id(5))
                return "quad";
            int n = Convert.ToInt32(id.Substring(Kit.Prefix.Length), 16);
            return n >= 10 && n <= 14 ? "hard" : n >= 20 && n < 50 ? (n % 2 == 0 ? "hard" : "soft") : null;
        }
        void Sources(out Bounds bounds)
        {
            bounds = new Bounds();
            layer = gameObject.layer;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (!r || r.forceRenderingOff || !(r is MeshRenderer || r is SkinnedMeshRenderer) || Attachment(r.transform, transform))
                    continue;
                if (hidden.Count == 0)
                {
                    bounds = r.bounds;
                    layer = r.gameObject.layer;
                }
                else
                    bounds.Encapsulate(r.bounds);
                hidden.Add(r);
            }
        }
        bool Add(string label, Transform bone, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            var part = Gallery.Add(label, bone, pos, rot, scale, layer);
            if (!part)
                return false;
            pieces.Add(part);
            RegisterDamage(label, part);
            if (label == "helmet") helmetRoot = part.transform;
            return true;
        }
        void Attach(string label, Transform bone, Vector3 pos, Quaternion rot)
        {
            if (bone)
                Add(label, bone, bone.InverseTransformPoint(pos), Quaternion.Inverse(bone.rotation) * rot, Vector3.one);
        }
        internal void Show(string name, Item item)
        {
            if (body || (preview == name && ReferenceEquals(source, item)))
                return;
            Remove();
            source = item;
            Sources(out var bounds);
            if (hidden.Count == 0)
                return;
            var target = Gallery.Get(name).bounds;
            float size = bounds.size.magnitude / target.size.magnitude;
            var scale = Vector3.one * Mathf.Clamp(size, .5f, 1.45f);
            var position = transform.InverseTransformPoint(bounds.center) - Vector3.Scale(target.center, scale);
            if (position.sqrMagnitude > .8f || !Add(name, transform, position, Quaternion.identity, scale))
            {
                Remove();
                return;
            }
            preview = name;
            UpdateDamage();
            foreach (var r in hidden)
                if (r)
                    r.forceRenderingOff = true;
        }
        internal void Wear(PlayerBody active, Item item)
        {
            Remove();
            source = item;
            var label = Label(item.StringTemplateId);
            if (!Gallery.Get(label) || label == "quad" || label == "hard" || label == "soft")
                return;
            if (active.PointOfView == null || active.PointOfView.Value == EPointOfView.FirstPerson || !Fit.Frame(active, out var center, out var rot))
                return;
            var bones = active.PlayerBones;
            var up = rot * Vector3.up;
            var forward = rot * Vector3.forward;
            Sources(out _);
            if (hidden.Count == 0)
                return;
            body = active;
            try
            {
                if (label == "helmet")
                {
                    if (bones.Head == null || !bones.Head.Original)
                    {
                        Remove();
                        return;
                    }
                    Transform mount = null;
                    foreach (var node in GetComponentsInChildren<Transform>(true))
                        if (string.Equals(node.name, "mod_nvg", StringComparison.OrdinalIgnoreCase))
                        {
                            mount = node;
                            break;
                        }
                    var pos = bones.Head.position + up * .08f;
                    if (mount && (mount.position - pos).sqrMagnitude < .09f)
                    {
                        var dir = Vector3.ProjectOnPlane(mount.position - pos, up);
                        if (dir.sqrMagnitude > .0025f)
                            rot = Quaternion.LookRotation(dir, up);
                        pos = mount.position - rot * Socket;
                    }
                    Attach("helmet", bones.Head.Original, pos, rot);
                }
                else if (label == "pack")
                    Attach("pack", bones.Spine3.Original, center - forward * .197f - up * .031f, rot * Quaternion.Euler(0, 180, 0));
                else
                {
                    Attach(label, bones.Spine3.Original, center, rot);
                    if (label == "chest" && pieces.Count > 0)
                    {
                        Attach("hip", bones.Pelvis.Original, center - up * .310f, rot);
                        if (bones.BodyPartColliders != null)
                            foreach (var b in bones.BodyPartColliders)
                            {
                                if (!b || !(b.Collider is CapsuleCollider c) || !c)
                                    continue;
                                int zone = Fit.Limb(b.BodyPartColliderType.ToString());
                                if (zone < 0)
                                    continue;
                                var part = Fit.Wrap(zone, c, Fit.Proximal(body, zone, c, center), rot, true, layer);
                                if (!part)
                                    continue;
                                pieces.Add(part);
                                RegisterDamage("guard", part, zone);
                            }
                    }
                }
                if (pieces.Count == 0)
                {
                    Remove();
                    return;
                }
                SetVisible(true);
                UpdateDamage();
            }
            catch { Remove(); throw; }
        }
        void SetVisible(bool show)
        {
            if (!show && opticVisible) ReleaseOptic();
            foreach (var r in hidden)
                if (r && r.forceRenderingOff != show)
                    r.forceRenderingOff = show;
            foreach (var p in pieces)
                if (p && p.activeSelf != show)
                    p.SetActive(show);
        }
        void LateUpdate()
        {
            UpdateDamage();
            if (helmetRoot) SyncOptic();
            if (preview != null || pieces.Count == 0)
                return;
            SetVisible(body && body.PointOfView != null && body.PointOfView.Value != EPointOfView.FirstPerson);
        }
        void OnEnable()
        {
            if (preview != null)
                SetVisible(true);
        }
        void OnDisable()
        {
            SetVisible(false);
        }
        void OnDestroy()
        {
            Remove();
        }
        public void Remove()
        {
            SetVisible(false);
            ReleaseOptic();
            helmetRoot = null;
            hidden.Clear();
            wear.Clear();
            source = null;
            at = 0;
            foreach (var p in pieces)
                if (p)
                    Destroy(p);
            pieces.Clear();
            body = null;
            preview = null;
        }
    }
}
