using System;
using System.IO;
using System.Collections.Generic;
using Comfort.Common;
using EFT;
using EFT.Trading;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;
using UnityEngine;
using IOPath = System.IO.Path;

namespace Nocturne
{
    public partial class Plugin
    {
        static bool Russian
        {
            get
            {
                try
                {
                    return LocalizationManager.Instance?.Culture?.StartsWith("ru", StringComparison.OrdinalIgnoreCase) != false;
                }
                catch { return true; }
            }
        }
        static string ProgressPath(Profile profile)
        {
            if (profile == null)
                return null;
            var user = Operation.Key(profile.AccountId, profile.Id);
            return user == null ? null : IOPath.Combine(Folder, "sweep-" + user + ".txt");
        }
        static readonly System.Reflection.FieldInfo WindowLabels = AccessTools.Field(typeof(ItemSpecificationPanel), "_itemLabels");
        static void ShowBadge(ItemSpecificationPanel __instance, ItemContext __0)
        {
            var tpl = __0?.Item?.StringTemplateId;
            if(app)ShowPackPanel(__instance,__0?.Item);
            if (!app || (tpl != Kit.Tag && tpl != Condition.Helmet && tpl != Condition.Chest))
                return;
            try
            {
                var labels = WindowLabels?.GetValue(__instance) as ItemInfoWindowLabels;
                if (!labels)
                    return;
                if (tpl != Kit.Tag)
                {
                    labels.SetDescriptionText(Condition.Describe(__0.Item, Russian));
                    return;
                }
                if (app.squad == null) return;
                var d = app.mission;
                var profile = local ? local.Profile : (Singleton<TarkovApplication>.Instance?.GetClientBackEndSession() as IProfileSession)?.Profile;
                var state = d?.state ?? SweepFile.Read(ProgressPath(profile));
                bool ru = Russian;
                var text = state.Report(ru, app.squad.Value && app.revenge.Value);
                if (d != null && d.spawned && !state.Revenge && !state.Eliminated)
                    text += "\n" + (ru ? "Личный зачёт  " : "Personal kills  ") + state.Credit.Count + " / 4";
                if (d != null && d.cordon.Closed)
                    text += "\n" + (ru ? "Выходы перекрыты. Переходы работают." : "Exits restricted. Transits operational.");
                labels.SetDescriptionText(Archive.Description(8, ru) + "\n\n<color=#d8b470>N.O.C.  //  BLACK CLEARANCE</color>\n" + text + "\n\n" + Archive.Fragment(ru));
            }
            catch (Exception e) { app.Logger.LogWarning("NOC tag: " + e.Message); }
        }
    }

    internal static partial class Gallery
    {
        static Texture2D badgeFace;
        static Material badgeMat;
        public static Texture2D Badge => badgeFace;
        public static void LoadTag(string file)
        {
            badgeFace = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = "Black Clearance", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            if (!ImageConversion.LoadImage(badgeFace, File.ReadAllBytes(file), false))
                throw new IOException("Unable to read tag");
            var shader = Shader.Find("Standard") ?? Shader.Find("Legacy Shaders/Transparent/Cutout/Diffuse") ?? Shader.Find("Unlit/Transparent Cutout");
            if (!shader)
                return;
            badgeMat = new Material(shader) { name = "NOC / black titanium", mainTexture = badgeFace };
            if (badgeMat.HasProperty("_Mode"))
            {
                badgeMat.SetFloat("_Mode", 1);
                badgeMat.SetOverrideTag("RenderType", "TransparentCutout");
                badgeMat.EnableKeyword("_ALPHATEST_ON");
                badgeMat.renderQueue = 2450;
            }
            if (badgeMat.HasProperty("_Cutoff"))
                badgeMat.SetFloat("_Cutoff", .42f);
            if (badgeMat.HasProperty("_Glossiness"))
                badgeMat.SetFloat("_Glossiness", .42f);
            if (badgeMat.HasProperty("_Metallic"))
                badgeMat.SetFloat("_Metallic", .23f);
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            var uv = new List<Vector2>();
            // Front and reverse, with an edge around the body and lanyard eyelet.
            const float dx = .030f, dy = .01816f, dz = .00115f;
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool reverse, bool rim)
            {
                int first = vertices.Count;
                foreach (var v in new[] { a, b, c, d })
                {
                    vertices.Add(v);
                    uv.Add(rim ? new Vector2(.31f, .604f) : new Vector2(.5f + v.x / (2 * dx), .5f + v.y / (2 * dy)));
                }
                foreach (int i in reverse ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3 })
                    indices.Add(first + i);
            }
            foreach (int k in new[] { -1, 1 })
            {
                float z = k * dz;
                Quad(new Vector3(-dx, -dy, z), new Vector3(dx, -dy, z), new Vector3(dx, dy, z), new Vector3(-dx, dy, z), k < 0, false);
            }
            void Rim(bool hole)
            {
                var path = new List<Vector3>();
                for (int s = 0; s < 4; s++)
                    for (int j = 0; j <= 10; j++)
                    {
                        float a = (s + j / 10f) * Mathf.PI * .5f;
                        float x = hole ? -.0253f : ((s == 0 || s == 3) ? .0208f : -.0208f);
                        float y = hole ? .0001f : (s < 2 ? .0053f : -.0053f);
                        float r = hole ? .00191f : .00915f;
                        path.Add(new Vector3(x + r * Mathf.Cos(a), y + r * Mathf.Sin(a), -dz));
                    }
                var e = Vector3.forward * (2 * dz);
                for (int i = 0; i < path.Count; i++)
                {
                    var a = path[i];
                    var b = path[(i + 1) % path.Count];
                    if ((a - b).sqrMagnitude > 1e-12f)
                        Quad(a, b, b + e, a + e, hole, true);
                }
            }
            Rim(false);
            Rim(true);
            var m = new Mesh { name = "NOC / tag" };
            m.SetVertices(vertices);
            m.SetUVs(0, uv);
            m.SetTriangles(indices, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            m.UploadMeshData(true);
            meshes.Add("tag", m);
        }
    }
}
