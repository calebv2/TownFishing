using System;
using System.Collections.Generic;
using UnityEngine;

namespace TownFishing
{
	internal sealed class FishingSpot
	{
		public string name = "Pond";

		public float x;

		public float y;

		public float z;

		public float radius = 6f;

		public Dictionary<string, double> fishWeights;

		public string lootRegion = "Town";

		internal Vector3 Centre => new Vector3(x, y, z);

		internal FishingLootRegion LootRegion
		{
			get
			{
				if (!string.Equals(lootRegion, "Forest", StringComparison.OrdinalIgnoreCase))
				{
					return FishingLootRegion.Town;
				}
				return FishingLootRegion.Forest;
			}
		}
	}
}
