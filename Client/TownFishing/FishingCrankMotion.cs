using System;

namespace TownFishing
{
	internal struct FishingCrankMotion
	{
		private const double ForwardDeadband = 2.0;

		private const double ReverseSlack = 8.0;

		private double slack;

		internal double WindPhysicalTurn(double degrees)
		{
			double num = slack - degrees;
			double num2 = Math.Max(0.0, num - 2.0);
			slack = Math.Max(-8.0, num - num2);
			return num2 * Math.PI / 180.0;
		}

		internal void Reset()
		{
			slack = 0.0;
		}
	}
}
