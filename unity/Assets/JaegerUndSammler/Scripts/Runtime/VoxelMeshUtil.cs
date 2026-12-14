using System.Collections.Generic;
using JaegerUndSammler.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace JaegerUndSammler
{
    /// <summary>Converts engine-independent MeshData into Unity meshes.</summary>
    public static class VoxelMeshUtil
    {
        static readonly List<Vector3> tmpV = new List<Vector3>();
        static readonly List<Vector3> tmpN = new List<Vector3>();
        static readonly List<Vector2> tmpUV = new List<Vector2>();
        static readonly Dictionary<MeshData, Mesh> shared = new Dictionary<MeshData, Mesh>();

        public static Mesh ToMesh(MeshData d, string name, Mesh reuse = null) => ToMesh(new[] { d }, name, reuse);

        /// <summary>Multiple MeshData as submeshes (e.g. [solid, cutout] -> 2 materials).</summary>
        public static Mesh ToMesh(MeshData[] parts, string name, Mesh reuse = null)
        {
            var m = reuse != null ? reuse : new Mesh();
            m.Clear();
            m.name = name;
            int total = 0;
            foreach (var p in parts) total += p.VertexCount;
            m.indexFormat = total > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;

            tmpV.Clear(); tmpN.Clear(); tmpUV.Clear();
            foreach (var p in parts)
            {
                for (int i = 0; i < p.Positions.Count; i++)
                {
                    var v = p.Positions[i]; var n = p.Normals[i]; var uv = p.UVs[i];
                    tmpV.Add(new Vector3(v.x, v.y, v.z));
                    tmpN.Add(new Vector3(n.x, n.y, n.z));
                    tmpUV.Add(new Vector2(uv.x, uv.y));
                }
            }
            m.SetVertices(tmpV);
            m.SetNormals(tmpN);
            m.SetUVs(0, tmpUV);
            m.subMeshCount = parts.Length;
            int baseVertex = 0;
            for (int s = 0; s < parts.Length; s++)
            {
                m.SetTriangles(parts[s].Indices, s, false, baseVertex);
                baseVertex += parts[s].VertexCount;
            }
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Unity mesh per MeshData, cached once (for figure parts and models).</summary>
        public static Mesh Shared(MeshData d, string name)
        {
            if (shared.TryGetValue(d, out var m) && m != null) return m;
            m = ToMesh(d, name);
            m.UploadMeshData(false);
            shared[d] = m;
            return m;
        }

        public static Mesh Shared(ModelMesh model, string name)
        {
            if (shared.TryGetValue(model.Solid, out var m) && m != null) return m;
            m = ToMesh(new[] { model.Solid, model.Cutout }, name);
            shared[model.Solid] = m;
            return m;
        }

        public static Vector3 V(Vec3 v) => new Vector3(v.x, v.y, v.z);
    }
}
