// Bit-exact C# port of shared/worldgen.ts.
// Client (Unity) and server (Node) compute the same world from the same seed;
// only mutations go over the network. Any change here must happen in the
// TypeScript in parallel (parity test: unity/Tools~/ParityTest).
//
// JS details that are reproduced exactly here:
//  - Bit operations run on int32/uint32 (Math.imul = low 32 bits).
//  - Math.round(x) = Math.Floor(x + 0.5) (not banker's rounding).
//  - All noise computations in double, in the same operation order.
using System;
using System.Collections.Generic;

namespace JaegerUndSammler.Core
{
    public enum Biome : byte
    {
        Lake, River, Wiesen, Wald, Savanne, Wueste, Felsen, Lava, Gebirge, Canyon
    }

    public enum TreeSpecies : byte { Deciduous, Conifer }

    public enum WaterDepth : byte { None, Shallow, Deep }

    public struct SpawnArea
    {
        public int cx, cy;
        public SpawnArea(int cx, int cy) { this.cx = cx; this.cy = cy; }
    }

    public struct ArtifactSpec
    {
        public int i, j, kindIdx; // 0 Stonehenge, 1 stone circle, 2 monolith
    }

    public static class WorldGen
    {
        public const int TilePaletteCount = 6;
        public const int SpawnGuardRadius = 3;
        public const int SpawnDistanceMin = 22;
        public const int SpawnDistanceMax = 38;
        public const int SpawnCount = 10;
        const int SpawnLandCheckRadius = 9;
        const double SpawnLandRatioMin = 0.78;
        public const double WaterLevel = 0.30;
        const double DeepWaterLevel = 0.18;
        public const int VolcanoCell = 22;
        const int SequoiaCell = 5;
        public const int ArtifactCount = 10;
        const int ArtifactAreaRadius = 180;
        const int ArtifactMinSeparation = 36;
        const int ArtifactMinSpawnDistance = 18;

        // ------------------------------------------------------------ hashing

        public static uint Hash3(int seed, int i, int j)
        {
            unchecked
            {
                uint h = (uint)seed;
                h = (h ^ (uint)i) * 0x9e3779b1u;
                h = (h ^ (uint)j) * 0x85ebca6bu;
                h ^= h >> 13;
                h *= 0xc2b2ae35u;
                h ^= h >> 16;
                return h;
            }
        }

        public static double Rand01(int seed, int i, int j) => Hash3(seed, i, j) / 4294967296.0;

        public static int TileVariant(int seed, int i, int j) => (int)(Hash3(seed ^ 0x1f1f1f, i, j) % TilePaletteCount);
        public static uint TileDecor(int seed, int i, int j) => Hash3(seed ^ 0x2b2b2b, i, j);

        /// <summary>mulberry32 as in TS; returns a generator of [0,1).</summary>
        sealed class Mulberry32
        {
            uint a;
            public Mulberry32(int seed) { a = unchecked((uint)seed); }
            public double Next()
            {
                unchecked
                {
                    a = a + 0x6d2b79f5u;
                    uint t = a;
                    t = (t ^ (t >> 15)) * (t | 1u);
                    t ^= t + (t ^ (t >> 7)) * (t | 61u);
                    return (t ^ (t >> 14)) / 4294967296.0;
                }
            }
        }

        static int JsRound(double x) => (int)Math.Floor(x + 0.5);

        // ------------------------------------------------------------- noise

        static double Smoothstep(double t) => t * t * (3 - 2 * t);

        public static double ValueNoise(int seed, double x, double y)
        {
            int x0 = (int)Math.Floor(x);
            int y0 = (int)Math.Floor(y);
            double fx = Smoothstep(x - x0);
            double fy = Smoothstep(y - y0);
            double v00 = Rand01(seed, x0, y0);
            double v10 = Rand01(seed, x0 + 1, y0);
            double v01 = Rand01(seed, x0, y0 + 1);
            double v11 = Rand01(seed, x0 + 1, y0 + 1);
            double top = v00 + (v10 - v00) * fx;
            double bot = v01 + (v11 - v01) * fx;
            return top + (bot - top) * fy;
        }

        public static double Fbm(int seed, double x, double y, int octaves)
        {
            double total = 0, amp = 1, freq = 1, max = 0;
            for (int o = 0; o < octaves; o++)
            {
                total += ValueNoise(unchecked(seed + o * 1009), x * freq, y * freq) * amp;
                max += amp;
                amp *= 0.5;
                freq *= 2;
            }
            return total / max;
        }

        public static double ElevationAt(int seed, int i, int j) =>
            Fbm(seed ^ 0xeeeeee, i * 0.03, j * 0.03, 4);

        // ------------------------------------------------------------ spawns

        static readonly Dictionary<int, SpawnArea[]> spawnCache = new Dictionary<int, SpawnArea[]>();

        static bool SpawnHasEnoughLand(int seed, int cx, int cy, double ratio)
        {
            int r = SpawnLandCheckRadius, land = 0, total = 0;
            for (int dj = -r; dj <= r; dj++)
                for (int di = -r; di <= r; di++)
                {
                    if (di * di + dj * dj > r * r) continue;
                    total++;
                    if (ElevationAt(seed, cx + di, cy + dj) >= WaterLevel) land++;
                }
            return total > 0 && (double)land / total >= ratio;
        }

        public static SpawnArea[] SpawnsFromSeed(int seed)
        {
            lock (spawnCache)
            {
                if (spawnCache.TryGetValue(seed, out var cached)) return cached;
            }
            var rng = new Mulberry32(seed ^ 0x5a5a5a5a);
            var result = new List<SpawnArea>();
            int minSep = SpawnDistanceMin, attempts = 0;
            const int maxAttempts = 20000;
            while (result.Count < SpawnCount && attempts < maxAttempts)
            {
                attempts++;
                int cx, cy;
                if (result.Count == 0)
                {
                    cx = (int)Math.Floor((rng.Next() - 0.5) * 280);
                    cy = (int)Math.Floor((rng.Next() - 0.5) * 280);
                }
                else
                {
                    var anchor = result[(int)Math.Floor(rng.Next() * result.Count)];
                    double angle = rng.Next() * Math.PI * 2;
                    double dist = SpawnDistanceMin + rng.Next() * (SpawnDistanceMax - SpawnDistanceMin);
                    cx = JsRound(anchor.cx + Math.Cos(angle) * dist);
                    cy = JsRound(anchor.cy + Math.Sin(angle) * dist);
                }
                bool ok = true;
                foreach (var a in result)
                {
                    int dx = cx - a.cx, dy = cy - a.cy;
                    if (dx * dx + dy * dy < minSep * minSep) { ok = false; break; }
                }
                if (!ok) continue;
                double progress = (double)attempts / maxAttempts;
                double ratio = progress < 0.5
                    ? SpawnLandRatioMin
                    : Math.Max(0.55, SpawnLandRatioMin - (progress - 0.5) * 0.4);
                if (!SpawnHasEnoughLand(seed, cx, cy, ratio)) continue;
                result.Add(new SpawnArea(cx, cy));
            }
            var arr = result.ToArray();
            lock (spawnCache) spawnCache[seed] = arr;
            return arr;
        }

        public static bool IsInsideSpawnGuard(int seed, int i, int j)
        {
            foreach (var a in SpawnsFromSeed(seed))
                if (Math.Abs(i - a.cx) <= SpawnGuardRadius && Math.Abs(j - a.cy) <= SpawnGuardRadius)
                    return true;
            return false;
        }

        // ----------------------------------------------------- biomes/height

        struct HeightProfile { public double b, hill; public HeightProfile(double b, double h) { this.b = b; hill = h; } }

        static readonly HeightProfile[] HeightProfiles =
        {
            new HeightProfile(0, 0),     // Lake
            new HeightProfile(0, 0),     // River
            new HeightProfile(0, 1.5),   // Wiesen
            new HeightProfile(2, 6),     // Wald
            new HeightProfile(2.5, 8),   // Savanne
            new HeightProfile(1, 4),     // Wueste
            new HeightProfile(17, 17),   // Felsen
            new HeightProfile(15, 4),    // Lava
            new HeightProfile(39, 29),   // Gebirge
            new HeightProfile(-11, 3),   // Canyon
        };

        /// <summary>Tile height in pixels (as in TS; 0 for water).</summary>
        public static double HeightAt(int seed, int i, int j)
        {
            var p = HeightProfiles[(int)BiomeAt(seed, i, j)];
            if (p.b == 0 && p.hill == 0) return 0;
            double hill = Fbm(seed ^ 0xa1b2c3, i * 0.10, j * 0.10, 3);
            return p.b + hill * p.hill;
        }

        public static double GroundHeight(int seed, double gx, double gy)
        {
            int i = (int)Math.Floor(gx), j = (int)Math.Floor(gy);
            double fx = gx - i, fy = gy - j;
            double h00 = HeightAt(seed, i, j), h10 = HeightAt(seed, i + 1, j);
            double h01 = HeightAt(seed, i, j + 1), h11 = HeightAt(seed, i + 1, j + 1);
            return h00 * (1 - fx) * (1 - fy) + h10 * fx * (1 - fy) + h01 * (1 - fx) * fy + h11 * fx * fy;
        }

        public static Biome BiomeRaw(int seed, int i, int j)
        {
            double elev = ElevationAt(seed, i, j);
            if (elev < WaterLevel) return Biome.Lake;
            if (elev > 0.85) return Biome.Gebirge;
            if (elev > 0.72)
            {
                double lavaNoise = Fbm(seed ^ 0x1ab1a, i * 0.18, j * 0.18, 3);
                if (lavaNoise > 0.62) return Biome.Lava;
                return Biome.Felsen;
            }
            double r = Math.Abs(ValueNoise(seed ^ 0x717171, i * 0.05 + 17.3, j * 0.05 + 7.7) - 0.5);
            if (r < 0.025 && elev < 0.62) return Biome.River;

            double temp = Fbm(seed ^ 0x111111, i * 0.045, j * 0.045, 3);
            double moist = Fbm(seed ^ 0x222222, i * 0.055, j * 0.055, 3);
            bool dry = temp > 0.58 && moist < 0.5;
            if (dry)
            {
                double canyonRidge = Math.Abs(ValueNoise(seed ^ 0xc417, i * 0.04 + 5.1, j * 0.04 + 11.7) - 0.5);
                if (canyonRidge < 0.022) return Biome.Canyon;
            }
            if (temp > 0.58)
            {
                if (moist < 0.38) return Biome.Wueste;
                if (moist < 0.6) return Biome.Savanne;
                return Biome.Wald;
            }
            if (moist > 0.6) return Biome.Wald;
            return Biome.Wiesen;
        }

        public static Biome BiomeAt(int seed, int i, int j) =>
            IsInsideSpawnGuard(seed, i, j) ? Biome.Wiesen : BiomeRaw(seed, i, j);

        public static bool IsWater(Biome b) => b == Biome.Lake || b == Biome.River;

        public static bool IsLandTile(int seed, int i, int j)
        {
            var b = BiomeAt(seed, i, j);
            return b != Biome.Lake && b != Biome.River && b != Biome.Gebirge && b != Biome.Lava;
        }

        // ---------------------------------------------------------- volcanoes

        static readonly Dictionary<(int, int, int), (int i, int j)?> volcanoCache = new Dictionary<(int, int, int), (int i, int j)?>();

        public static (int i, int j)? VolcanoForCell(int seed, int ci, int cj)
        {
            var key = (seed, ci, cj);
            lock (volcanoCache)
                if (volcanoCache.TryGetValue(key, out var c)) return c;
            (int, int)? result = null;
            if (Rand01(seed ^ 0x0c4b, ci, cj) < 0.45)
            {
                int bestI = 0, bestJ = 0;
                long bestScore = -1;
                for (int dj = 0; dj < VolcanoCell; dj++)
                    for (int di = 0; di < VolcanoCell; di++)
                    {
                        int ti = ci * VolcanoCell + di, tj = cj * VolcanoCell + dj;
                        if (IsInsideSpawnGuard(seed, ti, tj)) continue;
                        if (BiomeRaw(seed, ti, tj) != Biome.Felsen) continue;
                        long s = Hash3(seed ^ 0x0c4d, ti, tj);
                        if (s > bestScore) { bestScore = s; bestI = ti; bestJ = tj; }
                    }
                if (bestScore >= 0) result = (bestI, bestJ);
            }
            lock (volcanoCache) volcanoCache[key] = result;
            return result;
        }

        static int FloorDiv(int a, int b) => (int)Math.Floor((double)a / b);

        public static bool HasVolcanoAt(int seed, int i, int j)
        {
            var v = VolcanoForCell(seed, FloorDiv(i, VolcanoCell), FloorDiv(j, VolcanoCell));
            return v.HasValue && v.Value.i == i && v.Value.j == j;
        }

        // ---------------------------------------------------------- vegetation

        public static bool HasSequoiaAt(int seed, int i, int j)
        {
            int ci = FloorDiv(i, SequoiaCell), cj = FloorDiv(j, SequoiaCell);
            uint h = Hash3(seed ^ 0x5e90, ci, cj);
            int wantI = ci * SequoiaCell + (int)(h % SequoiaCell);
            int wantJ = cj * SequoiaCell + (int)((h >> 8) % SequoiaCell);
            if (i != wantI || j != wantJ) return false;
            if (IsInsideSpawnGuard(seed, i, j)) return false;
            var biome = BiomeRaw(seed, i, j);
            if (biome != Biome.Wald && biome != Biome.Wiesen) return false;
            double r = Rand01(seed ^ 0x5e91, ci, cj);
            double threshold = biome == Biome.Wald ? 0.018 : 0.005;
            return r < threshold;
        }

        public static bool HasTreeAt(int seed, int i, int j)
        {
            if (IsInsideSpawnGuard(seed, i, j)) return false;
            if (HasSequoiaAt(seed, i, j)) return false;
            var biome = BiomeRaw(seed, i, j);
            double threshold;
            switch (biome)
            {
                case Biome.Wald: threshold = 0.45; break;
                case Biome.Wiesen: threshold = 0.78; break;
                case Biome.Savanne: threshold = 0.88; break;
                case Biome.Wueste: threshold = 0.96; break;
                default: return false; // lake, river, felsen, lava, gebirge, canyon
            }
            double a = Rand01(seed ^ 0x37a, i, j);
            double b = Rand01(seed ^ 0xb1b, FloorDiv(i, 3), FloorDiv(j, 3)) * 0.6;
            return a * 0.55 + b * 0.45 > threshold;
        }

        public static int TreeWoodAt(int seed, int i, int j) => 18 + (int)(Hash3(seed ^ 0x77, i, j) % 12);

        public static TreeSpecies TreeSpeciesAt(int seed, int i, int j)
        {
            var biome = BiomeRaw(seed, i, j);
            double coniferBias = 0.35;
            if (biome == Biome.Wald) coniferBias = 0.5;
            else if (biome == Biome.Wiesen) coniferBias = 0.25;
            else if (biome == Biome.Savanne || biome == Biome.Wueste) coniferBias = 0.1;
            return Rand01(seed ^ 0xc01f, i, j) < coniferBias ? TreeSpecies.Conifer : TreeSpecies.Deciduous;
        }

        public static bool HasBushAt(int seed, int i, int j)
        {
            if (IsInsideSpawnGuard(seed, i, j)) return false;
            if (HasSequoiaAt(seed, i, j)) return false;
            if (HasTreeAt(seed, i, j)) return false;
            if (BiomeAt(seed, i, j) != Biome.Wiesen) return false;
            return Rand01(seed ^ 0xb05, i, j) < 0.045;
        }

        public static int BushBerriesAt(int seed, int i, int j) => 6 + (int)(Hash3(seed ^ 0xb05, i, j) % 5);

        public static bool HasMushroomAt(int seed, int i, int j)
        {
            if (IsInsideSpawnGuard(seed, i, j)) return false;
            if (HasSequoiaAt(seed, i, j)) return false;
            if (HasTreeAt(seed, i, j)) return false;
            if (HasBushAt(seed, i, j)) return false;
            var b = BiomeAt(seed, i, j);
            if (b != Biome.Wiesen && b != Biome.Wald) return false;
            return Rand01(seed ^ 0x70b, i, j) < (b == Biome.Wald ? 0.06 : 0.025);
        }

        public static bool HasKreuterAt(int seed, int i, int j)
        {
            if (IsInsideSpawnGuard(seed, i, j)) return false;
            if (HasSequoiaAt(seed, i, j)) return false;
            if (HasTreeAt(seed, i, j)) return false;
            if (HasBushAt(seed, i, j)) return false;
            if (HasMushroomAt(seed, i, j)) return false;
            var b = BiomeAt(seed, i, j);
            if (b != Biome.Wiesen && b != Biome.Wald) return false;
            return Rand01(seed ^ 0xc4eb, i, j) < (b == Biome.Wald ? 0.008 : 0.004);
        }

        public static int MushroomAmountAt(int seed, int i, int j) => 2 + (int)(Hash3(seed ^ 0x70b, i, j) % 3);
        public static int KreuterAmountAt(int seed, int i, int j) => 2 + (int)(Hash3(seed ^ 0xc4eb, i, j) % 2);
        public static int FishMeatAt(int seed, int i, int j) => 4 + (int)(Hash3(seed ^ 0xf15, i, j) % 4);
        public static int StoneAmountAt(int seed, int i, int j) => 4 + (int)(Hash3(seed ^ 0x57e, i, j) % 4);
        public static int CactusYieldAt(int seed, int i, int j) => 4 + (int)(Hash3(seed ^ 0xcac7, i, j) % 4);

        public static bool HasSharkAt(int seed, int i, int j)
        {
            var d = WaterDepthAt(seed, i, j);
            if (d == WaterDepth.None) return false;
            if (HasFishAt(seed, i, j)) return false;
            return Rand01(seed ^ 0x54a8, i, j) < (d == WaterDepth.Deep ? 0.020 : 0.010);
        }

        public static bool HasWhaleAt(int seed, int i, int j)
        {
            if (WaterDepthAt(seed, i, j) != WaterDepth.Deep) return false;
            if (HasFishAt(seed, i, j)) return false;
            if (HasSharkAt(seed, i, j)) return false;
            return Rand01(seed ^ 0xa1e, i, j) < 0.008;
        }

        public static bool HasFishAt(int seed, int i, int j)
        {
            var b = BiomeAt(seed, i, j);
            if (b != Biome.Lake && b != Biome.River) return false;
            return Rand01(seed ^ 0xf15, i, j) < (b == Biome.River ? 0.22 : 0.28);
        }

        public static WaterDepth WaterDepthAt(int seed, int i, int j)
        {
            var b = BiomeAt(seed, i, j);
            if (b != Biome.Lake && b != Biome.River) return WaterDepth.None;
            if (b == Biome.River) return WaterDepth.Shallow;
            return ElevationAt(seed, i, j) < DeepWaterLevel ? WaterDepth.Deep : WaterDepth.Shallow;
        }

        public static bool HasStoneAt(int seed, int i, int j)
        {
            if (IsInsideSpawnGuard(seed, i, j)) return false;
            if (HasVolcanoAt(seed, i, j)) return false;
            if (HasSequoiaAt(seed, i, j)) return false;
            if (HasTreeAt(seed, i, j)) return false;
            if (HasBushAt(seed, i, j)) return false;
            if (HasMushroomAt(seed, i, j)) return false;
            if (HasKreuterAt(seed, i, j)) return false;
            if (!IsLandTile(seed, i, j)) return false;
            var b = BiomeAt(seed, i, j);
            double baseP =
                b == Biome.Felsen ? 0.12 :
                b == Biome.Canyon ? 0.09 :
                b == Biome.Wueste ? 0.06 :
                b == Biome.Savanne ? 0.05 :
                b == Biome.Wald ? 0.03 : 0.04;
            return Rand01(seed ^ 0x57e, i, j) < baseP;
        }

        public static bool HasCactusAt(int seed, int i, int j)
        {
            if (IsInsideSpawnGuard(seed, i, j)) return false;
            if (BiomeAt(seed, i, j) != Biome.Wueste) return false;
            if (HasVolcanoAt(seed, i, j)) return false;
            if (HasSequoiaAt(seed, i, j)) return false;
            if (HasTreeAt(seed, i, j)) return false;
            if (HasBushAt(seed, i, j)) return false;
            if (HasMushroomAt(seed, i, j)) return false;
            if (HasStoneAt(seed, i, j)) return false;
            return Rand01(seed ^ 0xcac7, i, j) < 0.05;
        }

        // ----------------------------------------------------------- artifacts

        static readonly Dictionary<int, ArtifactSpec[]> artifactCache = new Dictionary<int, ArtifactSpec[]>();

        public static ArtifactSpec[] ArtifactsFromSeed(int seed)
        {
            lock (artifactCache)
                if (artifactCache.TryGetValue(seed, out var cached)) return cached;
            var rng = new Mulberry32(seed ^ unchecked((int)0xa1f4c7d1));
            var sp = SpawnsFromSeed(seed);
            var result = new List<ArtifactSpec>();
            int attempts = 0;
            while (result.Count < ArtifactCount && attempts < 8000)
            {
                attempts++;
                int i = (int)Math.Floor((rng.Next() - 0.5) * 2 * ArtifactAreaRadius);
                int j = (int)Math.Floor((rng.Next() - 0.5) * 2 * ArtifactAreaRadius);
                if (!IsLandTile(seed, i, j)) continue;
                var b = BiomeAt(seed, i, j);
                if (b == Biome.Lake || b == Biome.River || b == Biome.Gebirge || b == Biome.Lava) continue;
                if (HasVolcanoAt(seed, i, j)) continue;
                if (HasSequoiaAt(seed, i, j)) continue;
                if (HasTreeAt(seed, i, j)) continue;
                if (HasBushAt(seed, i, j)) continue;
                if (HasMushroomAt(seed, i, j)) continue;
                if (HasKreuterAt(seed, i, j)) continue;
                if (HasStoneAt(seed, i, j)) continue;
                if (HasCactusAt(seed, i, j)) continue;
                bool tooNear = false;
                foreach (var s in sp)
                {
                    int di = i - s.cx, dj = j - s.cy;
                    if (di * di + dj * dj < ArtifactMinSpawnDistance * ArtifactMinSpawnDistance) { tooNear = true; break; }
                }
                if (tooNear) continue;
                foreach (var a in result)
                {
                    int di = i - a.i, dj = j - a.j;
                    if (di * di + dj * dj < ArtifactMinSeparation * ArtifactMinSeparation) { tooNear = true; break; }
                }
                if (tooNear) continue;
                int kindIdx = (int)Math.Floor(rng.Next() * 3);
                result.Add(new ArtifactSpec { i = i, j = j, kindIdx = kindIdx });
            }
            var arr = result.ToArray();
            lock (artifactCache) artifactCache[seed] = arr;
            return arr;
        }
    }
}
