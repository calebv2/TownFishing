using System;

namespace TownFishing
{
	public sealed class FishingLootOdds
	{
		public double fish;

		public double junk;

		public double treasure;

		internal void Validate()
		{
			if (!ValidWeight(fish) || !ValidWeight(junk) || !ValidWeight(treasure) || fish + junk + treasure <= 0.0)
			{
				throw new ArgumentException("Fishing loot weights must be finite and between 0 and 100000, with at least one positive weight.");
			}
		}

		internal FishingLootCategory Choose(double unitRoll)
		{
			if (!(unitRoll >= 0.0) || !(unitRoll < 1.0))
			{
				throw new ArgumentOutOfRangeException("unitRoll", "Fishing loot rolls must be in [0, 1).");
			}
			double num = fish + junk + treasure;
			if (unitRoll < fish / num)
			{
				return FishingLootCategory.Fish;
			}
			if (unitRoll < (fish + junk) / num)
			{
				return FishingLootCategory.Junk;
			}
			return FishingLootCategory.Treasure;
		}

		private static bool ValidWeight(double value)
		{
			if (value >= 0.0)
			{
				return value <= 100000.0;
			}
			return false;
		}
	}
}
