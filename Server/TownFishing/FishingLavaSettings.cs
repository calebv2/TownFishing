using System;
using System.Collections.Generic;

namespace TownFishing
{
    // UserData/TownFishing/lava-fishing.json. Only for lines cast into the nether's lava.
    public sealed class FishingLavaSettings
    {
        public bool enabled = true;

        // Seconds until a bite, seconds to lift the rod, and seconds an overloaded line holds.
        public double minimumBiteDelay = 3;
        public double maximumBiteDelay = 8;
        public double biteWindow = 4;
        public double breakGraceSeconds = 1.2;

        // What a hook brings up, as relative weights.
        public double fish = 50;
        public double junk = 5;
        public double treasure = 45;

        public bool fishComeOutCooked = true;
        public double trophyPercent = 30;
        public Dictionary<string, double> fishWeights = new Dictionary<string, double>
        {
            ["Copperfin"] = 10, ["MoonTrout"] = 30, ["Swiftfin"] = 30, ["Cavefin"] = 30
        };

        public FishingLavaItem[] junkLoot =
        {
            new FishingLavaItem("Coal", 19658, 40, 3),
            new FishingLavaItem("Flint", 39484, 25, 3),
            new FishingLavaItem("Iron Ore", 61652, 25, 2),
            new FishingLavaItem("Hard Metal Small Bits", 62594, 10)
        };

        // The weights add up to 100, so each one is also its percentage of the treasure.
        public FishingLavaItem[] treasureLoot =
        {
            new FishingLavaItem("Red Iron Ingot", 31034, 15),
            new FishingLavaItem("Gold Ingot", 30092, 14),
            new FishingLavaItem("Gold Ore", 61650, 9, 3),
            new FishingLavaItem("Silver Ingot", 23528, 8),
            new FishingLavaItem("White Gold Ingot", 13158, 8),
            new FishingLavaItem("Orchi Ingot", 16464, 8),
            new FishingLavaItem("Mythril Ore", 11702, 8, 2),
            new FishingLavaItem("Crystal Gem Blue", 8002, 7),
            new FishingLavaItem("Mythril Ingot", 24774, 6),
            new FishingLavaItem("Carsi Ingot", 60868, 5),
            new FishingLavaItem("Ember Steel Ore", 20997, 5, 3),
            new FishingLavaItem("Evinon Steel Ingot", 32198, 3),
            new FishingLavaItem("Gold Coin", 61648, 2, 10),
            new FishingLavaItem("Death Steel Ore", 21003, 1.5, 2),
            new FishingLavaItem("Ember Steel Ingot", 20487, .5)
        };

        internal FishingLootOdds Odds => new FishingLootOdds { fish = fish, junk = junk, treasure = treasure };

        // The server's own fishing rules with the kinder lava timing.
        internal FishingRules Rules(FishingRules water)
        {
            var rules = water.ValidatedCopy();
            rules.MinimumBiteDelay = minimumBiteDelay;
            rules.MaximumBiteDelay = maximumBiteDelay;
            rules.BiteWindow = biteWindow;
            rules.BreakGraceSeconds = breakGraceSeconds;
            return rules.ValidatedCopy();
        }

        internal void Validate(FishingRules water)
        {
            Odds.Validate();
            Rules(water);
            if (!(trophyPercent >= 0 && trophyPercent <= 100)) throw new ArgumentException("trophyPercent must be from 0 to 100.");
            CheckItems(junkLoot, "junkLoot");
            CheckItems(treasureLoot, "treasureLoot");
        }

        private static void CheckItems(FishingLavaItem[] items, string table)
        {
            if (items == null || items.Length > 128) throw new ArgumentException(table + " must be a list of up to 128 items.");
            var seen = new HashSet<uint>();
            foreach (var entry in items)
                if (entry == null || entry.prefabHash == 0 || !seen.Add(entry.prefabHash) ||
                    !(entry.weight >= 0 && entry.weight <= 100000) || entry.quantity < 1 || entry.quantity > 100)
                    throw new ArgumentException(table + " has an invalid or repeated item" + (entry == null ? "." : ": " + entry.item + " #" + entry.prefabHash + "."));
        }
    }

    public sealed class FishingLavaItem
    {
        // The name is only a label for whoever edits the file. prefabHash picks the item.
        public string item;
        public uint prefabHash;
        public double weight = 1;
        public int quantity = 1;

        public FishingLavaItem() { }

        internal FishingLavaItem(string item, uint prefabHash, double weight, int quantity = 1)
        {
            this.item = item;
            this.prefabHash = prefabHash;
            this.weight = weight;
            this.quantity = quantity;
        }
    }
}
