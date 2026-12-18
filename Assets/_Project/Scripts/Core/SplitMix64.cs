using System;

namespace BulletCrypt.Core
{
    /// <summary>
    /// Deterministic SplitMix64 pseudo-random generator. Same seed always
    /// produces the same sequence, on every platform. Mutable struct: pass
    /// by <c>ref</c> when the caller must observe the advanced state.
    /// </summary>
    public struct SplitMix64
    {
        private ulong _state;

        public SplitMix64(ulong seed)
        {
            _state = seed;
        }

        public ulong NextUInt64()
        {
            unchecked
            {
                _state += 0x9E3779B97F4A7C15UL;
                ulong z = _state;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        /// <summary>Uniform float in [0, 1). Uses 24 bits so the result is exact and never rounds up to 1.</summary>
        public float NextFloat01()
        {
            return (NextUInt64() >> 40) * (1f / 16777216f);
        }

        /// <summary>Uniform float in [min, max). Throws if max is below min.</summary>
        public float Range(float min, float max)
        {
            if (max < min)
                throw new ArgumentException("max must be greater than or equal to min.", nameof(max));
            return min + (max - min) * NextFloat01();
        }

        /// <summary>Uniform int in [0, maxExclusive). Throws if maxExclusive is not positive.</summary>
        public int NextInt(int maxExclusive)
        {
            if (maxExclusive <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), "maxExclusive must be positive.");
            return (int)(NextUInt64() % (ulong)maxExclusive);
        }
    }
}
