// Small math and RNG helpers for the Unity-free core.
using System;
using System.Collections.Generic;

namespace JaegerUndSammler.Core
{
    public struct Vec3
    {
        public float x, y, z;
        public Vec3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vec3 operator +(Vec3 a, Vec3 b) => new Vec3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vec3 operator -(Vec3 a, Vec3 b) => new Vec3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vec3 operator *(Vec3 a, float s) => new Vec3(a.x * s, a.y * s, a.z * s);
        public static Vec3 Cross(Vec3 a, Vec3 b) => new Vec3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static float Dot(Vec3 a, Vec3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static readonly Vec3 Zero = new Vec3(0, 0, 0);
        public override string ToString() => $"({x:0.###}, {y:0.###}, {z:0.###})";
    }

    public struct Vec2
    {
        public float x, y;
        public Vec2(float x, float y) { this.x = x; this.y = y; }
    }

    /// <summary>Deterministic, fast RNG (mulberry32), independent of System.Random.</summary>
    public sealed class Rng
    {
        uint state;
        public Rng(int seed) { state = unchecked((uint)seed * 0x9e3779b9u + 0x632be5abu); }
        public Rng(int a, int b, int c) : this(unchecked((int)WorldGen.Hash3(a, b, c))) { }

        public uint NextUInt()
        {
            unchecked
            {
                state += 0x6d2b79f5u;
                uint t = state;
                t = (t ^ (t >> 15)) * (t | 1u);
                t ^= t + (t ^ (t >> 7)) * (t | 61u);
                return t ^ (t >> 14);
            }
        }

        public float Value => NextUInt() / 4294967296f;
        public float Range(float a, float b) => a + (b - a) * Value;
        public int Range(int a, int bExclusive) => a + (int)(NextUInt() % (uint)Math.Max(1, bExclusive - a));
        public bool Chance(float p) => Value < p;
        public T Pick<T>(IList<T> list) => list[Range(0, list.Count)];
    }

    public static class MathX
    {
        public static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Lerp(float a, float b, float t) => a + (b - a) * t;
        public static int FloorToInt(double v) => (int)Math.Floor(v);
        public static int FloorDiv(int a, int b) => a >= 0 ? a / b : -((-a + b - 1) / b);
        public static int Mod(int a, int m) { int r = a % m; return r < 0 ? r + m : r; }
    }
}
