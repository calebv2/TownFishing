using System;
using System.Linq;
using ATT.Saving;
using Alta.Impact;
using Alta.Networking;
using MelonLoader;
using SyncLib.Items;
using UnityEngine;

namespace TownFishing
{
	internal sealed class FishingRegistry : IDisposable
	{
		private const uint CoinDonor = 61648u;

		private const uint CuttableMushroom = 61666u;

		private static readonly Vector3 SliceSize = new Vector3(0.052f, 0.016f, 0.092f);

		private static readonly string[] FishNames = FishingConfig.Species.Select((string species) => "ATT_Fish_" + species).ToArray();

		private static readonly Vector3[] FishSizes = new Vector3[5]
		{
			new Vector3(0.1408f, 0.1602f, 0.3861f),
			new Vector3(0.1445f, 0.1695f, 0.4013f),
			new Vector3(0.1704f, 0.1605f, 0.4646f),
			new Vector3(0.1593f, 0.1535f, 0.4571f),
            new Vector3(0.1704f, 0.1605f, 0.4646f)
		};

		private static readonly Vector3[] FishVisualCentres = new Vector3[5]
		{
			new Vector3(0f, 0.0229f, -0.0144f),
			new Vector3(0f, 0.0155f, -0.0174f),
			new Vector3(0f, 0.0117f, -0.0161f),
			new Vector3(0f, 0.0088f, -0.0264f),
            new Vector3(0f, 0.0117f, -0.0161f)
		};

		private static readonly NetworkPrefab[] Fish = new NetworkPrefab[FishNames.Length];

		private static readonly NetworkPrefab[] CookedFish = new NetworkPrefab[FishNames.Length];

		private readonly MelonMod owner;

		private bool subscribed;

		private bool attempted;

		private bool disposed;

		internal FishingRegistry(MelonMod owner)
		{
			this.owner = owner;
		}

		internal static NetworkPrefab GetFish(int index, bool cooked = false)
		{
			if ((uint)index >= (uint)Fish.Length)
			{
				return null;
			}
			return cooked ? CookedFish[index] : Fish[index];
		}

		internal void Subscribe()
		{
			if (!subscribed && !disposed)
			{
				NetworkPrefabRegistry.RegisterPrefabs += Register;
				subscribed = true;
			}
		}

		internal void Preload()
		{
		}

		private void Register()
		{
			if (attempted || disposed)
			{
				return;
			}
			attempted = true;
			try
			{
				NetworkPrefab networkPrefab = PrefabManager.AllPrefabs.FirstOrDefault((NetworkPrefab prefab) => prefab != null && prefab.Hash == 61648);
				if (networkPrefab == null)
				{
					throw new InvalidOperationException("Native GoldCoin pickup donor #61648 is unavailable.");
				}
				FishingNative.PrepareFishFood();
				ImpactDetector impactDetector = PrefabManager.GetPrefab(61666u)?.GetComponent<ImpactDetector>();
				if (impactDetector == null || impactDetector.Channels == null || impactDetector.Channels.Length == 0)
				{
					Core.Error("FISHING_SASHIMI_CUT_DONOR_UNAVAILABLE Native mushroom cutting settings #61666 are missing.");
				}
				GameObject gameObject = new GameObject("Town Fishing prefab templates");
				gameObject.SetActive(value: false);
				UnityEngine.Object.DontDestroyOnLoad(gameObject);
                NetworkPrefab networkPrefab2 = RegisterRod(networkPrefab, gameObject.transform, FishingTackle.Rod);
				if (networkPrefab2 == null)
				{
					UnityEngine.Object.Destroy(gameObject);
					if (NetworkSceneManager.IsServer)
					{
						throw new InvalidOperationException("SyncLib refused ATT_FishingRod");
					}
					Core.Log("FISHING_UNAVAILABLE on this server");
					return;
				}
				NetworkPrefab[] array = new NetworkPrefab[FishNames.Length];
				for (int num = 0; num < FishNames.Length; num++)
				{
					bool flag = !NetworkSceneManager.IsServer && num >= 3;
					GameObject gameObject3 = FishingNative.ClonePickup(networkPrefab, gameObject.transform, FishNames[num]);
					Vector3 size = (gameObject3.AddComponent<BoxCollider>().size = Vector3.Scale(FishSizes[num], new Vector3(0.51f, 0.64f, 0.72f)));
					FishingNative.ConfigureFishCooking(gameObject3, cooked: false);
					FishingNative.ConfigureFishCutting(gameObject3, impactDetector);
					FishingNative.ConfigureFishEdible(gameObject3, FishingConfig.Species[num], cooked: false);
					gameObject3.AddComponent<FishingFishRelease>();
					Bounds bounds = new Bounds(FishVisualCentres[num], FishSizes[num]);
					Fish[num] = RegisterFishStage(gameObject3, bounds, num, flag, FishingNative.FoodStackSize);
					string name = FishNames[num] + "_Cooked";
					GameObject gameObject4 = FishingNative.ClonePickup(networkPrefab, gameObject.transform, name);
					gameObject4.AddComponent<BoxCollider>().size = size;
					FishingNative.ConfigureFishCooking(gameObject4, cooked: true);
					FishingNative.ConfigureFishCutting(gameObject4, impactDetector);
					gameObject4.AddComponent<FishingFishRelease>();
					FishingNative.ConfigureFishEdible(gameObject4, FishingConfig.Species[num], cooked: true);
					NetworkPrefab networkPrefab3 = (CookedFish[num] = array[num] = RegisterFishStage(gameObject4, bounds, num, flag, FishingNative.FoodStackSize));
					string name2 = FishNames[num] + "_Burnt";
					GameObject gameObject5 = FishingNative.ClonePickup(networkPrefab, gameObject.transform, name2);
					gameObject5.AddComponent<BoxCollider>().size = size;
					FishingNative.ConfigureFishHeat(gameObject5);
					gameObject5.AddComponent<FishingSpoiledFish>();
					NetworkPrefab networkPrefab4 = RegisterFishStage(gameObject5, bounds, num, flag, 1);
					if (Fish[num] != null)
					{
						FishingNative.SetFishCookingVersions(gameObject3, networkPrefab3, null);
					}
					if (networkPrefab3 != null)
					{
						FishingNative.SetFishCookingVersions(gameObject4, null, networkPrefab4);
					}
					if (flag && (Fish[num] == null || networkPrefab3 == null || networkPrefab4 == null))
					{
						Core.Log("FISHING_OPTIONAL_SPECIES_UNAVAILABLE " + FishingConfig.Species[num] + " is unavailable on this server.");
					}
				}
				var rodPage = FishingRodRecipe.Register(owner, networkPrefab2);
				for (int num2 = 0; num2 < FishNames.Length; num2++)
				{
					RegisterSlice(networkPrefab, gameObject.transform, num2, Fish[num2], cooked: false);
				}
				for (int num3 = 0; num3 < FishNames.Length; num3++)
				{
					RegisterSlice(networkPrefab, gameObject.transform, num3, array[num3], cooked: true);
				}
                foreach (string suffix in new[] { "_Trail", "_Deepwater" })
                {
                    var legacy = RegisterRod(networkPrefab, gameObject.transform, FishingTackle.Rod + suffix);
                    FishingTackle.Preserve(owner, gameObject.transform, legacy, networkPrefab2, rodPage, suffix);
                }
				FishingConfig.EnableLoot();
			}
			catch (Exception ex)
			{
				Core.Error("FISHING_REGISTRATION_FAILED " + ex);
				throw;
			}
		}

		private void RegisterSlice(NetworkPrefab donor, Transform staging, int index, NetworkPrefab wholeFish, bool cooked)
		{
			string text = FishNames[index] + (cooked ? "_CookedSlice" : "_Sashimi");
			GameObject gameObject = FishingNative.ClonePickup(donor, staging, text);
			gameObject.AddComponent<BoxCollider>().size = SliceSize;
			FishingNative.ConfigureFishEdible(gameObject, FishingConfig.Species[index], cooked, sliced: true);
			NetworkPrefab networkPrefab = RegisterPickup(gameObject, rod: false, new Bounds(Vector3.zero, SliceSize), 1, FishingItemMass.Slice, FishingNative.FoodStackSize);
			if (networkPrefab == null)
			{
				UnityEngine.Object.Destroy(gameObject);
				if (NetworkSceneManager.IsServer)
				{
					throw new InvalidOperationException("SyncLib refused " + text);
				}
			}
			else if (wholeFish != null && wholeFish.GetComponent<ImpactDetector>() != null)
			{
				wholeFish.gameObject.AddComponent<FishingSashimiCut>().SetResult(networkPrefab);
			}
		}

		private NetworkPrefab RegisterFishStage(GameObject root, Bounds bounds, int speciesIndex, bool optionalOnClient, int stackSize)
		{
			NetworkPrefab networkPrefab = RegisterPickup(root, rod: false, bounds, 1, FishingItemMass.Whole(speciesIndex), stackSize);
			if (networkPrefab != null)
			{
				FishingWorldCleanup.Register(networkPrefab.Hash);
				return networkPrefab;
			}
			string name = root.name;
			UnityEngine.Object.Destroy(root);
			if (!optionalOnClient)
			{
				throw new InvalidOperationException("SyncLib refused " + name);
			}
			return null;
		}

        private NetworkPrefab RegisterRod(NetworkPrefab donor, Transform staging, string name)
        {
				GameObject gameObject2 = FishingNative.ClonePickup(donor, staging, name);
				BoxCollider boxCollider = gameObject2.AddComponent<BoxCollider>();
				boxCollider.center = new Vector3(0f, 0f, -.047f);
				boxCollider.size = new Vector3(.050f, .050f, .266f);
				CapsuleCollider capsuleCollider = gameObject2.AddComponent<CapsuleCollider>();
				capsuleCollider.direction = 2;
				capsuleCollider.center = new Vector3(0f, .013f, .525f);
				capsuleCollider.radius = .020f;
				capsuleCollider.height = 0.9f;
				gameObject2.AddComponent<FishingRod>();
				return RegisterPickup(gameObject2, rod: true, new Bounds(new Vector3(-.054f, -.033f, .429f), new Vector3(.183f, .223f, 1.22f)), 2, 0.7f);
        }

		private NetworkPrefab RegisterPickup(GameObject root, bool rod, Bounds bounds, int size, float mass, int stackSize = 1)
		{
			FishingNative.ConfigurePickup(root, rod, mass);
			root.SetActive(value: true);
			NetworkPrefab networkPrefab = owner.RegisterCustomPrefab(root, root.name);
			if (networkPrefab == null)
			{
				return null;
			}
			networkPrefab.SaveMode = SaveMode.Base;
			FishingNative.RegisterItem(networkPrefab, bounds, size, mass, stackSize);
			FishingNative.Bind(root);
			Core.Log("FISHING_PREFAB_READY " + root.name + " #" + networkPrefab.Hash);
			return networkPrefab;
		}

		public void Dispose()
		{
			disposed = true;
			if (subscribed)
			{
				NetworkPrefabRegistry.RegisterPrefabs -= Register;
			}
			subscribed = false;
		}
	}
}
