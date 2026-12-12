using Alta.Chunks;
using Alta.Networking;
using UnityEngine;

namespace TownFishing
{
	internal readonly struct FishingLootReward
	{
		internal readonly NetworkPrefab Prefab;

		internal readonly FishingLootCategory Category;

		internal readonly int Quantity;

		internal readonly PhysicalMaterial Material;

		internal FishingLootReward(NetworkPrefab prefab, FishingLootCategory category, int quantity = 1, PhysicalMaterial material = null)
		{
			Prefab = prefab;
			Category = category;
			Quantity = quantity;
			Material = material;
		}

		internal NetworkEntity SpawnEntity(Chunk chunk, Vector3 position, Quaternion rotation)
		{
			NetworkEntity networkEntity;
			if (Quantity > 1)
			{
				networkEntity = SpawnHelper.SpawnPouchOrPickup(Prefab.GetComponent<Pickup>().Item, Quantity, SpawnData.DontGenerate, chunk, position, rotation);
			}
			else
			{
				SpawnHelper.SpawningCallback preChunking = ((Material == null) ? null : new SpawnHelper.SpawningCallback(SetLeatherColor));
				networkEntity = SpawnHelper.Spawn(Prefab, SpawnData.DontGenerate, chunk, position, rotation, preChunking);
			}
            return networkEntity != null && !networkEntity.IsBeingDestroyed ? networkEntity : null;
		}

		private void SetLeatherColor(NetworkEntity entity)
		{
			entity.GetComponent<PhysicalMaterialPart>().SetMaterial(Material);
		}
	}
}
