using Alta;
using Alta.Networking;
using MelonLoader;
using SyncLib.Items;
using UnityEngine;

namespace TownFishing
{
    internal static class FishingTackle
    {
        internal const string Rod = "ATT_FishingRod";
        internal const double Power = .36;
        internal const double DelayReduction = .10;
        internal const double LineProtection = .16;

        // Old saves reference both the rod and the loose paper by network ID.
        // Reuse the current page's recipe marker without adding recipes to the book.
        internal static void Preserve(MelonMod owner, Transform staging, NetworkPrefab rod,
            NetworkPrefab original, NetworkPrefab page, string suffix)
        {
            if (!rod) return;
            FishingNative.Set(rod, "canBeSpawnedThroughCommand", false);
            FishingNative.Set(rod.GetComponent<Pickup>().Item, "glyph", original.GetComponent<Pickup>().Item.Glyph);
            var paper = Object.Instantiate(page.gameObject, staging, false);
            paper.name = FishingRodRecipe.PageName + suffix;
            foreach (var body in paper.GetComponents<NetworkRigidbody>())
                Object.DestroyImmediate(body);
            FishingNative.Set(paper.GetComponent<Pickup>(), "networkRigidbody", null);
            var alias = owner.RegisterCustomPrefab(paper, paper.name);
            if (!alias) { Object.Destroy(paper); return; }
            alias.SaveMode = page.SaveMode;
            FishingNative.Set(alias, "canBeSpawnedThroughCommand", false);
            FishingNative.Bind(paper);
        }
    }
}
