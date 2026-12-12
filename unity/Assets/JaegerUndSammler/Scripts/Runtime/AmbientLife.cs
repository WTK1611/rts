using System.Collections.Generic;
using JaegerUndSammler.Core;
using UnityEngine;

namespace JaegerUndSammler
{
    /// <summary>
    /// Demo wildlife per chunk (deterministic from the seed), until the server
    /// streams real animals. Species follows the biome.
    /// </summary>
    public sealed class AmbientLife : MonoBehaviour
    {
        public WorldStreamer World;
        public int maxAnimals = 70;
        public System.Func<Vector3, Vector3?> NearestThreat;

        readonly Dictionary<(int, int), List<GameObject>> byChunk = new Dictionary<(int, int), List<GameObject>>();
        int count;

        public void Attach(WorldStreamer world)
        {
            World = world;
            world.ChunkLoaded += OnLoaded;
            world.ChunkUnloaded += OnUnloaded;
        }

        void OnDestroy()
        {
            if (World == null) return;
            World.ChunkLoaded -= OnLoaded;
            World.ChunkUnloaded -= OnUnloaded;
        }

        void OnUnloaded(ChunkView c)
        {
            if (!byChunk.TryGetValue((c.CX, c.CZ), out var list)) return;
            foreach (var go in list) if (go != null) Destroy(go);
            count -= list.Count;
            byChunk.Remove((c.CX, c.CZ));
        }

        void OnLoaded(ChunkView c)
        {
            var ts = World.Sampler;
            int n = TerrainBuilder.ChunkTiles;
            var rng = new Rng(ts.Seed ^ 0x41a1, c.CX, c.CZ);
            var list = new List<GameObject>();

            // Fish in water tiles
            int fish = 0;
            for (int k = 0; k < 12 && fish < 4; k++)
            {
                int i = c.CX * n + rng.Range(0, n), j = c.CZ * n + rng.Range(0, n);
                if (!ts.Tile(i, j).IsWater) continue;
                Spawn(list, CreatureKind.Fish, rng.Range(0, 4), new Vector3(i + 0.5f, 0, j + 0.5f), true, 1.5f);
                fish++;
            }

            if (count + list.Count < maxAnimals && rng.Chance(0.55f))
            {
                int ci = c.CX * n + rng.Range(2, n - 2), cj = c.CZ * n + rng.Range(2, n - 2);
                var t = ts.Tile(ci, cj);
                if (!t.IsWater && t.biome != Biome.Gebirge && t.biome != Biome.Lava)
                {
                    var (kind, group) = Pick(t.biome, ts.NearWater(ci, cj), rng);
                    for (int g = 0; g < group; g++)
                    {
                        var p = new Vector3(ci + 0.5f + rng.Range(-2f, 2f), 0, cj + 0.5f + rng.Range(-2f, 2f));
                        if (!ts.Walkable(p.x, p.z) && kind != CreatureKind.Alligator) continue;
                        Spawn(list, kind, rng.Range(0, 4), p, false, kind == CreatureKind.Hare ? 4f : 7f);
                    }
                }
            }
            if (list.Count > 0) { byChunk[(c.CX, c.CZ)] = list; count += list.Count; }
        }

        static (CreatureKind, int) Pick(Biome b, bool shore, Rng r)
        {
            if (shore && r.Chance(0.35f)) return (CreatureKind.Alligator, 1);
            switch (b)
            {
                case Biome.Wiesen:
                    return r.Chance(0.35f) ? (CreatureKind.Mammoth, r.Range(2, 4)) : r.Chance(0.5f) ? (CreatureKind.Deer, r.Range(2, 4)) : (CreatureKind.Hare, r.Range(1, 3));
                case Biome.Wald:
                    return r.Chance(0.3f) ? (CreatureKind.Bear, 1) : r.Chance(0.4f) ? (CreatureKind.Wolf, r.Range(2, 4)) : r.Chance(0.5f) ? (CreatureKind.Megaloceros, 1) : (CreatureKind.Reindeer, r.Range(2, 4));
                case Biome.Savanne:
                    return r.Chance(0.35f) ? (CreatureKind.CaveLion, r.Range(1, 3)) : (CreatureKind.Bison, r.Range(3, 5));
                case Biome.Wueste:
                    return (CreatureKind.Hare, 1);
                case Biome.Felsen:
                    return r.Chance(0.5f) ? (CreatureKind.Mammoth, 2) : (CreatureKind.Reindeer, 2);
                default:
                    return (CreatureKind.Bison, 2);
            }
        }

        void Spawn(List<GameObject> list, CreatureKind kind, int variant, Vector3 pos, bool water, float roam)
        {
            var go = new GameObject(kind.ToString());
            go.transform.SetParent(transform, false);
            var agent = go.AddComponent<AnimalAgent>();
            var fig = VoxelFigure.Create(VoxelCreatures.Get(kind, variant), go.transform, "Figur");
            agent.Init(World, fig, pos, water);
            agent.roam = roam;
            agent.NearestThreat = NearestThreat;
            agent.Teleport(pos);
            go.transform.rotation = Quaternion.Euler(0, Random.Range(0, 360f), 0);
            list.Add(go);
        }
    }
}
