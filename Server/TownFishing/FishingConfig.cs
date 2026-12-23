using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Alta;
using Alta.Inventory;
using Alta.Networking;
using MelonLoader.Utils;
using Newtonsoft.Json;
using UnityEngine;

namespace TownFishing
{
	internal sealed class FishingConfig
	{
		private struct ResolvedItem
		{
			internal NetworkPrefab Prefab;

			internal double CumulativeWeight;

			internal int Quantity;
		}

		private struct ResolvedColor
		{
			internal PhysicalMaterial Material;

			internal double CumulativeWeight;
		}

		internal static readonly string[] Species = new[] { "RiverPerch", "Copperfin", "MoonTrout", "Swiftfin", "Cavefin" };

		private const uint GoldCoin = 61648u;

		private const uint MediumLeather = 47760u;

		private const uint LargeLeather = 23206u;

		private static readonly string[] NativeLeather = new string[3] { "Dais Leather", "Unknown Leather", "Dais Red Leather" };

		private static readonly System.Random Random = new System.Random();

		private static string path;

		private static DateTime lastWrite;

		private static long lastLength = -1L;

		private static float nextCheck;

		private static bool lootReady;

		private ResolvedItem[] junkItems = Array.Empty<ResolvedItem>();

		private ResolvedItem[] treasureItems = Array.Empty<ResolvedItem>();

		private ResolvedColor[] colors = Array.Empty<ResolvedColor>();

		private NetworkPrefab rotatingPrefab;
        private readonly Dictionary<FishingLootRegion, ResolvedItem[]> localPools = new Dictionary<FishingLootRegion, ResolvedItem[]>();
        private readonly HashSet<FishingLootRegion> rareRegions = new HashSet<FishingLootRegion>();
        private ResolvedItem[] salvagePouches = Array.Empty<ResolvedItem>();

		public int schemaVersion = 1;

		public bool useGeneratedRivers = true;

		public FishingRules rules = new FishingRules();

		[JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
		public Dictionary<string, double> fishWeights = DefaultFishWeights();

		public FishingLootOdds townLoot = new FishingLootOdds
		{
			fish = 98.0,
			junk = 1.75,
			treasure = 0.25
		};

		public FishingLootOdds forestLoot = new FishingLootOdds
		{
			fish = 75.0,
			junk = 10.0,
			treasure = 15.0
		};

		[JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public Dictionary<FishingLootRegion, FishingRegionProfile> regions = FishingLootCatalog.Regions();

        public bool nightFishing = true;
        public bool useHeldBait = true;
        public bool useSalvagePouches = true;

        public FishingItemWeight[] junkLoot = FishingLootCatalog.Junk();

		public FishingItemWeight[] treasureLoot = FishingLootCatalog.Treasure();

		public FishingRareFind rotatingRareFind = new FishingRareFind();

		public FishingLeatherColor[] leatherColors = new FishingLeatherColor[3]
		{
			new FishingLeatherColor
			{
				material = "Dais Leather",
				weight = 60.0
			},
			new FishingLeatherColor
			{
				material = "Unknown Leather",
				weight = 25.0
			},
			new FishingLeatherColor
			{
				material = "Dais Red Leather",
				weight = 15.0
			}
		};

		public FishingSpot[] spots = new FishingSpot[0];

		internal static FishingConfig Current { get; private set; } = new FishingConfig();

		private static Dictionary<string, double> DefaultFishWeights()
		{
			return new Dictionary<string, double>
			{
				{ "RiverPerch", 50.0 },
				{ "Copperfin", 34.0 },
				{ "MoonTrout", 12.0 },
				{ "Swiftfin", 4.0 }
			};
		}

		internal static FishingItemWeight[] LegacyJunk()
		{
			return new FishingItemWeight[8]
			{
				new FishingItemWeight(61674u, 20.0),
				new FishingItemWeight(39484u, 20.0),
				new FishingItemWeight(20564u, 8.0),
				new FishingItemWeight(61670u, 12.0),
				new FishingItemWeight(43836u, 12.0),
				new FishingItemWeight(62594u, 9.0),
				new FishingItemWeight(63204u, 9.0),
				new FishingItemWeight(19658u, 10.0)
			};
		}

		internal static FishingItemWeight[] LegacyTreasure()
		{
			return new FishingItemWeight[22]
			{
				new FishingItemWeight(32850u, 13.5),
				new FishingItemWeight(23012u, 9.9),
				new FishingItemWeight(31034u, 6.75),
				new FishingItemWeight(23528u, 4.05),
				new FishingItemWeight(30092u, 3.6),
				new FishingItemWeight(13158u, 2.7),
				new FishingItemWeight(16464u, 2.25),
				new FishingItemWeight(60868u, 1.125),
				new FishingItemWeight(24774u, 0.675),
				new FishingItemWeight(32198u, 0.45),
				new FishingItemWeight(47760u, 18.75),
				new FishingItemWeight(23206u, 6.25),
				new FishingItemWeight(17302u, 6.0),
				new FishingItemWeight(55274u, 5.0),
				new FishingItemWeight(35274u, 4.0),
				new FishingItemWeight(44172u, 3.0),
				new FishingItemWeight(55054u, 2.0),
				new FishingItemWeight(45608u, 3.0),
				new FishingItemWeight(7092u, 2.5),
				new FishingItemWeight(8002u, 2.0),
				new FishingItemWeight(61648u, 2.0, 5),
				new FishingItemWeight(11702u, 0.5)
			};
		}

		internal static void Initialize()
		{
			string path = Path.Combine(MelonEnvironment.UserDataDirectory, "TownFishing");
			FishingConfig.path = Path.Combine(path, "fishing.json");
			try
			{
				Directory.CreateDirectory(path);
				if (!File.Exists(FishingConfig.path))
				{
					JsonSerializer jsonSerializer = JsonSerializer.Create(new JsonSerializerSettings
					{
						Formatting = Formatting.Indented
					});
					using (StreamWriter textWriter = File.CreateText(FishingConfig.path))
					{
						jsonSerializer.Serialize(textWriter, Current);
						return;
					}
				}
			}
			catch (Exception ex)
			{
				Core.Error("FISHING_CONFIG_WRITE_FAILED " + ex.GetBaseException().Message);
			}
		}

		internal static void EnableLoot()
		{
			Current.ResolveLoot(strict: false);
			FishingLava.EnableLoot();
			lootReady = true;
		}

		internal static void CheckForChanges()
		{
			if (!lootReady || path == null || Time.unscaledTime < nextCheck)
			{
				return;
			}
			nextCheck = Time.unscaledTime + 3f;
			FishingLava.CheckForChanges();
			try
			{
				FileInfo fileInfo = new FileInfo(path);
				if (!fileInfo.Exists || (fileInfo.LastWriteTimeUtc == lastWrite && fileInfo.Length == lastLength))
				{
					return;
				}
				lastWrite = fileInfo.LastWriteTimeUtc;
				lastLength = fileInfo.Length;
				if (lastLength > 262144)
				{
					throw new InvalidDataException("Fishing settings exceed 256 KiB.");
				}
				JsonSerializer jsonSerializer = JsonSerializer.Create(new JsonSerializerSettings
				{
					MissingMemberHandling = MissingMemberHandling.Error,
					MaxDepth = 10
				});
				FishingConfig fishingConfig;
				using (StreamReader reader = File.OpenText(path))
				{
					using (JsonTextReader reader2 = new JsonTextReader(reader))
					{
						fishingConfig = jsonSerializer.Deserialize<FishingConfig>(reader2);
					}
				}
				if (fishingConfig == null)
				{
					throw new InvalidDataException("Fishing settings are empty.");
				}
				fishingConfig.Validate();
				Current = fishingConfig;
				Core.Log("FISHING_CONFIG_READY spots=" + fishingConfig.spots.Length + " generatedRivers=" + fishingConfig.useGeneratedRivers + " junk=" + fishingConfig.junkItems.Length + " treasure=" + fishingConfig.treasureItems.Length + " rotatingRareFind=" + ((fishingConfig.rotatingPrefab == null) ? "off" : fishingConfig.rotatingPrefab.name));
			}
			catch (Exception ex)
			{
				Core.Error("FISHING_CONFIG_REJECTED " + ex.GetBaseException().Message);
			}
		}

		private void Validate()
		{
			if (schemaVersion != 1 || rules == null || spots == null || spots.Length > 128)
			{
				throw new InvalidDataException("Expected schema 1, rules, and up to 128 fishing spots.");
			}
			if (rules.MaximumCastDistance == 18.0)
			{
				rules.MaximumCastDistance = new FishingRules().MaximumCastDistance;
			}
			if (rules.MetresPerRevolution == 0.45 && rules.MaximumReelRevolutionsPerSecond == 1.5 && rules.ReelTensionPerMetre == 0.2)
			{
				FishingRules fishingRules = new FishingRules();
				rules.MetresPerRevolution = fishingRules.MetresPerRevolution;
				rules.MaximumReelRevolutionsPerSecond = fishingRules.MaximumReelRevolutionsPerSecond;
				rules.ReelTensionPerMetre = fishingRules.ReelTensionPerMetre;
			}
			var defaults = new FishingRules();
            if (rules.MinimumCastDistance == 2 && rules.LandingDistance == 1)
            {
                rules.MinimumCastDistance = defaults.MinimumCastDistance;
                rules.LandingDistance = defaults.LandingDistance;
            }
            if (rules.MinimumBiteDelay == 4 && rules.MaximumBiteDelay == 12)
            {
                rules.MinimumBiteDelay = defaults.MinimumBiteDelay;
                rules.MaximumBiteDelay = defaults.MaximumBiteDelay;
            }
            if (rules.MetresPerRevolution == 1.8 && rules.ReelTensionPerMetre == .05)
                rules.MetresPerRevolution = defaults.MetresPerRevolution;
            rules = rules.ValidatedCopy();
			if (fishWeights != null && fishWeights.Count == 3 && fishWeights.TryGetValue("RiverPerch", out var value) && value == 60.0 && fishWeights.TryGetValue("Copperfin", out var value2) && value2 == 30.0 && fishWeights.TryGetValue("MoonTrout", out var value3) && value3 == 10.0)
			{
				fishWeights = DefaultFishWeights();
			}
			ValidateWeights(fishWeights);
			if (townLoot == null || forestLoot == null)
			{
				throw new InvalidDataException("Set townLoot and forestLoot category weights.");
			}
			townLoot.Validate();
			forestLoot.Validate();
			if (MatchesLegacyLoot(junkLoot, (61674u, 35), (39484u, 30), (20564u, 20), (61670u, 15)))
			{
				junkLoot = FishingLootCatalog.Junk();
			}
			if (MatchesLegacyLoot(treasureLoot, (47760u, 30), (30092u, 25), (7092u, 25), (45608u, 15), (11702u, 5)))
			{
				treasureLoot = FishingLootCatalog.Treasure();
			}
            if (MatchesCatalog(junkLoot, LegacyJunk()))
                junkLoot = FishingLootCatalog.Junk();
            if (MatchesCatalog(treasureLoot, LegacyTreasure()))
                treasureLoot = FishingLootCatalog.Treasure();
            if (regions == null || regions.Count > 6)
                throw new InvalidDataException("Invalid regional fishing profiles.");
            foreach (var entry in regions)
            {
                var profile = entry.Value;
                if (!Enum.IsDefined(typeof(FishingLootRegion), entry.Key) || entry.Key == FishingLootRegion.Lava || profile == null || profile.odds == null ||
                    !Percent(profile.localTreasurePercent) || !Percent(profile.salvagePouchPercent) || !Percent(profile.trophyPercent))
                    throw new InvalidDataException("Invalid fishing profile for " + entry.Key);
                profile.odds.Validate();
                if (profile.fishWeights != null) ValidateWeights(profile.fishWeights);
            }
            ResolveLoot(strict: true);
			FishingSpot[] array = spots;
			foreach (FishingSpot fishingSpot in array)
			{
				if (fishingSpot == null || string.IsNullOrWhiteSpace(fishingSpot.name) || fishingSpot.name.Length > 100 || !FishingWater.Finite(fishingSpot.Centre) || fishingSpot.Centre.sqrMagnitude > 1E+10f || !FishingWater.Finite(fishingSpot.radius) || fishingSpot.radius < 0.5f || fishingSpot.radius > 100f)
				{
					throw new InvalidDataException("Each fishing spot needs a name, finite coordinates and a radius of 0.5 to 100 metres.");
				}
				if (fishingSpot.fishWeights != null)
				{
					ValidateWeights(fishingSpot.fishWeights);
				}
                ReadRegion(fishingSpot.lootRegion);
			}
		}

        private static bool Percent(double value) => FishingSession.IsFinite(value) && value >= 0 && value <= 100;

        private static FishingLootRegion ReadRegion(string value)
        {
            if (!Enum.TryParse(value, true, out FishingLootRegion parsed) || parsed == FishingLootRegion.Lava ||
                !Enum.GetNames(typeof(FishingLootRegion)).Contains(value, StringComparer.OrdinalIgnoreCase))
                throw new InvalidDataException("Unknown fishing region " + value + ". Use Town, Forest, LakeShallows, Lake, DeepLake or Cave.");
            return parsed;
        }

        private static bool MatchesCatalog(FishingItemWeight[] entries, FishingItemWeight[] stock) =>
            entries != null && entries.Length == stock.Length &&
            stock.All(item => entries.Any(e => e != null && e.prefabHash == item.prefabHash &&
                e.weight == item.weight && e.quantity == item.quantity));

        private FishingRegionProfile Profile(FishingLootRegion region) =>
            regions.TryGetValue(region, out var profile) ? profile : FishingLootCatalog.Profile(region);

        internal double TrophyChance(FishingLootRegion region) =>
            (region == FishingLootRegion.Lava ? FishingLava.Settings.trophyPercent : Profile(region).trophyPercent) / 100.0;

		private void ResolveLoot(bool strict)
		{
			junkItems = ResolveItems(junkLoot, "junkLoot", strict);
			treasureItems = ResolveItems(treasureLoot, "treasureLoot", strict);
			colors = ResolveColors(leatherColors, strict);
			rotatingPrefab = ResolveRotatingFind();
            salvagePouches = ResolveItems(FishingLootCatalog.Pouches(), "salvage pouches", strict);
            foreach (FishingLootRegion region in Enum.GetValues(typeof(FishingLootRegion)))
            {
                if (region == FishingLootRegion.Lava) continue;
                var profile = Profile(region);
                localPools[region] = ResolveItems(profile.localTreasure, region + " local treasure", strict);
                if (strict && (region != FishingLootRegion.Town && region != FishingLootRegion.Forest) &&
                    ((profile.odds.junk > 0 && junkItems.Length == 0) || (profile.odds.treasure > 0 && treasureItems.Length == 0)))
                    throw new InvalidDataException("Positive catch odds require nonempty loot tables for " + region);
            }
			if (strict)
			{
				if (junkItems.Length == 0 && (townLoot.junk > 0.0 || forestLoot.junk > 0.0))
				{
					throw new InvalidDataException("Positive junk odds require at least one item in junkLoot.");
				}
				if (treasureItems.Length == 0 && (townLoot.treasure > 0.0 || forestLoot.treasure > 0.0))
				{
					throw new InvalidDataException("Positive treasure odds require at least one item in treasureLoot.");
				}
			}
		}

		private static bool MatchesLegacyLoot(FishingItemWeight[] entries, params (uint hash, int weight)[] original)
		{
			if (entries != null && entries.Length == original.Length)
			{
				return original.All(((uint hash, int weight) item) => entries.Any((FishingItemWeight entry) => entry != null && entry.prefabHash == item.hash && entry.weight == (double)item.weight && entry.quantity == 1));
			}
			return false;
		}

		private NetworkPrefab ResolveRotatingFind()
		{
			if (rotatingRareFind == null || !FishingSession.IsFinite(rotatingRareFind.chancePercent) || rotatingRareFind.chancePercent < 0.0 || rotatingRareFind.chancePercent > 100.0)
			{
				throw new InvalidDataException("rotatingRareFind needs a chancePercent from 0 to 100.");
			}
			if (rotatingRareFind.regions == null || rotatingRareFind.regions.Length > 6 ||
                (rotatingRareFind.startsUtc.HasValue && rotatingRareFind.endsUtc.HasValue &&
                 rotatingRareFind.startsUtc.Value >= rotatingRareFind.endsUtc.Value))
                throw new InvalidDataException("Invalid rotating rare find regions or dates.");
            foreach (string name in rotatingRareFind.regions)
                if (!rareRegions.Add(ReadRegion(name)))
                    throw new InvalidDataException("Duplicate rotating rare find region " + name);
            if (rotatingRareFind.prefabHash == 0 || rotatingRareFind.chancePercent == 0.0)
			{
				return null;
			}
			NetworkPrefab lootPrefab = GetLootPrefab(rotatingRareFind.prefabHash);
			if (lootPrefab == null)
			{
				throw new InvalidDataException("rotatingRareFind #" + rotatingRareFind.prefabHash + " is not a spawnable pickup.");
			}
			return lootPrefab;
		}

		private static ResolvedColor[] ResolveColors(FishingLeatherColor[] entries, bool strict)
		{
			if (entries == null || entries.Length > NativeLeather.Length)
			{
				throw new InvalidDataException("leatherColors needs an array of native leather material weights.");
			}
			List<ResolvedColor> list = new List<ResolvedColor>();
			HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			double num = 0.0;
			foreach (FishingLeatherColor fishingLeatherColor in entries)
			{
				if (fishingLeatherColor == null || !NativeLeather.Contains(fishingLeatherColor.material, StringComparer.OrdinalIgnoreCase) || !hashSet.Add(fishingLeatherColor.material) || !FishingSession.IsFinite(fishingLeatherColor.weight) || fishingLeatherColor.weight < 0.0 || fishingLeatherColor.weight > 100000.0)
				{
					throw new InvalidDataException("leatherColors contains an invalid material, duplicate, or weight.");
				}
				if (fishingLeatherColor.weight != 0.0)
				{
					PhysicalMaterial physicalMaterial = HashedGeneralValue<PhysicalMaterial>.Get(fishingLeatherColor.material.ToLowerInvariant(), isLogging: false);
					if (physicalMaterial == null && strict)
					{
						Core.Log("FISHING_LEATHER_COLOR_FALLBACK " + fishingLeatherColor.material + " uses the stock leather color.");
					}
					num += fishingLeatherColor.weight;
					list.Add(new ResolvedColor
					{
						Material = physicalMaterial,
						CumulativeWeight = num
					});
				}
			}
			return list.ToArray();
		}

		internal static bool Stackable(NetworkPrefab prefab)
		{
			Item item = prefab.GetComponent<Pickup>().Item;
			return (object)item != null && item.IsStackable;
		}

		internal static NetworkPrefab GetLootPrefab(uint hash)
		{
			NetworkPrefab prefab = PrefabManager.GetPrefab(hash);
			if (!(prefab != null) || !prefab.CanBeSpawnedThroughCommand || !(prefab.GetComponent<Pickup>() != null))
			{
				return null;
			}
			return prefab;
		}

		private static ResolvedItem[] ResolveItems(FishingItemWeight[] entries, string table, bool strict)
		{
			if (entries == null || entries.Length > 128)
			{
				throw new InvalidDataException(table + " must be an array of up to 128 items.");
			}
			List<ResolvedItem> list = new List<ResolvedItem>();
			HashSet<uint> hashSet = new HashSet<uint>();
			double num = 0.0;
			foreach (FishingItemWeight fishingItemWeight in entries)
			{
				if (fishingItemWeight == null || fishingItemWeight.prefabHash == 0 || !hashSet.Add(fishingItemWeight.prefabHash) || !FishingSession.IsFinite(fishingItemWeight.weight) || fishingItemWeight.weight < 0.0 || fishingItemWeight.weight > 100000.0 || fishingItemWeight.quantity < 1 || fishingItemWeight.quantity > 100)
				{
					throw new InvalidDataException(table + " contains an invalid or duplicate item.");
				}
				if (fishingItemWeight.weight == 0.0)
				{
					continue;
				}
				NetworkPrefab lootPrefab = GetLootPrefab(fishingItemWeight.prefabHash);
				if (!(lootPrefab == null))
				{
					if (fishingItemWeight.quantity > 1)
					{
						Item item = lootPrefab.GetComponent<Pickup>().Item;
						if ((object)item == null || !item.IsStackable)
						{
							goto IL_0121;
						}
					}
					num += fishingItemWeight.weight;
					list.Add(new ResolvedItem
					{
						Prefab = lootPrefab,
						CumulativeWeight = num,
						Quantity = fishingItemWeight.quantity
					});
					continue;
				}
				goto IL_0121;
				IL_0121:
				if (strict)
				{
					throw new InvalidDataException(table + " #" + fishingItemWeight.prefabHash + " is not a spawnable pickup.");
				}
			}
			return list.ToArray();
		}

		internal static void ValidateWeights(Dictionary<string, double> weights)
		{
			if (weights == null || weights.Count == 0 || weights.Count > Species.Length)
			{
				throw new InvalidDataException("Set weights for RiverPerch, Copperfin, MoonTrout, Swiftfin or Cavefin.");
			}
			double num = 0.0;
			foreach (KeyValuePair<string, double> weight in weights)
			{
				if (Array.IndexOf(Species, weight.Key) < 0 || double.IsNaN(weight.Value) || double.IsInfinity(weight.Value) || weight.Value < 0.0 || weight.Value > 100000.0)
				{
					throw new InvalidDataException("Invalid fish weight for " + weight.Key);
				}
				num += weight.Value;
			}
			if (num <= 0.0)
			{
				throw new InvalidDataException("At least one fish weight must be positive.");
			}
		}

		internal static double Roll()
		{
			return Random.NextDouble();
		}

        internal FishingLootReward ChooseReward(FishingLootRegion region, FishingSpot spot, bool night, double baitPower, DateTimeOffset now)
        {
            if (region == FishingLootRegion.Lava) return FishingLava.Choose(this, baitPower);
            var profile = Profile(region);
            var odds = region == FishingLootRegion.Town ? townLoot : region == FishingLootRegion.Forest ? forestLoot : profile.odds;
            var category = odds.Choose(Roll());
            if (category == FishingLootCategory.Treasure)
            {
                if (rotatingPrefab != null && (rareRegions.Count == 0 || rareRegions.Contains(region)) &&
                    (!rotatingRareFind.startsUtc.HasValue || now >= rotatingRareFind.startsUtc.Value) &&
                    (!rotatingRareFind.endsUtc.HasValue || now < rotatingRareFind.endsUtc.Value) &&
                    Roll() * 100 < rotatingRareFind.chancePercent)
                    return MakeReward(rotatingPrefab, category, 1);

                var local = localPools[region];
                double pouchChance = profile.salvagePouchPercent * (1 + baitPower * .25);
                if (useSalvagePouches && salvagePouches.Length > 0 && Roll() * 100 < pouchChance)
                    return PickItem(salvagePouches, category);
                if (local.Length > 0 && Roll() * 100 < profile.localTreasurePercent)
                    return PickItem(local, category);
                if (treasureItems.Length > 0) return PickItem(treasureItems, category);
            }
            if (category == FishingLootCategory.Junk && junkItems.Length > 0)
                return PickItem(junkItems, category);
            var weights = spot?.fishWeights ?? profile.fishWeights ?? fishWeights;
            return new FishingLootReward(FishingRegistry.GetFish(ChooseSpecies(weights, fishWeights, nightFishing && night, baitPower)), FishingLootCategory.Fish);
        }

        private FishingLootReward PickItem(ResolvedItem[] items, FishingLootCategory category)
        {
            double roll = Roll() * items[items.Length - 1].CumulativeWeight;
            foreach (var item in items)
                if (roll < item.CumulativeWeight) return MakeReward(item.Prefab, category, item.Quantity);
            var last = items[items.Length - 1];
            return MakeReward(last.Prefab, category, last.Quantity);
        }

		internal FishingLootReward MakeReward(NetworkPrefab prefab, FishingLootCategory category, int quantity)
		{
			if ((prefab.Hash == 47760 || prefab.Hash == 23206) && colors.Length != 0 && prefab.GetComponent<PhysicalMaterialPart>() != null)
			{
				double num = Roll() * colors[colors.Length - 1].CumulativeWeight;
				ResolvedColor[] array = colors;
				for (int i = 0; i < array.Length; i++)
				{
					ResolvedColor resolvedColor = array[i];
					if (num < resolvedColor.CumulativeWeight)
					{
						return new FishingLootReward(prefab, category, quantity, resolvedColor.Material);
					}
				}
			}
			return new FishingLootReward(prefab, category, quantity);
		}

		internal static int ChooseSpecies(Dictionary<string, double> dictionary, Dictionary<string, double> global, bool night, double baitPower)
		{
            double moonMultiplier = night ? 2 : 1;
            // A zero in the global fishWeights removes that fish everywhere, including regions and spots with their own weights.
            bool Excluded(string name) => global != null && global.TryGetValue(name, out var g) && g <= 0.0;
            double RareFactor(string name) => name == "MoonTrout" ? moonMultiplier * (1 + baitPower) :
                (name == "Swiftfin" || name == "Cavefin") ? 1 + baitPower : 1;
            double num = dictionary.Where(entry => entry.Value > 0.0 && !Excluded(entry.Key) && Array.IndexOf(Species, entry.Key) >= 0)
                .Sum(entry => entry.Value * RareFactor(entry.Key));
			double num2 = Roll() * num;
			int result = 0;
			for (int i = 0; i < Species.Length; i++)
			{
				if (dictionary.TryGetValue(Species[i], out var value) && !(value <= 0.0) && !Excluded(Species[i]))
				{
					result = i;
                    value *= RareFactor(Species[i]);
					if (num2 < value)
					{
						return i;
					}
					num2 -= value;
				}
			}
			return result;
		}
	}
}
