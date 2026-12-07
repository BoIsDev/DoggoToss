using System;

namespace DoggoToss.Core
{
    /// <summary>2D point/vector in logical field space (no UnityEngine in Core).</summary>
    public readonly struct Vec2 : IEquatable<Vec2>
    {
        public readonly float X;
        public readonly float Y;

        public Vec2(float x, float y) { X = x; Y = y; }

        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Y + b.Y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Y - b.Y);
        public static Vec2 operator *(Vec2 a, float k) => new Vec2(a.X * k, a.Y * k);

        public float Length => (float)Math.Sqrt(X * X + Y * Y);

        public static float Distance(Vec2 a, Vec2 b) => (a - b).Length;

        public static Vec2 Lerp(Vec2 a, Vec2 b, float t) => new Vec2(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);

        /// <summary>Shortest distance from p to segment ab (used for swept collisions).</summary>
        public static float DistanceToSegment(Vec2 p, Vec2 a, Vec2 b)
        {
            var ab = b - a;
            float lenSq = ab.X * ab.X + ab.Y * ab.Y;
            if (lenSq <= 1e-12f) return Distance(p, a);
            float t = ((p.X - a.X) * ab.X + (p.Y - a.Y) * ab.Y) / lenSq;
            t = t < 0f ? 0f : t > 1f ? 1f : t;
            return Distance(p, a + ab * t);
        }

        public bool Equals(Vec2 o) => X == o.X && Y == o.Y;
        public override bool Equals(object obj) => obj is Vec2 o && Equals(o);
        public override int GetHashCode() => X.GetHashCode() * 397 ^ Y.GetHashCode();
        public override string ToString() => $"({X:0.###},{Y:0.###})";
    }
}
