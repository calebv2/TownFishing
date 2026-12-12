using System;

namespace TownFishing
{
	internal static class FishingBiteCue
	{
		internal static double NibbleDip(double secondsUntilBite)
		{
			return 0.025 * Tap(secondsUntilBite, 0.92, 0.13) + 0.04 * Tap(secondsUntilBite, 0.44, 0.14);
		}

		internal static double StrikeDip(double secondsSinceBite)
		{
			double num = Math.Max(0.0, secondsSinceBite);
			double num2 = Math.Min(1.0, num / 0.11);
			double num3 = Math.Min(1.0, Math.Max(0.0, (num - 0.17) / 0.3));
			return num2 * (0.116 - 0.052 * num3);
		}

		private static double Tap(double seconds, double centre, double halfWidth)
		{
			double num = Math.Abs(seconds - centre) / halfWidth;
			if (!(num >= 1.0))
			{
				return 0.5 + 0.5 * Math.Cos(num * Math.PI);
			}
			return 0.0;
		}
	}
}
