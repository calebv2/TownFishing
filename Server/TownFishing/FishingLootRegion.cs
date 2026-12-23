namespace TownFishing
{
    internal enum FishingLootRegion
    {
        Town,
        Forest,
        LakeShallows,
        Lake,
        DeepLake,
        Cave,
        // The nether's lava. Set by the cast, never by a spot; its settings are in lava-fishing.json.
        Lava
    }
}
