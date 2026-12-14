// Voxel terrain from the deterministic world generator.
// 1 tile = 1 m = 8x8 voxel columns (voxel edge 12.5 cm). Heights come from
// WorldGen.HeightAt (pixel units of the old 2D game) and are interpolated as a
// "plateau": tiles stay flat, steps arise at the tile edges -> terraces.
using System;
using System.Collections.Generic;

namespace JaegerUndSammler.Core
{
    public struct TileInfo
    {
        public Biome biome;
        public double heightPx;
        public WaterDepth water;
        public float surfaceVox; // target height in voxels (before plateau interpolation)
        public bool IsWater => water != WaterDepth.None;
    }

    /// <summary>Thread-safe cache of the tile data and voxel column heights.</summary>
    public sealed class TerrainSampler
    {
        public const int TileVox = 8;
        public const float VoxelSize = 1f / TileVox;
        public const float LandBaseVox = 4f;
        public const float HeightVoxPerPx = 0.34f;
        public const float WaterSurfaceVox = 3.45f;
        public const float WaterSurfaceY = WaterSurfaceVox * VoxelSize;
        const float Plateau = 2.4f;

        public readonly int Seed;
        readonly Dictionary<long, TileInfo> tiles = new Dictionary<long, TileInfo>();
        readonly Dictionary<long, bool> nearWater = new Dictionary<long, bool>();

        public TerrainSampler(int seed) { Seed = seed; }

        static long Key(int i, int j) => ((long)i << 32) ^ (uint)j;

        public TileInfo Tile(int i, int j)
        {
            long k = Key(i, j);
            lock (tiles)
            {
                if (tiles.TryGetValue(k, out var t)) return t;
            }
            var info = new TileInfo
            {
                biome = WorldGen.BiomeAt(Seed, i, j),
                heightPx = WorldGen.HeightAt(Seed, i, j),
            };
            info.water = WorldGen.WaterDepthAt(Seed, i, j);
            if (info.IsWater)
                info.surfaceVox = info.water == WaterDepth.Deep ? 0.6f : info.biome == Biome.River ? 2.3f : 1.9f;
            else
                info.surfaceVox = Math.Max(WaterSurfaceVox + 0.6f, LandBaseVox + (float)info.heightPx * HeightVoxPerPx);
            if (info.biome == Biome.Canyon) info.surfaceVox = LandBaseVox + (float)info.heightPx * HeightVoxPerPx;
            lock (tiles)
            {
                if (tiles.Count > 400000) { tiles.Clear(); }
                tiles[k] = info;
            }
            return info;
        }

        /// <summary>Land tile with water within one tile (beach).</summary>
        public bool NearWater(int i, int j)
        {
            long k = Key(i, j);
            lock (nearWater)
                if (nearWater.TryGetValue(k, out var b)) return b;
            bool r = false;
            if (!Tile(i, j).IsWater)
                for (int dj = -1; dj <= 1 && !r; dj++)
                    for (int di = -1; di <= 1 && !r; di++)
                        if ((di != 0 || dj != 0) && Tile(i + di, j + dj).IsWater) r = true;
            lock (nearWater)
            {
                if (nearWater.Count > 400000) nearWater.Clear();
                nearWater[k] = r;
            }
            return r;
        }

        static float PlateauT(float f) => MathX.Clamp01((f - 0.5f) * Plateau + 0.5f);

        /// <summary>Exact (float) target height of a voxel column.</summary>
        public float ColumnHeightF(int vx, int vz)
        {
            // Position relative to the tile centres.
            float gx = (vx + 0.5f) / TileVox - 0.5f;
            float gz = (vz + 0.5f) / TileVox - 0.5f;
            int i0 = (int)Math.Floor(gx), j0 = (int)Math.Floor(gz);
            float fx = PlateauT(gx - i0), fz = PlateauT(gz - j0);
            float h00 = Tile(i0, j0).surfaceVox, h10 = Tile(i0 + 1, j0).surfaceVox;
            float h01 = Tile(i0, j0 + 1).surfaceVox, h11 = Tile(i0 + 1, j0 + 1).surfaceVox;
            float h = h00 * (1 - fx) * (1 - fz) + h10 * fx * (1 - fz) + h01 * (1 - fx) * fz + h11 * fx * fz;

            // The column's own tile decides on water/land: keeps shorelines clean.
            var own = Tile(MathX.FloorDiv(vx, TileVox), MathX.FloorDiv(vz, TileVox));
            if (own.IsWater) h = Math.Min(h, WaterSurfaceVox - 0.6f);
            else if (own.biome != Biome.Canyon) h = Math.Max(h, WaterSurfaceVox + 0.6f);
            return h;
        }

        /// <summary>Number of solid voxels in a column (>= 1).</summary>
        public int ColumnHeight(int vx, int vz) => Math.Max(1, (int)Math.Round(ColumnHeightF(vx, vz)));

        /// <summary>World height of the top surface at world position (x,z) in metres.</summary>
        public float SurfaceY(float x, float z) =>
            ColumnHeight((int)Math.Floor(x * TileVox), (int)Math.Floor(z * TileVox)) * VoxelSize;

        /// <summary>Walkable for figures (land, not mountain/lava, not too steep).</summary>
        public bool Walkable(float x, float z)
        {
            var t = Tile((int)Math.Floor(x), (int)Math.Floor(z));
            return !t.IsWater && t.biome != Biome.Gebirge && t.biome != Biome.Lava;
        }
    }

    public sealed class TerrainChunkData
    {
        public int ChunkX, ChunkZ;
        public MeshData Ground = new MeshData();
        public MeshData Water = new MeshData();
        public int MaxHeightVox;
    }

    public static class TerrainBuilder
    {
        public const int ChunkTiles = 16;
        public const int ChunkVox = ChunkTiles * TerrainSampler.TileVox;

        public static TerrainChunkData Build(TerrainSampler ts, int cx, int cz)
        {
            const int pad = 1;
            int n = ChunkVox + pad * 2;
            int vx0 = cx * ChunkVox - pad, vz0 = cz * ChunkVox - pad;
            int seed = ts.Seed;

            // 1) Column heights including the margin.
            var heights = new int[n * n];
            int maxH = 1;
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    int h = ts.ColumnHeight(vx0 + x, vz0 + z);
                    heights[x + z * n] = h;
                    if (h > maxH) maxH = h;
                }

            var grid = new VoxelGrid(n, maxH + 1, n, TerrainSampler.VoxelSize)
            {
                Pivot = new Vec3(pad, 0, pad),
            };

            // 2) Colours per column.
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    int vx = vx0 + x, vz = vz0 + z;
                    int H = heights[x + z * n];
                    FillColumn(grid, ts, seed, x, z, vx, vz, H);
                }

            var data = new TerrainChunkData { ChunkX = cx, ChunkZ = cz, MaxHeightVox = maxH };
            VoxelMesher.Build(grid, new MesherOptions { PaddingXZ = pad, SkipBottom = true, GroupMask = MesherOptions.AllButWater }, data.Ground);
            BuildWater(ts, cx, cz, data.Water);
            return data;
        }

        static readonly byte[] RockBands = { P.SoilRock, P.Felsen + 1, P.Gebirge, P.Felsen };
        static readonly byte[] LavaBands = { P.SoilLava, P.VolcanoRock, P.VolcanoRock2, P.SoilLava };

        static void FillColumn(VoxelGrid g, TerrainSampler ts, int seed, int x, int z, int vx, int vz, int H)
        {
            // Ragged biome borders: colour tile with jitter per 2x2 voxel block.
            uint hj = WorldGen.Hash3(seed ^ 0x6a6a, vx >> 1, vz >> 1);
            float jx = ((hj & 0xff) / 255f - 0.5f) * 0.7f;
            float jz = (((hj >> 8) & 0xff) / 255f - 0.5f) * 0.7f;
            int ownI = MathX.FloorDiv(vx, TerrainSampler.TileVox), ownJ = MathX.FloorDiv(vz, TerrainSampler.TileVox);
            var own = ts.Tile(ownI, ownJ);
            int ci = (int)Math.Floor((vx + 0.5f) / TerrainSampler.TileVox + jx);
            int cj = (int)Math.Floor((vz + 0.5f) / TerrainSampler.TileVox + jz);
            var colTile = ts.Tile(ci, cj);
            // Water/land membership never comes from the jitter, only the colour does.
            if (colTile.IsWater != own.IsWater) { colTile = own; ci = ownI; cj = ownJ; }
            Biome b = colTile.biome;

            // Large-scale brightness variation (no grid pattern).
            double nv = WorldGen.ValueNoise(seed ^ 0x3e3e, vx / 6.0, vz / 6.0);
            int shade = nv < 0.38 ? 1 : nv > 0.64 ? 2 : 0;
            if ((hj >> 16 & 0xff) < 14) shade = (shade + 1) % 3;

            bool underwater = own.IsWater;
            bool beach = !underwater && H <= TerrainSampler.WaterSurfaceVox + 2.2f && ts.NearWater(ci, cj)
                         && (b == Biome.Wiesen || b == Biome.Wald || b == Biome.Savanne || b == Biome.Wueste);

            byte top, soil;
            switch (b)
            {
                case Biome.Wiesen: top = P.Wiesen; soil = P.SoilMeadow; break;
                case Biome.Wald: top = P.Wald; soil = P.SoilForest; break;
                case Biome.Savanne: top = P.Savanne; soil = P.SoilSavanna; break;
                case Biome.Wueste: top = P.Wueste; soil = P.SoilDesert; break;
                case Biome.Felsen: top = P.Felsen; soil = P.SoilRock; break;
                case Biome.Gebirge: top = P.Gebirge; soil = P.SoilRock; break;
                case Biome.Canyon: top = P.Canyon; soil = P.SoilCanyon; break;
                case Biome.Lava: top = P.LavaCrust; soil = P.SoilLava; break;
                default: top = P.Sand; soil = P.SoilSand; break;
            }
            top = (byte)(top + shade);
            if (beach) { top = (byte)(P.Sand + shade); soil = P.SoilSand; }
            if (b == Biome.Gebirge && H >= 23) top = (byte)(P.Snow + shade);
            if (b == Biome.Lava)
            {
                double crack = WorldGen.ValueNoise(seed ^ 0x1a7a, vx / 3.0, vz / 3.0);
                if (Math.Abs(crack - 0.5) < 0.07) top = (hj & 1) == 0 ? P.LavaGlow : P.LavaGlow2;
            }
            if (underwater)
            {
                uint hb = (hj >> 24) & 0xff;
                top = hb < 40 ? P.Pebble : hb < 120 ? P.Mud2 : P.Mud;
                if (own.water == WaterDepth.Shallow && hb > 200) top = P.Sand;
                soil = P.Mud;
            }

            bool rocky = b == Biome.Felsen || b == Biome.Gebirge;
            int bandOffset = (int)(WorldGen.Hash3(seed ^ 0x5717, vx >> 3, vz >> 3) % 2);
            for (int y = 0; y < H; y++)
            {
                int k = H - 1 - y; // depth below the surface
                byte c;
                if (k == 0) c = top;
                else if (y == 0) c = P.Bedrock;
                else if (b == Biome.Canyon && !underwater) c = (byte)(P.CanyonStrata + ((y + bandOffset) / 2) % 3);
                else if (rocky && !underwater) c = RockBands[((y + bandOffset) / 2) % 4];
                else if (b == Biome.Lava && !underwater) c = LavaBands[((y + bandOffset) / 2) % 4];
                else if (k <= 2) c = soil;
                else c = (byte)(P.Strata + ((y + bandOffset) / 2) % 4);
                g.Data[g.Index(x, y, z)] = c;
            }
        }

        /// <summary>Flat water surface per water tile, rows merged.</summary>
        static void BuildWater(TerrainSampler ts, int cx, int cz, MeshData water)
        {
            int i0 = cx * ChunkTiles, j0 = cz * ChunkTiles;
            float y = TerrainSampler.WaterSurfaceY;
            var up = new Vec3(0, 1, 0);
            for (int dj = 0; dj < ChunkTiles; dj++)
            {
                int di = 0;
                while (di < ChunkTiles)
                {
                    var t = ts.Tile(i0 + di, j0 + dj);
                    if (!t.IsWater) { di++; continue; }
                    byte col = WaterColor(t);
                    int w = 1;
                    while (di + w < ChunkTiles)
                    {
                        var t2 = ts.Tile(i0 + di + w, j0 + dj);
                        if (!t2.IsWater || WaterColor(t2) != col) break;
                        w++;
                    }
                    water.AddQuad(new Vec3(di, y, dj), new Vec3(w, 0, 0), new Vec3(0, 0, 1), up, col);
                    di += w;
                }
            }
        }

        static byte WaterColor(TileInfo t) =>
            t.biome == Biome.River ? P.WaterRiver : t.water == WaterDepth.Deep ? P.WaterDeep : P.WaterShallow;
    }
}
