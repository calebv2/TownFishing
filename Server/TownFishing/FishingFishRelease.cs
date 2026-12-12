using Alta.Networking;
using UnityEngine;

namespace TownFishing
{
	internal sealed class FishingFishRelease : MonoBehaviour
	{
		private const float SampleInterval = 0.08f;

		private const float ReleaseWindow = 12f;

		private Pickup pickup;

		private NetworkEntity entity;

		private FishingWater water;

		private Vector3 previous;

		private float nextSample;

		private float expires;

		private float lastMovement;

		private void Awake()
		{
			pickup = GetComponent<Pickup>();
			entity = GetComponent<NetworkEntity>();
			pickup.InteractionEnded += BeginRelease;
			base.enabled = false;
		}

		private void BeginRelease(Interactable target, Interactor interactor)
		{
			if (pickup.Interactors.Count == 0 && !pickup.IsDocked)
			{
				previous = base.transform.position;
				if (FishingWater.Finite(previous))
				{
					nextSample = (lastMovement = Time.unscaledTime);
					expires = nextSample + 12f;
					water = null;
					base.enabled = true;
				}
			}
		}

		private void Update()
		{
			float unscaledTime = Time.unscaledTime;
			if (unscaledTime < nextSample)
			{
				return;
			}
			nextSample = unscaledTime + 0.08f;
			if (unscaledTime >= expires || pickup.IsDocked || pickup.Interactors.Count != 0)
			{
				base.enabled = false;
				return;
			}
			if (!FishingWorldCleanup.IsLooseFish(entity))
			{
				if (unscaledTime - lastMovement >= 0.25f)
				{
					base.enabled = false;
				}
				return;
			}
			Vector3 position = base.transform.position;
			if (!FishingWater.Finite(position))
			{
				base.enabled = false;
				return;
			}
			if (water == null)
			{
				water = new FishingWater(FishingConfig.Current, previous, 24f);
			}
			if (water.ReleasedFishReachedWater(previous, position))
			{
				base.enabled = false;
				entity.SceneDestroy();
				return;
			}
			if ((position - previous).sqrMagnitude > 2.5E-05f)
			{
				lastMovement = unscaledTime;
			}
			previous = position;
			if (unscaledTime - lastMovement >= 0.6f)
			{
				base.enabled = false;
			}
		}

		private void OnDisable()
		{
			expires = 0f;
			water = null;
		}

		private void OnDestroy()
		{
			if (pickup != null)
			{
				pickup.InteractionEnded -= BeginRelease;
			}
		}
	}
}
