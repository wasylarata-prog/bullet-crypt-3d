using System;

namespace BulletCrypt.Core
{
    /// <summary>Immutable 2D vector of floats. Pure Core type with no engine dependency.</summary>
    public readonly struct Float2 : IEquatable<Float2>
    {
        public float X { get; }
        public float Y { get; }

        public Float2(float x, float y)
        {
            X = x;
            Y = y;
        }

        public static Float2 Zero => new Float2(0f, 0f);

        public float LengthSquared => X * X + Y * Y;

        public float Length => (float)Math.Sqrt(LengthSquared);

        /// <summary>
        /// Unit-length copy, or <see cref="Zero"/> when this vector is zero
        /// or its length is NaN (e.g. a NaN component).
        /// </summary>
        public Float2 Normalized
        {
            get
            {
                float length = Length;
                if (!(length > 0f))
                    return Zero;
                return new Float2(X / length, Y / length);
            }
        }

        public static Float2 operator +(Float2 a, Float2 b) => new Float2(a.X + b.X, a.Y + b.Y);

        public static Float2 operator -(Float2 a, Float2 b) => new Float2(a.X - b.X, a.Y - b.Y);

        public static Float2 operator -(Float2 a) => new Float2(-a.X, -a.Y);

        public static Float2 operator *(Float2 a, float scalar) => new Float2(a.X * scalar, a.Y * scalar);

        public static Float2 operator *(float scalar, Float2 a) => new Float2(a.X * scalar, a.Y * scalar);

        public static float Dot(Float2 a, Float2 b) => a.X * b.X + a.Y * b.Y;

        public static float Distance(Float2 a, Float2 b) => (a - b).Length;

        public bool Equals(Float2 other) => X.Equals(other.X) && Y.Equals(other.Y);

        public override bool Equals(object obj) => obj is Float2 other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                return (X.GetHashCode() * 397) ^ Y.GetHashCode();
            }
        }

        public static bool operator ==(Float2 a, Float2 b) => a.Equals(b);

        public static bool operator !=(Float2 a, Float2 b) => !a.Equals(b);

        public override string ToString() => "(" + X + ", " + Y + ")";
    }
}
