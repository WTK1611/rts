// Places resources (exactly as on the server) and decoration per chunk
// and merges them into two meshes per chunk (solid + cutout).
using System;
using System.Collections.Generic;

namespace JaegerUndSammler.Core
{
    public enum ResourceType : byte { None, Tree, Sequoia, Bush, Mushroom, Herb, Stone, Cactus, Volcano, Artifact }

    public struct PropInstance
    {
        public PropKind Kind;
        public int Variant;
        public int I, J;          // tile
        public Vec3 Local;        // position relative to the chunk origin
        public int Rot;           // 0..3 x 90 degrees
        public ResourceType Resource;
        /// <summary>Server ID of the resource (e.g. "t_12_-4"), empty for decoration.</summary>
        public string Id;
    }

    public sealed class ChunkPropsMesh
    {
        public MeshData Solid = new MeshData();
        public MeshData Cutout = new MeshData();
        public MeshData SolidLod = new MeshData();
        public MeshData CutoutLod = new MeshData();
    }

    public static class PropPlacer
    {
        public static List<PropInstance> ForChunk(TerrainSampler ts, int cx, int cz, bool decoration = true)
        {
            int seed = ts.Seed;
            int n = TerrainBuilder.ChunkTiles;
            int i0 = cx * n, j0 = cz * n;
            var list = new List<PropInstance>();

            for (int dj = 0; dj < n; dj++)
                for (int di = 0; di < n; di++)
                {
                    int i = i0 + di, j = j0 + dj;
                    uint h = WorldGen.Hash3(seed ^ 0x9a9a, i, j);
                    int rot = (int)(h & 3);
                    float ox = (((h >> 2) & 0xff) / 255f - 0.5f) * 0.36f;
                    float oz = (((h >> 10) & 0xff) / 255f - 0.5f) * 0.36f;

                    void Add(PropKind k, int variant, ResourceType res, string id, bool centred = false, float fx = 0, float fz = 0)
                    {
                        float x = i + 0.5f + (centred ? 0 : ox) + fx, z = j + 0.5f + (centred ? 0 : oz) + fz;
                        float y = ts.SurfaceY(x, z);
                        list.Add(new PropInstance
                        {
                            Kind = k, Variant = variant, I = i, J = j, Rot = centred && k == PropKind.Volcano ? 0 : rot,
                            Local = new Vec3(x - i0, y, z - j0), Resource = res, Id = id,
                        });
                    }

                    if (WorldGen.HasVolcanoAt(seed, i, j)) { Add(PropKind.Volcano, (int)(h >> 20), ResourceType.Volcano, $"v_{i}_{j}", true); continue; }
                    if (WorldGen.HasSequoiaAt(seed, i, j)) { Add(PropKind.Sequoia, (int)(h >> 20), ResourceType.Sequoia, $"q_{i}_{j}", true); continue; }
                    if (WorldGen.HasTreeAt(seed, i, j))
                    {
                        var sp = WorldGen.TreeSpeciesAt(seed, i, j);
                        Add(sp == TreeSpecies.Conifer ? PropKind.TreeConifer : PropKind.TreeDeciduous, (int)(h >> 20), ResourceType.Tree, $"t_{i}_{j}");
                        continue;
                    }
                    if (WorldGen.HasBushAt(seed, i, j)) { Add(PropKind.Bush, (int)(h >> 20), ResourceType.Bush, $"b_{i}_{j}"); continue; }
                    if (WorldGen.HasMushroomAt(seed, i, j)) { Add(PropKind.Mushroom, (int)(h >> 20), ResourceType.Mushroom, $"m_{i}_{j}"); continue; }
                    if (WorldGen.HasKreuterAt(seed, i, j)) { Add(PropKind.Herb, (int)(h >> 20), ResourceType.Herb, $"k_{i}_{j}"); continue; }
                    if (WorldGen.HasStoneAt(seed, i, j)) { Add(PropKind.Stone, (int)(h >> 20), ResourceType.Stone, $"s_{i}_{j}"); continue; }
                    if (WorldGen.HasCactusAt(seed, i, j)) { Add(PropKind.Cactus, (int)(h >> 20), ResourceType.Cactus, $"c_{i}_{j}"); continue; }

                    if (!decoration) continue;
                    var t = ts.Tile(i, j);
                    if (t.IsWater) continue;
                    uint d = WorldGen.TileDecor(seed, i, j);
                    int roll = (int)(d % 100);
                    int dv = (int)((d >> 8) & 0xff);
                    bool shore = ts.NearWater(i, j);
                    float fx2 = (((d >> 16) & 0xff) / 255f - 0.5f) * 0.5f, fz2 = (((d >> 24) & 0xff) / 255f - 0.5f) * 0.5f;
                    if (shore && t.biome != Biome.Felsen && t.biome != Biome.Gebirge && t.biome != Biome.Lava && roll < 45)
                    {
                        Add(PropKind.Reeds, dv, ResourceType.None, null, false, fx2, fz2);
                        continue;
                    }
                    switch (t.biome)
                    {
                        case Biome.Wiesen:
                            if (roll < 34) Add(PropKind.GrassTuft, dv, ResourceType.None, null, false, fx2, fz2);
                            else if (roll < 44) Add(PropKind.Flowers, dv, ResourceType.None, null, false, fx2, fz2);
                            else if (roll < 46) Add(PropKind.Pebbles, dv, ResourceType.None, null, false, fx2, fz2);
                            if ((d >> 5) % 3 == 0) Add(PropKind.GrassTuft, dv + 1, ResourceType.None, null, false, -fx2 * 1.4f, fz2 * 0.6f);
                            break;
                        case Biome.Wald:
                            if (roll < 26) Add(PropKind.GrassTuft, dv, ResourceType.None, null, false, fx2, fz2);
                            else if (roll < 31) Add(PropKind.Flowers, dv, ResourceType.None, null, false, fx2, fz2);
                            break;
                        case Biome.Savanne:
                            if (roll < 36) Add(PropKind.DryGrass, dv, ResourceType.None, null, false, fx2, fz2);
                            else if (roll < 39) Add(PropKind.Pebbles, dv, ResourceType.None, null, false, fx2, fz2);
                            break;
                        case Biome.Wueste:
                            if (roll < 6) Add(PropKind.DryGrass, dv, ResourceType.None, null, false, fx2, fz2);
                            else if (roll < 12) Add(PropKind.Pebbles, dv, ResourceType.None, null, false, fx2, fz2);
                            break;
                        case Biome.Felsen:
                        case Biome.Canyon:
                            if (roll < 10) Add(PropKind.Pebbles, dv, ResourceType.None, null, false, fx2, fz2);
                            break;
                    }
                }

            // Artifacts (server positions)
            foreach (var a in WorldGen.ArtifactsFromSeed(seed))
            {
                if (a.i < i0 || a.j < j0 || a.i >= i0 + n || a.j >= j0 + n) continue;
                var kind = a.kindIdx == 0 ? PropKind.Stonehenge : a.kindIdx == 1 ? PropKind.Steinkreis : PropKind.Monolith;
                float x = a.i + 0.5f, z = a.j + 0.5f;
                list.Add(new PropInstance
                {
                    Kind = kind, I = a.i, J = a.j, Local = new Vec3(x - i0, ts.SurfaceY(x, z), z - j0),
                    Resource = ResourceType.Artifact, Id = $"a_{a.i}_{a.j}",
                });
            }
            return list;
        }

        /// <summary>Merges all instances (except the excluded IDs, e.g. felled trees).</summary>
        public static ChunkPropsMesh BuildMesh(List<PropInstance> props, ICollection<string> removedIds = null, Func<PropInstance, bool> skip = null)
        {
            var m = new ChunkPropsMesh();
            foreach (var p in props)
            {
                if (removedIds != null && p.Id != null && removedIds.Contains(p.Id)) continue;
                if (skip != null && skip(p)) continue;   // z. B. Props, die als FBX-Modell stehen
                var model = VoxelModels.Get(p.Kind, p.Variant);
                m.Solid.Append(model.Solid, p.Local, p.Rot);
                m.Cutout.Append(model.Cutout, p.Local, p.Rot);
                bool small = p.Kind == PropKind.GrassTuft || p.Kind == PropKind.Flowers || p.Kind == PropKind.Pebbles ||
                             p.Kind == PropKind.DryGrass;
                if (small) continue; // decoration is omitted in the LOD
                m.SolidLod.Append(model.SolidLod, p.Local, p.Rot);
                m.CutoutLod.Append(model.CutoutLod, p.Local, p.Rot);
            }
            return m;
        }
    }
}
