// One 16x16 palette for the whole world (MagicaVoxel principle).
// Every voxel stores only an index; the mesh UV points to that texel.
// Seasons swap the palette texture instead of rebuilding meshes:
// leaves turn red, grass turns to snow, water to ice. Alpha 0 = cut out (bare in winter).
using System;

namespace JaegerUndSammler.Core
{
    public struct Rgba
    {
        public byte r, g, b, a;
        public Rgba(byte r, byte g, byte b, byte a = 255) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Rgba Hex(uint hex, byte a = 255) => new Rgba((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, a);

        public static Rgba Lerp(Rgba x, Rgba y, float t)
        {
            t = MathX.Clamp01(t);
            return new Rgba(
                (byte)Math.Round(x.r + (y.r - x.r) * t), (byte)Math.Round(x.g + (y.g - x.g) * t),
                (byte)Math.Round(x.b + (y.b - x.b) * t), (byte)Math.Round(x.a + (y.a - x.a) * t));
        }

        public Rgba Scale(float f) => new Rgba(
            (byte)MathX.Clamp(r * f, 0, 255), (byte)MathX.Clamp(g * f, 0, 255), (byte)MathX.Clamp(b * f, 0, 255), a);

        public uint ToHex() => ((uint)r << 16) | ((uint)g << 8) | b;
    }

    /// <summary>Semantic palette indices (0 = empty).</summary>
    public static class P
    {
        // --- Terrain tops, 3 shades each (index + 0..2)
        public const byte Wiesen = 1, Wald = 4, Savanne = 7, Wueste = 10, Felsen = 13, Gebirge = 16,
            Canyon = 19, LavaCrust = 22, Sand = 25, Snow = 28;
        public const byte LavaGlow = 31, LavaGlow2 = 32;
        // --- Soil and rock
        public const byte SoilMeadow = 33, SoilForest = 34, SoilSavanna = 35, SoilDesert = 36, SoilRock = 37,
            SoilCanyon = 38, SoilLava = 39, SoilSand = 40;
        public const byte Strata = 41;        // 4 bands 41..44
        public const byte CanyonStrata = 45;  // 3 bands 45..47
        public const byte Bedrock = 48, Mud = 49, Pebble = 50, Mud2 = 51;
        // --- Water (own material, transparent)
        public const byte WaterShallow = 54, WaterDeep = 55, WaterRiver = 56, Foam = 57;
        // --- Small vegetation on the ground
        public const byte Grass = 58;        // 3 shades 58..60
        public const byte DryGrass = 61, Reed = 62, ReedTop = 63;
        // --- Flora
        public const byte Bark = 64, Bark2 = 65, BarkDark = 66;
        public const byte Leaf = 67;          // 4 shades 67..70
        public const byte Blossom = 71;
        public const byte Conifer = 72, Conifer2 = 73, ConiferSnow = 74;
        public const byte SequoiaBark = 75, SequoiaBark2 = 76, SequoiaNeedle = 77, SequoiaNeedle2 = 78;
        public const byte BushLeaf = 79, BushLeaf2 = 80, Berry = 81, BerryDark = 82;
        public const byte Stone = 83, Stone2 = 84, Stone3 = 85, StoneMoss = 86;
        public const byte MushroomCap = 87, MushroomDots = 88, MushroomStem = 89;
        public const byte Herb = 90, Herb2 = 91, HerbFlower = 92;
        public const byte Cactus = 93, Cactus2 = 94, CactusFlower = 95;
        public const byte FlowerRed = 96, FlowerYellow = 97, FlowerBlue = 98, FlowerWhite = 99, FlowerStem = 100;
        public const byte Wood = 101, WoodCut = 102, Twig = 103;
        public const byte VolcanoRock = 105, VolcanoRock2 = 106, Ash = 107, VolcanoLava = 108;
        public const byte Megalith = 109, Megalith2 = 110, MegalithGlow = 111, Moss = 112;
        public const byte Ice = 113, SnowCap = 114, Bone = 115, Horn = 116;
        // --- People
        public const byte Skin = 128;         // 4 tones 128..131
        public const byte HairBlack = 132, HairBrown = 133, HairRed = 134, HairBlond = 135, HairGrey = 136;
        public const byte Fur = 137, Fur2 = 138, Fur3 = 139, Leather = 140, Leather2 = 141;
        public const byte Eye = 143, EyeWhite = 144, Mouth = 145, PaintRed = 146, PaintBlue = 147;
        public const byte ToolWood = 148, Flint = 149, FeatherRed = 150, FeatherWhite = 151, Basket = 152;
        public const byte Player = 160;       // 10 player colors 160..169
        // --- Fire and camp
        public const byte FlameYellow = 170, FlameOrange = 171, FlameRed = 172, Ember = 173, Charcoal = 174;
        public const byte Hide = 176, Hide2 = 177, TotemPaint = 178, TotemWood = 179, TotemWood2 = 180;
        // --- Animals
        public const byte Mammoth = 192, Mammoth2 = 193, Mammoth3 = 194, Tusk = 195;
        public const byte Bison = 196, Bison2 = 197, BisonMane = 198, AnimalHorn = 199;
        public const byte Deer = 200, Deer2 = 201, DeerBelly = 202, Antler = 203;
        public const byte Hare = 204, Hare2 = 205, HareBelly = 206;
        public const byte Reindeer = 207, Reindeer2 = 208, Megaloceros = 209, Megaloceros2 = 210;
        public const byte Lion = 211, Lion2 = 212, LionMane = 213;
        public const byte Gator = 214, Gator2 = 215, GatorBelly = 216;
        public const byte Bear = 217, Bear2 = 218, Fish = 219, Fish2 = 220, Shark = 221, Shark2 = 222;
        public const byte Whale = 223, Whale2 = 224, Hoof = 225, Pink = 226, Wolf = 227, Wolf2 = 228;
    }

    public static class VoxelPalette
    {
        public const int Side = 16;
        public const int Count = Side * Side;

        /// <summary>Indices that turn transparent seasonally and therefore must not hide neighbour faces.</summary>
        public static readonly byte[] CutoutGroup = BuildCutoutGroups();

        static byte[] BuildCutoutGroups()
        {
            var g = new byte[Count];
            void S(byte grp, params byte[] idx) { foreach (var i in idx) g[i] = grp; }
            S(1, P.Leaf, P.Leaf + 1, P.Leaf + 2, P.Leaf + 3, P.Blossom, P.BushLeaf, P.BushLeaf2, P.Berry, P.BerryDark);
            S(2, P.Grass, P.Grass + 1, P.Grass + 2);
            S(3, P.FlowerRed, P.FlowerYellow, P.FlowerBlue, P.FlowerWhite, P.FlowerStem, P.HerbFlower, P.CactusFlower);
            S(4, P.WaterShallow, P.WaterDeep, P.WaterRiver, P.Foam);
            return g;
        }

        /// <summary>UV of the texel centre for a palette index.</summary>
        public static Vec2 UV(byte idx) => new Vec2(((idx % Side) + 0.5f) / Side, ((idx / Side) + 0.5f) / Side);

        public static readonly uint[] PlayerColors =
        {
            0x4aa3ff, 0xff5a4a, 0x55d06a, 0xffc93c, 0xc77dff, 0xff8fd0, 0x3fe0d0, 0xff9b3d, 0xa0a0ff, 0xe0e0e0,
        };

        /// <summary>Palette for one season. All colours are sRGB.</summary>
        public static Rgba[] Build(Season season)
        {
            var c = new Rgba[Count];
            void S(byte i, uint hex, byte a = 255) => c[i] = Rgba.Hex(hex, a);
            void S3(byte i, uint a, uint b, uint d) { S(i, a); S((byte)(i + 1), b); S((byte)(i + 2), d); }

            // ---------- Summer base ----------
            S3(P.Wiesen, 0x86b94a, 0x7cb043, 0x93c457);
            S3(P.Wald, 0x4f8b38, 0x467f32, 0x5a9741);
            S3(P.Savanne, 0xc8b45c, 0xbba954, 0xd3c06a);
            S3(P.Wueste, 0xe9cf8f, 0xdfc483, 0xf0d89c);
            S3(P.Felsen, 0x9c968c, 0x8f8981, 0xa8a297);
            S3(P.Gebirge, 0x7f7a74, 0x736e69, 0x8b8680);
            S3(P.Canyon, 0xcc7440, 0xbf6838, 0xd8834e);
            S3(P.LavaCrust, 0x3b2c29, 0x2f2422, 0x473531);
            S3(P.Sand, 0xead69c, 0xe1cb8d, 0xf1dfab);
            S3(P.Snow, 0xdfe7ee, 0xe6eef4, 0xe9eff4);
            S(P.LavaGlow, 0xff7a1e); S(P.LavaGlow2, 0xffb03a);

            S(P.SoilMeadow, 0x7a4e2c); S(P.SoilForest, 0x6a4326); S(P.SoilSavanna, 0x8f6236);
            S(P.SoilDesert, 0xc9a464); S(P.SoilRock, 0x7d7871); S(P.SoilCanyon, 0xa85a32);
            S(P.SoilLava, 0x4a3530); S(P.SoilSand, 0xcdb27a);
            S(P.Strata, 0x6b4528); S(P.Strata + 1, 0x5a3a22); S(P.Strata + 2, 0x4b301d); S(P.Strata + 3, 0x3c2617);
            S(P.CanyonStrata, 0xb8653a); S(P.CanyonStrata + 1, 0x9c4f2c); S(P.CanyonStrata + 2, 0xd08a55);
            S(P.Bedrock, 0x2f1d12); S(P.Mud, 0x5b4a35); S(P.Pebble, 0x8a8478); S(P.Mud2, 0x6d5a40);

            S(P.WaterShallow, 0x4fc4bd, 150); S(P.WaterDeep, 0x1f6c99, 205); S(P.WaterRiver, 0x48b6c8, 160);
            S(P.Foam, 0xe8fbff, 220);

            S3(P.Grass, 0x6fa83a, 0x86bf48, 0x5c9330);
            S(P.DryGrass, 0xc9b26a); S(P.Reed, 0x6f8f3a); S(P.ReedTop, 0x7a5532);

            S(P.Bark, 0x6e4a2e); S(P.Bark2, 0x7d5636); S(P.BarkDark, 0x4f3420);
            S(P.Leaf, 0x3f8f3a); S(P.Leaf + 1, 0x4a9a3e); S(P.Leaf + 2, 0x357f33); S(P.Leaf + 3, 0x56a646);
            S(P.Blossom, 0x4a9a3e);
            S(P.Conifer, 0x25583a); S(P.Conifer2, 0x2c6340); S(P.ConiferSnow, 0x25583a);
            S(P.SequoiaBark, 0x9c4a2a); S(P.SequoiaBark2, 0x8a3f22);
            S(P.SequoiaNeedle, 0x2d6a3a); S(P.SequoiaNeedle2, 0x37763f);
            S(P.BushLeaf, 0x3d7d35); S(P.BushLeaf2, 0x4b8c3c); S(P.Berry, 0xd6283c); S(P.BerryDark, 0x8c1a40);
            S(P.Stone, 0x9a958d); S(P.Stone2, 0x86817a); S(P.Stone3, 0xaba69d); S(P.StoneMoss, 0x6f8a45);
            S(P.MushroomCap, 0xd2352b); S(P.MushroomDots, 0xf6efe0); S(P.MushroomStem, 0xeadcc0);
            S(P.Herb, 0x5aa04a); S(P.Herb2, 0x6db65a); S(P.HerbFlower, 0xa77be0);
            S(P.Cactus, 0x4f8f4a); S(P.Cactus2, 0x3f7a3d); S(P.CactusFlower, 0x4f8f4a);
            S(P.FlowerRed, 0xe8443a); S(P.FlowerYellow, 0xf6cf3a); S(P.FlowerBlue, 0x5a8af0); S(P.FlowerWhite, 0xf4f1ea);
            S(P.FlowerStem, 0x5a9a3a);
            S(P.Wood, 0x8a5e3a); S(P.WoodCut, 0xd8b27a); S(P.Twig, 0x5e432c);
            S(P.VolcanoRock, 0x3d3533); S(P.VolcanoRock2, 0x4d4340); S(P.Ash, 0x6c6460); S(P.VolcanoLava, 0xff6a18);
            S(P.Megalith, 0x8e8a84); S(P.Megalith2, 0x7a766f); S(P.MegalithGlow, 0xe8c35a); S(P.Moss, 0x5d7d3a);
            S(P.Ice, 0xbfe3f2); S(P.SnowCap, 0xdfe7ee); S(P.Bone, 0xe9e0c8); S(P.Horn, 0x4a4038);

            S(P.Skin, 0xe8b48a); S(P.Skin + 1, 0xc98d62); S(P.Skin + 2, 0x9c6640); S(P.Skin + 3, 0x6e4329);
            S(P.HairBlack, 0x2a201a); S(P.HairBrown, 0x5a3a22); S(P.HairRed, 0xa0482a); S(P.HairBlond, 0xd8b060);
            S(P.HairGrey, 0xb8b2aa);
            S(P.Fur, 0x9a6a3e); S(P.Fur2, 0x7d5430); S(P.Fur3, 0xb98a56); S(P.Leather, 0x8a5a34); S(P.Leather2, 0x6a4024);
            S(P.Eye, 0x1c1410); S(P.EyeWhite, 0xf4efe6); S(P.Mouth, 0x8a3a2a); S(P.PaintRed, 0xc8382a); S(P.PaintBlue, 0x3a6ac8);
            S(P.ToolWood, 0x9a6c40); S(P.Flint, 0x5a5a62); S(P.FeatherRed, 0xd8402a); S(P.FeatherWhite, 0xf2eee6);
            S(P.Basket, 0xc09a5a);
            for (int i = 0; i < 10; i++) S((byte)(P.Player + i), PlayerColors[i]);

            S(P.FlameYellow, 0xffe27a); S(P.FlameOrange, 0xff9a2a); S(P.FlameRed, 0xf2501e); S(P.Ember, 0xff6a20);
            S(P.Charcoal, 0x2a2220);
            S(P.Hide, 0xc8a070); S(P.Hide2, 0xb08a5c); S(P.TotemPaint, 0xc8382a); S(P.TotemWood, 0x8a5e3a); S(P.TotemWood2, 0x6e4a2e);

            S(P.Mammoth, 0x7a4a2a); S(P.Mammoth2, 0x6a3e22); S(P.Mammoth3, 0x8e5a34); S(P.Tusk, 0xf0e6cc);
            S(P.Bison, 0x5a3a24); S(P.Bison2, 0x4a2e1c); S(P.BisonMane, 0x3a2416); S(P.AnimalHorn, 0x2e2a26);
            S(P.Deer, 0xa8703e); S(P.Deer2, 0x95622f); S(P.DeerBelly, 0xe2caa4); S(P.Antler, 0xd8c8a4);
            S(P.Hare, 0x9a8468); S(P.Hare2, 0x8a7458); S(P.HareBelly, 0xe8e0d0);
            S(P.Reindeer, 0x8a7a66); S(P.Reindeer2, 0xd8d0c0); S(P.Megaloceros, 0x9a5e32); S(P.Megaloceros2, 0x7e4a26);
            S(P.Lion, 0xc8a066); S(P.Lion2, 0xb48c54); S(P.LionMane, 0x8a5a2e);
            S(P.Gator, 0x4a6a34); S(P.Gator2, 0x3a5628); S(P.GatorBelly, 0xc8c48a);
            S(P.Bear, 0x5e4028); S(P.Bear2, 0x4a3220); S(P.Fish, 0x8ab0c8); S(P.Fish2, 0x5a7e98);
            S(P.Shark, 0x7a8a96); S(P.Shark2, 0xd8dde0); S(P.Whale, 0x34485a); S(P.Whale2, 0xc8d0d8);
            S(P.Hoof, 0x2a221c); S(P.Pink, 0xd88a8a); S(P.Wolf, 0x8a8680); S(P.Wolf2, 0xc8c4bc);

            // ---------- Seasons ----------
            switch (season)
            {
                case Season.Spring:
                    S3(P.Wiesen, 0x95cc55, 0x8bc24e, 0xa2d464);
                    S3(P.Wald, 0x5a9c40, 0x518f3a, 0x66a84a);
                    S3(P.Savanne, 0xb4b85e, 0xa8ad56, 0xc0c46a);
                    S3(P.Grass, 0x8acc4e, 0x9ed85e, 0x74b840);
                    S(P.Leaf, 0x9bdc6c); S(P.Leaf + 1, 0x8fd35f); S(P.Leaf + 2, 0x7cc452); S(P.Leaf + 3, 0xb4e88a);
                    S(P.Blossom, 0xf3b6d0);
                    S(P.BushLeaf, 0x6cbc4c); S(P.BushLeaf2, 0x82cc5e);
                    S(P.Berry, 0xf4f0e6); S(P.BerryDark, 0xf3b6d0); // blossoms instead of berries
                    S(P.CactusFlower, 0xf06aa0);
                    S(P.Conifer, 0x2f6b3a); S(P.Conifer2, 0x3a7a44); S(P.ConiferSnow, 0x4a8a4a);
                    break;

                case Season.Summer:
                    break;

                case Season.Autumn:
                    S3(P.Wiesen, 0xa8a84a, 0x9c9a42, 0xb4b256);
                    S3(P.Wald, 0x7a7e36, 0x6e7030, 0x868a40);
                    S3(P.Savanne, 0xd2b45a, 0xc8a850, 0xdcc068);
                    S3(P.Grass, 0xb4a04a, 0xc8b058, 0x9c8a3c);
                    S(P.Leaf, 0xc8401c); S(P.Leaf + 1, 0xdd7e1c); S(P.Leaf + 2, 0xe8b528); S(P.Leaf + 3, 0xa8743f);
                    S(P.Blossom, 0xd0921e);
                    S(P.BushLeaf, 0xa8582a); S(P.BushLeaf2, 0xc87a30);
                    S(P.FlowerRed, 0, 0); S(P.FlowerBlue, 0, 0); S(P.FlowerWhite, 0, 0); S(P.HerbFlower, 0, 0);
                    S(P.FlowerStem, 0xa08a40);
                    S(P.Conifer, 0x2a5a36); S(P.Conifer2, 0x31633a); S(P.ConiferSnow, 0x2a5a36);
                    S(P.Herb, 0x8a9a40); S(P.Herb2, 0x9aa84a);
                    break;

                case Season.Winter:
                    S3(P.Wiesen, 0xdfe7ee, 0xd0dbe4, 0xe9eff4);
                    S3(P.Wald, 0xd8e2ea, 0xc9d6e0, 0xe3eaf0);
                    S3(P.Savanne, 0xdde4e8, 0xced8de, 0xe6ecee);
                    S3(P.Wueste, 0xe6dcc0, 0xdccfae, 0xeee6d0);
                    S3(P.Felsen, 0xd2dae2, 0xa39d94, 0xdce5ec);
                    S3(P.Canyon, 0xd8a88a, 0xc98058, 0xe8d0c0);
                    S3(P.Sand, 0xe8e2cc, 0xddd5bb, 0xf0ebda);
                    S3(P.Grass, 0, 0, 0); c[P.Grass].a = 0; c[P.Grass + 1].a = 0; c[P.Grass + 2].a = 0;
                    S(P.DryGrass, 0xd8cfa8);
                    for (byte i = P.Leaf; i <= P.Leaf + 3; i++) c[i] = Rgba.Hex(0x6b5a42, 0);
                    S(P.Blossom, 0, 0); S(P.BushLeaf, 0, 0); S(P.BushLeaf2, 0, 0);
                    S(P.Berry, 0, 0); S(P.BerryDark, 0, 0);
                    S(P.FlowerRed, 0, 0); S(P.FlowerYellow, 0, 0); S(P.FlowerBlue, 0, 0); S(P.FlowerWhite, 0, 0);
                    S(P.FlowerStem, 0, 0); S(P.HerbFlower, 0, 0);
                    S(P.Conifer, 0x2a4e40); S(P.Conifer2, 0x34584a); S(P.ConiferSnow, 0xdfe7ee);
                    S(P.SequoiaNeedle, 0x3a5e46); S(P.SequoiaNeedle2, 0xd8e2ea);
                    S(P.StoneMoss, 0xdce5ec); S(P.Moss, 0xd3dde5);
                    S(P.Herb, 0x7a8a6a); S(P.Herb2, 0xdde6ea);
                    S(P.Reed, 0xa89a6a);
                    S(P.WaterShallow, 0xbfe3f2, 245); S(P.WaterRiver, 0xb4dcee, 240); S(P.WaterDeep, 0x8cc4e0, 235);
                    S(P.Foam, 0xf2fbff, 250);
                    S(P.Hare, 0xf2f2f0); S(P.Hare2, 0xe0e0dc); S(P.HareBelly, 0xffffff);
                    S(P.Hide, 0xc8a070);
                    break;
            }
            // Index 0 is always empty.
            c[0] = new Rgba(0, 0, 0, 0);
            return c;
        }

        /// <summary>Emission palette: black everywhere except glowing materials.</summary>
        public static Rgba[] BuildEmission()
        {
            var c = new Rgba[Count];
            for (int i = 0; i < Count; i++) c[i] = new Rgba(0, 0, 0, 255);
            c[P.LavaGlow] = Rgba.Hex(0xff5a10); c[P.LavaGlow2] = Rgba.Hex(0xff9a2a);
            c[P.VolcanoLava] = Rgba.Hex(0xff5a10);
            c[P.FlameYellow] = Rgba.Hex(0xffd860); c[P.FlameOrange] = Rgba.Hex(0xff8a20);
            c[P.FlameRed] = Rgba.Hex(0xe84010); c[P.Ember] = Rgba.Hex(0xff5a10);
            c[P.MegalithGlow] = Rgba.Hex(0x6a5010);
            return c;
        }

        /// <summary>Blend two palettes (season transitions).</summary>
        public static Rgba[] Blend(Rgba[] a, Rgba[] b, float t)
        {
            var r = new Rgba[Count];
            for (int i = 0; i < Count; i++)
            {
                // Alpha jumps instead of fading so that cutout stays clean (no flicker at 0.5).
                Rgba col;
                if (a[i].a == 0 && b[i].a > 0) { col = b[i]; col.a = (byte)(t > 0.5f ? b[i].a : 0); }
                else if (b[i].a == 0 && a[i].a > 0) { col = a[i]; col.a = (byte)(t > 0.5f ? 0 : a[i].a); }
                else col = Rgba.Lerp(a[i], b[i], t);
                r[i] = col;
            }
            return r;
        }

        /// <summary>Nearest palette index (summer) for an RGB colour, e.g. for .vox imports.</summary>
        public static byte Nearest(uint rgb, Rgba[] palette = null)
        {
            palette = palette ?? Build(Season.Summer);
            int r = (int)(rgb >> 16) & 255, g = (int)(rgb >> 8) & 255, b = (int)rgb & 255;
            int best = 1, bestD = int.MaxValue;
            for (int i = 1; i < Count; i++)
            {
                var p = palette[i];
                if (p.a == 0 && p.r == 0 && p.g == 0 && p.b == 0) continue;
                if (CutoutGroup[i] == 4) continue; // never map to water
                int dr = p.r - r, dg = p.g - g, db = p.b - b;
                int d = 3 * dr * dr + 4 * dg * dg + 2 * db * db;
                if (d < bestD) { bestD = d; best = i; }
            }
            return (byte)best;
        }
    }
}
