using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Alta;
using Alta.Alchemy;
using Alta.Cooking;
using Alta.Heat;
using Alta.Impact;
using Alta.Inventory;
using Alta.Networking;
using Alta.StatSystem;
using UnityEngine;

namespace TownFishing
{
	internal static class FishingNative
	{
		private static CookingTemperatures fishTemperatures;

		private static EdibleObject fishFoodSource;

		private static CookingPoint fishHeatEffects;

		private static SphereCollider fishHeatCollider;

		internal static int FoodStackSize { get; private set; } = 30;

		internal static void PrepareFishFood()
		{
			NetworkPrefab networkPrefab = PrefabManager.AllPrefabs.FirstOrDefault((NetworkPrefab p) => p != null && p.Hash == 47394);
			NetworkPrefab networkPrefab2 = PrefabManager.AllPrefabs.FirstOrDefault((NetworkPrefab p) => p != null && p.Hash == 43452);
			Cookable cookable = ((networkPrefab == null) ? null : networkPrefab.GetComponentInChildren<Cookable>(includeInactive: true));
			CookingPoint cookingPoint = ((networkPrefab == null) ? null : networkPrefab.GetComponentInChildren<CookingPoint>(includeInactive: true));
			fishHeatCollider = ((cookingPoint == null) ? null : cookingPoint.GetComponent<SphereCollider>());
			fishHeatEffects = ((networkPrefab2 == null) ? null : networkPrefab2.GetComponentInChildren<CookingPoint>(includeInactive: true));
			fishFoodSource = ((networkPrefab2 == null) ? null : networkPrefab2.GetComponentInChildren<EdibleObject>(includeInactive: true));
			CookingTemperatures cookingTemperatures = ((cookable == null) ? null : cookable.CookingTemperatures);
			if (cookingTemperatures == null || fishHeatCollider == null || fishHeatEffects == null || fishFoodSource == null || fishFoodSource.ConsumptionEffects == null || fishFoodSource.ConsumptionEffects.Length == 0)
			{
				throw new InvalidOperationException("Native venison cooking or food settings are unavailable (#47394/#43452).");
			}
			Item item = networkPrefab2.GetComponent<Pickup>()?.Item;
			if (item != null && item.IsStackable && item.DockedStackSize > 1)
			{
				FoodStackSize = item.DockedStackSize;
			}
			fishTemperatures = new CookingTemperatures();
			Set(fishTemperatures, "weakCooking", new CookingTemperatureDuration(cookingTemperatures.WeakCooking.Temperature, 20f));
			Set(fishTemperatures, "optimalCooking", new CookingTemperatureDuration(cookingTemperatures.OptimalCooking.Temperature, 9f));
			Set(fishTemperatures, "burningCooking", cookingTemperatures.BurningCooking);
			Set(fishTemperatures, "instantBurnTemperature", float.MaxValue);
			object value = Field(typeof(EdibleObject), "biteEffects").GetValue(fishFoodSource);
			if (value == null || Field(value.GetType(), "biteEffect").GetValue(value) == null)
			{
				throw new InvalidOperationException("Native venison bite settings are unavailable.");
			}
			FishingMeal.Prepare();
		}

		internal static void ConfigureFishHeat(GameObject root)
		{
			CookingPoint cookingPoint = root.AddComponent<CookingPoint>();
			root.AddComponent<HeatPointCollection>().AddChild(cookingPoint);
			Set(cookingPoint, "effectParent", root.transform);
			string[] array = new string[4] { "cookingEffect", "burningEffect", "androidCookingEffect", "androidBurningEffect" };
			foreach (string name in array)
			{
				Set(cookingPoint, name, Field(typeof(CookingPoint), name).GetValue(fishHeatEffects));
			}
			GameObject gameObject = new GameObject("Fish heat receiver");
			gameObject.layer = fishHeatCollider.gameObject.layer;
			gameObject.transform.SetParent(root.transform, worldPositionStays: false);
			SphereCollider sphereCollider = gameObject.AddComponent<SphereCollider>();
			sphereCollider.radius = fishHeatCollider.radius;
			sphereCollider.isTrigger = fishHeatCollider.isTrigger;
		}

		internal static FieldInfo Field(Type type, string name)
		{
			Type type2 = type;
			while (type2 != null)
			{
				FieldInfo field = type2.GetField(name, BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				if (field != null)
				{
					return field;
				}
				type2 = type2.BaseType;
			}
			throw new MissingFieldException(type.FullName, name);
		}

		internal static void Set(object target, string name, object value)
		{
			Field(target.GetType(), name).SetValue(target, value);
		}

		internal static void ConfigureFishCooking(GameObject root, bool cooked)
		{
			ConfigureFishHeat(root);
			Cookable target = root.AddComponent<Cookable>();
			Set(target, "cookingTemperatures", fishTemperatures);
			Set(target, "isCookable", !cooked);
			Set(target, "isBurnable", cooked);
		}

		internal static void SetFishCookingVersions(GameObject root, NetworkPrefab cookedPrefab, NetworkPrefab burntPrefab)
		{
			Cookable component = root.GetComponent<Cookable>();
			Set(component, "cookedVersion", cookedPrefab);
			Set(component, "burntVersion", burntPrefab);
		}

		internal static ImpactDetector ConfigureFishCutting(GameObject root, ImpactDetector source)
		{
			if (source == null || source.Channels == null || source.Channels.Length == 0)
			{
				return null;
			}
			ImpactDetector impactDetector = root.AddComponent<ImpactDetector>();
			Set(impactDetector, "channels", source.Channels);
			Set(impactDetector, "mappedColliders", Array.Empty<ColliderMap>());
			Set(impactDetector, "entity", root.GetComponent<NetworkEntity>());
			return impactDetector;
		}

		internal static void ConfigureFishEdible(GameObject root, string species, bool cooked, bool sliced = false)
		{
			EdibleObject obj = fishFoodSource;
			EdibleObject target = root.AddComponent<EdibleObject>();
			Set(target, "pickup", root.GetComponent<Pickup>());
			EdibleObject.EatenStage eatenStage = (EdibleObject.EatenStage)Field(typeof(EdibleObject), "biteEffects").GetValue(obj);
			if (sliced)
			{
				EdibleObject.EatenStage eatenStage2 = new EdibleObject.EatenStage();
				Set(eatenStage2, "biteEffect", eatenStage.BiteEffect);
				Set(eatenStage2, "numberOfBites", 1);
				Set(eatenStage2, "biteDuration", eatenStage.BiteDuration);
				eatenStage = eatenStage2;
			}
			Set(target, "biteEffects", eatenStage);
			Set(target, "biteHaptic", Field(typeof(EdibleObject), "biteHaptic").GetValue(obj));
			Set(target, "consumptionEffects", FishingMeal.Effects(species, cooked, sliced));
			Set(target, "finishedEating", new EdibleEvent());
		}

		internal static GameObject ClonePickup(NetworkPrefab donor, Transform staging, string name)
		{
			GameObject gameObject = donor.gameObject;
			if (gameObject.GetComponents<NetworkPrefab>().Length != 1 || gameObject.GetComponent<NetworkPrefab>() != donor || gameObject.GetComponents<NetworkEntity>().Length != 1 || gameObject.GetComponents<Pickup>().Length != 1 || gameObject.GetComponents<Rigidbody>().Length != 1)
			{
				throw new InvalidOperationException("GoldCoin pickup donor no longer has the expected native root.");
			}
			GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, staging, worldPositionStays: false);
			gameObject2.name = name;
			gameObject2.transform.localPosition = Vector3.zero;
			gameObject2.transform.localRotation = Quaternion.identity;
			gameObject2.transform.localScale = Vector3.one;
			gameObject2.GetComponent<NetworkPrefab>().Embedded.Clear();
			while (gameObject2.transform.childCount != 0)
			{
				UnityEngine.Object.DestroyImmediate(gameObject2.transform.GetChild(0).gameObject);
			}
			MonoBehaviour[] components = gameObject2.GetComponents<MonoBehaviour>();
			foreach (MonoBehaviour monoBehaviour in components)
			{
				if (!(monoBehaviour is NetworkPrefab) && !(monoBehaviour is NetworkEntity) && !(monoBehaviour is Pickup) && !(monoBehaviour is ColliderGroup))
				{
					UnityEngine.Object.DestroyImmediate(monoBehaviour);
				}
			}
			Renderer[] components2 = gameObject2.GetComponents<Renderer>();
			for (int i = 0; i < components2.Length; i++)
			{
				UnityEngine.Object.DestroyImmediate(components2[i]);
			}
			MeshFilter[] components3 = gameObject2.GetComponents<MeshFilter>();
			for (int i = 0; i < components3.Length; i++)
			{
				UnityEngine.Object.DestroyImmediate(components3[i]);
			}
			Collider[] components4 = gameObject2.GetComponents<Collider>();
			for (int i = 0; i < components4.Length; i++)
			{
				UnityEngine.Object.DestroyImmediate(components4[i]);
			}
			LODGroup[] components5 = gameObject2.GetComponents<LODGroup>();
			for (int i = 0; i < components5.Length; i++)
			{
				UnityEngine.Object.DestroyImmediate(components5[i]);
			}
			return gameObject2;
		}

		internal static void ConfigurePickup(GameObject root, bool rod, float mass)
		{
			Pickup component = root.GetComponent<Pickup>();
			BindColliders(root, component);
			Set(component, "grabPointsScale", 1f);
			Set(component, "isTightGrab", false);
			Set(component, "isCumbersome", false);
			Set(component, "isSwingable", false);
			Set(component, "blockLevel", BlockLevel.CantBlock);
			Set(component, "multipleAllowance", rod ? MultipleInteractionAllowance.MultipleHandsPerPlayer : ((MultipleInteractionAllowance)0));
			Set(component, "multipleNotAllowedAction", MultipleNotAllowedAction.Block);
			Set(component, "docked", new PickupDockedEvent());
			Set(component, "undocked", new PickupDockedEvent());
			Set(component, "breakEvent", new PickupEvent());
			Set(component, "subDocks", null);
			Set(component, "durabilityModule", null);
			Set(component, "craftingPart", null);
			Set(component, "interfereWithDockingObjects", Array.Empty<MonoBehaviour>());
			Set(component, "isLoggingOwnerChanged", false);
			Set(component, "isNextTreatedAsDocked", false);
			Set(component, "isEnvironmentalJoint", false);
			Set(component, "isChunkingParentStatic", false);
			GrabPoint[] value = rod ? new[] {
                CreateGrip(new Vector3(0, 0, -.11f)), CreateGrip(Vector3.zero),
                CreateGrip(new Vector3(0, 0, .13f)), CreateGrip(new Vector3(0, .003f, .28f)),
                CreateGrip(new Vector3(0, .008f, .43f)), CreateGrip(new Vector3(0, .014f, .58f))
            } : new[] { CreateGrip(Vector3.zero) };
            Set(component, "grabPoints", value);
			Rigidbody component2 = root.GetComponent<Rigidbody>();
			component2.mass = mass;
			component2.useGravity = true;
			component2.isKinematic = false;
			component2.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
			component2.ResetCenterOfMass();
			component2.ResetInertiaTensor();
		}

		private static GrabPoint CreateGrip(Vector3 position)
		{
			GrabPoint obj = new GrabPoint
			{
				rotationMode = RotationMode.Free
			};
			Set(obj, "isUsingLocal", true);
			Set(obj, "position", position);
			Set(obj, "isIgnoringAngle", true);
			Set(obj, "isSetupWithLeft", false);
			Set(obj, "refuseMultipleHands", true);
			return obj;
		}

		internal static void Bind(GameObject root)
		{
			Pickup component = root.GetComponent<Pickup>();
			NetworkPrefab component2 = root.GetComponent<NetworkPrefab>();
			NetworkEntity component3 = root.GetComponent<NetworkEntity>();
			NetworkRigidbody component4 = root.GetComponent<NetworkRigidbody>();
			Set(component, "networkRigidbody", component4);
			NetworkEntityBehaviour[] components = root.GetComponents<NetworkEntityBehaviour>();
			for (int i = 0; i < components.Length; i++)
			{
				Set(components[i], "entity", component3);
			}
			NetworkColliderGroup[] components2 = root.GetComponents<NetworkColliderGroup>();
			for (int i = 0; i < components2.Length; i++)
			{
				Set(components2[i], "entity", component3);
			}
			Set(component2, "entity", component3);
			Set(component4, "cachedTransform", root.transform);
			component4.UpdateRigidbody();
			MonoBehaviour[] array = (from value in root.GetComponents<MonoBehaviour>()
				where value is INetworkEntityBehaviour
				select value).ToArray();
			Set(component3, "networkEntityBehaviours", array);
			Set(component3, "hasNetworkBehaviours", array.Length != 0);
			Set(component3, "prefab", component2);
			Set(component3, "commonPickup", component);
			Set(component3, "commonInteractable", component);
			Set(component3, "commonImpactTool", null);
		}

		private static void BindColliders(GameObject root, Pickup pickup)
		{
			Collider[] components = root.GetComponents<Collider>();
			ColliderGroup colliderGroup = root.GetComponent<ColliderGroup>();
			if (colliderGroup == null)
			{
				colliderGroup = root.AddComponent<ColliderGroup>();
			}
			colliderGroup.Components.Clear();
			Collider[] array = components;
			foreach (Collider item in array)
			{
				colliderGroup.Add(item);
			}
			Set(pickup, "childrenColliders", components);
			pickup.Colliders.Clear();
			array = components;
			foreach (Collider item2 in array)
			{
				pickup.Colliders.Add(item2);
			}
			Set(pickup, "rigidbody", root.GetComponent<Rigidbody>());
		}

		internal static void RegisterItem(NetworkPrefab prefab, Bounds bounds, int size, float mass, int stackSize)
		{
			Item item = ScriptableObject.CreateInstance<Item>();
			item.name = prefab.name;
			item.Prefab = prefab;
			Set(item, "hash", (int)prefab.Hash);
			ConfigureStacking(item, stackSize);
			Set(item, "isStackableWhenCrafted", false);
			Set(item, "size", size);
			Set(item, "weight", mass);
			Set(item, "isUsingShrunkenVisual", false);
			Set(item, "isScalingOnGrab", false);
			Set(item, "normalPositioning", new Item.DockPositioning(Vector3.zero, Vector3.zero));
			Set(item, "customPositions", Array.Empty<Item.CustomDockPositioning>());
			Set(item, "customPositionsWhenCrafted", Array.Empty<Item.CustomDockPositioning>());
			PickupDockSettings pouchDockSettings = CommonPrefabs.PouchDockSettings;
			PickupTag pickupTag = ((pouchDockSettings == null) ? null : pouchDockSettings.IncludedTags.SingleOrDefault((PickupTag tag) => tag != null && tag.name == "All"));
			if (pickupTag == null)
			{
				throw new InvalidOperationException("Native All storage tag is unavailable.");
			}
			item.Tags.Add(pickupTag);
			if (stackSize > 1 && fishFoodSource != null)
			{
				Item item2 = fishFoodSource.GetComponent<Pickup>()?.Item;
				if (item2 != null)
				{
					foreach (PickupTag tag in item2.Tags)
					{
						if (tag != null && !item.Tags.Contains(tag))
						{
							item.Tags.Add(tag);
						}
					}
				}
			}
			float num = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
			float num2 = Mathf.Min(0.5f, 0.18f / num);
			Set(item, "storeScale", Vector3.one * num2);
			Set(item, "scaledPositioning", new Item.DockPositioning(-bounds.center * num2, Vector3.zero));
			Dictionary<uint, Item> obj = (Dictionary<uint, Item>)Field(typeof(HashedGeneralValue<Item>), "items").GetValue(null);
			if (obj.ContainsKey(prefab.Hash))
			{
				throw new InvalidOperationException("Fishing item hash collision: " + prefab.Hash);
			}
			obj.Add(prefab.Hash, item);
			Field(typeof(HashedGeneralValue<Item>), "itemsByName").SetValue(null, null);
			prefab.GetComponent<Pickup>().Item = item;
		}

		internal static void ConfigureStacking(Item item, int stackSize)
		{
			Set(item, "isStackable", stackSize > 1);
			Set(item, "dockedStackSize", stackSize);
		}
	}
}
