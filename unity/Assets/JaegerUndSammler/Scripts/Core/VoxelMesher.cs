// Greedy mesher: merges neighbouring visible voxel faces of the same colour
// into large quads. Only faces with an empty (or seasonally transparent)
// neighbour are emitted.
using System;

namespace JaegerUndSammler.Core
{
    public struct MesherOptions
    {
        /// <summary>Margin in X/Z that only hides faces but emits none (chunk neighbours).</summary>
        public int PaddingXZ;
        /// <summary>Skip downward faces on the bottom layer (terrain).</summary>
        public bool SkipBottom;
        /// <summary>Offset in world units after scaling.</summary>
        public Vec3 Offset;
        /// <summary>Bitmask of the cutout groups to emit (bit 0 = solid, 1-3 = foliage/grass/flowers, 4 = water). 0 = all except water.</summary>
        public int GroupMask;

        public const int Solid = 1, Cutout = 2 | 4 | 8, Water = 16, AllButWater = Solid | Cutout;

        public static MesherOptions Default => new MesherOptions { GroupMask = AllButWater };
    }

    public static class VoxelMesher
    {
        public static MeshData Build(VoxelGrid g) => Build(g, MesherOptions.Default, new MeshData());

        public static MeshData Build(VoxelGrid g, MesherOptions opt, MeshData output)
        {
            var groups = VoxelPalette.CutoutGroup;
            int[] dims = { g.SX, g.SY, g.SZ };
            float s = g.VoxelSize;
            var pivot = g.Pivot;
            int pad = opt.PaddingXZ;
            int mask_ = opt.GroupMask == 0 ? MesherOptions.AllButWater : opt.GroupMask;

            for (int d = 0; d < 3; d++)
            {
                int u = (d + 1) % 3, v = (d + 2) % 3;
                int du = dims[u], dv = dims[v];
                var mask = new byte[du * dv];
                var pos = new int[3];
                var q = new int[3]; q[d] = 1;

                for (int dir = -1; dir <= 1; dir += 2)
                {
                    for (int slice = 0; slice < dims[d]; slice++)
                    {
                        // Fill mask: face of voxel 'slice' in direction 'dir'.
                        Array.Clear(mask, 0, mask.Length);
                        bool any = false;
                        for (int b = 0; b < dv; b++)
                            for (int a = 0; a < du; a++)
                            {
                                pos[d] = slice; pos[u] = a; pos[v] = b;
                                int x = pos[0], y = pos[1], z = pos[2];
                                if (pad > 0 && (x < pad || z < pad || x >= g.SX - pad || z >= g.SZ - pad)) continue;
                                byte self = g.Data[g.Index(x, y, z)];
                                if (self == 0) continue;
                                int grp = groups[self];
                                if ((mask_ & (1 << grp)) == 0) continue;
                                if (opt.SkipBottom && d == 1 && dir < 0 && y == 0) continue;
                                int nx = x + q[0] * dir, ny = y + q[1] * dir, nz = z + q[2] * dir;
                                byte nb = g.Get(nx, ny, nz);
                                if (nb != 0)
                                {
                                    int ng = groups[nb];
                                    if (ng == 0 || ng == grp) continue;
                                }
                                mask[a + b * du] = self;
                                any = true;
                            }
                        if (!any) continue;

                        // Greedy merge over the mask.
                        for (int b = 0; b < dv; b++)
                        {
                            for (int a = 0; a < du;)
                            {
                                byte c = mask[a + b * du];
                                if (c == 0) { a++; continue; }
                                int w = 1;
                                while (a + w < du && mask[a + w + b * du] == c) w++;
                                int h = 1;
                                bool done = false;
                                while (b + h < dv)
                                {
                                    for (int k = 0; k < w; k++)
                                        if (mask[a + k + (b + h) * du] != c) { done = true; break; }
                                    if (done) break;
                                    h++;
                                }
                                for (int hh = 0; hh < h; hh++)
                                    for (int k = 0; k < w; k++) mask[a + k + (b + hh) * du] = 0;

                                // Quad in voxel coordinates.
                                var p0 = new float[3];
                                p0[d] = slice + (dir > 0 ? 1 : 0);
                                p0[u] = a; p0[v] = b;
                                var e1 = new float[3]; e1[u] = w;
                                var e2 = new float[3]; e2[v] = h;
                                var n = new float[3]; n[d] = dir;

                                var P0 = new Vec3((p0[0] - pivot.x) * s, (p0[1] - pivot.y) * s, (p0[2] - pivot.z) * s) + opt.Offset;
                                var DU = new Vec3(e1[0] * s, e1[1] * s, e1[2] * s);
                                var DV = new Vec3(e2[0] * s, e2[1] * s, e2[2] * s);
                                output.AddQuad(P0, DU, DV, new Vec3(n[0], n[1], n[2]), c);
                                a += w;
                            }
                        }
                    }
                }
            }
            return output;
        }
    }
}
