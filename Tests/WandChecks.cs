using System;
using TownFishing;

static class WandChecks
{
    static void Check(bool valid, string description)
    {
        if (!valid) throw new Exception(description);
    }

    static void Main()
    {
        foreach (string profile in new[] { "vive_controller", "HTC Vive Controller OpenXR", "ViveWand", "HTC VIVE Wand Left" })
            Check(FishingWandInput.MatchesProfile(profile), profile);
        foreach (string profile in new[] { "vive_cosmos_controller", "vive_focus_controller", "knuckles", "Oculus Touch", "", null })
            Check(!FishingWandInput.MatchesProfile(profile), "Non-Wand profile " + profile);

        Check(FishingWandInput.Grip(true, false, .1f, false, false) == true, "Steam press");
        Check(FishingWandInput.Grip(false, true, 1f, true, true) == false, "Steam release overrides stale actions");
        Check(FishingWandInput.Grip(null, false, .8f, true, true) == false, "XR digital release");
        Check(FishingWandInput.Grip(null, null, .5f, false, false) == true, "XR analog press");
        Check(FishingWandInput.Grip(null, null, .4f, false, false) == false, "Initial XR deadzone");
        Check(FishingWandInput.Grip(null, null, .4f, false, true) == true, "XR release hysteresis");
        Check(FishingWandInput.Grip(null, null, .28f, true, true) == false, "XR analog release");
        Check(FishingWandInput.Grip(null, null, float.NaN, true, true) == true, "Assist fallback on unreadable axis");
        Check(FishingWandInput.Grip(null, null, null, false, true) == false, "Assist release");
        Check(FishingWandInput.Grip(null, null, null, null, true) == null, "Unavailable input must not trigger a cast");
        Check(FishingWandInput.Grip(false, false, null, false, false, true) == true,
            "Active SteamVR Wand press works even with empty legacy button state");
        Check(FishingWandInput.Grip(true, true, 1, true, true, false) == false,
            "Active SteamVR Wand release wins over stale fallback states");
        Console.WriteLine("FISHING_WAND_PASS checks=22");
    }
}
