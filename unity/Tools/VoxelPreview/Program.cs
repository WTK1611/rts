using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using JaegerUndSammler.Core;

// Exports meshes from the C# core into a compact binary file for the three.js preview.
// All vertices are pre-transformed into Unity world space (left-handed, y up); the viewer mirrors z.
static class Exporter
{
    sealed class Item { public string name; public int mat; public float[] pos; public sbyte[] nrm; public byte[] col; public uint[] idx; public bool shadow = true; public string tag = ""; }
    static readonly List<Item> items = new List<Item>();

    static byte PalIndex(Vec2 uv) { int x = (int)(uv.x * 16), y = (int)(uv.y * 16); return (byte)(y * 16 + x); }

    static void Add(string name, int mat, MeshData m, Vec3 off, float rotDeg = 0, float scale = 1, string tag = "", bool shadow = true)
    {
        if (m == null || m.IsEmpty) return;
        double a = rotDeg * Math.PI / 180; float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
        var it = new Item { name = name, mat = mat, tag = tag, shadow = shadow };
        int n = m.VertexCount;
        it.pos = new float[n * 3]; it.nrm = new sbyte[n * 3]; it.col = new byte[n];
        for (int i = 0; i < n; i++)
        {
            var p = m.Positions[i] * scale; var q = m.Normals[i];
            // Unity Quaternion.Euler(0, a, 0)
            it.pos[i * 3] = p.x * c + p.z * s + off.x; it.pos[i * 3 + 1] = p.y + off.y; it.pos[i * 3 + 2] = -p.x * s + p.z * c + off.z;
            it.nrm[i * 3] = (sbyte)Math.Round((q.x * c + q.z * s) * 127); it.nrm[i * 3 + 1] = (sbyte)Math.Round(q.y * 127); it.nrm[i * 3 + 2] = (sbyte)Math.Round((-q.x * s + q.z * c) * 127);
            it.col[i] = PalIndex(m.UVs[i]);
        }
        it.idx = m.Indices.Select(x => (uint)x).ToArray();
        items.Add(it);
    }

    static void AddModel(string name, ModelMesh mm, Vec3 off, float rot, string tag = "", bool shadow = true)
    {
        Add(name, 0, mm.Solid, off, rot, 1, tag, shadow);
        Add(name + "+", 1, mm.Cutout, off, rot, 1, tag, shadow);
    }

    static void AddCreature(string name, CreatureModel cm, Vec3 off, float rot, string tag = "")
    {
        foreach (var p in cm.Parts)
        {
            double a = rot * Math.PI / 180; float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            var j = p.Joint; var jr = new Vec3(j.x * c + j.z * s, j.y, -j.x * s + j.z * c);
            Add(name + "-" + p.Role, 0, p.Mesh, off + jr, rot, 1, tag);
        }
    }

    static SpawnArea PickLivelySpawn(int seed, TerrainSampler ts)
    {
        var spawns = WorldGen.SpawnsFromSeed(seed);
        SpawnArea best = spawns[0]; float bestScore = float.MinValue;
        foreach (var s in spawns)
        {
            var biomes = new HashSet<Biome>(); int trees = 0, water = 0, rough = 0;
            for (int dj = -12; dj <= 12; dj += 2)
                for (int di = -12; di <= 12; di += 2)
                {
                    int i = s.cx + di, j = s.cy + dj; var t = ts.Tile(i, j);
                    biomes.Add(t.biome); if (t.IsWater) water++;
                    if (t.biome == Biome.Felsen || t.biome == Biome.Gebirge) rough++;
                    if (WorldGen.HasTreeAt(seed, i, j)) trees++;
                }
            float score = biomes.Count * 2f + Math.Min(trees, 40) * 0.12f + (water > 0 ? 3f : 0) + Math.Min(rough, 10) * 0.15f - Math.Max(0, water - 40) * 0.1f;
            if (score > bestScore) { bestScore = score; best = s; }
        }
        return best;
    }

    static void Main(string[] args)
    {
        int seed = args.Length > 0 ? int.Parse(args[0]) : 81;
        string mode = args.Length > 1 ? args[1] : "world";
        int radius = args.Length > 2 ? int.Parse(args[2]) : 2;
        string outPath = args.Length > 3 ? args[3] : $"{mode}.bin";
        var meta = new Dictionary<string, object>();
        var ts = new TerrainSampler(seed);
        if (mode == "world")
        {
            var sp = PickLivelySpawn(seed, ts);
            float cxw = sp.cx + 0.5f, czw = sp.cy + 0.5f; float cy = ts.SurfaceY(cxw, czw);
            meta["camp"] = new[] { cxw, cy, czw };
            meta["seed"] = seed;
            int ccx = (int)Math.Floor(cxw / TerrainBuilder.ChunkTiles), ccz = (int)Math.Floor(czw / TerrainBuilder.ChunkTiles);
            var sw = System.Diagnostics.Stopwatch.StartNew();
            int biomeHist = 0;
            for (int dz = -radius; dz <= radius; dz++)
                for (int dx = -radius; dx <= radius; dx++)
                {
                    int cx = ccx + dx, cz = ccz + dz;
                    var td = TerrainBuilder.Build(ts, cx, cz);
                    var org = new Vec3(cx * TerrainBuilder.ChunkTiles, 0, cz * TerrainBuilder.ChunkTiles);
                    Add($"Boden {cx},{cz}", 0, td.Ground, org);
                    Add($"Wasser {cx},{cz}", 2, td.Water, org, 0, 1, "", false);
                    var props = PropPlacer.ForChunk(ts, cx, cz);
                    // Remove a few trees right at the camp, like the server's spawn guard does.
                    var pm = PropPlacer.BuildMesh(props);
                    bool far = Math.Max(Math.Abs(dx), Math.Abs(dz)) >= 2;
                    Add($"Objekte {cx},{cz}", 0, far ? pm.SolidLod : pm.Solid, org);
                    Add($"Objekte+ {cx},{cz}", 1, far ? pm.CutoutLod : pm.Cutout, org);
                    biomeHist += props.Count;
                }
            Console.Error.WriteLine($"terrain+props {sw.ElapsedMilliseconds} ms, props {biomeHist}");
            var camp = new Vec3(cxw, cy, czw);
            Vec3 G(float dx, float dz) { float x = cxw + dx, z = czw + dz; return new Vec3(x, ts.SurfaceY(x, z), z); }
            AddModel("Lagerfeuer", VoxelModels.Get(PropKind.Campfire, 0), camp, 0, "camp");
            AddModel("Flamme", VoxelModels.Get(PropKind.FlameBig, 0), camp + new Vec3(0, 0.08f, 0), 0, "flame", false);
            AddModel("Flamme", VoxelModels.Get(PropKind.FlameMid, 1), camp + new Vec3(0.12f, 0.07f, 0.1f), 40, "flame", false);
            AddModel("Flamme", VoxelModels.Get(PropKind.FlameSmall, 2), camp + new Vec3(-0.13f, 0.07f, -0.06f), 90, "flame", false);
            AddModel("Totem", VoxelModels.Get(PropKind.Totem, 0), G(2.1f, 1.1f), 225, "camp", false);
            AddModel("Zelt", VoxelModels.Get(PropKind.Tent, 0), G(-2.6f, -1.6f), 30, "camp");
            AddModel("Holzstapel", VoxelModels.Get(PropKind.LogPile, 0), G(1.6f, -2.3f), 15, "camp");
            for (int i = 0; i < 5; i++)
            {
                var look = HumanLook.FromSeed(seed * 31 + i, 0, i == 0);
                if (i == 1) look.Tool = ToolKind.Basket;
                double a = i * Math.PI * 2 / 5 + 0.4;
                float r = i == 0 ? 1.5f : 1.9f + (i % 2) * 0.6f;
                var p = G((float)Math.Cos(a) * r, (float)Math.Sin(a) * r);
                // face the fire: Unity yaw where +z is forward
                float yaw = (float)(Math.Atan2(cxw - p.x, czw - p.z) * 180 / Math.PI);
                AddCreature($"Mensch{i}", VoxelCreatures.Human(look), p, yaw + (i == 3 ? 160 : 0), "tribe");
            }
            // A few animals on walkable ground around the camp (deterministic search).
            var herd = new (CreatureKind k, float d, float ang)[] {
                (CreatureKind.Mammoth, 9, 0.6f), (CreatureKind.Mammoth, 10.5f, 0.75f), (CreatureKind.Deer, 7, 2.4f), (CreatureKind.Deer, 7.8f, 2.55f),
                (CreatureKind.Hare, 4.5f, 3.6f), (CreatureKind.Bison, 11, 4.3f), (CreatureKind.Bison, 12, 4.45f), (CreatureKind.Wolf, 13, 5.4f), (CreatureKind.Bear, 14, 1.7f) };
            int vi = 0;
            foreach (var (k, d, ang) in herd)
            {
                for (int tries = 0; tries < 24; tries++)
                {
                    float aa = ang + tries * 0.21f, dd = d + (tries % 4) * 0.7f;
                    float x = cxw + (float)Math.Cos(aa) * dd, z = czw + (float)Math.Sin(aa) * dd;
                    if (!ts.Walkable(x, z)) continue;
                    if (props_near(ts, seed, x, z)) continue;
                    AddCreature($"{k}{vi}", VoxelCreatures.Get(k, vi % 4), new Vec3(x, ts.SurfaceY(x, z), z), (vi * 73) % 360, "animal");
                    break;
                }
                vi++;
            }
            // fish in nearby water
            int fish = 0;
            for (int j = sp.cy - 20; j <= sp.cy + 20 && fish < 6; j += 3)
                for (int i = sp.cx - 20; i <= sp.cx + 20 && fish < 6; i += 3)
                    if (ts.Tile(i, j).IsWater) { AddCreature($"Fisch{fish}", VoxelCreatures.Get(CreatureKind.Fish, fish % 4), new Vec3(i + 0.5f, TerrainSampler.WaterSurfaceY - 0.12f, j + 0.5f), fish * 61, "fish"); fish++; }
        }
        else
        {
            // Gallery: every model in rows on a flat platform.
            float x = 0, z = 0, rowDepth = 0;
            foreach (PropKind k in Enum.GetValues(typeof(PropKind)))
            {
                if (k == PropKind.Volcano || k == PropKind.FlameSmall || k == PropKind.FlameMid || k == PropKind.FlameBig) continue;
                int vars = Math.Min(VoxelModels.Variants(k), k == PropKind.Totem ? 2 : 3);
                float w = k == PropKind.Sequoia ? 3f : k == PropKind.Stonehenge ? 3.6f : k == PropKind.Steinkreis ? 2.8f : 1.6f;
                for (int v = 0; v < vars; v++)
                {
                    if (x + w > 30) { x = 0; z += rowDepth + 0.6f; rowDepth = 0; }
                    AddModel($"{k}-{v}", VoxelModels.Get(k, v), new Vec3(x + w / 2, 0, z + w / 2), 0);
                    x += w; rowDepth = Math.Max(rowDepth, w);
                }
            }
            z += rowDepth + 1;
            AddModel("Volcano", VoxelModels.Get(PropKind.Volcano, 0), new Vec3(36, 0, 8), 0);
            x = 0.8f;
            foreach (CreatureKind k in Enum.GetValues(typeof(CreatureKind)))
            {
                var cm = k == CreatureKind.Human ? VoxelCreatures.Human(HumanLook.FromSeed(3, 0, true)) : VoxelCreatures.Get(k, 0);
                float w = Math.Max(1.0f, cm.Length + 0.6f);
                AddCreature($"{k}", cm, new Vec3(x + w / 2, 0, z + 1.6f), 200, "animal");
                x += w;
            }
            for (int i = 0; i < 6; i++)
                AddCreature($"Mensch{i}", VoxelCreatures.Human(HumanLook.FromSeed(i * 17 + 2, i, i == 0)), new Vec3(1 + i * 0.9f, 0, z + 4.2f), 180, "tribe");
            meta["camp"] = new[] { 16f, 0f, z / 2 + 2 };
            meta["gallery"] = true;
        }

        // Palettes: 4 seasons + emission, 256 RGBA each.
        var pals = new List<byte>();
        for (int s = 0; s < 4; s++) foreach (var c in VoxelPalette.Build((Season)s)) { pals.Add(c.r); pals.Add(c.g); pals.Add(c.b); pals.Add(c.a); }
        foreach (var c in VoxelPalette.BuildEmission()) { pals.Add(c.r); pals.Add(c.g); pals.Add(c.b); pals.Add(c.a); }

        // Compact quad format: per quad 4 vertices as uint16 (quantised per mesh) + normal (3 x int8) + palette index.
        using var body = new MemoryStream();
        var bw = new BinaryWriter(body);
        void Align() { while (body.Length % 4 != 0) bw.Write((byte)0); }
        long palOff = body.Position; bw.Write(pals.ToArray()); Align();
        var entries = new List<string>();
        long quads = 0;
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        foreach (var it in items)
        {
            int vc = it.pos.Length / 3, qc = vc / 4;
            float[] mn = { float.MaxValue, float.MaxValue, float.MaxValue }, mx = { float.MinValue, float.MinValue, float.MinValue };
            for (int i = 0; i < vc; i++) for (int a = 0; a < 3; a++) { mn[a] = Math.Min(mn[a], it.pos[i * 3 + a]); mx[a] = Math.Max(mx[a], it.pos[i * 3 + a]); }
            float[] sc = new float[3];
            for (int a = 0; a < 3; a++) sc[a] = Math.Max(1e-6f, (mx[a] - mn[a]) / 65535f);
            long po = body.Position;
            for (int i = 0; i < vc; i++) for (int a = 0; a < 3; a++) bw.Write((ushort)Math.Round((it.pos[i * 3 + a] - mn[a]) / sc[a]));
            Align();
            long no = body.Position;
            for (int q = 0; q < qc; q++) { int v0 = q * 4; bw.Write(it.nrm[v0 * 3]); bw.Write(it.nrm[v0 * 3 + 1]); bw.Write(it.nrm[v0 * 3 + 2]); bw.Write(it.col[v0]); }
            quads += qc;
            string F(float x) => x.ToString("R", inv);
            entries.Add($"{{\"n\":{Json(it.name)},\"m\":{it.mat},\"t\":{Json(it.tag)},\"s\":{(it.shadow ? 1 : 0)},\"q\":{qc},\"po\":{po},\"no\":{no},\"o\":[{F(mn[0])},{F(mn[1])},{F(mn[2])}],\"k\":[{F(sc[0])},{F(sc[1])},{F(sc[2])}]}}");
        }
        var metaJson = string.Join(",", meta.Select(kv => $"{Json(kv.Key)}:{ToJson(kv.Value)}"));
        var header = $"{{\"pal\":{palOff},\"meta\":{{{metaJson}}},\"items\":[{string.Join(",", entries)}]}}";
        var hb = Encoding.UTF8.GetBytes(header);
        using var f2 = File.Create(outPath);
        var w2 = new BinaryWriter(f2);
        w2.Write(0x324C5856); // 'VXL2'
        int pad = (4 - (hb.Length % 4)) % 4;
        w2.Write(hb.Length + pad); w2.Write(hb); for (int i = 0; i < pad; i++) w2.Write((byte)' ');
        body.Position = 0; body.CopyTo(f2);
        Console.Error.WriteLine($"{mode}: {items.Count} meshes, {quads} quads, {f2.Length / 1024} KB");
    }

    static bool props_near(TerrainSampler ts, int seed, float x, float z)
    {
        int i = (int)Math.Floor(x), j = (int)Math.Floor(z);
        return WorldGen.HasTreeAt(seed, i, j) || WorldGen.HasBushAt(seed, i, j) || WorldGen.HasStoneAt(seed, i, j);
    }
    static string Json(string s) => "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
    static string ToJson(object o) => o switch
    {
        float[] a => "[" + string.Join(",", a.Select(v => v.ToString(System.Globalization.CultureInfo.InvariantCulture))) + "]",
        bool b => b ? "true" : "false",
        int i => i.ToString(),
        _ => Json(o.ToString()),
    };
}
