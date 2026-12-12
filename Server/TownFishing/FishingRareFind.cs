namespace TownFishing
{
	internal sealed class FishingRareFind
	{
		public uint prefabHash;

		public double chancePercent = 0.5;

        public string[] regions = System.Array.Empty<string>();

        public System.DateTimeOffset? startsUtc;
        public System.DateTimeOffset? endsUtc;
	}
}
