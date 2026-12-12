namespace TownFishing
{
	internal static class FishingFoodValues
	{
		internal const int SlicesPerFish = 8;

		internal const float RawNourishment = 0.5f;

		internal const float RawBuff = 0.25f;

		private static float Portion(bool sliced)
		{
			if (!sliced)
			{
				return 1f;
			}
			return 0.125f;
		}

		internal static float Nourishment(bool cooked, bool sliced)
		{
			return Portion(sliced) * (cooked ? 1f : 0.5f);
		}

		internal static float Buff(bool cooked, bool sliced)
		{
			return Portion(sliced) * (cooked ? 1f : 0.25f);
		}
	}
}
