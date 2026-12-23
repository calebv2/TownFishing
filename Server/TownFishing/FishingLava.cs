using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MelonLoader.Utils;
using Newtonsoft.Json;

namespace TownFishing
{
    // The settings file for nether lava, and what a hook in that lava brings up.
    internal static class FishingLava
    {
        private static string path;
        private static DateTime lastWrite;
        private static long lastLength = -1;
        private static FishingItemWeight[] junk = Array.Empty<FishingItemWeight>();
        private static FishingItemWeight[] treasure = Array.Empty<FishingItemWeight>();

        internal static FishingLavaSettings Settings { get; private set; } = new FishingLavaSettings();

        internal static void Initialize()
        {
            path = Path.Combine(MelonEnvironment.UserDataDirectory, "TownFishing", "lava-fishing.json");
            try
            {
                if (File.Exists(path)) return;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, JsonConvert.SerializeObject(Settings, Formatting.Indented));
            }
            catch (Exception ex)
            {
                Core.Error("FISHING_LAVA_CONFIG_WRITE_FAILED " + ex.GetBaseException().Message);
            }
        }

        // Item prefabs, including those added by other mods, are known from here on.
        internal static void EnableLoot() => Use(Settings);

        internal static void CheckForChanges()
        {
            try
            {
                var file = new FileInfo(path);
                if (!file.Exists || (file.LastWriteTimeUtc == lastWrite && file.Length == lastLength)) return;
                lastWrite = file.LastWriteTimeUtc;
                lastLength = file.Length;
                if (lastLength > 262144) throw new InvalidDataException("Lava fishing settings exceed 256 KiB.");
                var read = JsonConvert.DeserializeObject<FishingLavaSettings>(File.ReadAllText(path), new JsonSerializerSettings
                {
                    MissingMemberHandling = MissingMemberHandling.Error,
                    ObjectCreationHandling = ObjectCreationHandling.Replace,
                    MaxDepth = 10
                });
                if (read == null) throw new InvalidDataException("Lava fishing settings are empty.");
                read.Validate(FishingConfig.Current.rules);
                FishingConfig.ValidateWeights(read.fishWeights);
                Use(read);
                Core.Log($"FISHING_LAVA_CONFIG_READY enabled={read.enabled} fish={read.fish} junk={read.junk} treasure={read.treasure} junkItems={junk.Length}/{read.junkLoot.Length} treasureItems={treasure.Length}/{read.treasureLoot.Length}");
            }
            catch (Exception ex)
            {
                Core.Error("FISHING_LAVA_CONFIG_REJECTED Keeping the settings in use. " + ex.GetBaseException().Message);
            }
        }

        // An item from a mod this server does not run is left out; the rest of the table still works.
        private static void Use(FishingLavaSettings settings)
        {
            junk = Known(settings.junkLoot);
            treasure = Known(settings.treasureLoot);
            Settings = settings;
        }

        private static FishingItemWeight[] Known(FishingLavaItem[] items)
        {
            var found = new List<FishingItemWeight>();
            foreach (var entry in items)
            {
                if (entry.weight <= 0) continue;
                var prefab = FishingConfig.GetLootPrefab(entry.prefabHash);
                if (prefab == null)
                {
                    Core.Log("FISHING_LAVA_ITEM_SKIPPED " + entry.item + " #" + entry.prefabHash + " is not an item on this server.");
                    continue;
                }
                bool stacks = FishingConfig.Stackable(prefab);
                if (entry.quantity > 1 && !stacks)
                    Core.Log("FISHING_LAVA_ITEM_SINGLE " + entry.item + " #" + entry.prefabHash + " does not stack, so it comes up one at a time.");
                found.Add(new FishingItemWeight(entry.prefabHash, entry.weight, stacks ? entry.quantity : 1));
            }
            return found.ToArray();
        }

        internal static FishingLootReward Choose(FishingConfig config, double baitPower)
        {
            var category = Settings.Odds.Choose(FishingConfig.Roll());
            var items = category == FishingLootCategory.Junk ? junk : category == FishingLootCategory.Treasure ? treasure : null;
            if (items != null && items.Length > 0)
            {
                double roll = FishingConfig.Roll() * items.Sum(entry => entry.weight);
                var pick = items[items.Length - 1];
                foreach (var entry in items)
                {
                    if (roll < entry.weight) { pick = entry; break; }
                    roll -= entry.weight;
                }
                return config.MakeReward(FishingConfig.GetLootPrefab(pick.prefabHash), category, pick.quantity);
            }
            int species = FishingConfig.ChooseSpecies(Settings.fishWeights, config.fishWeights, false, baitPower);
            return new FishingLootReward(FishingRegistry.GetFish(species, Settings.fishComeOutCooked), FishingLootCategory.Fish);
        }
    }
}
