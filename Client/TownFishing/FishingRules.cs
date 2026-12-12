using System;

namespace TownFishing
{
	public sealed class FishingRules
	{
		public double MaximumCastDistance = 36.0;

		public double MinimumCastDistance = 1.25;

		public double LandingDistance = 0.7;

		public double MinimumBiteDelay = 5.0;

		public double MaximumBiteDelay = 14.0;

		public double BiteWindow = 2.5;

		public bool RetryMissedBites = true;

		public double MaximumCastSeconds = 4.0;

		public double MaximumFightSeconds = 90.0;

		public double MaximumSessionSeconds = 120.0;

		public double MinimumFightSeconds = 3.0;

		public double MetresPerRevolution = 2.35;

		public double MaximumReelRevolutionsPerSecond = 2.5;

		public double ReelTensionPerMetre = 0.05;

		public double RelaxationPerSecond = 0.14;

		public double RodStrainPerSecond = 0.22;

		public double FishPullPerSecond = 0.09;

		public double BreakTension = 1.0;

		public double BreakGraceSeconds = 0.7;

		internal FishingRules ValidatedCopy()
		{
			double[] array = new double[18]
			{
				MaximumCastDistance, MinimumCastDistance, LandingDistance, MinimumBiteDelay, MaximumBiteDelay, BiteWindow, MaximumCastSeconds, MaximumFightSeconds, MaximumSessionSeconds, MinimumFightSeconds,
				MetresPerRevolution, MaximumReelRevolutionsPerSecond, ReelTensionPerMetre, RelaxationPerSecond, RodStrainPerSecond, FishPullPerSecond, BreakTension, BreakGraceSeconds
			};
			foreach (double num in array)
			{
				if (!FishingSession.IsFinite(num) || num <= 0.0)
				{
					throw new ArgumentException("Fishing rules must contain finite positive values.");
				}
			}
			if (MaximumCastDistance > 100.0 || MinimumCastDistance <= LandingDistance || MinimumCastDistance > MaximumCastDistance || MaximumBiteDelay < MinimumBiteDelay || MinimumFightSeconds >= MaximumFightSeconds || MaximumFightSeconds > MaximumSessionSeconds || MaximumSessionSeconds > 3600.0 || MetresPerRevolution > 5.0 || MaximumReelRevolutionsPerSecond > 10.0 || BreakTension > 1.0 || BreakGraceSeconds > 5.0)
			{
				throw new ArgumentException("Fishing rule ranges are inconsistent or exceed supported limits.");
			}
			return (FishingRules)MemberwiseClone();
		}
	}
}
