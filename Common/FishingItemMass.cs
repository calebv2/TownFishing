namespace TownFishing
{
    internal static class FishingItemMass
    {
        internal const float Slice = .0375f;

        internal static float Whole(int speciesIndex) => .125f + .05f * speciesIndex;
    }
}
