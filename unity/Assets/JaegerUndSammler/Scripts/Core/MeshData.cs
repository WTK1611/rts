// Engine-independent mesh: positions, normals, palette UVs, triangles.
// Unity converts it in VoxelMeshUtil.ToMesh; the preview tool writes it as JSON.
using System;
using System.Collections.Generic;

namespace JaegerUndSammler.Core
{
    public sealed class MeshData
    {
        public readonly List<Vec3> Positions = new List<Vec3>();
        public readonly List<Vec3> Normals = new List<Vec3>();
        public readonly List<Vec2> UVs = new List<Vec2>();
        public readonly List<int> Indices = new List<int>();

        public int VertexCount => Positions.Count;
        public int QuadCount => Indices.Count / 6;
        public bool IsEmpty => Positions.Count == 0;

        public void Clear()
        {
            Positions.Clear(); Normals.Clear(); UVs.Clear(); Indices.Clear();
        }

        /// <summary>
        /// Adds a quad (p0, p0+du, p0+du+dv, p0+dv). The winding order is chosen so that
        /// the front face points along 'normal' (Unity: clockwise = front side).
        /// </summary>
        public void AddQuad(Vec3 p0, Vec3 du, Vec3 dv, Vec3 normal, byte color)
        {
            int b = Positions.Count;
            Positions.Add(p0);
            Positions.Add(p0 + du);
            Positions.Add(p0 + du + dv);
            Positions.Add(p0 + dv);
            var uv = VoxelPalette.UV(color);
            for (int k = 0; k < 4; k++) { Normals.Add(normal); UVs.Add(uv); }
            // Cross(b-a, c-a) in Unity points to the visible side for clockwise triangles.
            bool flip = Vec3.Dot(Vec3.Cross(du, du + dv), normal) < 0;
            if (!flip)
            {
                Indices.Add(b); Indices.Add(b + 1); Indices.Add(b + 2);
                Indices.Add(b); Indices.Add(b + 2); Indices.Add(b + 3);
            }
            else
            {
                Indices.Add(b); Indices.Add(b + 2); Indices.Add(b + 1);
                Indices.Add(b); Indices.Add(b + 3); Indices.Add(b + 2);
            }
        }

        /// <summary>Appends another mesh: rotated by rot90 x 90 degrees around Y, scaled, then translated.</summary>
        public void Append(MeshData src, Vec3 offset, int rot90 = 0, float scale = 1f)
        {
            int b = Positions.Count;
            rot90 = ((rot90 % 4) + 4) % 4;
            for (int i = 0; i < src.Positions.Count; i++)
            {
                Positions.Add(RotY(src.Positions[i], rot90) * scale + offset);
                Normals.Add(RotY(src.Normals[i], rot90));
                UVs.Add(src.UVs[i]);
            }
            foreach (var idx in src.Indices) Indices.Add(idx + b);
        }

        public static Vec3 RotY(Vec3 p, int rot90)
        {
            switch (rot90)
            {
                case 1: return new Vec3(p.z, p.y, -p.x);
                case 2: return new Vec3(-p.x, p.y, -p.z);
                case 3: return new Vec3(-p.z, p.y, p.x);
                default: return p;
            }
        }

        public void GetBounds(out Vec3 min, out Vec3 max)
        {
            min = new Vec3(float.MaxValue, float.MaxValue, float.MaxValue);
            max = new Vec3(float.MinValue, float.MinValue, float.MinValue);
            foreach (var p in Positions)
            {
                min = new Vec3(Math.Min(min.x, p.x), Math.Min(min.y, p.y), Math.Min(min.z, p.z));
                max = new Vec3(Math.Max(max.x, p.x), Math.Max(max.y, p.y), Math.Max(max.z, p.z));
            }
            if (Positions.Count == 0) { min = Vec3.Zero; max = Vec3.Zero; }
        }
    }
}
