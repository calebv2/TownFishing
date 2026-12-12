using System;

namespace TownFishing
{
    internal static class FishingCast
    {
        // Tip motion includes the metre-long lever. A quick wrist rotation alone
        // must not have the same power as a full forward stroke of the rod hand.
        internal static float Strength(float tipSpeed, float tipTravel, float handTravel)
        {
            if (tipSpeed < .55f || tipTravel < .065f) return 0f;
            float stroke = Math.Min(tipTravel, .10f + 2.6f * handTravel);
            return Math.Min(15f, Math.Min(tipSpeed, .50f + 12f * stroke));
        }

        internal static float LaunchSpeed(float strength)
        {
            return Math.Min(26f, strength * (1.25f + .055f * strength));
        }

        internal static float HorizontalLimit(float strength, float configuredMaximum)
        {
            // Preserve the horizontal reach of strong casts, including from bridges.
            return Math.Min(configuredMaximum, .55f + .85f * strength + .27f * strength * strength);
        }
    }
}
