using System;

namespace TownFishing
{
    internal static class FishingWandInput
    {
        internal static bool MatchesProfile(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return false;
            string name = value.Trim().Replace('_', ' ').Replace('-', ' ');
            return name.IndexOf("vive cosmos", StringComparison.OrdinalIgnoreCase) < 0 &&
                name.IndexOf("vive focus", StringComparison.OrdinalIgnoreCase) < 0 &&
                (name.IndexOf("vive controller", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 name.IndexOf("vive wand", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 name.IndexOf("vivecontroller", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 name.IndexOf("vivewand", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        internal static bool? Grip(bool? steamButton, bool? xrButton, float? xrAxis,
            bool? xrAssist, bool wasDown, bool? steamAssist = null)
        {
            // ATT binds this action to the Wand side grip. The legacy OpenVR state
            // can have no button bits while SteamVR's action binding is active.
            if (steamAssist.HasValue) return steamAssist;
            if (steamButton.HasValue) return steamButton;
            if (xrButton.HasValue) return xrButton;
            if (xrAxis.HasValue && !float.IsNaN(xrAxis.Value) && !float.IsInfinity(xrAxis.Value))
                return xrAxis.Value >= (wasDown ? .30f : .48f);
            return xrAssist;
        }
    }
}
