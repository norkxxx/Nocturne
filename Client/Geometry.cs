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
                tex.LoadRawTextureData(data);
                tex.Apply(true, true);
                return tex;
            }
            catch { U.Destroy(tex); throw; }
        }
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static Texture2D texture;
        static Material surface;
        public static void Load(string path)
        {
            var shader = Shader.Find("Standard") ?? Shader.Find("Legacy Shaders/Diffuse") ?? Shader.Find("Unlit/Texture");
            if (!shader)
                throw new IOException("No compatible shader");
            using (var f = new BinaryReader(File.OpenRead(path)))
            {
                if (f.ReadUInt32() != 0x34434f4e || f.ReadInt32() != labels.Length)
                    throw new InvalidDataException("NOCTURNE 4 header");
                for (int l = 0; l < labels.Length; l++)
                {
                    string label = Encoding.ASCII.GetString(f.ReadBytes(12)).TrimEnd('\0');
                    int n = f.ReadInt32(), m = f.ReadInt32();
                    if (label != labels[l] || n < 3 || n > 65534 || m < 3 || m > 300000 || m % 3 != 0 || meshes.ContainsKey(label))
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
                    mesh.vertices = vertices;
                    mesh.normals = normals;
                    mesh.uv = uv;
                    mesh.triangles = tri;
                    mesh.RecalculateTangents();
                    mesh.RecalculateBounds();
                    Remember(label, vertices, normals, uv, tri);
                    mesh.UploadMeshData(true);
                }
                if (f.BaseStream.Position != f.BaseStream.Length)
                    throw new InvalidDataException("Trailing data");
            }
            string root = Path.GetDirectoryName(path);
            texture = ReadTexture(root, "albedo", false);
            surface = new Material(shader) { name = "NOC / graphite", mainTexture = texture };
            if (surface.HasProperty("_BumpMap"))
            {
                normal = ReadTexture(root, "normal", true);
                surface.SetTexture("_BumpMap", normal);
                surface.EnableKeyword("_NORMALMAP");
                if (surface.HasProperty("_BumpScale"))
                    surface.SetFloat("_BumpScale", 1);
            }
            if (surface.HasProperty("_MetallicGlossMap"))
            {
                finish = ReadTexture(root, "finish", true);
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
        public static void Clear()
        {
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
        }
    }
}
