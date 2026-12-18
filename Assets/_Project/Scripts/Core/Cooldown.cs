namespace BulletCrypt.Core
{
    /// <summary>
    /// Simple countdown timer for abilities, dodges and weapon cadence.
    /// Starts ready. Mutable struct: keep it in a field, not a property copy.
    /// A negative duration is clamped to zero (always ready).
    /// </summary>
    public struct Cooldown
    {
        public float Duration { get; }
        public float Remaining { get; private set; }

        public Cooldown(float duration)
        {
            Duration = duration > 0f ? duration : 0f;
            Remaining = 0f;
        }

        /// <summary>
        /// Cooldown with progress already made, for rebuilding one whose
        /// duration changed mid-flight (e.g. a dodge-cooldown upgrade).
        /// Remaining is clamped to [0, Duration].
        /// </summary>
        public Cooldown(float duration, float remaining)
        {
            Duration = duration > 0f ? duration : 0f;
            Remaining = remaining > 0f
                ? (remaining < Duration ? remaining : Duration)
                : 0f;
        }

        public bool IsReady => Remaining <= 0f;

        /// <summary>0 right after <see cref="Trigger"/>, 1 when ready. Zero-duration cooldowns report 1.</summary>
        public float FractionReady
        {
            get
            {
                if (Duration <= 0f)
                    return 1f;
                float fraction = 1f - Remaining / Duration;
                if (fraction < 0f)
                    return 0f;
                if (fraction > 1f)
                    return 1f;
                return fraction;
            }
        }

        /// <summary>Advances the timer. Non-positive or NaN dt is ignored; Remaining never goes below zero.</summary>
        public void Tick(float dt)
        {
            if (!(dt > 0f))
                return;
            Remaining -= dt;
            if (Remaining < 0f)
                Remaining = 0f;
        }

        /// <summary>Starts (or restarts) the full cooldown.</summary>
        public void Trigger()
        {
            Remaining = Duration;
        }

        /// <summary>Makes the cooldown ready immediately.</summary>
        public void Reset()
        {
            Remaining = 0f;
        }
    }
}
