using UnityEngine;

namespace TownFishing
{
	internal struct FishingSnapshot
	{
		public uint Cast;
        public uint CatchId, FishKind;
        public float FishScale;
        // Bait entity hanging under the tip (0 if none), and the bait kind riding the current cast.
        public uint BaitId, BaitKind;

		public FishingPhase Phase;

		public Vector3 FloatPosition;

		public float Tension;

		public float ReelDegrees;

		public float SecondsUntilBite;

		public float RunStrength;

		public bool Active
		{
			get
			{
				if (Phase >= FishingPhase.Cast)
				{
					return Phase <= FishingPhase.Hooked;
				}
				return false;
			}
		}
	}
}
