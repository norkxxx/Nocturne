using System;
using System.Collections.Generic;
using UnityEngine;
using U = UnityEngine.Object;
namespace Nocturne
{
    // One skin per hand. Each shell has a single bone influence, so hard plates cannot stretch.
    internal static partial class Gallery
    {
        sealed class HandData
        {
            internal Vector3[] positions, normals;
            internal Vector2[] uv, contact;
            internal int[] indices;
        }
        static readonly string[] segments = { "glove","thumbbase","thumbmid","thumbtip",
            "proximal","middle","tip","proximal","middle","tip","proximal","middle","tip","proximal","middle","tip" };
        static readonly Dictionary<string, HandData>[] handLevels =
        {
            new Dictionary<string, HandData>(), new Dictionary<string, HandData>(),
            new Dictionary<string, HandData>(), new Dictionary<string, HandData>()
        };
        static readonly Mesh[] handTemplates = new Mesh[4];
        static void Remember(string id, Vector3[] vertices, Vector3[] normals, Vector2[] uv, int[] indices, int lod, Vector2[] contact)
        {
            if (Array.IndexOf(segments, id) >= 0)
                handLevels[lod][id] = new HandData { positions = vertices, normals = normals, uv = uv, contact = contact, indices = indices };
        }
        static void ClearHands()
        {
            for (int i=0; i<handLevels.Length; i++)
            {
                handLevels[i].Clear();
                if (handTemplates[i]) U.Destroy(handTemplates[i]);
                handTemplates[i]=null;
            }
        }
        static Mesh Template(int level)
        {
            var hands=handLevels[level];
            var handBase=handTemplates[level];
            if (handBase) return handBase;
            var points = new List<Vector3>(33000);
            var normals = new List<Vector3>(33000);
            var uv = new List<Vector2>(33000);
            var contact = new List<Vector2>(33000);
            var triangles = new List<int>(83000);
            var weights = new List<BoneWeight>(33000);
            var initial = new Matrix4x4[segments.Length];
            for (int i = 0; i < segments.Length; i++)
            {
                var chunk = hands[segments[i]];
                int offset = points.Count;
                points.AddRange(chunk.positions);
                normals.AddRange(chunk.normals);
                uv.AddRange(chunk.uv);
                contact.AddRange(chunk.contact);
                foreach (int index in chunk.indices) triangles.Add(index + offset);
                for (int j = 0; j < chunk.positions.Length; j++)
                    weights.Add(new BoneWeight { boneIndex0 = i, weight0 = 1f });
                initial[i] = Matrix4x4.identity;
            }
            if (points.Count >= 65535) throw new InvalidOperationException("NOC hand index limit");
            var mesh = new Mesh { name = "NOC / phalanges" };
            try
            {
                mesh.SetVertices(points);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uv);
                mesh.SetUVs(1, contact);
                mesh.SetTriangles(triangles, 0);
                mesh.bindposes = initial;
                mesh.boneWeights = weights.ToArray();
                mesh.RecalculateTangents();
                mesh.bounds = new Bounds(Vector3.zero, Vector3.one * .55f);
                handTemplates[level] = mesh;
                return mesh;
            }
            catch { U.Destroy(mesh); throw; }
        }
        static Mesh Skin(int level, Matrix4x4[] poses, int missing)
        {
            var hands=handLevels[level];
            var mesh=U.Instantiate(Template(level));
            try
            {
                // In mesh coordinates every rigid section starts at its own pivot.
                // joint.localToWorldMatrix * pose maps that section to the current hand.
                if (missing != 0)
                {
                    var indices = new List<int>();
                    int offset = 0;
                    for (int i=0; i<segments.Length; i++)
                    {
                        var section=hands[segments[i]];
                        if (i==0 || (missing & (1 << ((i-1)/3)))==0)
                            foreach (int tri in section.indices) indices.Add(offset+tri);
                        offset+=section.positions.Length;
                    }
                    mesh.SetTriangles(indices,0,false);
                }
                mesh.bindposes = poses;
                mesh.UploadMeshData(true);
                return mesh;
            }
            catch { U.Destroy(mesh); throw; }
        }
        internal static GameObject Hand(Transform palm, Transform[] joints, Matrix4x4[] poses, int layer, bool first, int missing)
        {
            var choices=new Mesh[4];
            GameObject go=null;
            try
            {
                choices[0]=Skin(0,poses,missing);
                if (!first)
                    for (int level=1; level<choices.Length; level++)
                    {
                        if (!Palette(level)) continue;
                        try { choices[level]=Skin(level,poses,missing); }
                        catch(Exception e) { Debug.LogWarning("NOC / glove LOD"+level+" unavailable: "+e.Message); }
                    }
                go = new GameObject("NOC / articulated glove", typeof(SkinnedMeshRenderer));
                go.layer = layer;
                go.transform.SetParent(palm, false);
                var r = go.GetComponent<SkinnedMeshRenderer>();
                r.rootBone = palm;
                r.bones = joints;
                r.sharedMaterial = surface;
                r.sharedMesh = choices[0];
                r.localBounds = new Bounds(Vector3.zero, Vector3.one * .55f);
                r.updateWhenOffscreen = first;
                if (first) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                go.AddComponent<HandLifetime>().Owned = choices;
                return go;
            }
            catch
            {
                if (go) U.Destroy(go);
                foreach(var m in choices) if(m) U.Destroy(m);
                throw;
            }
        }
    }
    public sealed class HandLifetime : MonoBehaviour
    {
        internal Mesh[] Owned;
        internal void SelectLevel(int level)
        {
            if (Owned==null) return;
            while(level>0 && !Owned[level]) level--;
            var r=GetComponent<SkinnedMeshRenderer>();
            if (!r || !Owned[level]) return;
            r.sharedMesh=Owned[level];
            r.sharedMaterial=Gallery.Palette(level);
        }
        void OnDestroy()
        {
            if (Owned!=null) foreach(var mesh in Owned) if(mesh) Destroy(mesh);
            Owned=null;
        }
    }
}
