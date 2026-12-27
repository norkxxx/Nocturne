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
            internal Vector2[] uv;
            internal int[] indices;
        }
        static readonly string[] segments = { "glove","thumbbase","thumbmid","thumbtip",
            "proximal","middle","tip","proximal","middle","tip","proximal","middle","tip","proximal","middle","tip" };
        static readonly Dictionary<string, HandData> hands = new Dictionary<string, HandData>();
        static Mesh handBase;
        static void Remember(string id, Vector3[] vertices, Vector3[] normals, Vector2[] uv, int[] indices)
        {
            if (Array.IndexOf(segments, id) >= 0)
                hands[id] = new HandData { positions = vertices, normals = normals, uv = uv, indices = indices };
        }
        static void ClearHands()
        {
            hands.Clear();
            if (handBase) U.Destroy(handBase);
            handBase = null;
        }
        static Mesh Template()
        {
            if (handBase) return handBase;
            var points = new List<Vector3>(33000);
            var normals = new List<Vector3>(33000);
            var uv = new List<Vector2>(33000);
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
                mesh.SetTriangles(triangles, 0);
                mesh.bindposes = initial;
                mesh.boneWeights = weights.ToArray();
                mesh.RecalculateTangents();
                mesh.bounds = new Bounds(Vector3.zero, Vector3.one * .55f);
                handBase = mesh;
                return mesh;
            }
            catch { U.Destroy(mesh); throw; }
        }
        internal static GameObject Hand(Transform palm, Transform[] joints, Matrix4x4[] poses, int layer, bool first, int missing)
        {
            var mesh = U.Instantiate(Template());
            GameObject go = null;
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
                go = new GameObject("NOC / articulated glove", typeof(SkinnedMeshRenderer));
                go.layer = layer;
                go.transform.SetParent(palm, false);
                var r = go.GetComponent<SkinnedMeshRenderer>();
                r.rootBone = palm;
                r.bones = joints;
                r.sharedMaterial = surface;
                r.sharedMesh = mesh;
                r.localBounds = new Bounds(Vector3.zero, Vector3.one * .55f);
                r.updateWhenOffscreen = first;
                if (first) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                go.AddComponent<HandLifetime>().Owned = mesh;
                return go;
            }
            catch { if (go) U.Destroy(go); U.Destroy(mesh); throw; }
        }
    }
    public sealed class HandLifetime : MonoBehaviour
    {
        internal Mesh Owned;
        void OnDestroy() { if (Owned) Destroy(Owned); }
    }
}
