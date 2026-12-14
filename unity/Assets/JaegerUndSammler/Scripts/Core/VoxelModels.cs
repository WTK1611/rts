// Procedural voxel models for flora and objects. Every model is deterministic
// per (kind, variant); swapping in hand-made MagicaVoxel models (.vox) is possible
// via VoxLoader + ModelOverrides.
using System;
using System.Collections.Generic;

namespace JaegerUndSammler.Core
{
    public enum PropKind : byte
    {
        TreeDeciduous, TreeConifer, Sequoia, Bush, Stone, Mushroom, Herb, Cactus,
        GrassTuft, Flowers, DryGrass, Reeds, Pebbles,
        Volcano, Stonehenge, Steinkreis, Monolith,
        Campfire, Totem, Tent, LogPile, FlameSmall, FlameMid, FlameBig,
    }

    public sealed class ModelMesh
    {
        public MeshData Solid = new MeshData();
        public MeshData Cutout = new MeshData();
        /// <summary>Coarser version (voxels 2x as large) for distant/zoomed-out views.</summary>
        public MeshData SolidLod = new MeshData();
        public MeshData CutoutLod = new MeshData();
        public float Height;
        public VoxelGrid Grid;
    }

    public static class VoxelModels
    {
        static readonly Dictionary<(PropKind, int), ModelMesh> cache = new Dictionary<(PropKind, int), ModelMesh>();

        /// <summary>Optional: replaces procedural models (e.g. from .vox files).</summary>
        public static readonly Dictionary<(PropKind, int), VoxelGrid> Overrides = new Dictionary<(PropKind, int), VoxelGrid>();

        public static int Variants(PropKind k)
        {
            switch (k)
            {
                case PropKind.TreeDeciduous: case PropKind.TreeConifer: return 6;
                case PropKind.Sequoia: return 3;
                case PropKind.Bush: case PropKind.Stone: case PropKind.Cactus: case PropKind.GrassTuft:
                case PropKind.Flowers: case PropKind.DryGrass: return 4;
                case PropKind.Mushroom: case PropKind.Herb: case PropKind.Reeds: case PropKind.Pebbles: return 3;
                case PropKind.Volcano: return 2;
                case PropKind.Totem: return 10; // one per player colour
                case PropKind.FlameSmall: case PropKind.FlameMid: case PropKind.FlameBig: return 3;
                default: return 1;
            }
        }

        public static ModelMesh Get(PropKind k, int variant)
        {
            variant = MathX.Mod(variant, Variants(k));
            var key = (k, variant);
            lock (cache)
                if (cache.TryGetValue(key, out var m)) return m;
            VoxelGrid g;
            lock (Overrides) Overrides.TryGetValue(key, out g);
            g = g ?? BuildGrid(k, variant);
            var mm = new ModelMesh { Grid = g, Height = (g.SY - g.Pivot.y) * g.VoxelSize };
            // Props stand on the ground: the bottom faces of the lowest layer are never visible.
            bool grounded = g.Pivot.y <= 0.01f;
            VoxelMesher.Build(g, new MesherOptions { GroupMask = MesherOptions.Solid, SkipBottom = grounded }, mm.Solid);
            VoxelMesher.Build(g, new MesherOptions { GroupMask = MesherOptions.Cutout, SkipBottom = grounded }, mm.Cutout);
            var lod = g.Downsample2();
            VoxelMesher.Build(lod, new MesherOptions { GroupMask = MesherOptions.Solid, SkipBottom = grounded }, mm.SolidLod);
            VoxelMesher.Build(lod, new MesherOptions { GroupMask = MesherOptions.Cutout, SkipBottom = grounded }, mm.CutoutLod);
            lock (cache) cache[key] = mm;
            return mm;
        }

        public static void ClearCache() { lock (cache) cache.Clear(); }

        public static VoxelGrid BuildGrid(PropKind k, int v)
        {
            var r = new Rng(0x70de1, (int)k, v);
            switch (k)
            {
                case PropKind.TreeDeciduous: return Deciduous(r, v);
                case PropKind.TreeConifer: return Conifer(r, v);
                case PropKind.Sequoia: return Sequoia(r);
                case PropKind.Bush: return Bush(r);
                case PropKind.Stone: return Stone(r, v);
                case PropKind.Mushroom: return Mushrooms(r);
                case PropKind.Herb: return Herb(r);
                case PropKind.Cactus: return Cactus(r, v);
                case PropKind.GrassTuft: return Tuft(r, false);
                case PropKind.DryGrass: return Tuft(r, true);
                case PropKind.Flowers: return Flowers(r, v);
                case PropKind.Reeds: return Reeds(r);
                case PropKind.Pebbles: return Pebbles(r);
                case PropKind.Volcano: return Volcano(r);
                case PropKind.Stonehenge: return Stonehenge(r);
                case PropKind.Steinkreis: return Steinkreis(r);
                case PropKind.Monolith: return Monolith(r);
                case PropKind.Campfire: return Campfire(r);
                case PropKind.Totem: return Totem(r, v);
                case PropKind.Tent: return Tent(r);
                case PropKind.LogPile: return LogPile(r);
                case PropKind.FlameSmall: return Flame(r, 0);
                case PropKind.FlameMid: return Flame(r, 1);
                default: return Flame(r, 2);
            }
        }

        // ------------------------------------------------------------ helpers

        static bool IsSurface(VoxelGrid g, int x, int y, int z) =>
            g.Get(x + 1, y, z) == 0 || g.Get(x - 1, y, z) == 0 || g.Get(x, y + 1, z) == 0 ||
            g.Get(x, y - 1, z) == 0 || g.Get(x, y, z + 1) == 0 || g.Get(x, y, z - 1) == 0;

        /// <summary>Recolours surface voxels of the given colours randomly.</summary>
        static void Sprinkle(VoxelGrid g, Rng r, Func<byte, bool> match, float chance, params byte[] colors)
        {
            var hits = new List<int>();
            for (int y = 0; y < g.SY; y++)
                for (int z = 0; z < g.SZ; z++)
                    for (int x = 0; x < g.SX; x++)
                    {
                        byte c = g.Data[g.Index(x, y, z)];
                        if (c != 0 && match(c) && IsSurface(g, x, y, z) && r.Chance(chance)) hits.Add(g.Index(x, y, z));
                    }
            foreach (var i in hits) g.Data[i] = colors[r.Range(0, colors.Length)];
        }

        static Func<int, int, int, byte> Clustered(int seed, byte baseIdx, int count, int cluster = 2) =>
            (x, y, z) =>
            {
                uint h = WorldGen.Hash3(seed, x / cluster + 101 * (y / cluster), z / cluster);
                return (byte)(baseIdx + (int)(h % (uint)count));
            };

        // ------------------------------------------------------------ flora

        static VoxelGrid Deciduous(Rng r, int v)
        {
            const int S = 26;
            var g = new VoxelGrid(S, 32, S, 1f / 12f);
            int c = S / 2;
            int trunkH = r.Range(9, 13);
            // Trunk 2x2 with root flare.
            for (int y = 0; y < trunkH + 4; y++)
                for (int dx = 0; dx < 2; dx++)
                    for (int dz = 0; dz < 2; dz++)
                        g.Set(c - 1 + dx, y, c - 1 + dz, ((y + dx * 2 + dz) % 3 == 0) ? P.Bark2 : P.Bark);
            int[,] roots = { { -1, 0 }, { 2, 0 }, { 0, -1 }, { 0, 2 }, { -1, 1 }, { 2, 1 }, { 1, -1 }, { 1, 2 } };
            for (int k = 0; k < roots.GetLength(0); k++)
                if (r.Chance(0.6f)) g.Set(c - 1 + roots[k, 0], 0, c - 1 + roots[k, 1], P.BarkDark);

            // Branches (visible in winter).
            int nb = r.Range(3, 5);
            var tips = new List<Vec3>();
            for (int b = 0; b < nb; b++)
            {
                double ang = (b + r.Value * 0.6) / nb * Math.PI * 2;
                float len = r.Range(4f, 7f);
                var a = new Vec3(c, trunkH - r.Range(1, 4), c);
                var e = new Vec3(c + (float)Math.Cos(ang) * len, trunkH + r.Range(3f, 7f), c + (float)Math.Sin(ang) * len);
                g.Line(a, e, 0.5f, P.Bark);
                tips.Add(e);
                // Twigs
                var tw = e + new Vec3(r.Range(-2.5f, 2.5f), r.Range(1f, 3f), r.Range(-2.5f, 2.5f));
                g.Line(e, tw, 0.5f, P.Twig);
            }

            // Canopy: main blob + side blobs, leaves only in empty cells.
            int seed = (int)r.NextUInt();
            var leafPick = Clustered(seed, P.Leaf, 4, 4);
            float cy = trunkH + 6.5f;
            g.Ellipsoid(c, cy, c, r.Range(5.5f, 7f), r.Range(4.5f, 6f), r.Range(5.5f, 7f), P.Leaf, leafPick, onlyEmpty: true);
            foreach (var tp in tips)
                g.Ellipsoid(tp.x, tp.y + 0.5f, tp.z, r.Range(3f, 4.5f), r.Range(2.5f, 3.5f), r.Range(3f, 4.5f), P.Leaf, leafPick, onlyEmpty: true);
            // Blossoms/fruit (spring pink, otherwise leaf colour).
            Sprinkle(g, r, col => col >= P.Leaf && col <= P.Leaf + 3, 0.035f, P.Blossom);
            return g;
        }

        static VoxelGrid Conifer(Rng r, int v)
        {
            const int S = 18;
            int tiers = r.Range(3, 5);
            int H = 5 + tiers * 6 + 4;
            var g = new VoxelGrid(S, H, S, 1f / 12f);
            float c = S / 2f;
            g.Box((int)c - 1, 0, (int)c - 1, (int)c, H - 3, (int)c, P.Bark);
            float baseR = r.Range(6.5f, 8f);
            for (int t = 0; t < tiers; t++)
            {
                int y0 = 4 + t * 6;
                float r0 = baseR - t * (baseR - 2.5f) / tiers;
                byte col = t % 2 == 0 ? P.Conifer : P.Conifer2;
                // Radius changes only every 2 layers -> larger merged side faces.
                for (int y = y0; y <= y0 + 7; y++)
                {
                    float tt = (float)((y - y0) / 2 * 2) / 7f;
                    float rad = Math.Max(0.8f, r0 + (0.8f - r0) * tt);
                    g.Cylinder(c, c, rad, y, y, col);
                }
            }
            g.Cone(c, c, 4 + tiers * 6, H - 1, 2.2f, 0.4f, P.Conifer, null);
            // Snow / new growth on the upper sides of the tiers.
            g.PaintTops(P.Conifer, P.ConiferSnow);
            g.PaintTops(P.Conifer2, P.ConiferSnow);
            return g;
        }

        static VoxelGrid Sequoia(Rng r)
        {
            const int S = 32, H = 66;
            var g = new VoxelGrid(S, H, S, 1f / 12f);
            float c = S / 2f;
            Func<int, int, int, byte> bark = (x, y, z) => ((x + z) % 2 == 0) ? P.SequoiaBark : P.SequoiaBark2;
            g.Cone(c, c, 0, 3, 5f, 3.4f, P.SequoiaBark, bark);
            g.Cone(c, c, 3, H - 6, 3.4f, 1.4f, P.SequoiaBark, bark);
            var needle = (Func<int, int, int, byte>)((x, y, z) =>
                (WorldGen.Hash3(77, x / 4 + y / 3 * 13, z / 4) % 4 == 0) ? P.SequoiaNeedle2 : P.SequoiaNeedle);
            for (int y = 22; y < H - 6; y += 5)
            {
                float f = 1f - (y - 22) / 52f * 0.65f;
                int clumps = r.Range(3, 5);
                for (int k = 0; k < clumps; k++)
                {
                    double a = r.Value * Math.PI * 2;
                    float d = r.Range(3.5f, 6.5f) * f;
                    float px = c + (float)Math.Cos(a) * d, pz = c + (float)Math.Sin(a) * d;
                    g.Line(new Vec3(c, y - 1, c), new Vec3(px, y, pz), 0.5f, P.SequoiaBark2);
                    g.Ellipsoid(px, y + 0.5f, pz, 5f * f + 1.5f, 2.2f, 5f * f + 1.5f, P.SequoiaNeedle, needle, onlyEmpty: true);
                }
            }
            g.Cone(c, c, H - 8, H - 1, 3.2f, 0.5f, P.SequoiaNeedle, needle);
            g.PaintTops(P.SequoiaNeedle, P.SequoiaNeedle2);
            return g;
        }

        static VoxelGrid Bush(Rng r)
        {
            const int S = 16;
            var g = new VoxelGrid(S, 12, S, 1f / 16f);
            float c = S / 2f;
            for (int t = 0; t < 4; t++)
                g.Line(new Vec3(c, 0, c), new Vec3(c + r.Range(-4f, 4f), r.Range(4f, 8f), c + r.Range(-4f, 4f)), 0.5f, P.Twig);
            var pick = Clustered((int)r.NextUInt(), P.BushLeaf, 2, 3);
            g.Ellipsoid(c, 4.5f, c, r.Range(5f, 6.5f), 4.2f, r.Range(5f, 6.5f), P.BushLeaf, pick, onlyEmpty: true);
            for (int k = 0; k < 2; k++)
                g.Ellipsoid(c + r.Range(-3f, 3f), r.Range(5f, 7f), c + r.Range(-3f, 3f), 3.5f, 3f, 3.5f, P.BushLeaf, pick, onlyEmpty: true);
            Sprinkle(g, r, col => col == P.BushLeaf || col == P.BushLeaf2, 0.1f, P.Berry, P.Berry, P.BerryDark);
            return g;
        }

        static VoxelGrid Stone(Rng r, int v)
        {
            // 1/12 m voxels and colour patches of 3x2x3 voxels: reads as rock, meshes into few quads.
            const int S = 12;
            var g = new VoxelGrid(S, 9, S, 1f / 12f);
            float c = S / 2f;
            Func<int, int, int, byte> pick = (x, y, z) =>
            {
                uint h = WorldGen.Hash3(v + 5, x / 3 + (y / 2) * 7, z / 3);
                return h % 5 == 0 ? P.Stone3 : ((y / 2) % 2 == 0 ? P.Stone2 : P.Stone);
            };
            int n = v == 3 ? 1 : r.Range(2, 4);
            for (int k = 0; k < n; k++)
            {
                float rr = (k == 0 ? r.Range(4.5f, 6f) : r.Range(2.5f, 4f)) * 0.75f;
                float ox = k == 0 ? 0 : r.Range(-3f, 3f), oz = k == 0 ? 0 : r.Range(-3f, 3f);
                g.Ellipsoid(c + ox, rr * 0.55f, c + oz, rr, rr * (v == 3 ? 1.5f : 0.85f), rr * r.Range(0.8f, 1.1f), P.Stone, pick);
            }
            MossTops(g, v);
            return g;
        }

        /// <summary>Moss in coherent patches on top faces (instead of single noisy voxels).</summary>
        static void MossTops(VoxelGrid g, int seed)
        {
            for (int z = 0; z < g.SZ; z++)
                for (int x = 0; x < g.SX; x++)
                    for (int y = g.SY - 1; y >= 0; y--)
                    {
                        byte col = g.Get(x, y, z);
                        if (col == 0) continue;
                        if ((col == P.Stone || col == P.Stone2) && WorldGen.Hash3(seed + 77, x / 3, z / 3) % 3 == 0) g.Set(x, y, z, P.StoneMoss);
                        break;
                    }
        }

        static VoxelGrid Mushrooms(Rng r)
        {
            var g = new VoxelGrid(16, 12, 16, 1f / 24f);
            int n = r.Range(2, 5);
            for (int k = 0; k < n; k++)
            {
                float x = 8 + r.Range(-4.5f, 4.5f), z = 8 + r.Range(-4.5f, 4.5f);
                int h = r.Range(3, 7);
                float cr = r.Range(2.2f, 3.6f);
                g.Cylinder(x, z, 1.0f, 0, h, P.MushroomStem);
                g.Ellipsoid(x, h + 0.8f, z, cr, 1.8f, cr, P.MushroomCap);
                // Flat underside
                g.Cylinder(x, z, cr - 0.5f, h, h, P.MushroomStem);
            }
            Sprinkle(g, r, col => col == P.MushroomCap, 0.12f, P.MushroomDots);
            return g;
        }

        static VoxelGrid Herb(Rng r)
        {
            var g = new VoxelGrid(12, 11, 12, 1f / 20f);
            int n = r.Range(5, 8);
            for (int k = 0; k < n; k++)
            {
                var top = new Vec3(6 + r.Range(-4f, 4f), r.Range(5f, 9f), 6 + r.Range(-4f, 4f));
                g.Line(new Vec3(6, 0, 6), top, 0.5f, r.Chance(0.5f) ? P.Herb : P.Herb2);
                g.Ellipsoid(top.x, top.y - 1.5f, top.z, 1.6f, 1.2f, 1.6f, P.Herb2, null, onlyEmpty: true);
                g.Set((int)top.x, (int)top.y + 1, (int)top.z, P.HerbFlower);
                g.Set((int)top.x, (int)top.y, (int)top.z, P.HerbFlower);
            }
            return g;
        }

        static VoxelGrid Cactus(Rng r, int v)
        {
            if (v == 3)
            {
                var b = new VoxelGrid(12, 10, 12, 1f / 14f);
                Func<int, int, int, byte> rib = (x, y, z) => ((x + z) % 2 == 0) ? P.Cactus : P.Cactus2;
                b.Ellipsoid(6, 3.5f, 6, 4.5f, 4f, 4.5f, P.Cactus, rib);
                b.Set(6, 8, 6, P.CactusFlower); b.Set(5, 8, 6, P.CactusFlower); b.Set(6, 8, 5, P.CactusFlower);
                return b;
            }
            const int S = 16;
            int H = r.Range(16, 23);
            var g = new VoxelGrid(S, H + 3, S, 1f / 14f);
            float c = S / 2f;
            Func<int, int, int, byte> ribs = (x, y, z) => ((x + z) % 2 == 0) ? P.Cactus : P.Cactus2;
            g.Cylinder(c, c, 1.8f, 0, H, P.Cactus, ribs);
            g.Ellipsoid(c, H + 0.5f, c, 1.8f, 1.5f, 1.8f, P.Cactus, ribs);
            g.Set((int)c, H + 2, (int)c, P.CactusFlower);
            int arms = r.Range(1, 3);
            for (int a = 0; a < arms; a++)
            {
                int dir = a == 0 ? 1 : -1;
                bool alongX = r.Chance(0.5f);
                int ay = r.Range(H / 3, H * 2 / 3);
                int len = 4;
                for (int s = 1; s <= len; s++)
                {
                    int ax = alongX ? (int)c + dir * s : (int)c;
                    int az = alongX ? (int)c : (int)c + dir * s;
                    g.Box(ax - (alongX ? 0 : 1), ay, az - (alongX ? 1 : 0), ax, ay + 1, az, P.Cactus);
                }
                float tx = alongX ? c + dir * len : c, tz = alongX ? c : c + dir * len;
                int up = r.Range(4, 8);
                g.Cylinder(tx, tz, 1.3f, ay, ay + up, P.Cactus, ribs);
                g.Set((int)tx, ay + up + 1, (int)tz, P.CactusFlower);
            }
            return g;
        }

        static VoxelGrid Tuft(Rng r, bool dry)
        {
            // Few straight blades, one colour per tuft (plus an accent): ~20 quads instead of ~80.
            var g = new VoxelGrid(8, 7, 8, 1f / 16f);
            int n = r.Range(4, 7);
            byte main = dry ? P.DryGrass : (byte)(P.Grass + r.Range(0, 2));
            byte accent = dry ? (byte)(P.Savanne + 2) : (byte)(P.Grass + 2);
            for (int k = 0; k < n; k++)
            {
                int x = r.Range(1, 7), z = r.Range(1, 7), h = r.Range(2, 6);
                byte col = r.Chance(0.25f) ? accent : main;
                for (int y = 0; y < h; y++) g.Set(x, y, z, col);
                if (h >= 4 && r.Chance(0.35f)) g.Set(x + r.Range(-1, 2), h, z + r.Range(-1, 2), col);
            }
            return g;
        }

        static VoxelGrid Flowers(Rng r, int v)
        {
            var g = new VoxelGrid(9, 7, 9, 1f / 16f);
            byte[] heads = { P.FlowerRed, P.FlowerYellow, P.FlowerBlue, P.FlowerWhite };
            int n = r.Range(3, 7);
            for (int k = 0; k < n; k++)
            {
                int x = r.Range(2, 7), z = r.Range(2, 7), h = r.Range(2, 5);
                for (int y = 0; y < h; y++) g.Set(x, y, z, P.FlowerStem);
                byte col = heads[(v + (r.Chance(0.3f) ? 1 : 0)) % 4];
                g.Set(x, h, z, P.FlowerYellow == col ? P.FlowerRed : P.FlowerYellow);
                g.Set(x + 1, h, z, col); g.Set(x - 1, h, z, col); g.Set(x, h, z + 1, col); g.Set(x, h, z - 1, col);
            }
            return g;
        }

        static VoxelGrid Reeds(Rng r)
        {
            var g = new VoxelGrid(9, 16, 9, 1f / 16f);
            int n = r.Range(5, 9);
            for (int k = 0; k < n; k++)
            {
                int x = r.Range(1, 8), z = r.Range(1, 8), h = r.Range(8, 15);
                for (int y = 0; y < h; y++) g.Set(x, y, z, P.Reed);
                if (r.Chance(0.6f)) { g.Set(x, h, z, P.ReedTop); g.Set(x, h - 1, z, P.ReedTop); }
            }
            return g;
        }

        static VoxelGrid Pebbles(Rng r)
        {
            var g = new VoxelGrid(12, 3, 12, 1f / 16f);
            int n = r.Range(3, 6);
            for (int k = 0; k < n; k++)
            {
                float x = r.Range(2f, 10f), z = r.Range(2f, 10f);
                g.Ellipsoid(x, 0.4f, z, r.Range(1f, 2f), 1.1f, r.Range(1f, 2f), r.Chance(0.5f) ? P.Stone : P.Stone2);
            }
            return g;
        }

        // ------------------------------------------------------------ landmarks

        static VoxelGrid Volcano(Rng r)
        {
            const int S = 46, H = 34, sink = 8;
            var g = new VoxelGrid(S, H, S, 1f / 8f) { Pivot = new Vec3(S / 2f, sink, S / 2f) };
            float c = S / 2f;
            int top = H - 3;
            Func<int, int, int, byte> rock = (x, y, z) =>
            {
                uint h = WorldGen.Hash3(911, x / 2 + y * 37, z / 2);
                if (y > top - 8 && h % 3 == 0) return P.Ash;
                return h % 4 == 0 ? P.VolcanoRock2 : P.VolcanoRock;
            };
            g.Cone(c, c, 0, top, 22.5f, 6f, P.VolcanoRock, rock);
            // Crater with lava lake.
            g.Cylinder(c, c, 4.2f, top - 3, H - 1, 0);
            g.Cylinder(c, c, 4.4f, top - 4, top - 4, P.VolcanoLava);
            // Lava streams down the flanks.
            int streams = r.Range(2, 4);
            for (int s = 0; s < streams; s++)
            {
                double a = r.Value * Math.PI * 2;
                for (float t = 0; t <= 1f; t += 0.01f)
                {
                    double aa = a + Math.Sin(t * 9 + s) * 0.12;
                    float rad = 5.5f + 16f * t;
                    int x = (int)(c + Math.Cos(aa) * rad), z = (int)(c + Math.Sin(aa) * rad);
                    for (int w = -1; w <= 0; w++)
                        for (int y = H - 1; y >= 0; y--)
                        {
                            int xx = x + (Math.Abs(Math.Cos(aa)) < 0.7 ? w : 0), zz = z + (Math.Abs(Math.Cos(aa)) >= 0.7 ? w : 0);
                            byte col = g.Get(xx, y, zz);
                            if (col == 0) continue;
                            if (y < sink) break;
                            g.Set(xx, y, zz, P.VolcanoLava);
                            break;
                        }
                }
            }
            return g;
        }

        static void Upright(VoxelGrid g, float x, float z, int w, int h, int d, byte col)
        {
            int x0 = (int)Math.Round(x - w / 2f), z0 = (int)Math.Round(z - d / 2f);
            g.Box(x0, 0, z0, x0 + w - 1, h - 1, z0 + d - 1, col);
        }

        static VoxelGrid Stonehenge(Rng r)
        {
            const int S = 40;
            var g = new VoxelGrid(S, 16, S, 1f / 12f);
            float c = S / 2f, R = 14f;
            int n = 7;
            for (int k = 0; k < n; k++)
            {
                double a = (k + 0.15) / n * Math.PI * 2;
                double t = a + Math.PI / 2;
                float px = c + (float)Math.Cos(a) * R, pz = c + (float)Math.Sin(a) * R;
                float ox = (float)Math.Cos(t) * 2.6f, oz = (float)Math.Sin(t) * 2.6f;
                byte col = k % 2 == 0 ? P.Megalith : P.Megalith2;
                if (k == 4)
                {
                    // Fallen lintel
                    g.Line(new Vec3(px - ox * 1.3f, 1, pz - oz * 1.3f), new Vec3(px + ox * 1.3f, 1, pz + oz * 1.3f), 1.1f, P.Megalith2);
                    Upright(g, px - ox, pz - oz, 2, 10, 2, col);
                    continue;
                }
                Upright(g, px - ox, pz - oz, 2, 11, 2, col);
                Upright(g, px + ox, pz + oz, 2, 11, 2, col);
                g.Line(new Vec3(px - ox * 1.35f, 11.8f, pz - oz * 1.35f), new Vec3(px + ox * 1.35f, 11.8f, pz + oz * 1.35f), 1.0f, P.Megalith2);
            }
            g.Box((int)c - 3, 0, (int)c - 1, (int)c + 2, 1, (int)c + 1, P.Megalith);
            g.Box((int)c - 2, 2, (int)c, (int)c + 1, 2, (int)c, P.MegalithGlow);
            g.PaintTops(P.Megalith, P.Moss, r, 0.2f);
            g.PaintTops(P.Megalith2, P.Moss, r, 0.2f);
            return g;
        }

        static VoxelGrid Steinkreis(Rng r)
        {
            const int S = 30;
            var g = new VoxelGrid(S, 12, S, 1f / 12f);
            float c = S / 2f;
            int n = 11;
            for (int k = 0; k < n; k++)
            {
                double a = (double)k / n * Math.PI * 2;
                float px = c + (float)Math.Cos(a) * 11f, pz = c + (float)Math.Sin(a) * 11f;
                int h = r.Range(5, 10);
                g.Cone(px, pz, 0, h, 1.6f, 1.0f, P.Megalith, (x, y, z) => (y + x) % 3 == 0 ? P.Megalith2 : P.Megalith);
            }
            g.Cylinder(c, c, 2.2f, 0, 2, P.Megalith2);
            g.Cylinder(c, c, 1.2f, 3, 3, P.MegalithGlow);
            g.PaintTops(P.Megalith, P.Moss, r, 0.25f);
            return g;
        }

        static VoxelGrid Monolith(Rng r)
        {
            var g = new VoxelGrid(14, 30, 14, 1f / 12f);
            g.Box(1, 0, 1, 12, 1, 12, P.Megalith);
            g.Box(3, 2, 3, 10, 2, 10, P.Megalith2);
            for (int y = 3; y < 28; y++)
            {
                int inset = y > 24 ? 1 : 0;
                g.Box(5 + inset, y, 5, 8 - inset, y, 7, P.Megalith2);
            }
            for (int y = 6; y < 24; y += 3) g.Set(6 + (y / 3) % 2, y, 8, P.MegalithGlow);
            for (int x = 5; x <= 8; x++) g.Set(x, 21, 8, P.MegalithGlow);
            g.PaintTops(P.Megalith, P.Moss, r, 0.4f);
            return g;
        }

        // ------------------------------------------------------------ camp

        static VoxelGrid Campfire(Rng r)
        {
            var g = new VoxelGrid(16, 6, 16, 1f / 16f);
            float c = 8f;
            for (int k = 0; k < 9; k++)
            {
                double a = (double)k / 9 * Math.PI * 2;
                int x = (int)(c + Math.Cos(a) * 6), z = (int)(c + Math.Sin(a) * 6);
                byte col = k % 3 == 0 ? P.Stone3 : k % 3 == 1 ? P.Stone : P.Stone2;
                g.Box(x - 1, 0, z - 1, x, 1, z, col);
            }
            g.Box(5, 0, 5, 10, 0, 10, P.Charcoal);
            g.Line(new Vec3(4, 1, 4), new Vec3(12, 2.5f, 12), 0.7f, P.Wood);
            g.Line(new Vec3(12, 1, 4), new Vec3(4, 2.5f, 12), 0.7f, P.Wood);
            g.Set(7, 1, 7, P.Ember); g.Set(8, 1, 8, P.Ember); g.Set(8, 1, 7, P.Charcoal); g.Set(7, 1, 8, P.Ember);
            return g;
        }

        static VoxelGrid Flame(Rng r, int size)
        {
            int w = 4 + size * 2, h = 6 + size * 4;
            var g = new VoxelGrid(w + 2, h + 1, w + 2, 1f / 16f);
            float c = (w + 2) / 2f;
            for (int y = 0; y < h; y++)
            {
                float t = (float)y / h;
                float rad = (w / 2f + 0.3f) * (1f - t * t) + 0.3f;
                for (int z = 0; z < w + 2; z++)
                    for (int x = 0; x < w + 2; x++)
                    {
                        float dx = x + 0.5f - c, dz = z + 0.5f - c;
                        float d = (float)Math.Sqrt(dx * dx + dz * dz);
                        if (d > rad) continue;
                        if (r.Chance(0.12f * t)) continue;
                        float rel = d / Math.Max(0.5f, rad);
                        byte col = rel < 0.45f && t < 0.7f ? P.FlameYellow : rel < 0.8f ? P.FlameOrange : P.FlameRed;
                        g.Set(x, y, z, col);
                    }
            }
            return g;
        }

        static VoxelGrid Totem(Rng r, int player)
        {
            var g = new VoxelGrid(16, 40, 16, 1f / 16f);
            byte pc = (byte)(P.Player + MathX.Mod(player, 10));
            g.Box(6, 0, 6, 9, 33, 9, P.TotemWood);
            for (int y = 0; y < 34; y += 4) g.Box(6, y, 6, 9, y, 9, P.TotemWood2);
            // Two carved faces.
            foreach (int fy in new[] { 6, 17 })
            {
                g.Box(5, fy, 5, 10, fy + 7, 10, P.TotemWood);
                g.Box(5, fy + 7, 5, 10, fy + 7, 10, P.TotemPaint);
                g.Set(6, fy + 5, 10, P.EyeWhite); g.Set(9, fy + 5, 10, P.EyeWhite);
                g.Set(6, fy + 4, 10, P.Eye); g.Set(9, fy + 4, 10, P.Eye);
                g.Box(7, fy + 2, 11, 8, fy + 4, 11, P.TotemWood2); // nose
                g.Box(6, fy + 1, 10, 9, fy + 1, 10, P.Charcoal); // mouth
                g.Box(5, fy, 5, 10, fy, 10, pc);
            }
            // Wings
            g.Box(1, 27, 7, 14, 28, 8, P.TotemPaint);
            g.Box(0, 29, 7, 3, 29, 8, P.TotemWood2); g.Box(12, 29, 7, 15, 29, 8, P.TotemWood2);
            // Horns
            g.Line(new Vec3(6, 34, 7.5f), new Vec3(3, 38, 7.5f), 0.5f, P.Horn);
            g.Line(new Vec3(9, 34, 7.5f), new Vec3(12, 38, 7.5f), 0.5f, P.Horn);
            g.Box(6, 34, 6, 9, 35, 9, P.Bone);
            // Banner in player colour
            g.Box(14, 20, 7, 14, 27, 8, pc);
            g.Box(13, 20, 7, 13, 20, 8, pc);
            return g;
        }

        static VoxelGrid Tent(Rng r)
        {
            const int S = 26, H = 26;
            var g = new VoxelGrid(S, H, S, 1f / 16f);
            float c = S / 2f;
            for (int y = 0; y < H - 4; y++)
            {
                float rad = 11f * (1f - (float)y / (H - 3)) + 0.6f;
                for (int z = 0; z < S; z++)
                    for (int x = 0; x < S; x++)
                    {
                        float dx = x + 0.5f - c, dz = z + 0.5f - c;
                        float d = (float)Math.Sqrt(dx * dx + dz * dz);
                        if (d > rad || d < rad - 1.6f) continue;
                        // Door
                        if (dz > 0 && Math.Abs(dx) < 3f - y * 0.3f && y < 8) continue;
                        byte col = (y == 6 || y == 7) ? P.PaintRed : ((int)Math.Floor((Math.Atan2(dz, dx) + Math.PI) * 1.6) % 2 == 0 ? P.Hide : P.Hide2);
                        g.Set(x, y, z, col);
                    }
            }
            for (int k = 0; k < 5; k++)
            {
                double a = (double)k / 5 * Math.PI * 2 + 0.3;
                g.Line(new Vec3(c + (float)Math.Cos(a) * 10.5f, 0, c + (float)Math.Sin(a) * 10.5f),
                    new Vec3(c - (float)Math.Cos(a) * 1.5f, H - 1, c - (float)Math.Sin(a) * 1.5f), 0.5f, P.Wood);
            }
            return g;
        }

        static VoxelGrid LogPile(Rng r)
        {
            var g = new VoxelGrid(18, 9, 14, 1f / 16f);
            int row = 0;
            for (float y = 1.5f; y < 8; y += 2.6f, row++)
                for (float z = 2.5f + row * 1.3f; z < 12 - row * 1.3f; z += 2.8f)
                    g.Line(new Vec3(1, y, z), new Vec3(16, y, z), 1.3f, P.Wood);
            for (int y = 0; y < 9; y++)
                for (int z = 0; z < 14; z++)
                {
                    if (g.Get(1, y, z) != 0) g.Set(0, y, z, P.WoodCut);
                    if (g.Get(16, y, z) != 0) g.Set(17, y, z, P.WoodCut);
                }
            return g;
        }
    }
}
