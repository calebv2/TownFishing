using System;
using Alta.Chunks;
using Alta.Cooking;
using Alta.Impact;
using Alta.Networking;
using UnityEngine;

namespace TownFishing
{
	internal sealed class FishingSashimiCut : MonoBehaviour
	{
		private const float CutDamage = 0.03f;

		private const float HitTolerance = 0.22f;

		private const int SliceColumns = 2;

		private const float ColumnSpacing = 0.068f;

		private const float RowSpacing = 0.102f;

		[SerializeField]
		private NetworkPrefab slicePrefab;

		private Pickup pickup;

		private NetworkEntity entity;

		private ImpactDetector detector;

		private Collider body;

		private bool cutting;

		internal void SetResult(NetworkPrefab prefab)
		{
			slicePrefab = prefab;
		}

		private void Awake()
		{
			pickup = GetComponent<Pickup>();
			entity = GetComponent<NetworkEntity>();
			detector = GetComponent<ImpactDetector>();
			body = GetComponent<BoxCollider>();
		}

		private void OnEnable()
		{
			cutting = false;
			detector.Hit += OnHit;
		}

		private void OnDisable()
		{
			detector.Hit -= OnHit;
		}

		private void OnHit(ImpactHit hit)
		{
			if (cutting || slicePrefab == null || !NetworkSceneManager.IsServer || !entity.IsInitialized || entity.IsBeingDestroyed || entity.PrefabRoot != entity || pickup.IsDocked || pickup.IsCraftedChild || !(hit is ImpactHitWithTool impactHitWithTool) || impactHitWithTool.ImpactType != ImpactType.Slash || !impactHitWithTool.IsValid || Array.IndexOf(detector.Channels, impactHitWithTool.FirstChannel) < 0 || impactHitWithTool.Tool == null || impactHitWithTool.Impactor == null || !impactHitWithTool.Tool.GetCurrentPlayerWielder(out var wielder) || wielder == null || wielder.NetworkPlayer == null || !wielder.IsAlive || wielder.IsDowned)
			{
				return;
			}
			float num = impactHitWithTool.BaseHealthDamage * impactHitWithTool.Effectiveness * impactHitWithTool.Multipliers * impactHitWithTool.HealthMultiplier;
			if (!FishingWater.Finite(num) || num < 0.03f || !IsNearCut(impactHitWithTool, wielder))
			{
				return;
			}
			foreach (Interactor interactor in pickup.Interactors)
			{
				if (interactor == null || interactor.Controller == null || interactor.Controller.PlayerController != wielder)
				{
					return;
				}
			}
			Chunk positionChunk = entity.PositionChunk;
			if (positionChunk == null || SpawnHelper.Manager == null)
			{
				return;
			}
			cutting = true;
			NetworkEntity[] array = new NetworkEntity[8];
			try
			{
				Vector3 vector = Vector3.ProjectOnPlane(base.transform.forward, Vector3.up);
				if (vector.sqrMagnitude < 0.01f)
				{
					vector = Vector3.forward;
				}
				vector.Normalize();
				Quaternion rotation = Quaternion.LookRotation(vector, Vector3.up);
				Vector3 vector2 = body.bounds.center + Vector3.up * 0.055f;
				Vector3 vector3 = Vector3.Cross(Vector3.up, vector);
				float num2 = 0.5f;
				float num3 = (float)(array.Length / 2 - 1) * 0.5f;
				for (int i = 0; i < array.Length; i++)
				{
					float num4 = (float)(i % 2) - num2;
					float num5 = (float)(i / 2) - num3;
					Vector3 position = vector2 + vector3 * (num4 * 0.068f) + vector * (num5 * 0.102f);
					CreateSlice(ref array[i], position, rotation);
				}
				NetworkEntity[] array2 = array;
				for (int j = 0; j < array2.Length; j++)
				{
					array2[j].Chunk = positionChunk;
				}
				entity.SceneDestroy();
				if (entity != null)
				{
					if (!entity.IsBeingDestroyed)
					{
						throw new InvalidOperationException("The source fish could not be removed.");
					}
					Cookable component = GetComponent<Cookable>();
					if (component != null)
					{
						component.enabled = false;
					}
					EdibleObject component2 = GetComponent<EdibleObject>();
					if (component2 != null)
					{
						component2.enabled = false;
						component2.StopAllCoroutines();
					}
				}
			}
			catch (Exception ex)
			{
				if (entity != null && !entity.IsBeingDestroyed)
				{
					bool flag = true;
					NetworkEntity[] array2 = array;
					foreach (NetworkEntity slice in array2)
					{
						flag &= Discard(slice);
					}
					cutting = !flag;
				}
				Core.Error("FISHING_SASHIMI_CUT_FAILED " + ex.GetBaseException().Message);
			}
		}

		private bool IsNearCut(ImpactHitWithTool cut, PlayerController player)
		{
			Vector3 point = cut.Point;
			if (!FishingWater.Finite(point) || (point - body.ClosestPoint(point)).sqrMagnitude > 0.0484f || (point - player.transform.position).sqrMagnitude > 9f)
			{
				return false;
			}
			Transform transform = cut.Impactor.transform;
			Vector3 vector = point - transform.position;
			float num = Mathf.Clamp(Vector3.Dot(vector, transform.up), 0f, cut.Impactor.ImpactorValues.EdgeLength);
			return (vector - transform.up * num).sqrMagnitude <= 0.25f;
		}

		private void CreateSlice(ref NetworkEntity slice, Vector3 position, Quaternion rotation)
		{
			slice = SpawnHelper.Manager.SpawnInternal(slicePrefab.Hash);
			if (slice == null)
			{
				throw new InvalidOperationException("Could not spawn " + slicePrefab.name);
			}
			slice.transform.SetPositionAndRotation(position, rotation);
			slice.InitializeWithChildrenAsServer(SpawnData.DontGenerate);
		}

		private static bool Discard(NetworkEntity slice)
		{
			if (slice == null || slice.IsBeingDestroyed)
			{
				return true;
			}
			try
			{
				slice.SceneDestroy();
				return slice == null || slice.IsBeingDestroyed;
			}
			catch (Exception ex)
			{
				Core.Error("FISHING_SASHIMI_ROLLBACK_FAILED " + ex.GetBaseException().Message);
				return false;
			}
		}
	}
}
