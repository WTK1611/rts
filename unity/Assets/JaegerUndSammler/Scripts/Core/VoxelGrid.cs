// Voxel grid with simple shape operations (box, ellipsoid, cylinder, cone, line).
// Coordinates are voxel units; a voxel (x,y,z) occupies [x,x+1)x[y,y+1)x[z,z+1).
using System;

namespace JaegerUndSammler.Core
{
    public sealed class VoxelGrid
    {
        public readonly int SX, SY, SZ;
        public readonly byte[] Data;

        /// <summary>Edge length of a voxel in world units (Unity metres; 1 tile = 1 m).</summary>
        public float VoxelSize = 1f / 16f;

        /// <summary>Pivot in voxel coordinates; it lands at the local origin of the mesh.</summary>
        public Vec3 Pivot;

        public VoxelGrid(int sx, int sy, int sz, float voxelSize = 1f / 16f)
        {
            SX = sx; SY = sy; SZ = sz;
            Data = new byte[sx * sy * sz];
            VoxelSize = voxelSize;
            Pivot = new Vec3(sx * 0.5f, 0, sz * 0.5f);
        }

        public int Index(int x, int y, int z) => x + SX * (z + SZ * y);
        public bool InBounds(int x, int y, int z) => x >= 0 && y >= 0 && z >= 0 && x < SX && y < SY && z < SZ;

        public byte Get(int x, int y, int z) => InBounds(x, y, z) ? Data[Index(x, y, z)] : (byte)0;

        public void Set(int x, int y, int z, byte c)
        {
            if (InBounds(x, y, z)) Data[Index(x, y, z)] = c;
        }

        public void SetIfEmpty(int x, int y, int z, byte c)
        {
            if (InBounds(x, y, z) && Data[Index(x, y, z)] == 0) Data[Index(x, y, z)] = c;
        }

        public void Clear() => Array.Clear(Data, 0, Data.Length);

        // ------------------------------------------------------------ shapes

        public void Box(int x0, int y0, int z0, int x1, int y1, int z1, byte c)
        {
            if (x0 > x1) (x0, x1) = (x1, x0);
            if (y0 > y1) (y0, y1) = (y1, y0);
            if (z0 > z1) (z0, z1) = (z1, z0);
            for (int y = Math.Max(0, y0); y <= Math.Min(SY - 1, y1); y++)
                for (int z = Math.Max(0, z0); z <= Math.Min(SZ - 1, z1); z++)
                    for (int x = Math.Max(0, x0); x <= Math.Min(SX - 1, x1); x++)
                        Data[Index(x, y, z)] = c;
        }

        /// <summary>Ellipsoid around (cx,cy,cz) (voxel centres). Optional colour picker per voxel.</summary>
        public void Ellipsoid(float cx, float cy, float cz, float rx, float ry, float rz, byte c,
            Func<int, int, int, byte> pick = null, bool onlyEmpty = false)
        {
            int x0 = (int)Math.Floor(cx - rx), x1 = (int)Math.Ceiling(cx + rx);
            int y0 = (int)Math.Floor(cy - ry), y1 = (int)Math.Ceiling(cy + ry);
            int z0 = (int)Math.Floor(cz - rz), z1 = (int)Math.Ceiling(cz + rz);
            for (int y = y0; y <= y1; y++)
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry, dz = (z + 0.5f - cz) / rz;
                        if (dx * dx + dy * dy + dz * dz > 1f) continue;
                        if (!InBounds(x, y, z)) continue;
                        if (onlyEmpty && Data[Index(x, y, z)] != 0) continue;
                        Data[Index(x, y, z)] = pick != null ? pick(x, y, z) : c;
                    }
        }

        /// <summary>Vertical cylinder with radius r from y0..y1 (inclusive).</summary>
        public void Cylinder(float cx, float cz, float r, int y0, int y1, byte c, Func<int, int, int, byte> pick = null)
        {
            int x0 = (int)Math.Floor(cx - r), x1 = (int)Math.Ceiling(cx + r);
            int z0 = (int)Math.Floor(cz - r), z1 = (int)Math.Ceiling(cz + r);
            for (int y = y0; y <= y1; y++)
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float dx = x + 0.5f - cx, dz = z + 0.5f - cz;
                        if (dx * dx + dz * dz > r * r) continue;
                        Set(x, y, z, pick != null ? pick(x, y, z) : c);
                    }
        }

        /// <summary>Vertical cone/frustum: radius r0 at y0 down to r1 at y1.</summary>
        public void Cone(float cx, float cz, int y0, int y1, float r0, float r1, byte c, Func<int, int, int, byte> pick = null)
        {
            for (int y = y0; y <= y1; y++)
            {
                float t = y1 == y0 ? 0 : (float)(y - y0) / (y1 - y0);
                float r = r0 + (r1 - r0) * t;
                if (r < 0.35f) r = 0.35f;
                Cylinder(cx, cz, r, y, y, c, pick);
            }
        }

        /// <summary>Thick line between two points (voxel coordinates).</summary>
        public void Line(Vec3 a, Vec3 b, float radius, byte c)
        {
            var d = b - a;
            float len = (float)Math.Sqrt(Vec3.Dot(d, d));
            int steps = Math.Max(1, (int)Math.Ceiling(len * 2));
            for (int s = 0; s <= steps; s++)
            {
                var p = a + d * ((float)s / steps);
                if (radius <= 0.5f) Set((int)Math.Floor(p.x), (int)Math.Floor(p.y), (int)Math.Floor(p.z), c);
                else Ellipsoid(p.x, p.y, p.z, radius, radius, radius, c);
            }
        }

        /// <summary>Replace colour 'from' with random variants (deterministic).</summary>
        public void Jitter(Rng rng, byte from, byte[] variants, float chance)
        {
            for (int i = 0; i < Data.Length; i++)
                if (Data[i] == from && rng.Chance(chance)) Data[i] = variants[rng.Range(0, variants.Length)];
        }

        /// <summary>Paint voxels of colour 'from' whose top neighbour is empty (e.g. snow, moss).</summary>
        public void PaintTops(byte from, byte to, Rng rng = null, float chance = 1f)
        {
            for (int y = SY - 1; y >= 0; y--)
                for (int z = 0; z < SZ; z++)
                    for (int x = 0; x < SX; x++)
                    {
                        int i = Index(x, y, z);
                        if (Data[i] != from) continue;
                        if (y + 1 < SY && Data[Index(x, y + 1, z)] != 0) continue;
                        if (rng != null && !rng.Chance(chance)) continue;
                        Data[i] = to;
                    }
        }

        public int CountSolid()
        {
            int n = 0;
            foreach (var b in Data) if (b != 0) n++;
            return n;
        }

        public float WorldHeight => SY * VoxelSize;

        /// <summary>Half resolution: each 2x2x2 block takes its most common colour (from 2 of 8 solid voxels on).</summary>
        public VoxelGrid Downsample2()
        {
            int nx = (SX + 1) / 2, ny = (SY + 1) / 2, nz = (SZ + 1) / 2;
            var g = new VoxelGrid(nx, ny, nz, VoxelSize * 2) { Pivot = new Vec3(Pivot.x / 2, Pivot.y / 2, Pivot.z / 2) };
            var cols = new byte[8];
            var counts = new int[8];
            for (int y = 0; y < ny; y++)
                for (int z = 0; z < nz; z++)
                    for (int x = 0; x < nx; x++)
                    {
                        int n = 0;
                        for (int k = 0; k < 8; k++)
                        {
                            byte c = Get(x * 2 + (k & 1), y * 2 + ((k >> 1) & 1), z * 2 + ((k >> 2) & 1));
                            if (c == 0) continue;
                            int f = 0;
                            while (f < n && cols[f] != c) f++;
                            if (f == n) { cols[n] = c; counts[n] = 0; n++; }
                            counts[f]++;
                        }
                        int total = 0, best = -1;
                        for (int f = 0; f < n; f++) { total += counts[f]; if (best < 0 || counts[f] > counts[best]) best = f; }
                        if (total >= 2) g.Data[g.Index(x, y, z)] = cols[best];
                    }
            return g;
        }
    }
}
