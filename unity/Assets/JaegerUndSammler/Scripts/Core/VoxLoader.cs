// Reads MagicaVoxel files (.vox, version 150/200, first model).
// Colours are mapped onto the nearest world-palette index,
// so imported models follow the seasons automatically.
// MagicaVoxel is Z-up; mapped here to Unity's Y-up (x, z, y).
using System;
using System.IO;
using System.Text;

namespace JaegerUndSammler.Core
{
    public static class VoxLoader
    {
        public static VoxelGrid Load(byte[] bytes, float voxelSize = 1f / 16f)
        {
            using (var br = new BinaryReader(new MemoryStream(bytes)))
            {
                if (Encoding.ASCII.GetString(br.ReadBytes(4)) != "VOX ") throw new InvalidDataException("No .vox file");
                br.ReadInt32(); // version
                int sx = 0, sy = 0, sz = 0;
                byte[] xyzi = null;
                var palette = new uint[256];
                bool hasPalette = false;
                bool gotSize = false;

                // Walk the chunks (MAIN contains SIZE/XYZI/RGBA as children).
                while (br.BaseStream.Position + 12 <= br.BaseStream.Length)
                {
                    string id = Encoding.ASCII.GetString(br.ReadBytes(4));
                    int content = br.ReadInt32();
                    int children = br.ReadInt32();
                    long start = br.BaseStream.Position;
                    if (id == "MAIN") continue; // children follow directly
                    if (id == "SIZE" && !gotSize)
                    {
                        sx = br.ReadInt32(); sy = br.ReadInt32(); sz = br.ReadInt32();
                        gotSize = true;
                    }
                    else if (id == "XYZI" && xyzi == null)
                    {
                        int n = br.ReadInt32();
                        xyzi = br.ReadBytes(n * 4);
                    }
                    else if (id == "RGBA")
                    {
                        for (int i = 0; i < 256; i++)
                        {
                            byte r = br.ReadByte(), g = br.ReadByte(), b = br.ReadByte(); br.ReadByte();
                            // MagicaVoxel: colour i+1 sits at position i
                            if (i < 255) palette[i + 1] = ((uint)r << 16) | ((uint)g << 8) | b;
                        }
                        hasPalette = true;
                    }
                    br.BaseStream.Position = start + content; // child chunks follow and are read flat
                }
                if (!gotSize || xyzi == null) throw new InvalidDataException("No model in the .vox file");
                if (!hasPalette) for (int i = 1; i < 256; i++) palette[i] = DefaultPalette(i);

                var map = new byte[256];
                var world = VoxelPalette.Build(Season.Summer);
                // Exported with the world palette? Then keep indices 1:1 (seasonal semantics stay intact).
                int same = 0;
                for (int i = 1; i < 256; i++) if (palette[i] == world[i].ToHex()) same++;
                bool identity = hasPalette && same >= 200;
                for (int i = 1; i < 256; i++) map[i] = identity ? (byte)i : VoxelPalette.Nearest(palette[i], world);

                // vox: x, y (depth), z (up) -> grid: x, y=z, z=y
                var grid = new VoxelGrid(sx, sz, sy, voxelSize);
                for (int k = 0; k + 3 < xyzi.Length; k += 4)
                    grid.Set(xyzi[k], xyzi[k + 2], xyzi[k + 1], map[xyzi[k + 3]]);
                return grid;
            }
        }

        /// <summary>Writes a grid as .vox (world palette, indices 1:1) for editing in MagicaVoxel.</summary>
        public static byte[] Save(VoxelGrid g)
        {
            var world = VoxelPalette.Build(Season.Summer);
            var voxels = new System.Collections.Generic.List<byte>();
            int count = 0;
            for (int y = 0; y < g.SY; y++)
                for (int z = 0; z < g.SZ; z++)
                    for (int x = 0; x < g.SX; x++)
                    {
                        byte c = g.Data[g.Index(x, y, z)];
                        if (c == 0) continue;
                        voxels.Add((byte)x); voxels.Add((byte)z); voxels.Add((byte)y); voxels.Add(c);
                        count++;
                    }
            using (var ms = new MemoryStream())
            using (var bw = new BinaryWriter(ms))
            {
                void Header(string id, int content, int children)
                {
                    bw.Write(Encoding.ASCII.GetBytes(id)); bw.Write(content); bw.Write(children);
                }
                int sizeChunk = 12 + 12;
                int xyziChunk = 12 + 4 + count * 4;
                int rgbaChunk = 12 + 256 * 4;
                bw.Write(Encoding.ASCII.GetBytes("VOX "));
                bw.Write(150);
                Header("MAIN", 0, sizeChunk + xyziChunk + rgbaChunk);
                Header("SIZE", 12, 0);
                bw.Write(g.SX); bw.Write(g.SZ); bw.Write(g.SY);
                Header("XYZI", 4 + count * 4, 0);
                bw.Write(count);
                bw.Write(voxels.ToArray());
                Header("RGBA", 256 * 4, 0);
                for (int i = 0; i < 256; i++)
                {
                    // Position i = colour index i+1
                    var c = i + 1 < 256 ? world[i + 1] : new Rgba(0, 0, 0, 255);
                    bw.Write(c.r); bw.Write(c.g); bw.Write(c.b); bw.Write((byte)255);
                }
                bw.Flush();
                return ms.ToArray();
            }
        }

        static uint DefaultPalette(int i)
        {
            // Approximation of the MagicaVoxel default palette (6x6x6 colour cube + grey ramps).
            if (i <= 215)
            {
                int k = i - 1;
                int r = 5 - k / 36 % 6, g = 5 - k / 6 % 6, b = 5 - k % 6;
                return (uint)((r * 51) << 16 | (g * 51) << 8 | b * 51);
            }
            int v = (255 - i) * 6;
            return (uint)(v << 16 | v << 8 | v);
        }
    }
}
