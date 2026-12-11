// Voxel figures made of parts with joints (for limb animation in Unity).
// Coordinate system: figure looks along +Z, feet at y = 0, centre at x = z = 0.
using System;
using System.Collections.Generic;

namespace JaegerUndSammler.Core
{
    public enum PartRole : byte
    {
        Body, Head, ArmL, ArmR, LegL, LegR, LegFL, LegFR, LegBL, LegBR, Tail, Tool, Trunk,
    }

    public enum CreatureKind : byte
    {
        Human, Mammoth, Bison, Deer, Reindeer, Megaloceros, Hare, CaveLion, Bear, Wolf, Alligator, Fish,
    }

    public enum ToolKind : byte { None, Spear, Club, Basket, Torch }

    public sealed class CreaturePart
    {
        public PartRole Role;
        public MeshData Mesh;
        /// <summary>Joint position relative to the figure origin (metres).</summary>
        public Vec3 Joint;
        public PartRole Parent = PartRole.Body;
        public bool IsRoot => Role == PartRole.Body;
    }

    public sealed class CreatureModel
    {
        public CreatureKind Kind;
        public readonly List<CreaturePart> Parts = new List<CreaturePart>();
        public float Height, Length;
        /// <summary>Typical walking speed in m/s (for animation and AI).</summary>
        public float WalkSpeed = 1f;
        public CreaturePart Find(PartRole r) => Parts.Find(p => p.Role == r);
    }

    public struct HumanLook
    {
        public int Skin;        // 0..3
        public byte Hair;       // palette index
        public bool Beard, LongHair, Chief;
        public int Player;      // 0..9
        public ToolKind Tool;
        public byte Tunic;      // P.Fur / Fur2 / Fur3

        public static HumanLook FromSeed(int seed, int player, bool chief = false)
        {
            var r = new Rng(seed, player, 0x4b1);
            byte[] hair = { P.HairBlack, P.HairBrown, P.HairBrown, P.HairRed, P.HairBlond, P.HairGrey };
            byte[] tunic = { P.Fur, P.Fur2, P.Fur3 };
            ToolKind[] tools = { ToolKind.Spear, ToolKind.Spear, ToolKind.Club, ToolKind.Basket, ToolKind.None };
            bool beard = r.Chance(0.4f);
            return new HumanLook
            {
                Skin = r.Range(0, 4),
                Hair = r.Pick(hair),
                Beard = beard,
                LongHair = !beard && r.Chance(0.6f),
                Chief = chief,
                Player = player,
                Tool = chief ? ToolKind.Spear : r.Pick(tools),
                Tunic = r.Pick(tunic),
            };
        }
    }

    public static class VoxelCreatures
    {
        sealed class Builder
        {
            public readonly CreatureModel M;
            readonly float vs;
            public Builder(CreatureKind k, float voxelSize) { M = new CreatureModel { Kind = k }; vs = voxelSize; }

            public void Add(PartRole role, VoxelGrid g, float jx, float jy, float jz, PartRole parent = PartRole.Body)
            {
                g.VoxelSize = vs;
                var mesh = VoxelMesher.Build(g, new MesherOptions { GroupMask = MesherOptions.AllButWater }, new MeshData());
                M.Parts.Add(new CreaturePart { Role = role, Mesh = mesh, Joint = new Vec3(jx * vs, jy * vs, jz * vs), Parent = parent });
            }

            public CreatureModel Done(float heightVox, float lengthVox, float speed)
            {
                M.Height = heightVox * vs; M.Length = lengthVox * vs; M.WalkSpeed = speed;
                return M;
            }
        }

        static readonly Dictionary<(CreatureKind, int), CreatureModel> cache = new Dictionary<(CreatureKind, int), CreatureModel>();

        public static CreatureModel Get(CreatureKind k, int variant = 0)
        {
            lock (cache)
                if (cache.TryGetValue((k, variant), out var m)) return m;
            var model = Build(k, variant);
            lock (cache) cache[(k, variant)] = model;
            return model;
        }

        public static CreatureModel Build(CreatureKind k, int variant)
        {
            switch (k)
            {
                case CreatureKind.Human: return Human(HumanLook.FromSeed(variant, variant % 10, variant % 7 == 0));
                case CreatureKind.Mammoth: return Mammoth(variant);
                case CreatureKind.Bison: return Bison(variant);
                case CreatureKind.Deer: return Deer(variant, CreatureKind.Deer);
                case CreatureKind.Reindeer: return Deer(variant, CreatureKind.Reindeer);
                case CreatureKind.Megaloceros: return Deer(variant, CreatureKind.Megaloceros);
                case CreatureKind.Hare: return Hare(variant);
                case CreatureKind.CaveLion: return Lion(variant);
                case CreatureKind.Bear: return Bear(variant);
                case CreatureKind.Wolf: return Wolf(variant);
                case CreatureKind.Alligator: return Alligator(variant);
                default: return Fish(variant);
            }
        }

        // ================================================================ humans

        public const float HumanVoxel = 1f / 28f;

        public static CreatureModel Human(HumanLook look)
        {
            var b = new Builder(CreatureKind.Human, HumanVoxel);
            byte skin = (byte)(P.Skin + MathX.Clamp(look.Skin, 0, 3));
            byte pc = (byte)(P.Player + MathX.Mod(look.Player, 10));
            byte tunic = look.Tunic == 0 ? P.Fur : look.Tunic;
            byte tunic2 = tunic == P.Fur2 ? P.Fur : P.Fur2;

            // Legs (pivot at the hip)
            for (int side = -1; side <= 1; side += 2)
            {
                var leg = new VoxelGrid(2, 6, 3) { Pivot = new Vec3(1, 6, 1) };
                leg.Box(0, 0, 0, 1, 0, 2, P.Leather2);
                leg.Box(0, 1, 0, 1, 2, 1, skin);
                leg.Box(0, 3, 0, 1, 5, 1, P.Leather);
                b.Add(side < 0 ? PartRole.LegL : PartRole.LegR, leg, side, 6, -0.5f);
            }

            // Torso with skirt, belt and shoulder strap.
            var t = new VoxelGrid(6, 8, 4) { Pivot = new Vec3(3, 1, 2) };
            t.Box(0, 0, 0, 5, 1, 3, tunic);
            for (int x = 0; x < 6; x += 2) { t.Set(x, 0, 3, tunic2); t.Set(x + 1, 0, 0, tunic2); }
            t.Box(0, 2, 0, 5, 2, 3, pc);
            t.Box(0, 3, 0, 5, 7, 3, tunic);
            for (int k = 0; k < 4; k++) { t.Set(1 + k, 3 + k, 3, P.Leather); t.Set(1 + k, 3 + k, 0, P.Leather); }
            t.Box(2, 7, 1, 3, 7, 2, skin); // neck
            t.Set(4, 4, 3, P.Bone);         // tooth necklace
            b.Add(PartRole.Body, t, 0, 6, 0);

            // Arms (pivot at the shoulder)
            for (int side = -1; side <= 1; side += 2)
            {
                var arm = new VoxelGrid(2, 7, 2) { Pivot = new Vec3(1, 7, 1) };
                arm.Box(0, 0, 0, 1, 4, 1, skin);
                arm.Box(0, 5, 0, 1, 6, 1, tunic);
                if (look.Chief && side > 0) arm.Box(0, 3, 0, 1, 3, 1, pc); // armband
                b.Add(side < 0 ? PartRole.ArmL : PartRole.ArmR, arm, side * 4, 13, 0);
            }

            // Head
            var h = new VoxelGrid(6, 11, 7) { Pivot = new Vec3(3, 0, 3) };
            h.Box(0, 0, 0, 5, 5, 5, skin);
            h.Set(2, 2, 6, (byte)Math.Min(P.Skin + 3, skin + 1)); h.Set(3, 2, 6, (byte)Math.Min(P.Skin + 3, skin + 1)); // nose
            h.Set(1, 3, 5, P.Eye); h.Set(4, 3, 5, P.Eye);
            h.Box(1, 4, 5, 1, 4, 5, look.Hair); h.Box(4, 4, 5, 4, 4, 5, look.Hair); // brows
            h.Box(2, 1, 5, 3, 1, 5, P.Mouth);
            // Hair: top, back, sides
            h.Box(0, 5, 0, 5, 5, 5, look.Hair);
            h.Box(0, 6, 1, 5, 6, 4, look.Hair);
            h.Box(0, 2, 0, 5, 5, 0, look.Hair);
            h.Box(0, 3, 0, 0, 5, 3, look.Hair); h.Box(5, 3, 0, 5, 5, 3, look.Hair);
            if (look.LongHair)
            {
                h.Box(0, 0, 0, 5, 2, 0, look.Hair);
                h.Box(0, 0, 0, 0, 3, 2, look.Hair); h.Box(5, 0, 0, 5, 3, 2, look.Hair);
            }
            if (look.Beard)
            {
                h.Box(1, 0, 5, 4, 1, 5, look.Hair);
                h.Set(2, 1, 5, P.Mouth); h.Set(3, 1, 5, P.Mouth);
                h.Box(0, 0, 4, 5, 0, 4, look.Hair);
                h.Box(2, 0, 6, 3, 0, 6, look.Hair);
            }
            if (look.Chief)
            {
                h.Box(0, 4, 0, 5, 4, 5, pc);
                h.Set(1, 3, 5, P.Eye); h.Set(4, 3, 5, P.Eye);
                h.Set(1, 4, 5, pc); h.Set(4, 4, 5, pc);
                h.Box(2, 7, 0, 2, 10, 0, P.FeatherRed);
                h.Box(3, 7, 0, 3, 9, 0, P.FeatherWhite);
                h.Box(1, 7, 0, 1, 8, 0, P.FeatherWhite);
                h.Set(2, 10, 0, P.Eye);
                // Face paint
                h.Set(0, 2, 5, P.PaintRed); h.Set(5, 2, 5, P.PaintRed);
            }
            b.Add(PartRole.Head, h, 0, 13, 0);

            // Tool in the right hand
            VoxelGrid tool = null;
            switch (look.Tool)
            {
                case ToolKind.Spear:
                    tool = new VoxelGrid(1, 24, 1) { Pivot = new Vec3(0.5f, 7, 0.5f) };
                    tool.Box(0, 0, 0, 0, 20, 0, P.ToolWood);
                    tool.Box(0, 21, 0, 0, 23, 0, P.Flint);
                    tool.Set(0, 20, 0, P.Leather);
                    break;
                case ToolKind.Club:
                    tool = new VoxelGrid(3, 11, 3) { Pivot = new Vec3(1.5f, 1, 1.5f) };
                    tool.Box(1, 0, 1, 1, 7, 1, P.ToolWood);
                    tool.Box(0, 7, 0, 2, 10, 2, P.Wood);
                    tool.Set(0, 9, 1, P.Flint); tool.Set(2, 8, 1, P.Flint);
                    break;
                case ToolKind.Basket:
                    tool = new VoxelGrid(5, 6, 5) { Pivot = new Vec3(2.5f, 5, 2.5f) };
                    tool.Box(0, 0, 0, 4, 3, 4, P.Basket);
                    tool.Box(1, 1, 1, 3, 3, 3, 0);
                    tool.Box(1, 3, 1, 3, 3, 3, P.Berry);
                    tool.Box(2, 4, 0, 2, 5, 0, P.Leather); tool.Box(2, 4, 4, 2, 5, 4, P.Leather); tool.Box(2, 5, 1, 2, 5, 3, P.Leather);
                    break;
                case ToolKind.Torch:
                    tool = new VoxelGrid(3, 14, 3) { Pivot = new Vec3(1.5f, 4, 1.5f) };
                    tool.Box(1, 0, 1, 1, 10, 1, P.ToolWood);
                    tool.Box(0, 10, 0, 2, 11, 2, P.Leather);
                    tool.Box(1, 12, 1, 1, 13, 1, P.FlameYellow);
                    tool.Set(0, 12, 1, P.FlameOrange); tool.Set(2, 12, 1, P.FlameOrange); tool.Set(1, 12, 0, P.FlameRed);
                    break;
            }
            if (tool != null) b.Add(PartRole.Tool, tool, 4, 7, 1, PartRole.ArmR);
            return b.Done(19, 4, 1.3f);
        }

        // ================================================================ animals

        static VoxelGrid Leg(int w, int len, int d, byte col, byte hoof, int hoofRows = 1, byte upper = 0)
        {
            var g = new VoxelGrid(w, len, d) { Pivot = new Vec3(w / 2f, len, d / 2f) };
            g.Box(0, 0, 0, w - 1, len - 1, d - 1, col);
            if (hoof != 0) g.Box(0, 0, 0, w - 1, hoofRows - 1, d - 1, hoof);
            if (upper != 0) g.Box(0, len * 2 / 3, 0, w - 1, len - 1, d - 1, upper);
            return g;
        }

        static Func<int, int, int, byte> Fur(int seed, byte a, byte b, int every = 4) =>
            (x, y, z) => WorldGen.Hash3(seed, x / 2 + y * 31, z / 2) % (uint)every == 0 ? b : a;

        static CreatureModel Mammoth(int v)
        {
            var b = new Builder(CreatureKind.Mammoth, 1f / 20f);
            const int legLen = 9;
            int[,] legs = { { -4, 6 }, { 4, 6 }, { -4, -6 }, { 4, -6 } };
            PartRole[] roles = { PartRole.LegFL, PartRole.LegFR, PartRole.LegBL, PartRole.LegBR };
            for (int k = 0; k < 4; k++)
                b.Add(roles[k], Leg(5, legLen, 5, P.Mammoth2, P.Mammoth3, 1), legs[k, 0], legLen, legs[k, 1]);

            // Body with hump and fur skirt
            var body = new VoxelGrid(16, 18, 22) { Pivot = new Vec3(8, 3, 11) };
            var fur = Fur(31 + v, P.Mammoth, P.Mammoth3, 3);
            body.Ellipsoid(8, 9, 11, 7.5f, 6.5f, 10.5f, P.Mammoth, fur);
            body.Ellipsoid(8, 13, 15, 5.5f, 4.5f, 5f, P.Mammoth, fur); // shoulder hump
            var rng = new Rng(77, v, 1);
            for (int z = 2; z < 20; z++)
                for (int x = 1; x < 15; x++)
                {
                    if (body.Get(x, 4, z) == 0) continue;
                    int hang = rng.Range(1, 4);
                    for (int y = 4 - hang; y < 4; y++) body.Set(x, y, z, P.Mammoth2);
                }
            body.Box(7, 9, 0, 8, 10, 0, P.Mammoth2); // tail root
            b.Add(PartRole.Body, body, 0, legLen - 3 + 3, 0);

            // Head with domed skull, ears, eyes, tusks
            var head = new VoxelGrid(16, 14, 16) { Pivot = new Vec3(8, 4, 3) };
            head.Ellipsoid(8, 8, 5, 5f, 5.5f, 4.5f, P.Mammoth, fur);
            head.Ellipsoid(8, 11.5f, 4.5f, 3.5f, 2.5f, 3.5f, P.Mammoth3);
            head.Box(2, 6, 3, 3, 10, 5, P.Mammoth2); head.Box(12, 6, 3, 13, 10, 5, P.Mammoth2); // ears
            head.Set(5, 8, 9, P.Eye); head.Set(10, 8, 9, P.Eye);
            for (int side = -1; side <= 1; side += 2)
            {
                var a = new Vec3(8 + side * 2.5f, 4, 8);
                var m1 = new Vec3(8 + side * 3.5f, 2, 12);
                var e = new Vec3(8 + side * 2f, 6, 15);
                head.Line(a, m1, 0.5f, P.Tusk);
                head.Line(m1, e, 0.5f, P.Tusk);
                head.Set((int)(8 + side * 2.5f), 4, 8, P.Tusk);
            }
            b.Add(PartRole.Head, head, 0, legLen + 14, 9);

            // Trunk (own part, swings)
            var trunk = new VoxelGrid(4, 13, 6) { Pivot = new Vec3(2, 13, 1.5f) };
            trunk.Box(1, 3, 1, 2, 12, 2, P.Mammoth);
            trunk.Box(0, 9, 0, 3, 12, 3, P.Mammoth);
            trunk.Box(1, 1, 2, 2, 3, 3, P.Mammoth2);
            trunk.Box(1, 0, 3, 2, 1, 5, P.Mammoth2);
            for (int y = 4; y < 12; y += 2) trunk.Box(1, y, 2, 2, y, 2, P.Mammoth2);
            b.Add(PartRole.Trunk, trunk, 0, legLen + 16, 15, PartRole.Head);

            // Tail
            var tail = new VoxelGrid(2, 7, 2) { Pivot = new Vec3(1, 7, 1) };
            tail.Box(0, 2, 0, 1, 6, 1, P.Mammoth2); tail.Box(0, 0, 0, 1, 1, 1, P.BisonMane);
            b.Add(PartRole.Tail, tail, 0, legLen + 9, -11);
            return b.Done(29, 26, 1.0f);
        }

        static CreatureModel Bison(int v)
        {
            var b = new Builder(CreatureKind.Bison, 1f / 20f);
            const int legLen = 8;
            int[,] legs = { { -3, 5 }, { 3, 5 }, { -3, -5 }, { 3, -5 } };
            PartRole[] roles = { PartRole.LegFL, PartRole.LegFR, PartRole.LegBL, PartRole.LegBR };
            for (int k = 0; k < 4; k++)
                b.Add(roles[k], Leg(3, legLen, 3, P.Bison2, P.Hoof, 1, k < 2 ? P.BisonMane : (byte)0), legs[k, 0], legLen, legs[k, 1]);
            var body = new VoxelGrid(12, 15, 18) { Pivot = new Vec3(6, 1, 9) };
            body.Ellipsoid(6, 6, 7, 5f, 4.8f, 7f, P.Bison, Fur(5 + v, P.Bison, P.Bison2));
            body.Ellipsoid(6, 8, 12, 5.8f, 6.5f, 5f, P.BisonMane, Fur(6 + v, P.BisonMane, P.Bison2)); // hump
            body.Box(5, 7, 0, 6, 7, 0, P.Bison2);
            b.Add(PartRole.Body, body, 0, legLen - 1, 0);
            var head = new VoxelGrid(12, 10, 9) { Pivot = new Vec3(6, 5, 2) };
            head.Box(3, 2, 1, 8, 7, 6, P.BisonMane);
            head.Box(4, 1, 6, 7, 5, 8, P.Bison2);
            head.Box(4, 0, 2, 7, 1, 5, P.BisonMane); // beard
            head.Set(4, 5, 7, P.Eye); head.Set(7, 5, 7, P.Eye);
            head.Box(5, 2, 8, 6, 2, 8, P.Hoof);
            head.Line(new Vec3(3, 7, 4), new Vec3(0.5f, 7, 4), 0.5f, P.AnimalHorn); head.Line(new Vec3(0.5f, 7, 4), new Vec3(0.5f, 9, 5), 0.5f, P.AnimalHorn);
            head.Line(new Vec3(8.5f, 7, 4), new Vec3(11.5f, 7, 4), 0.5f, P.AnimalHorn); head.Line(new Vec3(11.5f, 7, 4), new Vec3(11.5f, 9, 5), 0.5f, P.AnimalHorn);
            b.Add(PartRole.Head, head, 0, legLen + 6, 10);
            var tail = new VoxelGrid(1, 6, 1) { Pivot = new Vec3(0.5f, 6, 0.5f) };
            tail.Box(0, 0, 0, 0, 5, 0, P.BisonMane);
            b.Add(PartRole.Tail, tail, 0, legLen + 6, -9);
            return b.Done(22, 22, 1.2f);
        }

        static CreatureModel Deer(int v, CreatureKind kind)
        {
            bool mega = kind == CreatureKind.Megaloceros, rein = kind == CreatureKind.Reindeer;
            var b = new Builder(kind, mega ? 1f / 20f : 1f / 24f);
            byte main = mega ? P.Megaloceros : rein ? P.Reindeer : P.Deer;
            byte dark = mega ? P.Megaloceros2 : rein ? P.Reindeer : P.Deer2;
            byte belly = rein ? P.Reindeer2 : P.DeerBelly;
            int legLen = 11;
            int[,] legs = { { -2, 5 }, { 2, 5 }, { -2, -5 }, { 2, -5 } };
            PartRole[] roles = { PartRole.LegFL, PartRole.LegFR, PartRole.LegBL, PartRole.LegBR };
            for (int k = 0; k < 4; k++)
                b.Add(roles[k], Leg(2, legLen, 2, dark, P.Hoof), legs[k, 0], legLen, legs[k, 1]);
            var body = new VoxelGrid(8, 14, 16) { Pivot = new Vec3(4, 1, 8) };
            body.Ellipsoid(4, 4.5f, 8, 3.8f, 3.6f, 7.5f, main, Fur(9 + v, main, dark, 5));
            body.Box(2, 1, 3, 5, 2, 12, belly);
            body.Box(3, 5, 12, 4, 12, 14, main); // neck
            if (rein) body.Box(2, 4, 13, 5, 10, 15, P.Reindeer2); // white mane
            body.Box(3, 6, 0, 4, 7, 0, P.DeerBelly); // tail
            b.Add(PartRole.Body, body, 0, legLen - 1, 0);
            int aw = mega ? 26 : rein ? 16 : 14;
            var head = new VoxelGrid(aw, 16, 8) { Pivot = new Vec3(aw / 2f, 1, 2) };
            float c = aw / 2f;
            head.Box((int)c - 2, 1, 1, (int)c + 1, 4, 4, main);
            head.Box((int)c - 1, 1, 5, (int)c, 3, 7, main);
            head.Set((int)c - 1, 3, 7, P.Hoof);
            head.Set((int)c - 2, 4, 4, P.Eye); head.Set((int)c + 1, 4, 4, P.Eye);
            head.Set((int)c - 3, 5, 2, main); head.Set((int)c + 2, 5, 2, main); // ears
            if (mega)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    head.Line(new Vec3(c + side, 5, 2), new Vec3(c + side * 5, 8, 2), 0.5f, P.Antler);
                    head.Box(Math.Min((int)(c + side * 5), (int)(c + side * 12)), 8, 1, Math.Max((int)(c + side * 5), (int)(c + side * 12)), 9, 3, P.Antler);
                    for (int t = 0; t < 4; t++) head.Line(new Vec3(c + side * (6 + t * 2), 9, 2), new Vec3(c + side * (6.5f + t * 2), 12 + (t % 2), 1.5f), 0.5f, P.Antler);
                }
            }
            else
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var a0 = new Vec3(c + side * 1, 5, 2);
                    var a1 = new Vec3(c + side * 4, 10, 1);
                    var a2 = new Vec3(c + side * 5, 14, 3);
                    head.Line(a0, a1, 0.5f, P.Antler);
                    head.Line(a1, a2, 0.5f, P.Antler);
                    head.Line(new Vec3(c + side * 3, 8, 1), new Vec3(c + side * 2, 11, 4), 0.5f, P.Antler);
                    if (rein) head.Line(new Vec3(c + side * 2, 6, 2), new Vec3(c + side * 1, 8, 6), 0.5f, P.Antler);
                }
            }
            b.Add(PartRole.Head, head, 0, legLen + 11, 6);
            return b.Done(mega ? 30 : 26, 16, mega ? 2.2f : 2.4f);
        }

        static CreatureModel Hare(int v)
        {
            var b = new Builder(CreatureKind.Hare, 1f / 40f);
            b.Add(PartRole.LegFL, Leg(1, 4, 1, P.Hare2, 0), -1, 4, 3);
            b.Add(PartRole.LegFR, Leg(1, 4, 1, P.Hare2, 0), 1, 4, 3);
            b.Add(PartRole.LegBL, Leg(2, 4, 4, P.Hare2, 0), -2, 4, -2);
            b.Add(PartRole.LegBR, Leg(2, 4, 4, P.Hare2, 0), 2, 4, -2);
            var body = new VoxelGrid(7, 8, 10) { Pivot = new Vec3(3.5f, 0, 5) };
            body.Ellipsoid(3.5f, 4, 5, 3.3f, 3.6f, 4.8f, P.Hare, Fur(3 + v, P.Hare, P.Hare2));
            body.Box(2, 1, 2, 4, 2, 7, P.HareBelly);
            body.Box(3, 4, 0, 4, 5, 0, P.HareBelly);
            b.Add(PartRole.Body, body, 0, 3, 0);
            var head = new VoxelGrid(6, 12, 6) { Pivot = new Vec3(3, 0, 1) };
            head.Box(1, 0, 0, 4, 4, 4, P.Hare);
            head.Box(2, 0, 5, 3, 2, 5, P.Hare2);
            head.Set(2, 1, 5, P.Pink);
            head.Set(1, 3, 4, P.Eye); head.Set(4, 3, 4, P.Eye);
            head.Box(1, 5, 1, 1, 11, 1, P.Hare); head.Box(4, 5, 1, 4, 11, 1, P.Hare);
            head.Box(1, 6, 2, 1, 10, 2, P.Pink); head.Box(4, 6, 2, 4, 10, 2, P.Pink);
            b.Add(PartRole.Head, head, 0, 8, 4);
            return b.Done(19, 10, 3.0f);
        }

        static CreatureModel Lion(int v)
        {
            var b = new Builder(CreatureKind.CaveLion, 1f / 24f);
            const int legLen = 9;
            int[,] legs = { { -2, 6 }, { 2, 6 }, { -2, -6 }, { 2, -6 } };
            PartRole[] roles = { PartRole.LegFL, PartRole.LegFR, PartRole.LegBL, PartRole.LegBR };
            for (int k = 0; k < 4; k++) b.Add(roles[k], Leg(3, legLen, 3, P.Lion2, P.Lion2), legs[k, 0], legLen, legs[k, 1]);
            var body = new VoxelGrid(9, 10, 18) { Pivot = new Vec3(4.5f, 1, 9) };
            body.Ellipsoid(4.5f, 4.5f, 9, 4f, 3.8f, 8.5f, P.Lion, Fur(41 + v, P.Lion, P.Lion2, 6));
            b.Add(PartRole.Body, body, 0, legLen - 1, 0);
            bool male = v % 2 == 0;
            var head = new VoxelGrid(11, 10, 10) { Pivot = new Vec3(5.5f, 3, 3) };
            if (male) head.Ellipsoid(5.5f, 5, 3.5f, 5.2f, 5f, 3.5f, P.LionMane, Fur(43, P.LionMane, P.Lion2, 5));
            head.Box(3, 2, 3, 7, 7, 7, P.Lion);
            head.Box(4, 2, 8, 6, 4, 9, P.Lion2);
            head.Set(5, 4, 9, P.Hoof);
            head.Set(3, 6, 7, P.Eye); head.Set(7, 6, 7, P.Eye);
            head.Set(3, 8, 4, P.Lion2); head.Set(7, 8, 4, P.Lion2);
            b.Add(PartRole.Head, head, 0, legLen + 6, 9);
            var tail = new VoxelGrid(2, 11, 2) { Pivot = new Vec3(1, 11, 1) };
            tail.Box(0, 2, 0, 0, 10, 0, P.Lion2); tail.Box(0, 0, 0, 1, 2, 1, P.LionMane);
            b.Add(PartRole.Tail, tail, 0, legLen + 5, -9);
            return b.Done(22, 22, 2.6f);
        }

        static CreatureModel Bear(int v)
        {
            var b = new Builder(CreatureKind.Bear, 1f / 20f);
            const int legLen = 7;
            int[,] legs = { { -3, 5 }, { 3, 5 }, { -3, -5 }, { 3, -5 } };
            PartRole[] roles = { PartRole.LegFL, PartRole.LegFR, PartRole.LegBL, PartRole.LegBR };
            for (int k = 0; k < 4; k++) b.Add(roles[k], Leg(4, legLen, 4, P.Bear2, P.Hoof), legs[k, 0], legLen, legs[k, 1]);
            var body = new VoxelGrid(12, 12, 17) { Pivot = new Vec3(6, 1, 8.5f) };
            body.Ellipsoid(6, 5.5f, 8.5f, 5.5f, 5f, 8f, P.Bear, Fur(51 + v, P.Bear, P.Bear2, 4));
            body.Ellipsoid(6, 8, 11, 4f, 3f, 3.5f, P.Bear);
            b.Add(PartRole.Body, body, 0, legLen - 2, 0);
            var head = new VoxelGrid(9, 9, 10) { Pivot = new Vec3(4.5f, 3, 2) };
            head.Box(1, 1, 1, 7, 6, 6, P.Bear);
            head.Box(3, 1, 7, 5, 3, 9, P.Bear2);
            head.Set(4, 3, 9, P.Hoof);
            head.Set(2, 5, 6, P.Eye); head.Set(6, 5, 6, P.Eye);
            head.Box(1, 7, 2, 2, 8, 3, P.Bear2); head.Box(6, 7, 2, 7, 8, 3, P.Bear2);
            b.Add(PartRole.Head, head, 0, legLen + 5, 9);
            return b.Done(20, 20, 1.8f);
        }

        static CreatureModel Wolf(int v)
        {
            var b = new Builder(CreatureKind.Wolf, 1f / 24f);
            const int legLen = 8;
            int[,] legs = { { -2, 5 }, { 2, 5 }, { -2, -5 }, { 2, -5 } };
            PartRole[] roles = { PartRole.LegFL, PartRole.LegFR, PartRole.LegBL, PartRole.LegBR };
            for (int k = 0; k < 4; k++) b.Add(roles[k], Leg(2, legLen, 2, P.Wolf, P.Wolf2), legs[k, 0], legLen, legs[k, 1]);
            var body = new VoxelGrid(8, 9, 15) { Pivot = new Vec3(4, 1, 7.5f) };
            body.Ellipsoid(4, 4, 7.5f, 3.4f, 3.3f, 7f, P.Wolf, Fur(61 + v, P.Wolf, P.Wolf2, 5));
            body.Box(3, 1, 4, 4, 2, 11, P.Wolf2);
            b.Add(PartRole.Body, body, 0, legLen - 1, 0);
            var head = new VoxelGrid(7, 9, 10) { Pivot = new Vec3(3.5f, 2, 2) };
            head.Box(1, 1, 1, 5, 5, 5, P.Wolf);
            head.Box(2, 1, 6, 4, 3, 8, P.Wolf2);
            head.Set(3, 3, 9, P.Hoof);
            head.Set(1, 4, 5, P.Eye); head.Set(5, 4, 5, P.Eye);
            head.Box(1, 6, 2, 1, 7, 2, P.Wolf); head.Box(5, 6, 2, 5, 7, 2, P.Wolf);
            b.Add(PartRole.Head, head, 0, legLen + 5, 8);
            var tail = new VoxelGrid(3, 9, 3) { Pivot = new Vec3(1.5f, 9, 1.5f) };
            tail.Box(0, 0, 0, 2, 8, 2, P.Wolf); tail.Box(0, 0, 0, 2, 1, 2, P.Wolf2);
            b.Add(PartRole.Tail, tail, 0, legLen + 4, -7);
            return b.Done(18, 18, 2.8f);
        }

        static CreatureModel Alligator(int v)
        {
            var b = new Builder(CreatureKind.Alligator, 1f / 20f);
            int[,] legs = { { -4, 4 }, { 4, 4 }, { -4, -4 }, { 4, -4 } };
            PartRole[] roles = { PartRole.LegFL, PartRole.LegFR, PartRole.LegBL, PartRole.LegBR };
            for (int k = 0; k < 4; k++) b.Add(roles[k], Leg(2, 3, 3, P.Gator2, P.Gator2), legs[k, 0], 3, legs[k, 1]);
            var body = new VoxelGrid(8, 5, 14) { Pivot = new Vec3(4, 0, 7) };
            body.Box(0, 0, 0, 7, 3, 13, P.Gator);
            body.Box(1, 0, 1, 6, 0, 12, P.GatorBelly);
            for (int z = 1; z < 13; z += 2) { body.Set(2, 4, z, P.Gator2); body.Set(5, 4, z, P.Gator2); }
            b.Add(PartRole.Body, body, 0, 1, 0);
            var head = new VoxelGrid(6, 4, 11) { Pivot = new Vec3(3, 0, 0) };
            head.Box(0, 0, 0, 5, 2, 4, P.Gator);
            head.Box(1, 0, 5, 4, 1, 10, P.Gator);
            head.Box(1, 0, 5, 4, 0, 10, P.GatorBelly);
            head.Set(1, 3, 2, P.Eye); head.Set(4, 3, 2, P.Eye);
            head.Set(1, 3, 3, P.Gator2); head.Set(4, 3, 3, P.Gator2);
            for (int z = 5; z < 10; z += 2) { head.Set(0, 1, z, P.Bone); head.Set(5, 1, z, P.Bone); }
            b.Add(PartRole.Head, head, 0, 1, 7);
            var tail = new VoxelGrid(6, 4, 16) { Pivot = new Vec3(3, 0, 16) };
            for (int z = 0; z < 16; z++)
            {
                int w = 1 + z * 2 / 8;
                w = Math.Min(w, 3);
                tail.Box(3 - w, 0, z, 2 + w, z > 8 ? 2 : 1, z, P.Gator);
                if (z % 2 == 0) tail.Set(3, z > 8 ? 3 : 2, z, P.Gator2);
            }
            b.Add(PartRole.Tail, tail, 0, 1, -7);
            return b.Done(6, 41, 0.9f);
        }

        static CreatureModel Fish(int v)
        {
            var b = new Builder(CreatureKind.Fish, 1f / 24f);
            var body = new VoxelGrid(3, 5, 9) { Pivot = new Vec3(1.5f, 2.5f, 4.5f) };
            body.Ellipsoid(1.5f, 2.5f, 4.5f, 1.5f, 2.4f, 4.5f, P.Fish, (x, y, z) => y >= 3 ? P.Fish2 : P.Fish);
            body.Set(0, 3, 7, P.Eye); body.Set(2, 3, 7, P.Eye);
            body.Set(1, 5 - 1, 4, P.Fish2);
            b.Add(PartRole.Body, body, 0, 0, 0);
            var tail = new VoxelGrid(1, 5, 3) { Pivot = new Vec3(0.5f, 2.5f, 3) };
            tail.Box(0, 0, 0, 0, 4, 0, P.Fish2); tail.Box(0, 1, 1, 0, 3, 1, P.Fish2); tail.Box(0, 2, 2, 0, 2, 2, P.Fish);
            b.Add(PartRole.Tail, tail, 0, 0, -4.5f);
            return b.Done(5, 12, 1.5f);
        }
    }
}
