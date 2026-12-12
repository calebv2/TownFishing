using System.Collections.Generic;

namespace TownFishing
{
    internal static class FishingLootCatalog
    {
        private static readonly Dictionary<FishingLootRegion, FishingRegionProfile> DefaultRegions = Regions();
        internal static FishingRegionProfile Profile(FishingLootRegion region) => DefaultRegions[region];

        internal static FishingItemWeight[] Junk() => new FishingItemWeight[]
        {
            new FishingItemWeight(61674u, 20, 1), // Stick
            new FishingItemWeight(39484u, 20, 1), // Flint
            new FishingItemWeight(20564u, 8, 1), // Stick Charred
            new FishingItemWeight(61670u, 12, 1), // Stone
            new FishingItemWeight(43836u, 12, 1), // Rope Clump
            new FishingItemWeight(62594u, 9, 1), // Hard Metal Small Bits
            new FishingItemWeight(63204u, 9, 1), // Soft Fabric Medium Strips
            new FishingItemWeight(19658u, 10, 1), // Coal
            new FishingItemWeight(57872u, 5, 1), // Grass Clump
            new FishingItemWeight(29078u, 5, 1), // Onion Leaves
            new FishingItemWeight(10440u, 5, 1), // Carrot Leaves
            new FishingItemWeight(1266u, 5, 1), // Garlic Leaves
            new FishingItemWeight(32068u, 5, 1), // Onion Roots
            new FishingItemWeight(57564u, 5, 1), // Garlic Roots
            new FishingItemWeight(902u, 5, 1), // Apple Core Ripe
            new FishingItemWeight(2792u, 5, 1), // Coal Ash
            new FishingItemWeight(55930u, 5, 1), // Sandstone Stone
            new FishingItemWeight(58068u, 5, 1), // Woodcut Wedge Charred
            new FishingItemWeight(232u, 5, 1), // Woodcut Wedge Ashen
            new FishingItemWeight(47118u, 5, 1), // Woodcut Wedge
            new FishingItemWeight(29772u, 4, 1), // Arrow Shaft Wooden
            new FishingItemWeight(56460u, 4, 1), // Arrow
            new FishingItemWeight(25908u, 4, 1), // Wooden Bowl
            new FishingItemWeight(34570u, 4, 1), // Thin Cloth Medium Square
            new FishingItemWeight(40010u, 3, 1), // Apple Full Ripe
            new FishingItemWeight(58838u, 3, 1), // Carrot Full Ripe
            new FishingItemWeight(54692u, 3, 1), // Potato Full Ripe
            new FishingItemWeight(47730u, 3, 1), // Onion Full Ripe
            new FishingItemWeight(53982u, 3, 1), // Eggplant Full Ripe
            new FishingItemWeight(52126u, 3, 1), // Garlic Full Ripe
            new FishingItemWeight(45012u, 3, 1), // Blueberry Full Ripe
            new FishingItemWeight(61666u, 3, 1), // MushroomBrown Full Ripe
            new FishingItemWeight(61658u, 3, 1), // MushroomRed Full Ripe
            new FishingItemWeight(38966u, 3, 1), // MushroomGlowing Full Ripe
            new FishingItemWeight(58270u, 3, 1), // MushroomCaveSmall Full Ripe
            new FishingItemWeight(23514u, 2.25, 1), // Flower Blue
            new FishingItemWeight(61634u, 2.25, 1), // Flower Red
            new FishingItemWeight(24406u, 2.25, 1), // SpriggullDrumstick Bone
            new FishingItemWeight(61488u, 2.25, 1), // Small Bone Spike
            new FishingItemWeight(7918u, 2, 1), // Spriggull Feather Blue
            new FishingItemWeight(25446u, 2, 1), // Spriggull Feather Green
            new FishingItemWeight(36248u, 2, 1), // Spriggull Feather Purple
            new FishingItemWeight(18734u, 2, 1), // Spriggull Feather Red
        };

        internal static FishingItemWeight[] Treasure() => new FishingItemWeight[]
        {
            new FishingItemWeight(32850u, 13.5, 1), // Copper Ingot
            new FishingItemWeight(23012u, 9.9, 1), // Iron Ingot
            new FishingItemWeight(31034u, 6.75, 1), // Red Iron Ingot
            new FishingItemWeight(23528u, 4.05, 1), // Silver Ingot
            new FishingItemWeight(30092u, 3.6, 1), // Gold Ingot
            new FishingItemWeight(13158u, 2.7, 1), // White Gold Ingot
            new FishingItemWeight(16464u, 2.25, 1), // Orchi Ingot
            new FishingItemWeight(60868u, 1.125, 1), // Carsi Ingot
            new FishingItemWeight(24774u, 0.675, 1), // Mythril Ingot
            new FishingItemWeight(32198u, 0.45, 1), // Evinon Steel Ingot
            new FishingItemWeight(47760u, 18.75, 1), // Soft Fabric Medium Roll
            new FishingItemWeight(23206u, 6.25, 1), // Soft Fabric Large Roll
            new FishingItemWeight(17302u, 6, 1), // Oak Tree Seed
            new FishingItemWeight(55274u, 5, 1), // Birch Tree Seed
            new FishingItemWeight(35274u, 4, 1), // Ash Tree Seed
            new FishingItemWeight(44172u, 3, 1), // Walnut Tree Seed
            new FishingItemWeight(55054u, 2, 1), // Redwood Tree Seed
            new FishingItemWeight(45608u, 3, 1), // Wooden Dice
            new FishingItemWeight(7092u, 2.5, 1), // Crystal Shard Blue
            new FishingItemWeight(8002u, 2, 1), // Crystal Gem Blue
            new FishingItemWeight(61648u, 2, 5), // GoldCoin
            new FishingItemWeight(11702u, 0.5, 1), // Mythril Ore
            new FishingItemWeight(2484u, 3, 1), // Copper Ore
            new FishingItemWeight(61652u, 3, 1), // Iron Ore
            new FishingItemWeight(61650u, 3, 1), // Gold Ore
            new FishingItemWeight(9586u, 3, 1), // Silver Ore
            new FishingItemWeight(59336u, 3, 1), // Geode Tier 1
            new FishingItemWeight(50988u, 1.6, 1), // Hard Plate Metal Medium Square
            new FishingItemWeight(1274u, 1.6, 1), // Craft Piece Side 1Way
            new FishingItemWeight(24046u, 1.6, 1), // Craft Piece Side 2Way
            new FishingItemWeight(32160u, 1.6, 1), // Craft Piece Side 4Way
            new FishingItemWeight(38606u, 1.6, 1), // Craft Piece Side Flat 1Way
            new FishingItemWeight(26748u, 1.6, 1), // Craft Piece SideFlat 2Way
            new FishingItemWeight(41438u, 1, 1), // Handle Medium Standard
            new FishingItemWeight(19316u, 1, 1), // Handle Medium Curved
            new FishingItemWeight(42230u, 1, 1), // Handle Short
            new FishingItemWeight(61098u, 1, 1), // Handle Large Branch
            new FishingItemWeight(20640u, 1, 1), // Handle Spear
            new FishingItemWeight(64172u, 1, 1), // Curled Wooden Handle
            new FishingItemWeight(64410u, 1, 1), // Handle Bow
            new FishingItemWeight(59588u, 1, 1), // Rod Slim 40cm
            new FishingItemWeight(44204u, 1, 1), // Rod Medium
            new FishingItemWeight(44066u, 1, 1), // Rod Long
            new FishingItemWeight(51672u, 0.8, 1), // Guard
            new FishingItemWeight(62140u, 0.8, 1), // Guard Fancy
            new FishingItemWeight(21776u, 0.8, 1), // Guard Round Ends
            new FishingItemWeight(43186u, 0.8, 1), // Guard Handle
            new FishingItemWeight(15658u, 0.8, 1), // Pommel
            new FishingItemWeight(57966u, 0.8, 1), // Pommel Circle
            new FishingItemWeight(52360u, 0.8, 1), // Pommel Cone
            new FishingItemWeight(42764u, 0.8, 1), // Pommel Diamond
            new FishingItemWeight(29032u, 0.65, 1), // Gourd Canteen
            new FishingItemWeight(44380u, 0.65, 1), // Chisel
            new FishingItemWeight(41760u, 0.65, 1), // Lantern
            new FishingItemWeight(15476u, 0.65, 1), // Hammer Head Small
            new FishingItemWeight(35878u, 0.65, 1), // Pickaxe Head
            new FishingItemWeight(34412u, 0.65, 1), // Axe Head
            new FishingItemWeight(32874u, 0.65, 1), // Forage Side Pouch Attachment
            new FishingItemWeight(7852u, 0.65, 1), // Standard Side Pouch Attachment
            new FishingItemWeight(7102u, 0.65, 1), // Timber Side Pouch Attachment
            new FishingItemWeight(61020u, 0.65, 1), // Ore Side Pouch Attachment
            new FishingItemWeight(32526u, 0.6, 1), // Babu Leg Bone
            new FishingItemWeight(59342u, 0.6, 1), // Gotera Seedling Orb
            new FishingItemWeight(41402u, 0.6, 1), // Redwood Gotera Core
            new FishingItemWeight(44360u, 0.6, 1), // Healing Pod
            new FishingItemWeight(7014u, 0.6, 1), // Spriggull Egg
            new FishingItemWeight(43552u, 0.6, 1), // Dragonfly Corpse
            new FishingItemWeight(18456u, 0.35, 1), // Hebios Handle Kunai
            new FishingItemWeight(5144u, 0.35, 1), // Hebios Guard
            new FishingItemWeight(53200u, 0.35, 1), // Hebios Handle Katana
            new FishingItemWeight(47662u, 0.35, 1), // Hebios Handle Wakizashi
            new FishingItemWeight(24220u, 0.35, 1), // Hebios Handle Naginata
            new FishingItemWeight(12388u, 0.35, 1), // Hebios Katana Blade Part 01
            new FishingItemWeight(12386u, 0.35, 1), // Hebios Katana Blade Part 02
            new FishingItemWeight(960u, 0.35, 1), // Ka Karimata Arrow
            new FishingItemWeight(16142u, 0.65, 1), // Chess Black Rook
            new FishingItemWeight(17084u, 0.65, 1), // Chess White Rook
            new FishingItemWeight(17291u, 0.65, 1), // Chess Black Knight
            new FishingItemWeight(17038u, 0.65, 1), // Chess White Knight
            new FishingItemWeight(17282u, 0.65, 1), // Chess Black Pawn
            new FishingItemWeight(17240u, 0.65, 1), // Chess White Pawn
            new FishingItemWeight(16204u, 0.65, 1), // Chess Black Queen
            new FishingItemWeight(16246u, 0.65, 1), // Chess White Queen
        };

        internal static FishingItemWeight[] Pouches() => new FishingItemWeight[]
        {
            new FishingItemWeight(43836u, 4, 4), // Rope Clump
            new FishingItemWeight(39484u, 4, 4), // Flint
            new FishingItemWeight(34570u, 4, 4), // Thin Cloth Medium Square
            new FishingItemWeight(29772u, 4, 4), // Arrow Shaft Wooden
            new FishingItemWeight(19658u, 2.5, 3), // Coal
            new FishingItemWeight(2484u, 2.5, 3), // Copper Ore
            new FishingItemWeight(61652u, 2.5, 3), // Iron Ore
            new FishingItemWeight(7918u, 2.5, 3), // Spriggull Feather Blue
            new FishingItemWeight(18734u, 2.5, 3), // Spriggull Feather Red
            new FishingItemWeight(17302u, 1, 2), // Oak Tree Seed
            new FishingItemWeight(55274u, 1, 2), // Birch Tree Seed
            new FishingItemWeight(35274u, 1, 2), // Ash Tree Seed
            new FishingItemWeight(44172u, 1, 2), // Walnut Tree Seed
            new FishingItemWeight(55054u, 1, 2), // Redwood Tree Seed
            new FishingItemWeight(32850u, 2, 2), // Copper Ingot
            new FishingItemWeight(23012u, 2, 2), // Iron Ingot
            new FishingItemWeight(7092u, 2, 2), // Crystal Shard Blue
            new FishingItemWeight(61648u, 1, 8), // GoldCoin
        };

        internal static Dictionary<FishingLootRegion, FishingRegionProfile> Regions() =>
            new Dictionary<FishingLootRegion, FishingRegionProfile>
            {
                [FishingLootRegion.Town] = new FishingRegionProfile
                {
                    odds = new FishingLootOdds { fish = 98, junk = 1.75, treasure = 0.25 },
                    localTreasurePercent = 35,
                    salvagePouchPercent = 10,
                    trophyPercent = 6,
                },
                [FishingLootRegion.Forest] = new FishingRegionProfile
                {
                    odds = new FishingLootOdds { fish = 75, junk = 10, treasure = 15 },
                    fishWeights = new Dictionary<string, double> { ["RiverPerch"] = 38, ["Copperfin"] = 32, ["MoonTrout"] = 12, ["Swiftfin"] = 18 },
                    localTreasure = new FishingItemWeight[]
                    {
                        new FishingItemWeight(41402u, 3, 1), // Redwood Gotera Core
                        new FishingItemWeight(59342u, 3, 1), // Gotera Seedling Orb
                        new FishingItemWeight(18456u, 3, 1), // Hebios Handle Kunai
                        new FishingItemWeight(5144u, 3, 1), // Hebios Guard
                        new FishingItemWeight(44172u, 3, 1), // Walnut Tree Seed
                        new FishingItemWeight(55054u, 3, 1), // Redwood Tree Seed
                    },
                    localTreasurePercent = 35,
                    salvagePouchPercent = 30,
                    trophyPercent = 14,
                },
                [FishingLootRegion.LakeShallows] = new FishingRegionProfile
                {
                    odds = new FishingLootOdds { fish = 96, junk = 3.5, treasure = 0.5 },
                    fishWeights = new Dictionary<string, double> { ["RiverPerch"] = 65, ["Copperfin"] = 29, ["MoonTrout"] = 5, ["Swiftfin"] = 1 },
                    localTreasurePercent = 35,
                    salvagePouchPercent = 10,
                    trophyPercent = 7,
                },
                [FishingLootRegion.Lake] = new FishingRegionProfile
                {
                    odds = new FishingLootOdds { fish = 88, junk = 5, treasure = 7 },
                    fishWeights = new Dictionary<string, double> { ["RiverPerch"] = 39, ["Copperfin"] = 27, ["MoonTrout"] = 28, ["Swiftfin"] = 6 },
                    localTreasure = new FishingItemWeight[]
                    {
                        new FishingItemWeight(45608u, 2, 1), // Wooden Dice
                        new FishingItemWeight(29032u, 2, 1), // Gourd Canteen
                        new FishingItemWeight(34570u, 2, 1), // Thin Cloth Medium Square
                        new FishingItemWeight(55274u, 2, 1), // Birch Tree Seed
                    },
                    localTreasurePercent = 35,
                    salvagePouchPercent = 33,
                    trophyPercent = 17,
                },
                [FishingLootRegion.DeepLake] = new FishingRegionProfile
                {
                    odds = new FishingLootOdds { fish = 85, junk = 5, treasure = 10 },
                    fishWeights = new Dictionary<string, double> { ["RiverPerch"] = 25, ["Copperfin"] = 25, ["MoonTrout"] = 40, ["Swiftfin"] = 10 },
                    localTreasure = new FishingItemWeight[]
                    {
                        new FishingItemWeight(8002u, 2, 1), // Crystal Gem Blue
                        new FishingItemWeight(9586u, 2, 1), // Silver Ore
                        new FishingItemWeight(61650u, 2, 1), // Gold Ore
                        new FishingItemWeight(45608u, 2, 1), // Wooden Dice
                    },
                    localTreasurePercent = 35,
                    salvagePouchPercent = 33,
                    trophyPercent = 25,
                },
                [FishingLootRegion.Cave] = new FishingRegionProfile
                {
                    odds = new FishingLootOdds { fish = 80, junk = 8, treasure = 12 },
                    fishWeights = new Dictionary<string, double> { ["RiverPerch"] = 20, ["Copperfin"] = 35, ["MoonTrout"] = 15, ["Swiftfin"] = 10, ["Cavefin"] = 35 },
                    localTreasure = new FishingItemWeight[]
                    {
                        new FishingItemWeight(7092u, 3, 1), // Crystal Shard Blue
                        new FishingItemWeight(8002u, 3, 1), // Crystal Gem Blue
                        new FishingItemWeight(59336u, 3, 1), // Geode Tier 1
                        new FishingItemWeight(2484u, 3, 1), // Copper Ore
                        new FishingItemWeight(61652u, 3, 1), // Iron Ore
                        new FishingItemWeight(9586u, 3, 1), // Silver Ore
                        new FishingItemWeight(11702u, 0.4, 1), // Mythril Ore
                    },
                    localTreasurePercent = 35,
                    salvagePouchPercent = 33,
                    trophyPercent = 19,
                },
            };
    }
}
