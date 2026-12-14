using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using JaegerUndSammler.Core;

// Checks for the Unity-free core: determinism, .vox round trip, mesh budgets.
// Usage: dotnet run --project Tools/CoreTests [-- seed]
static class CoreTests
{
    static int failures;

    static void Check(bool ok, string what)
    {
        Console.WriteLine((ok ? "  ok    " : "  FEHLER ") + what);
        if (!ok) failures++;
    }

    static int Main(string[] args)
    {
        int seed = args.Length > 0 ? int.Parse(args[0]) : 81;
        var ts = new TerrainSampler(seed);

        Console.WriteLine("Determinismus");
        var a = TerrainBuilder.Build(ts, 9, 9);
        var b = TerrainBuilder.Build(new TerrainSampler(seed), 9, 9);
        Check(a.Ground.Positions.SequenceEqual(b.Ground.Positions) && a.Ground.Indices.SequenceEqual(b.Ground.Indices), "Gelände-Chunk ist bei gleichem Seed identisch");
        var pa = PropPlacer.ForChunk(ts, 9, 9).Select(p => p.Id).ToList();
        var pb = PropPlacer.ForChunk(new TerrainSampler(seed), 9, 9).Select(p => p.Id).ToList();
        Check(pa.SequenceEqual(pb), $"Objekte im Chunk sind identisch ({pa.Count})");

        Console.WriteLine(".vox-Roundtrip (MagicaVoxel)");
        int same = 0, total = 0;
        foreach (PropKind k in Enum.GetValues(typeof(PropKind)))
            for (int v = 0; v < Math.Min(2, VoxelModels.Variants(k)); v++)
            {
                var g = VoxelModels.BuildGrid(k, v);
                var g2 = VoxLoader.Load(VoxLoader.Save(g), g.VoxelSize);
                total++;
                if (g.SX == g2.SX && g.SY == g2.SY && g.SZ == g2.SZ && g.Data.SequenceEqual(g2.Data)) same++;
            }
        Check(same == total, $"{same}/{total} Modelle unverändert nach Speichern und Laden");

        Console.WriteLine("Mesh-Budgets (Vertices)");
        foreach (var (k, max) in new[] { (PropKind.TreeDeciduous, 4000), (PropKind.TreeConifer, 3000), (PropKind.Bush, 2000), (PropKind.Stone, 900), (PropKind.GrassTuft, 160), (PropKind.Flowers, 450), (PropKind.Mushroom, 1200) })
        {
            int n = VoxelModels.Variants(k), sum = 0;
            for (int v = 0; v < n; v++) { var m = VoxelModels.Get(k, v); sum += m.Solid.VertexCount + m.Cutout.VertexCount; }
            Check(sum / n <= max, $"{k,-14} Ø {sum / n,5} (Grenze {max})");
        }
        foreach (CreatureKind k in Enum.GetValues(typeof(CreatureKind)))
        {
            var cm = k == CreatureKind.Human ? VoxelCreatures.Human(HumanLook.FromSeed(1, 0)) : VoxelCreatures.Get(k);
            int verts = cm.Parts.Sum(p => p.Mesh.VertexCount);
            Check(verts <= 6000, $"{k,-14} {verts,5} Vertices, {cm.Parts.Count} Teile");
        }

        Console.WriteLine("Chunks rund um den Spawn");
        var sp = WorldGen.SpawnsFromSeed(seed)[0];
        int ccx = MathX.FloorDiv(sp.cx, TerrainBuilder.ChunkTiles), ccz = MathX.FloorDiv(sp.cy, TerrainBuilder.ChunkTiles);
        long ground = 0, full = 0, lod = 0; var sw = Stopwatch.StartNew();
        for (int dz = -1; dz <= 1; dz++)
            for (int dx = -1; dx <= 1; dx++)
            {
                var t = TerrainBuilder.Build(ts, ccx + dx, ccz + dz);
                var pm = PropPlacer.BuildMesh(PropPlacer.ForChunk(ts, ccx + dx, ccz + dz));
                ground += t.Ground.VertexCount;
                full += pm.Solid.VertexCount + pm.Cutout.VertexCount;
                lod += pm.SolidLod.VertexCount + pm.CutoutLod.VertexCount;
            }
        Console.WriteLine($"  3x3 Chunks: Boden {ground / 1000}k, Objekte {full / 1000}k (LOD {lod / 1000}k) Vertices, {sw.ElapsedMilliseconds} ms");
        Check(lod * 2 < full, "LOD halbiert die Objekt-Vertices mindestens");

        Console.WriteLine(failures == 0 ? "Alles in Ordnung." : $"{failures} Prüfung(en) fehlgeschlagen.");
        return failures == 0 ? 0 : 1;
    }
}
