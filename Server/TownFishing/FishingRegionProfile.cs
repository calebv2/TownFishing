using System.Collections.Generic;

namespace TownFishing
{
    internal sealed class FishingRegionProfile
    {
        public FishingLootOdds odds = new FishingLootOdds();
        public Dictionary<string, double> fishWeights;
        public FishingItemWeight[] localTreasure = System.Array.Empty<FishingItemWeight>();
        public double localTreasurePercent = 25;
        public double salvagePouchPercent = 25;
        public double trophyPercent = 12;
    }
}
