using System;
using System.Collections.Generic;

namespace BulletCrypt.Core
{
    /// <summary>Pure aiming rules: touch auto-aim target picking and PC aim assist.</summary>
    public static class AimMath
    {
        /// <summary>
        /// Index of the closest visible target within <paramref name="maxRange"/>
        /// of <paramref name="origin"/> (a target exactly at maxRange counts), or
        /// -1 when there is none. Ties resolve to the lowest index, so the result
        /// is deterministic. <paramref name="visible"/> must have one entry per target.
        /// A negative or NaN <paramref name="maxRange"/> yields -1.
        /// </summary>
        public static int NearestVisibleIndex(
            Float2 origin, IReadOnlyList<Float2> targets, IReadOnlyList<bool> visible, float maxRange)
        {
            if (targets == null)
                throw new ArgumentNullException(nameof(targets));
            if (visible == null)
                throw new ArgumentNullException(nameof(visible));
            if (visible.Count != targets.Count)
                throw new ArgumentException("visible must have one entry per target.", nameof(visible));
            if (!(maxRange >= 0f))
                return -1;

            float maxRangeSquared = maxRange * maxRange;
            int bestIndex = -1;
            float bestDistanceSquared = float.MaxValue;

            for (int i = 0; i < targets.Count; i++)
            {
                if (!visible[i])
                    continue;
                float distanceSquared = (targets[i] - origin).LengthSquared;
                if (distanceSquared > maxRangeSquared)
                    continue;
                // Strictly-less keeps the first index on ties.
                if (distanceSquared < bestDistanceSquared)
                {
                    bestDistanceSquared = distanceSquared;
                    bestIndex = i;
                }
            }

            return bestIndex;
        }

        /// <summary>
        /// Aim assist that only corrects shots already close to the target: if the
        /// angular difference between aim and target (normalized to [-PI, PI], so
        /// the PI wrap is handled) is within <paramref name="maxAssistRad"/>, the
        /// shot snaps to <paramref name="targetRad"/>; otherwise the aim is
        /// returned unchanged. Angles are radians.
        /// </summary>
        public static float ClampAssistAngle(float aimRad, float targetRad, float maxAssistRad)
        {
            double difference = Math.IEEERemainder(targetRad - aimRad, 2.0 * Math.PI);
            if (Math.Abs(difference) <= maxAssistRad)
                return targetRad;
            return aimRad;
        }

        /// <summary>Angle of a direction in radians, in [-PI, PI]. The zero vector yields 0.</summary>
        public static float AngleOf(Float2 direction)
        {
            return (float)Math.Atan2(direction.Y, direction.X);
        }

        /// <summary>Unit direction for an angle in radians.</summary>
        public static Float2 DirectionFromAngle(float radians)
        {
            return new Float2((float)Math.Cos(radians), (float)Math.Sin(radians));
        }
    }
}
