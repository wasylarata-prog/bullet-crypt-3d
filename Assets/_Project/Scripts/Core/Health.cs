using System;

namespace BulletCrypt.Core
{
    /// <summary>
    /// Hit points clamped to [0, Max]. Damage and healing report the amount
    /// actually applied. Healing never revives: once dead, only
    /// <see cref="Reset"/> (respawn) or <see cref="Revive"/> (the
    /// simulated-ad revive, phase 1 v0.4) brings health back.
    /// </summary>
    public sealed class Health
    {
        public float Max { get; private set; }
        public float Current { get; private set; }

        public Health(float max)
        {
            if (!(max > 0f) || float.IsInfinity(max))
                throw new ArgumentOutOfRangeException(
                    nameof(max), "Max health must be positive and finite.");
            Max = max;
            Current = max;
        }

        public bool IsDead => Current <= 0f;

        /// <summary>Applies damage, clamped to the remaining health. Returns the damage actually dealt.</summary>
        public float Damage(float amount)
        {
            if (!(amount > 0f) || IsDead)
                return 0f;
            float applied = amount < Current ? amount : Current;
            Current -= applied;
            return applied;
        }

        /// <summary>
        /// Restores health, clamped to <see cref="Max"/>. Returns the amount
        /// actually healed. Does not revive the dead: returns 0 when dead.
        /// </summary>
        public float Heal(float amount)
        {
            if (!(amount > 0f) || IsDead)
                return 0f;
            float missing = Max - Current;
            float healed = amount < missing ? amount : missing;
            Current += healed;
            return healed;
        }

        /// <summary>
        /// Changes <see cref="Max"/> (e.g. a max-health upgrade applied or
        /// removed). Growing also heals by the increase, so +15 max health
        /// is felt immediately; shrinking clamps <see cref="Current"/>.
        /// Never revives: a dead health stays at 0 whatever the new max.
        /// </summary>
        public void ResizeMax(float newMax)
        {
            if (!(newMax > 0f) || float.IsInfinity(newMax))
                throw new ArgumentOutOfRangeException(
                    nameof(newMax), "Max health must be positive and finite.");
            if (IsDead)
            {
                Max = newMax;
                Current = 0f;
                return;
            }
            float increase = newMax - Max;
            Max = newMax;
            Current += increase > 0f ? increase : 0f;
            if (Current > Max)
                Current = Max;
        }

        /// <summary>Restaura la vida de un snapshot de
        /// reanudación: clamp a (0, Max], nunca revive a 0
        /// (snapshot válido siempre tiene vida &gt; 0).</summary>
        public void RestoreCurrent(float value)
        {
            if (!(value > 0f) || float.IsInfinity(value))
                value = Max;
            Current = value > Max ? Max : value;
        }

        /// <summary>Refills health to <see cref="Max"/>, reviving if dead. Used on respawn.</summary>
        public void Reset()
        {
            Current = Max;
        }

        /// <summary>
        /// Revives a dead health at a fraction of <see cref="Max"/>
        /// (0 &lt; fraction &lt;= 1). Returns false without changing
        /// anything when alive: revive is not a heal.
        /// </summary>
        public bool Revive(float fraction)
        {
            if (!(fraction > 0f) || fraction > 1f ||
                float.IsNaN(fraction))
                throw new ArgumentOutOfRangeException(
                    nameof(fraction),
                    "Revive fraction must be in (0, 1].");
            if (!IsDead)
                return false;
            Current = Max * fraction;
            return true;
        }
    }
}
