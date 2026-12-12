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

		public FishingItemWeight[] junkLoot = DefaultJunk();

		public FishingItemWeight[] treasureLoot = DefaultTreasure();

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

		private static FishingItemWeight[] DefaultJunk()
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

		private static FishingItemWeight[] DefaultTreasure()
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
			lootReady = true;
		}

		internal static void CheckForChanges()
		{
			if (!lootReady || path == null || Time.unscaledTime < nextCheck)
			{
				return;
			}
			nextCheck = Time.unscaledTime + 3f;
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
				junkLoot = DefaultJunk();
			}
			if (MatchesLegacyLoot(treasureLoot, (47760u, 30), (30092u, 25), (7092u, 25), (45608u, 15), (11702u, 5)))
			{
				treasureLoot = DefaultTreasure();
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
				if (!string.Equals(fishingSpot.lootRegion, "Town", StringComparison.OrdinalIgnoreCase) && !string.Equals(fishingSpot.lootRegion, "Forest", StringComparison.OrdinalIgnoreCase))
				{
					throw new InvalidDataException("Unknown lootRegion for " + fishingSpot.name + ". Use Town or Forest.");
				}
			}
		}

		private void ResolveLoot(bool strict)
		{
			junkItems = ResolveItems(junkLoot, "junkLoot", strict);
			treasureItems = ResolveItems(treasureLoot, "treasureLoot", strict);
			colors = ResolveColors(leatherColors, strict);
			rotatingPrefab = ResolveRotatingFind();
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

		private static NetworkPrefab GetLootPrefab(uint hash)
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
			if (entries == null || entries.Length > 64)
			{
				throw new InvalidDataException(table + " must be an array of up to 64 items.");
			}
			List<ResolvedItem> list = new List<ResolvedItem>();
			HashSet<uint> hashSet = new HashSet<uint>();
			double num = 0.0;
			foreach (FishingItemWeight fishingItemWeight in entries)
			{
				if (fishingItemWeight == null || fishingItemWeight.prefabHash == 0 || !hashSet.Add(fishingItemWeight.prefabHash) || !FishingSession.IsFinite(fishingItemWeight.weight) || fishingItemWeight.weight < 0.0 || fishingItemWeight.weight > 100000.0 || fishingItemWeight.quantity < 1 || fishingItemWeight.quantity > 100 || (fishingItemWeight.quantity > 1 && fishingItemWeight.prefabHash != 61648))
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

		private static void ValidateWeights(Dictionary<string, double> weights)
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

		internal FishingLootReward ChooseReward(FishingLootRegion region, FishingSpot spot)
		{
			FishingLootCategory fishingLootCategory = ((region == FishingLootRegion.Forest) ? forestLoot : townLoot).Choose(Roll());
			if (fishingLootCategory == FishingLootCategory.Treasure && rotatingPrefab != null && Roll() * 100.0 < rotatingRareFind.chancePercent)
			{
				return MakeReward(rotatingPrefab, fishingLootCategory, 1);
			}
			if (fishingLootCategory != FishingLootCategory.Fish)
			{
				ResolvedItem[] array = ((fishingLootCategory == FishingLootCategory.Junk) ? junkItems : treasureItems);
				if (array.Length != 0)
				{
					double num = Roll() * array[array.Length - 1].CumulativeWeight;
					ResolvedItem[] array2 = array;
					for (int i = 0; i < array2.Length; i++)
					{
						ResolvedItem resolvedItem = array2[i];
						if (num < resolvedItem.CumulativeWeight)
						{
							return MakeReward(resolvedItem.Prefab, fishingLootCategory, resolvedItem.Quantity);
						}
					}
					ResolvedItem resolvedItem2 = array[array.Length - 1];
					return MakeReward(resolvedItem2.Prefab, fishingLootCategory, resolvedItem2.Quantity);
				}
			}
			return new FishingLootReward(FishingRegistry.GetFish(ChooseSpecies(spot)), FishingLootCategory.Fish);
		}

		private FishingLootReward MakeReward(NetworkPrefab prefab, FishingLootCategory category, int quantity)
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

		private int ChooseSpecies(FishingSpot spot)
		{
			Dictionary<string, double> dictionary = ((spot != null && spot.fishWeights != null) ? spot.fishWeights : fishWeights);
			double num = 0.0;
			foreach (double value2 in dictionary.Values)
			{
				num += value2;
			}
			double num2 = Roll() * num;
			int result = 0;
			for (int i = 0; i < Species.Length; i++)
			{
				if (dictionary.TryGetValue(Species[i], out var value) && !(value <= 0.0))
				{
					result = i;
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
