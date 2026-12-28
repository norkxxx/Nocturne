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
        static Texture2D ReadTexture(string dir, string key, bool linear, int lod=0)
        {
            int size = 4096 >> lod;
            int byteCount = size * size * 4;
            byte[] data;
            using (var stream = lod == 0 ? File.OpenRead(Path.Combine(dir, "noc-" + key + ".tga")) : Resource(lod,key))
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
            " · LOD=" + loadedLevels + " · albedo=" + (texture != null) + " normal=" + (normal != null) + " finish=" + (finish != null);
        public static void Load(string path)
        {
            var shader = Shader.Find("Standard") ?? Shader.Find("Legacy Shaders/Diffuse") ?? Shader.Find("Unlit/Texture") ?? Shader.Find("Sprites/Default");
            if (!shader)
                throw new IOException("No compatible shader");
            PrepareVisor(shader);
            ReadMeshes(File.OpenRead(path),labels,meshes,0);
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
            BindContact(surface, finish);
            palettes[0]=surface;
            LoadDistance(root);
            for (int i=0;i<4;i++)
                if (palettes[i] && sights[i])
                    helmetMats[i]=new []{palettes[i],sights[i],sights[i]};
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
            Apply(go,mesh,label,0);
            return go;
        }
        static readonly string[] bodies="helmet quad jacket chest rig pack waist hip sleeve pauldron cuff brace thigh tasset shin greave boot plaincap glove proximal middle tip thumbbase thumbmid thumbtip".Split(' ');
        static readonly Dictionary<string,Mesh>[] banks={meshes,new Dictionary<string,Mesh>(),new Dictionary<string,Mesh>(),new Dictionary<string,Mesh>()};
        static readonly Dictionary<Mesh,string> keys=new Dictionary<Mesh,string>();
        static readonly Material[] palettes=new Material[4];
        static readonly Material[][] helmetMats=new Material[4][];
        static readonly Texture2D[,] maps=new Texture2D[4,3];
        static int loadedLevels;
        static Stream Resource(int lod,string kind) =>
            typeof(Gallery).Assembly.GetManifestResourceStream("Nocturne.L"+lod+"."+kind)
                ?? throw new InvalidDataException("LOD "+lod+" "+kind);
        static void LoadDistance(string dir)
        {
            loadedLevels=1;
            foreach(string name in bodies) keys[meshes[name]]=name;
            for(int i=1;i<4;i++)
            {
                try
                {
                    ReadMeshes(Resource(i,"mesh"),bodies,banks[i],i);
                    if (banks[i]["helmet"].subMeshCount!=meshes["helmet"].subMeshCount)
                        throw new InvalidDataException("inconsistent optical surfaces");
                    maps[i,0]=ReadTexture(dir,"albedo",false,i);
                    maps[i,1]=ReadTexture(dir,"normal",true,i);
                    maps[i,2]=ReadTexture(dir,"finish",true,i);
                    var m=palettes[i]=new Material(surface) { name="NOC / LOD"+i, mainTexture=maps[i,0] };
                    if(m.HasProperty("_BumpMap")) {m.SetTexture("_BumpMap",maps[i,1]);m.EnableKeyword("_NORMALMAP");}
                    if(m.HasProperty("_MetallicGlossMap")) {m.SetTexture("_MetallicGlossMap",maps[i,2]);m.EnableKeyword("_METALLICGLOSSMAP");}
                    BindContact(m, maps[i,2]);
                    foreach(string name in bodies) keys[banks[i][name]]=name;
                    loadedLevels++;
                }
                catch(Exception e)
                {
                    DropLevel(i);
                    Debug.LogWarning("NOC / LOD"+i+" unavailable: "+e.Message);
                }
            }
        }
        internal static Material Palette(int lod)=>palettes[lod];
        static void Apply(GameObject go,Mesh mesh,string name,int lod)
        {
            var r=go.GetComponent<MeshRenderer>();
            if(!r)return;
            if(name=="helmet" && mesh.subMeshCount==3 && helmetMats[lod]!=null)
                r.sharedMaterials=helmetMats[lod];
            else r.sharedMaterial=name=="tag"?badgeMat:palettes[lod];
        }
        // N-02 includes all four KAP pads, bound to the existing chest mesh.
        // Keep the tighter bounds for every other part and validate before allocation.
        static bool ValidSize(string id, int n, int m) =>
            n >= 3 && n <= (id == "chest" ? 305000 : 115000) &&
            m >= 3 && m <= (id == "chest" ? 1125000 : 450000) && m % 3 == 0;
        static void ReadMeshes(Stream stream, string[] labels, Dictionary<string,Mesh> meshes, int lod)
        {
            using (var f = new BinaryReader(stream))
            {
                if (f.ReadUInt32() != 0x34434f4e || f.ReadInt32() != labels.Length)
                    throw new InvalidDataException("NOCTURNE 4 header");
                var contacts = ReadContacts(labels, lod);
                for (int l = 0; l < labels.Length; l++)
                {
                    string label = Encoding.ASCII.GetString(f.ReadBytes(12)).TrimEnd('\0');
                    int n = f.ReadInt32(), m = f.ReadInt32();
                    if (label != labels[l] || !ValidSize(label, n, m) || meshes.ContainsKey(label))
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
                    var contact = ContactUV(contacts?[l], n, m, label);
                    mesh.uv2 = contact;
                    mesh.triangles = tri;
                    if (label=="helmet" && sights[lod]) SplitVisor(mesh,vertices,uv,tri);
                    mesh.RecalculateTangents();
                    mesh.RecalculateBounds();
                    Remember(label, vertices, normals, uv, tri, lod, contact);
                    mesh.UploadMeshData(true);
                }
                if (f.BaseStream.Position != f.BaseStream.Length)
                    throw new InvalidDataException("Trailing data");
            }
        }
        static void DropLevel(int level)
        {
            foreach(var m in banks[level].Values) if(m) {keys.Remove(m); U.Destroy(m);}
            banks[level].Clear();
            if(palettes[level]) U.Destroy(palettes[level]);
            palettes[level]=null;
            for(int i=0;i<3;i++)
            {
                if(maps[level,i]) U.Destroy(maps[level,i]);
                maps[level,i]=null;
            }
            helmetMats[level]=null;
        }
        internal static void Switch(GameObject part,int level)
        {
            if(!part)return;
            while(level>0 && !palettes[level]) --level;
            if(!part.TryGetComponent<MeshFilter>(out var filter))
            {
                if(part.TryGetComponent<HandLifetime>(out var glove))glove.SelectLevel(level);
                return;
            }
            var old=filter.sharedMesh;
            if(!old || !keys.TryGetValue(old,out var name) || !banks[level].TryGetValue(name,out var mesh) || mesh==old)return;
            filter.sharedMesh=mesh;
            Apply(part,mesh,name,level);
        }
        public static void Clear()
        {
            for(int i=1;i<4;i++) DropLevel(i);
            keys.Clear();
            ClearVisor();
            if (contactRamp) U.Destroy(contactRamp);
            contactRamp = null;
            palettes[0]=null;
            helmetMats[0]=null;
            loadedLevels=0;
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

    // Only confirmed NOC actors. Keep display windows, the local player and first-person hands at full detail.
    internal sealed class GearDetail
    {
        int level;
        float next, previousZoom=1;
        bool extended;
        GameObject lastOptic;
        internal void Reset(){level=0;next=0;lastOptic=null;previousZoom=1;extended=false;}
        // Hysteresis on squared distances, direct jumps on teleports.
        // Leave inspect views, first person and the local character on LOD0.
        internal static int Select(int current,float squared,bool extended=false)
        {
            if(!(squared>=0) || float.IsInfinity(squared)) return 0;
            int far = extended ? (current==3 ? 156 : 180) : (current==3 ? 130 : 150);
            int mid = extended ? (current>=2 ? 66 : 78) : (current>=2 ? 50 : 60);
            int near = extended ? (current>=1 ? 24 : 30) : (current>=1 ? 20 : 25);
            if(squared>=far*far) return 3;
            if(squared>=mid*mid) return 2;
            if(squared>=near*near) return 1;
            return 0;
        }
        internal void Update(EFT.PlayerBody body,List<GameObject> pieces,GameObject optic)
        {
            float now=Time.unscaledTime;
            if(now>=next || now<next-.13f)
            {
                next=now+.10f;
                float squared=Plugin.DistanceSquared(body,out var zoom);
                if (!(zoom>=1) || float.IsInfinity(zoom)) zoom=1;
                // A new view starts at its true distance. Don't inherit the old
                // hysteresis band when the user lifts a scope or changes preset.
                bool profile=Plugin.ExtendedLod;
                bool reset=profile!=extended || (zoom>1)!=(previousZoom>1) ||
                    zoom>previousZoom*1.25f || previousZoom>zoom*1.25f;
                int value=Select(reset ? 0 : level,squared/(zoom*zoom),profile);
                extended=profile;
                previousZoom=zoom;
                if(value!=level)
                {
                    foreach(var part in pieces) Gallery.Switch(part,value);
                    Gallery.Switch(optic,value);
                    level=value;
                }
            }
            if(optic && !ReferenceEquals(optic,lastOptic))Gallery.Switch(optic,level);
            lastOptic=optic;
        }
    }
}
