namespace TownFishing
{
    internal static class FishingTackle
    {
        internal const string RiverRod = "ATT_FishingRod";
        internal const string TrailRod = "ATT_FishingRod_Trail";
        internal const string DeepwaterRod = "ATT_FishingRod_Deepwater";

        internal static int Tier(string name) => name == DeepwaterRod ? 2 : name == TrailRod ? 1 : 0;
    }
}
