using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using U = UnityEngine.Object;
namespace Nocturne
{
    // Surface palette and Y-up meshes are exported together by Art/BuildModels.py.
    internal static partial class Gallery
    {
        static readonly string[] labels = { "helmet", "quad", "jacket", "chest", "rig", "pack", "waist", "hip", "sleeve", "pauldron", "cuff", "brace", "thigh", "tasset", "shin", "greave", "hard", "soft", "scuff", "impact", "boot", "glove", "proximal", "middle", "tip", "thumbbase", "thumbmid", "thumbtip", "plaincap" };
        static Texture2D normal, finish;
        static Texture2D ReadTexture(string dir, string key, bool linear)
        {
            const int size = 2048;
            const int byteCount = size * size * 4;
            byte[] data;
            using (var stream = File.OpenRead(Path.Combine(dir, "noc-" + key + ".tga")))
            using (var file = new BinaryReader(stream))
            {
                // Uncompressed BGRA, bottom-left, 8 alpha bits. Keep one map in staging memory.
                if (stream.Length != 18 + byteCount)
                    throw new InvalidDataException(key);
                var header = file.ReadBytes(18);
                if (header.Length != 18 || header[0] != 0 || header[1] != 0 || header[2] != 2 ||
                    (header[12] | header[13] << 8) != size || (header[14] | header[15] << 8) != size ||
                    header[16] != 32 || header[17] != 8)
                    throw new InvalidDataException(key);
                data = file.ReadBytes(byteCount);
                if (data.Length != byteCount)
                    throw new EndOfStreamException(key);
            }
            for (int i = 0; i < byteCount; i += 4)
            {
                byte b = data[i];
                data[i] = data[i + 2];
                data[i + 2] = b;
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, linear) { name = "NOC / " + key, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            try
            {
                // TGA stores level zero only. The GPU chain is built by Apply below.
                tex.SetPixelData<byte>(data, 0, 0);
                tex.Apply(true, true);
                return tex;
            }
            catch { U.Destroy(tex); throw; }
        }
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static Texture2D texture;
        static Material surface;
        static Texture2D ReadMap(string directory, string name, bool linear)
        {
            try { return ReadTexture(directory, name, linear); }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnityException || ex is ArgumentException)
            {
                Debug.LogWarning("NOC / " + name + " unavailable, keeping custom meshes. " + ex.Message);
                return null;
            }
        }
        internal static string Report => "NOC / models ready " + labels.Length + " · " + surface.shader.name +
            " · LOD=" + toFar.Count + " · albedo=" + (texture != null) + " normal=" + (normal != null) + " finish=" + (finish != null);
        public static void Load(string path)
        {
            var shader = Shader.Find("Standard") ?? Shader.Find("Legacy Shaders/Diffuse") ?? Shader.Find("Unlit/Texture") ?? Shader.Find("Sprites/Default");
            if (!shader)
                throw new IOException("No compatible shader");
            ReadMeshes(File.OpenRead(path),labels,meshes,false);
            try
            {
                var coarse = typeof(Gallery).Assembly.GetManifestResourceStream("Nocturne.Far");
                if (coarse != null)
                {
                    ReadMeshes(coarse,farLabels,coarseMeshes,true);
                    foreach(var label in farLabels)
                    {
                        toFar.Add(meshes[label], coarseMeshes[label]);
                        toNear.Add(coarseMeshes[label], meshes[label]);
                    }
                }
            }
            catch(Exception e)
            {
                ClearFar();
                Debug.LogWarning("NOC / fallback to full models: " + e.Message);
            }
            string root = Path.GetDirectoryName(path);
            texture = ReadMap(root, "albedo", false);
            surface = new Material(shader) { name = "NOC / graphite" };
            if (texture) surface.mainTexture = texture;
            else if (surface.HasProperty("_Color")) surface.color = new Color(.115f, .125f, .14f, 1f);
            if (surface.HasProperty("_BumpMap") && (normal = ReadMap(root, "normal", true)))
            {
                surface.SetTexture("_BumpMap", normal);
                surface.EnableKeyword("_NORMALMAP");
                if (surface.HasProperty("_BumpScale"))
                    surface.SetFloat("_BumpScale", 1);
            }
            if (surface.HasProperty("_MetallicGlossMap") && (finish = ReadMap(root, "finish", true)))
            {
                surface.SetTexture("_MetallicGlossMap", finish);
                surface.EnableKeyword("_METALLICGLOSSMAP");
                if (surface.HasProperty("_GlossMapScale"))
                    surface.SetFloat("_GlossMapScale", 1);
            }
            if (surface.HasProperty("_Cull"))
                surface.SetFloat("_Cull", 0);
        }
        public static Mesh Get(string label) => surface && label != null && meshes.TryGetValue(label, out var m) ? m : null;
        public static GameObject Add(string label, Transform parent, Vector3 position, Quaternion rotation, Vector3 scale, int layer)
        {
            var mesh = Get(label);
            if (!mesh || !parent)
                return null;
            var go = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            go.transform.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = label == "tag" ? badgeMat : surface;
            return go;
        }
        static readonly string[] farLabels = "helmet quad jacket chest rig pack waist hip sleeve pauldron cuff brace thigh tasset shin greave boot plaincap".Split(' ');
        static readonly Dictionary<string,Mesh> coarseMeshes = new Dictionary<string,Mesh>();
        static readonly Dictionary<Mesh,Mesh> toNear = new Dictionary<Mesh,Mesh>(), toFar = new Dictionary<Mesh,Mesh>();
        static void ReadMeshes(Stream stream, string[] labels, Dictionary<string,Mesh> meshes, bool far)
        {
            using (var f = new BinaryReader(stream))
            {
                if (f.ReadUInt32() != 0x34434f4e || f.ReadInt32() != labels.Length)
                    throw new InvalidDataException("NOCTURNE 4 header");
                for (int l = 0; l < labels.Length; l++)
                {
                    string label = Encoding.ASCII.GetString(f.ReadBytes(12)).TrimEnd('\0');
                    int n = f.ReadInt32(), m = f.ReadInt32();
                    if (label != labels[l] || n < 3 || n > 115000 || m < 3 || m > 450000 || m % 3 != 0 || meshes.ContainsKey(label))
                        throw new InvalidDataException(label);
                    var vertices = new Vector3[n];
                    var normals = new Vector3[n];
                    var uv = new Vector2[n];
                    var tri = new int[m];
                    Vector3 V() => new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
                    for (int i = 0; i < n; i++)
                    {
                        vertices[i] = V();
                        normals[i] = V();
                        uv[i] = new Vector2(f.ReadSingle(), f.ReadSingle());
                        if (!(vertices[i].sqrMagnitude < 4) || !(normals[i].sqrMagnitude > .95f && normals[i].sqrMagnitude < 1.05f) || !(uv[i].x > 0 && uv[i].x < 1 && uv[i].y > 0 && uv[i].y < 1))
                            throw new InvalidDataException(label);

                    }
                    for (int j = 0; j < m; j++)
                        if ((uint)(tri[j] = f.ReadInt32()) >= n)
                            throw new InvalidDataException(label);
                    var mesh = new Mesh { name = "NOC / " + label };
                    meshes.Add(label, mesh);
                    if (n > 65534) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                    mesh.vertices = vertices;
                    mesh.normals = normals;
                    mesh.uv = uv;
                    mesh.triangles = tri;
                    mesh.RecalculateTangents();
                    mesh.RecalculateBounds();
                    if (!far) Remember(label, vertices, normals, uv, tri);
                    mesh.UploadMeshData(true);
                }
                if (f.BaseStream.Position != f.BaseStream.Length)
                    throw new InvalidDataException("Trailing data");
            }
        }
        static void ClearFar()
        {
            toNear.Clear();
            toFar.Clear();
            foreach (var m in coarseMeshes.Values) if (m) U.Destroy(m);
            coarseMeshes.Clear();
        }
        internal static void Switch(GameObject part, bool distant)
        {
            if (!part || !part.TryGetComponent<MeshFilter>(out var filter)) return;
            var mesh = filter.sharedMesh;
            if (mesh && (distant ? toFar : toNear).TryGetValue(mesh, out var other))
                filter.sharedMesh = other;
        }
        public static void Clear()
        {
            ClearFar();
            ClearHands();
            if (badgeFace)
                U.Destroy(badgeFace);
            if (badgeMat)
                U.Destroy(badgeMat);
            if (surface)
                U.Destroy(surface);
            if (normal)
                U.Destroy(normal);
            if (finish)
                U.Destroy(finish);
            if (texture)
                U.Destroy(texture);
            foreach (var m in meshes.Values)
                if (m)
                    U.Destroy(m);
            meshes.Clear();
            normal = finish = texture = badgeFace = null;
            surface = badgeMat = null;
        }
    }

    // Only confirmed NOC actors. Keep display windows, the local player and hands at full detail.
    internal sealed class GearDetail
    {
        bool far;
        float next;
        GameObject lastOptic;
        internal void Reset() { far=false; next=0; lastOptic=null; }
        internal void Update(EFT.PlayerBody body, List<GameObject> pieces, GameObject optic)
        {
            float now=Time.unscaledTime;
            if (now >= next)
            {
                next=now+.22f;
                bool distant = Plugin.DistanceSquared(body) > (far ? 26*26 : 32*32);
                if (distant != far)
                {
                    far=distant;
                    foreach (var part in pieces) Gallery.Switch(part,far);
                    Gallery.Switch(optic,far);
                }
            }
            if (far && optic && !ReferenceEquals(optic,lastOptic)) Gallery.Switch(optic,true);
            lastOptic=optic;
        }
    }
}
