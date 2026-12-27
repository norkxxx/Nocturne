using EFT.InventoryLogic;
using UnityEngine;
using System;
using System.Collections.Generic;
using System.Text;
namespace Nocturne
{
    internal static class Condition
    {
        public static readonly string Helmet = Kit.Id(1), Chest = Kit.Id(2);
        static Slot Find(Item item, string key)
        {
            if (item is CompoundItem carrier && carrier.Slots != null)
                foreach (var s in carrier.Slots)
                    if (string.Equals(s?.ID, key, StringComparison.OrdinalIgnoreCase))
                        return s;
            return null;
        }
        public static int Read(Item part)
        {
            if (part == null)
                return Protection.Missing;
            RepairableComponent repair = null;
            if (part.Components != null)
            foreach (var c in part.Components)
            {
                if (c is RepairableComponent direct)
                {
                    repair = direct;
                    break;
                }
                if (c is ArmorComponent armor)
                    repair = armor.Repairable;
            }
            return repair == null ? Protection.Unknown : Protection.Points(repair.Durability);
        }
        public static Slot Zone(Item carrier, int zone, bool liner) => Find(carrier, Protection.Socket(carrier.StringTemplateId == Helmet, zone, liner));
        public static string Describe(Item carrier, bool ru)
        {
            bool head = carrier.StringTemplateId == Helmet;
            var sb = new StringBuilder(Archive.Description(head ? 1 : 2, ru));
            sb.Append("\n\n<color=#d8b470>").Append(ru ? "Состояние / 2 500  ·  БР6" : "Condition / 2,500  ·  Class 6");
            if (!head)
                sb.Append(ru ? "  /  БР4" : "  /  Class 4");
            sb.Append("</color>");
            void Score(int v)
            {
                string color = v == Kit.Strength ? "#b9cbc1" : v > Kit.Strength / 2 ? "#edbb71" : "#e98672";
                sb.Append("<color=").Append(color).Append(">").Append(Protection.Value(v, ru)).Append("</color>");
            }
            for (int i = 0; i < (head ? 5 : 15); i++)
            {
                sb.Append('\n').Append(Protection.Part(head, i, ru)).Append("   ");
                Score(Read(Zone(carrier, i, false)?.ContainedItem));
                if (!head)
                {
                    sb.Append("  /  ");
                    Score(Read(Zone(carrier, i, true)?.ContainedItem));
                }
            }
            return sb.ToString();
        }
    }

    // Vertex-space anchors measured on the exported mesh. These marks indicate zone wear, not shot coordinates.
    internal sealed class FinishWear
    {
        readonly Transform root;
        readonly Vector3 spot, scale;
        readonly Quaternion rotation;
        readonly Slot outer, inner;
        readonly Item single;
        int previous;
        GameObject mark;
        public FinishWear(Transform parent, Item item, int zone, Vector3 position, Vector3 normal, float size)
        {
            root = parent;
            spot = (position + normal * .38f) * .001f;
            rotation = Quaternion.LookRotation(normal, Vector3.up) * Quaternion.Euler(0, 0, (zone * 53) % 180);
            scale = Vector3.one * size;
            if (zone < 0)
                single = item;
            else
            {
                outer = Condition.Zone(item, zone, false);
                if (item.StringTemplateId == Condition.Chest)
                    inner = Condition.Zone(item, zone, true);
            }
        }
        public void Refresh()
        {
            if (!root)
                return;
            int state = Protection.Mark(Condition.Read(single ?? outer?.ContainedItem));
            if (inner != null)
                state = Math.Max(state, Protection.Mark(Condition.Read(inner.ContainedItem)));
            if (state == previous)
                return;
            if (mark)
            {
                mark.SetActive(false);
                UnityEngine.Object.Destroy(mark);
            }
            if (state != 0)
                mark = Gallery.Add(state == 2 ? "impact" : "scuff", root, spot, rotation, scale, root.gameObject.layer);
            previous = state;
        }
    }
    public sealed partial class Shell
    {
        readonly List<FinishWear> wear = new List<FinishWear>();
        float at;
        Item source;
        void RegisterDamage(string label, GameObject part, int limb = -1)
        {
            void Pin(int id, float x, float y, float z, float nx = 0, float ny = 0, float nz = 1, float width = 1)
            {
                wear.Add(new FinishWear(part.transform, source, id, new Vector3(x, y, z), new Vector3(nx, ny, nz).normalized, width));
            }
            switch (label)
            {
                case "helmet":
                    Pin(0, 34, 71, 96.7724f, 0.3829f, 0.5647f, 0.731f, .82f);
                    Pin(1, -25, 19, -109.0533f, -0.2339f, -0.1334f, -0.9631f);
                    Pin(2, 33, -16, 127.4801f, 0.2906f, 0.2128f, 0.9329f, .77f);
                    Pin(3, -11, -70, 149.3565f, 0.0092f, -0.14f, 0.9901f, .70f);
                    Pin(4, 98.3495f, -12, 28, 0.9548f, -0.0943f, 0.2818f, .74f);
                    break;
                case "chest":
                    Pin(0, -52, 77, 161.0656f, -0.0914f, 0.1042f, 0.9903f);
                    Pin(1, 50, -41, -149.0237f, 0.0538f, -0.0475f, -0.9974f);
                    Pin(2, -177.3696f, -78, 17, -0.998f, 0, 0.063f);
                    Pin(3, 177.3696f, -78, 17, 0.998f, 0, 0.063f);
                    Pin(4, 61, 177, 102.5753f, 0.5851f, 0.0784f, 0.8071f, .60f);
                    break;
                case "hip":
                    Pin(7, -23, -104, 164.1995f, -0.0373f, -0.0899f, 0.9952f);
                    Pin(14, 70, -94, -193.8222f, 0.252f, -0.0984f, -0.9627f);
                    break;
                case "guard":
                    if (limb < 8) Pin(limb, -19, 86, 88.6973f, -0.0706f, 0.2394f, 0.9683f, .81f);
                    else if (limb < 10) Pin(limb, -20, 25, 77.7428f, 0.2716f, -0.1206f, 0.9548f, .70f);
                    else if (limb < 12) Pin(limb, -19, -34, 115.6159f, 0.0945f, -0.1142f, 0.989f, .91f);
                    else Pin(limb, 6, -57, 90.4104f, -0.5548f, -0.0692f, 0.8291f, .82f);
                    break;
                case "hard":
                    Pin(-1, 23, 37, 20, 0, 0, 1);
                    break;
                case "soft":
                    Pin(-1, 20, 19, 20, 0, 0, 1);
                    break;
            }
        }
        void UpdateDamage()
        {
            if (wear.Count == 0 || Time.unscaledTime < at)
                return;
            at = Time.unscaledTime + .45f;
            try
            {
                foreach (var zone in wear)
                    zone.Refresh();
            }
            catch (Exception e) { wear.Clear(); Debug.LogWarning("NOC condition " + e.Message); }
        }
    }
}
