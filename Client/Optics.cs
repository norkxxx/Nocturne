using System;
using System.Collections.Generic;
using EFT.InventoryLogic;
using UnityEngine;

namespace Nocturne
{
    // Visuals only. Leave the slot, its behaviour and third-party attachments intact.
    public sealed partial class Shell
    {
        static readonly Vector3 Socket = new Vector3(0, .040f, .133f);
        readonly List<Renderer> replacedOptics = new List<Renderer>();
        Transform helmetRoot, donorSocket;
        GameObject optic;
        float nextOptic, scanOptic;
        bool opticVisible;
        Item AttachedQuad()
        {
            if (!(source is CompoundItem carrier) || carrier.Slots == null) return null;
            foreach (var slot in carrier.Slots)
                if (string.Equals(slot?.ID, "mod_nvg", StringComparison.OrdinalIgnoreCase))
                {
                    var item = slot.ContainedItem;
                    return item?.StringTemplateId == Kit.Thermal ? item : null;
                }
            return null;
        }
        static bool Lowered(Item item)
        {
            if (item.Components != null)
                foreach (var c in item.Components)
                {
                    if (c is NightVisionComponent night) return night.Togglable?.On != false;
                    if (c is TogglableComponent t) return t.On;
                }
            return true;
        }
        void SyncOptic()
        {
            float now = Time.unscaledTime;
            if (now < nextOptic || !helmetRoot.gameObject.activeInHierarchy) return;
            nextOptic = now + .15f;
            try
            {
                Item device = AttachedQuad();
                if (device == null)
                {
                    if (opticVisible) ReleaseOptic();
                    return;
                }
                if (!donorSocket)
                {
                    foreach (var t in GetComponentsInChildren<Transform>(true))
                        if (string.Equals(t.name, "mod_nvg", StringComparison.OrdinalIgnoreCase))
                        {
                            donorSocket = t;
                            break;
                        }
                    if (!donorSocket)
                    {
                        ReleaseOptic();
                        nextOptic = now + 1;
                        return;
                    }
                }
                if (!optic)
                    optic = Gallery.Add("quad", helmetRoot, Socket, Quaternion.identity, Vector3.one, layer);
                if (!optic) { ReleaseOptic(); return; }
                opticVisible = true;
                optic.transform.localRotation = Quaternion.Euler(Lowered(device) ? 0f : -86f, 0, 0);
                // A pooled attachment may be populated after the parent helmet.
                if (now < scanOptic) return;
                scanOptic = now + .6f;
                for (int i = replacedOptics.Count - 1; i >= 0; --i)
                {
                    var r = replacedOptics[i];
                    if (r && r.transform.IsChildOf(donorSocket)) continue;
                    if (r) r.forceRenderingOff = false;
                    replacedOptics.RemoveAt(i);
                }
                foreach (var r in donorSocket.GetComponentsInChildren<Renderer>(true))
                {
                    if (!r || r.forceRenderingOff || r.transform.IsChildOf(helmetRoot) ||
                        !(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                    if (!replacedOptics.Contains(r)) replacedOptics.Add(r);
                    r.forceRenderingOff = true;
                }
            }
            catch (Exception e)
            {
                ReleaseOptic();
                nextOptic = now + 8;
                Debug.LogWarning("NOC Q4 fitting: " + e.Message);
            }
        }
        void ReleaseOptic()
        {
            if (optic)
            {
                optic.SetActive(false);
                Destroy(optic);
            }
            optic = null;
            opticVisible = false;
            foreach (var r in replacedOptics)
                if (r) r.forceRenderingOff = false;
            replacedOptics.Clear();
            donorSocket = null;
            nextOptic = scanOptic = 0;
        }
    }
}
