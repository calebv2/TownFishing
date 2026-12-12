using Alta.Networking;
using UnityEngine;

namespace TownFishing
{
	internal sealed class FishingSpoiledFish : MonoBehaviour
	{
		private const float DespawnDelay = 2.5f;

		private float despawnAt;

		private void OnEnable()
		{
			despawnAt = Time.unscaledTime + 2.5f;
		}

		private void Update()
		{
			if (Time.unscaledTime < despawnAt)
			{
				return;
			}
			NetworkEntity component = GetComponent<NetworkEntity>();
			if (!(component == null))
			{
				if (!component.IsBeingDestroyed)
				{
					component.SceneDestroy();
				}
				base.enabled = false;
			}
		}
	}
}
