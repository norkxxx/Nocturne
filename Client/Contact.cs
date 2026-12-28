using System;
using System.IO;
using System.Text;
using UnityEngine;
using U = UnityEngine.Object;

namespace Nocturne
{
    internal static partial class Gallery
    {
        // Per-vertex self-occlusion. Never bake one removable item onto a neighbour.
        sealed class Cavity
        {
            internal byte[] Values;
            internal int IndexCount;
        }

        static Cavity[] ReadContacts(string[] order, int lod)
        {
            try
            {
                using (var f = new BinaryReader(Resource(lod, "contact")))
                {
                    if (f.ReadUInt32() != 0x31414f4e || f.ReadInt32() != lod || f.ReadInt32() != order.Length)
                        throw new InvalidDataException("NOA1 header");
                    var contacts = new Cavity[order.Length];
                    for (int i = 0; i < order.Length; ++i)
                    {
                        string id = Encoding.ASCII.GetString(f.ReadBytes(12)).TrimEnd('\0');
                        int n = f.ReadInt32(), m = f.ReadInt32();
                        if (id != order[i] || !ValidSize(id, n, m))
                            throw new InvalidDataException(order[i]);
                        var bytes = f.ReadBytes(n);
                        if (bytes.Length != n) throw new EndOfStreamException(id);
                        contacts[i] = new Cavity { Values = bytes, IndexCount = m };
                    }
                    if (f.BaseStream.ReadByte() != -1) throw new InvalidDataException("Trailing data");
                    return contacts;
                }
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException)
            {
                Debug.LogWarning("NOC / LOD" + lod + " contact map skipped: " + ex.Message);
                return null;
            }
        }

        static Vector2[] ContactUV(Cavity data, int n, int m, string id)
        {
            var uv = new Vector2[n];
            if (data == null) return uv;
            if (data.Values.Length != n || data.IndexCount != m)
            {
                Debug.LogWarning("NOC / stale contact data for " + id);
                return uv;
            }
            for (int i = 0; i < n; ++i) uv[i] = new Vector2((.5f + data.Values[i]) / 256f, .5f);
            return uv;
        }

        // Standard reads detail albedo from UV1. Neutral grey for open areas.
        // One sRGB ramp for all four levels. There are no per-actor textures.
        static Texture2D contactRamp;
        static Texture2D BuildRamp()
        {
            var pixels = new byte[256 * 2 * 4];
            for (int i = 0; i < 512; i++)
            {
                double d = (i & 255) / 255.0;
                var value = (byte)Math.Round(127.5 * Math.Pow(1 - .60 * d, 1 / 2.2));
                int pos = i * 4;
                pixels[pos] = pixels[pos + 1] = pixels[pos + 2] = value;
                pixels[pos + 3] = 255;
            }
            var tex = new Texture2D(256, 2, TextureFormat.RGBA32, false, false) {
                name = "NOC / contact", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            try
            {
                tex.SetPixelData<byte>(pixels, 0, 0);
                tex.Apply(false, true);
                return tex;
            }
            catch { U.Destroy(tex); throw; }
        }

        static void BindContact(Material material, Texture2D packed)
        {
            if (material.shader.name != "Standard") return;
            try
            {
                if (packed && material.HasProperty("_OcclusionMap"))
                {
                    material.SetTexture("_OcclusionMap", packed);
                    material.SetFloat("_OcclusionStrength", .78f);
                }
                if (!material.HasProperty("_DetailAlbedoMap") || !material.HasProperty("_UVSec")) return;
                if (!contactRamp) contactRamp = BuildRamp();
                material.SetFloat("_UVSec", 1f);
                material.SetTexture("_DetailAlbedoMap", contactRamp);
                material.EnableKeyword("_DETAIL_MULX2");
            }
            catch (Exception ex) when (ex is UnityException || ex is ArgumentException)
            {
                Debug.LogWarning("NOC / detail shading unavailable: " + ex.Message);
            }
        }
    }
}
