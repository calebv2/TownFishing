using System;

namespace TownFishing
{
	public sealed class FishingSession
	{
		private const double FullTurn = Math.PI * 2.0;

		private const double MaximumIntegratedStep = 0.25;

		private readonly FishingRules rules;

		private double phaseSeconds;

		private double sessionSeconds;

		private double biteDelay;

		private double tension;

		private double strain;

		private double reelBudget;

		private double overloadSeconds;

		private double fishStrength;

		private double fishRhythm;

		private double firstRunAt;

		private double runInterval;

		private double runDuration;

		private bool fishRuns;

		private bool claimed;

		private ulong lastCastId;

		public FishingPhase Phase { get; private set; }

		public FishingEscapeReason EscapeReason { get; private set; }

		public ulong CastId { get; private set; }

		public double LineRemaining { get; private set; }

		public double Tension => Clamp(tension, 0.0, 1.0);

		public double PhaseSeconds => phaseSeconds;

        private double retrieveMultiplier = 1;
        private double runIntensity = 1;
        private int runLimit = int.MaxValue;
        private double lineProtection;
        private double waitMultiplier = 1;

		internal double SecondsUntilBite
		{
			get
			{
				if (Phase != FishingPhase.Waiting)
				{
					return 0.0;
				}
				return biteDelay * waitMultiplier - phaseSeconds;
			}
		}

		internal double RunStrength { get; private set; }

		internal int RunSide { get; private set; }

		public bool IsActive
		{
			get
			{
				if (Phase != FishingPhase.Cast && Phase != FishingPhase.Waiting && Phase != FishingPhase.Bite)
				{
					return Phase == FishingPhase.Hooked;
				}
				return true;
			}
		}

		public FishingSession(FishingRules settings)
		{
			if (settings == null)
			{
				throw new ArgumentNullException("settings");
			}
			rules = settings.ValidatedCopy();
		}

		public bool BeginCast(ulong castId, double randomUnit, double strength = 1.0)
		{
			if (IsActive || (Phase == FishingPhase.Landed && !claimed) || castId == 0L || castId <= lastCastId || !IsFinite(randomUnit) || randomUnit < 0.0 || randomUnit > 1.0 || !IsFinite(strength) || strength < 0.25 || strength > 3.0)
			{
				return false;
			}
			ResetState();
			lastCastId = castId;
			CastId = castId;
			biteDelay = rules.MinimumBiteDelay + (rules.MaximumBiteDelay - rules.MinimumBiteDelay) * randomUnit;
			fishStrength = strength;
			fishRhythm = randomUnit * (Math.PI * 2.0);
			firstRunAt = 1.1 + randomUnit * 0.55;
			runDuration = 1.2 + randomUnit * 0.35;
			runInterval = 4.4 + (1.0 - randomUnit) * 0.6;
			Phase = FishingPhase.Cast;
			return true;
		}

        internal float RunSpeed { get; private set; } = .76f;
        internal void ConfigureFish(int species, float size, bool pacedEncounter = false)
        {
            double[] durations = { .75, 1.7, 1.05, .6, 1.1 };
            double[] intervals = { 4.7, 5.0, 3.6, 2.7, 3.3 };
            float[] speeds = { .55f, .65f, .8f, 1.15f, .85f };
            if (pacedEncounter)
            {
                bool strongFish = species >= 2 || (species >= 0 && size > 1.1f);
                retrieveMultiplier = strongFish ? .90 : species < 0 ? .92 : 1.30;
                runIntensity = strongFish ? 1 : .32;
                runLimit = strongFish ? 2 : 1;
            }
            if (species < 0 || species >= durations.Length) return;
            runDuration = durations[species];
            runInterval = intervals[species];
            fishStrength = Math.Min(1.35, Math.Max(.75, size));
            RunSpeed = speeds[species] * size;
        }

        internal void ConfigureTackle(double delayReduction, double protection)
        {
            waitMultiplier = 1 - Clamp(delayReduction, 0, .35);
            lineProtection = Clamp(protection, 0, .35);
        }

		public bool WaterContact(double lineDistance)
		{
			if (Phase != FishingPhase.Cast || !IsFinite(lineDistance) || lineDistance < rules.MinimumCastDistance || lineDistance > rules.MaximumCastDistance)
			{
				return false;
			}
			LineRemaining = lineDistance;
			ChangePhase(FishingPhase.Waiting);
			return true;
		}

		public bool SetHook()
		{
			return SetHook(isFish: true);
		}

        internal bool CanSetHook => Phase == FishingPhase.Bite && phaseSeconds < rules.BiteWindow;

		internal bool SetHook(bool isFish)
		{
			if (!CanSetHook)
			{
				return false;
			}
			ChangePhase(FishingPhase.Hooked);
			tension = 0.15;
			fishRuns = isFish;
			return true;
		}

		public bool Pull(double strain01)
		{
			if (!IsActive || !IsFinite(strain01) || strain01 < 0.0 || strain01 > 1.0)
			{
				return false;
			}
			strain = strain01;
			return true;
		}

		public double Reel(double positiveRadians)
		{
			double acceptedRadians;
			return Reel(positiveRadians, out acceptedRadians);
		}

		internal double Reel(double positiveRadians, out double acceptedRadians)
		{
			acceptedRadians = 0.0;
			if (!CanReel(Phase) || !IsFinite(positiveRadians) || positiveRadians <= 0.0 || reelBudget <= 0.0)
			{
				return 0.0;
			}
			acceptedRadians = Math.Min(positiveRadians, reelBudget);
			reelBudget -= acceptedRadians;
			double val = acceptedRadians / (Math.PI * 2.0) * rules.MetresPerRevolution * retrieveMultiplier;
			val = Math.Min(val, Math.Max(0.0, LineRemaining - rules.LandingDistance));
			LineRemaining -= val;
			if (Phase == FishingPhase.Hooked)
			{
				double num = (0.5 + 0.5 * strain) * (1.0 + RunStrength * 1.25);
				tension = Math.Min(1.5, tension + val * rules.ReelTensionPerMetre * num * (1 - lineProtection));
				CheckLanding();
			}
			else if (LineRemaining <= rules.LandingDistance)
			{
				Cancel();
			}
			return val;
		}

		internal static bool CanReel(FishingPhase phase)
		{
			if (phase != FishingPhase.Waiting && phase != FishingPhase.Bite)
			{
				return phase == FishingPhase.Hooked;
			}
			return true;
		}

		internal double RunTravel(double distance)
		{
			if (!(RunStrength > 0.0))
			{
				return 0.0;
			}
			return Clamp(distance, 0.0, rules.MaximumCastDistance - LineRemaining);
		}

		internal void PayOutRun(double distance)
		{
			LineRemaining += RunTravel(distance);
		}

		public void Tick(double deltaTime)
		{
			Tick(deltaTime, expectedWaterLanding: false);
		}

		internal void Tick(double deltaTime, bool expectedWaterLanding)
		{
			if (!IsActive || !IsFinite(deltaTime) || deltaTime <= 0.0)
			{
				return;
			}
			sessionSeconds += deltaTime;
			phaseSeconds += deltaTime;
			if (sessionSeconds >= rules.MaximumSessionSeconds)
			{
				Escape(FishingEscapeReason.SessionTimedOut);
				return;
			}
			if (Phase == FishingPhase.Cast)
			{
				if (phaseSeconds >= rules.MaximumCastSeconds && !expectedWaterLanding)
				{
					Escape(FishingEscapeReason.MissedWater);
				}
				return;
			}
			if (Phase == FishingPhase.Waiting && phaseSeconds >= biteDelay * waitMultiplier)
			{
				phaseSeconds -= biteDelay * waitMultiplier;
				Phase = FishingPhase.Bite;
			}
			if (Phase == FishingPhase.Bite && phaseSeconds >= rules.BiteWindow)
			{
				if (rules.RetryMissedBites)
				{
					ChangePhase(FishingPhase.Waiting);
				}
				else
				{
					Escape(FishingEscapeReason.MissedBite);
				}
				return;
			}
			if (Phase == FishingPhase.Hooked && phaseSeconds >= rules.MaximumFightSeconds)
			{
				Escape(FishingEscapeReason.FightTimedOut);
				return;
			}
			double num = Math.Min(deltaTime, 0.25);
			double num2 = Math.PI * 2.0 * rules.MaximumReelRevolutionsPerSecond;
			reelBudget = Math.Min(num2 * 0.25, reelBudget + num2 * num);
			if (Phase == FishingPhase.Hooked)
			{
				UpdateRun();
				double num3 = Math.Sin(phaseSeconds * 1.7 + fishRhythm);
				double num4 = (fishRuns ? (0.35 + 0.15 * num3 * num3 + RunStrength * 1.8) : (0.5 + 0.5 * num3 * num3));
				double num5 = rules.FishPullPerSecond * fishStrength * num4;
				tension = Clamp(tension + (num5 + strain * rules.RodStrainPerSecond - rules.RelaxationPerSecond) * num, 0.0, 1.5);
				overloadSeconds = ((tension >= rules.BreakTension) ? (overloadSeconds + num) : 0.0);
				if (overloadSeconds >= rules.BreakGraceSeconds)
				{
					Escape(FishingEscapeReason.LineBroken);
				}
				else
				{
					CheckLanding();
				}
			}
		}

		private void UpdateRun()
		{
			if (fishRuns && !(phaseSeconds < firstRunAt))
			{
				double num = phaseSeconds - firstRunAt;
				int num2 = (int)(num / runInterval);
				double num3 = (num - (double)num2 * runInterval) / runDuration;
				double num4 = Clamp(Math.Min(num3, 1.0 - num3) / 0.22, 0.0, 1.0);
				RunStrength = num2 >= runLimit ? 0 : num4 * num4 * (3.0 - 2.0 * num4) * runIntensity;
				RunSide = ((num2 % 2 == 0) ? 1 : (-1));
			}
		}

		public bool TryClaimCatch(out ulong castId)
		{
			castId = 0uL;
			if (Phase != FishingPhase.Landed || claimed)
			{
				return false;
			}
			claimed = true;
			castId = CastId;
			return true;
		}

		internal bool LandAtWaterExit()
		{
			// Reaching the bank or the rod tip still needs the same fight as a normal landing.
			if (Phase != FishingPhase.Hooked || phaseSeconds < rules.MinimumFightSeconds || tension >= rules.BreakTension)
			{
				return false;
			}
			ChangePhase(FishingPhase.Landed);
			return true;
		}

		public void Cancel()
		{
			ResetState();
			CastId = 0uL;
		}

		private void CheckLanding()
		{
			if (Phase == FishingPhase.Hooked && LineRemaining <= rules.LandingDistance && phaseSeconds >= rules.MinimumFightSeconds && tension < rules.BreakTension)
			{
				ChangePhase(FishingPhase.Landed);
			}
		}

		private void ChangePhase(FishingPhase phase)
		{
			Phase = phase;
			phaseSeconds = 0.0;
			reelBudget = 0.0;
			overloadSeconds = 0.0;
			RunStrength = 0.0;
			RunSide = 0;
		}

		private void Escape(FishingEscapeReason reason)
		{
			EscapeReason = reason;
			ChangePhase(FishingPhase.Escaped);
		}

		private void ResetState()
		{
			Phase = FishingPhase.Idle;
			EscapeReason = FishingEscapeReason.None;
			phaseSeconds = (sessionSeconds = (biteDelay = 0.0));
			tension = (strain = (reelBudget = (overloadSeconds = 0.0)));
			double num = (LineRemaining = 0.0);
			fishStrength = (fishRhythm = num);
			fishRuns = false;
            retrieveMultiplier = runIntensity = waitMultiplier = 1;
            runLimit = int.MaxValue;
            lineProtection = 0;
			RunStrength = 0.0;
			RunSide = 0;
			claimed = false;
		}

		internal static bool IsFinite(double value)
		{
			if (!double.IsNaN(value))
			{
				return !double.IsInfinity(value);
			}
			return false;
		}

		private static double Clamp(double value, double minimum, double maximum)
		{
			return Math.Max(minimum, Math.Min(maximum, value));
		}
	}
}
