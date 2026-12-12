using System.ComponentModel;
using Newtonsoft.Json;

namespace TownFishing
{
	internal sealed class FishingItemWeight
	{
		public uint prefabHash;

		public double weight = 1.0;

		[JsonProperty(DefaultValueHandling = DefaultValueHandling.IgnoreAndPopulate)]
		[DefaultValue(1)]
		public int quantity = 1;

		public FishingItemWeight()
		{
		}

		internal FishingItemWeight(uint hash, double weight, int quantity = 1)
		{
			prefabHash = hash;
			this.weight = weight;
			this.quantity = quantity;
		}
	}
}
