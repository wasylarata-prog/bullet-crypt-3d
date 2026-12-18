namespace BulletCrypt.Core
{
    /// <summary>Pure movement integration rules shared by player and enemies.</summary>
    public static class MovementMath
    {
        // Desired speeds at or below this magnitude count as "stopping".
        private const float StoppingEpsilon = 0.0001f;

        /// <summary>
        /// Moves <paramref name="current"/> toward <paramref name="desired"/> by at
        /// most rate * dt, never overshooting <paramref name="desired"/>.
        /// The rate is <paramref name="acceleration"/> when speeding up, when
        /// turning to a desired speed at least the current speed (including a
        /// perpendicular turn at equal magnitude), or when the desired
        /// direction differs from the current one by more than 90 degrees
        /// (a hard turn/reversal, even to a smaller magnitude), and
        /// <paramref name="deceleration"/> when stopping (desired is near
        /// zero) or slowing to a smaller magnitude without reversing.
        /// Non-positive or NaN dt returns <paramref name="current"/> unchanged.
        /// </summary>
        public static Float2 StepVelocity(
            Float2 current, Float2 desired, float acceleration, float deceleration, float dt)
        {
            if (!(dt > 0f))
                return current;

            Float2 delta = desired - current;
            float distance = delta.Length;
            if (distance <= 0f)
                return desired;

            float currentSpeed = current.Length;
            float desiredSpeed = desired.Length;

            float rate;
            if (desiredSpeed <= StoppingEpsilon)
            {
                rate = deceleration;
            }
            else if (Float2.Dot(current, desired) < 0f)
            {
                // Hard direction change (over 90 degrees): accelerate into the turn.
                rate = acceleration;
            }
            else if (desiredSpeed >= currentSpeed)
            {
                // Includes perpendicular turns at equal magnitude (dot == 0):
                // turning is acceleration work, not braking.
                rate = acceleration;
            }
            else
            {
                rate = deceleration;
            }

            float maxStep = rate * dt;
            if (maxStep <= 0f)
                return current;
            if (distance <= maxStep)
                return desired;

            return current + delta * (maxStep / distance);
        }
    }
}
