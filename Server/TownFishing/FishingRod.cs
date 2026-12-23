using System;
using Alta.Networking;
using Alta.Networking.Scripts.Player;
using Alta.Serialization;
using UnityEngine;

namespace TownFishing
{
	internal sealed class FishingRod : NetworkEntityBehaviour
	{
		private const uint Protocol = 1u;

		private const uint SnapshotProtocol = 3u;

		private const EntityMessageType Topic = EntityMessageType.SyncMaterial;

		private MethodSync sync;

		private Pickup pickup;

		private FishingSnapshot snapshot;
        private readonly FishingCatchHold caught = new FishingCatchHold();

		private const int WaterLayer = 4;

		private const int ObstacleLayers = -21;

		private const float ReelPacketWindow = 1f / 12f;

		private const float MovingSnapshotInterval = 0.08f;

		private const float RunSpeed = 0.76f;

		private readonly RaycastHit[] obstacleHits = new RaycastHit[16];

		private IPlayer holder;

		private FishingConfig castConfig;

		private FishingWater water;

		private FishingSession session;

		private uint nextId;

		private Vector3 floatPosition;

		private Vector3 floatVelocity;

		private Vector3 castOrigin;

		private Vector3 castEnd;
		private float castReach;

		private float reelDegrees;

		private float nextCast;

		private float nextSnapshot;

		private float terminalUntil;

		private float queuedReel;

		private float reelWindow;

		private float windingUntil;

		private float runTravel;

		private FishingLootRegion lootRegion;

		private FishingLootReward reward;

		private bool landedAtWaterExit;
        private FishingSpot landingSpot;
        private bool nightAtLanding;
        private DateTimeOffset landedAt;
        private FishingBait bait;
        private double baitPower;
        private readonly FishingHookBait hookBait = new FishingHookBait();
        private float nextBaitSnapshot;

		private bool waterBelowCastEnd;
        private int species = -1;
        private float fishScale = 1, runSpeed = .76f;

		private Vector3 Tip => base.transform.TransformPoint(FishingRodGeometry.TipOffset);

		public override void Initialize()
		{
			base.Initialize();
			pickup = GetComponent<Pickup>();
			sync = new MethodSync(base.Entity, EntityMessageType.SyncMaterial, Serialize);
		}

		public override void OnConnected(Player player)
		{
			base.OnConnected(player);
			if (sync != null)
			{
				sync.SendToPlayer(player);
			}
		}

		public override void OnDisconnected(Player player)
		{
			base.OnDisconnected(player);
			if (ReferenceEquals(holder, player))
			{
				ResetSession(send: true);
			}
		}

		private void Update()
		{
			if (sync != null && !(pickup == null))
			{
				UpdateHookBait();
				ServerUpdate();
			}
		}

		private void OnDisable()
		{
            caught.Release();
			hookBait.Clear();
			ResetSession(send: false);
		}

		private bool TryAnyHolder(out Controller hand)
		{
			hand = null;
			if (pickup == null || !pickup.isActiveAndEnabled || pickup.IsDocked || pickup.Dock != null || base.Entity == null || base.Entity.IsBeingDestroyed)
			{
				return false;
			}
			foreach (Interactor interactor in pickup.Interactors)
			{
				if (interactor == null || interactor.InteractingWith != pickup || interactor.Controller == null) continue;
				PlayerController playerController = interactor.Controller.PlayerController;
				if (playerController != null && playerController.IsAlive && !playerController.IsDowned)
				{
					hand = interactor.Controller;
					return true;
				}
			}
			return false;
		}

		private void UpdateHookBait()
		{
			try
			{
				Controller hand;
				if (session != null) TryHolder(holder, out hand);
				else TryAnyHolder(out hand);
				bool changed = hookBait.Update(base.transform, Tip, hand, session == null && !caught.Active);
				// While idle, clients need a fresh snapshot to keep showing the bait on the hook.
				if (session == null && (changed || (hookBait.HangingId != 0 && Time.unscaledTime >= nextBaitSnapshot)))
				{
					nextBaitSnapshot = Time.unscaledTime + 1f;
					snapshot = IdleSnapshot();
					Broadcast();
				}
				else if (changed)
				{
					Publish(immediate: true);
				}
			}
			catch (Exception ex)
			{
				hookBait.Drop();
				Core.Error("FISHING_BAIT_FAILED " + ex.GetBaseException().Message);
			}
		}

		private FishingSnapshot IdleSnapshot()
		{
			return new FishingSnapshot { Phase = FishingPhase.Idle, BaitId = hookBait.HangingId, FishScale = 1f };
		}

		private bool TryHolder(IPlayer required, out Controller hand)
		{
			hand = null;
			if (required == null || pickup == null || !pickup.isActiveAndEnabled || pickup.IsDocked || pickup.Dock != null || base.Entity == null || base.Entity.IsBeingDestroyed)
			{
				return false;
			}
			foreach (Interactor interactor in pickup.Interactors)
			{
				if (!(interactor == null) && !(interactor.InteractingWith != pickup) && !(interactor.Controller == null))
				{
					PlayerController playerController = interactor.Controller.PlayerController;
					if (!(playerController == null) && playerController.IsAlive && !playerController.IsDowned && ReferenceEquals(playerController.NetworkPlayer, required))
					{
						hand = interactor.Controller;
						return true;
					}
				}
			}
			return false;
		}

		private static void Vector(Stream stream, ref Vector3 value)
		{
			stream.SerializeFloat(ref value.x);
			stream.SerializeFloat(ref value.y);
			stream.SerializeFloat(ref value.z);
		}

		private void Serialize(IPlayer player, Stream stream)
		{
			if (stream.IsReading)
			{
				uint value = 0u;
				uint value2 = 0u;
				uint value3 = 0u;
				Vector3 value4 = Vector3.zero;
				stream.SerializeUnsignedInt(ref value);
				stream.SerializeUnsignedInt(ref value2);
				stream.SerializeUnsignedInt(ref value3);
				Vector(stream, ref value4);
				if (value == 1 && value2 >= 1 && value2 <= 4 && FishingWater.Finite(value4))
				{
					ReceiveRequest(player, (FishingAction)value2, value3, value4);
				}
			}
			else
			{
				uint value5 = 3u;
				uint phase = (uint)snapshot.Phase;
				uint cast = snapshot.Cast;
				stream.SerializeUnsignedInt(ref value5);
				Vector3 point = snapshot.FloatPosition;
				float tension = snapshot.Tension;
				float reel = snapshot.ReelDegrees;
				float biteLead = snapshot.SecondsUntilBite;
				float run = snapshot.RunStrength;
				SerializeSnapshot(stream, ref phase, ref cast, ref point, ref tension, ref reel, ref biteLead, ref run);
                uint catchId = snapshot.CatchId, fishKind = snapshot.FishKind;
                float fishScale = snapshot.FishScale;
                stream.SerializeUnsignedInt(ref catchId);
                stream.SerializeUnsignedInt(ref fishKind);
                stream.SerializeFloat(ref fishScale);
                uint baitId = snapshot.BaitId, baitKind = snapshot.BaitKind;
                stream.SerializeUnsignedInt(ref baitId);
                stream.SerializeUnsignedInt(ref baitKind);
			}
		}

		private static void SerializeSnapshot(Stream stream, ref uint phase, ref uint cast, ref Vector3 point, ref float tension, ref float reel, ref float biteLead, ref float run)
		{
			stream.SerializeUnsignedInt(ref phase);
			stream.SerializeUnsignedInt(ref cast);
			Vector(stream, ref point);
			stream.SerializeFloat(ref tension);
			stream.SerializeFloat(ref reel);
			stream.SerializeFloat(ref biteLead);
			stream.SerializeFloat(ref run);
		}

		private static float HorizontalDistance(Vector3 a, Vector3 b)
		{
			float num = a.x - b.x;
			float num2 = a.z - b.z;
			return Mathf.Sqrt(num * num + num2 * num2);
		}

		private void ReceiveRequest(IPlayer sender, FishingAction action, uint cast, Vector3 input)
		{
			if (!TryHolder(sender, out var hand))
			{
				return;
			}
			if (action == FishingAction.Cast)
			{
				if (cast == 0)
				{
					StartCast(sender, hand, input);
				}
			}
			else
			{
				if (sender != holder || session == null || !session.IsActive || cast != session.CastId)
				{
					return;
				}
				switch (action)
				{
				case FishingAction.Hook:
                    if (session.CanSetHook)
                    {
                        // The bait was spent when the float landed; its rarity bonus counts for this hook only.
                        double power = baitPower;
                        baitPower = 0;
                        hookBait.Eat();
                        reward = castConfig.ChooseReward(lootRegion, landingSpot, nightAtLanding, power + FishingTackle.Power, landedAt);
                        species = -1;
                        if (reward.Category == FishingLootCategory.Fish)
                            for (int i = 0; i < FishingConfig.Species.Length; i++)
                                if (FishingRegistry.GetFish(i) == reward.Prefab || FishingRegistry.GetFish(i, cooked: true) == reward.Prefab) species = i;
                        double sizeRoll = FishingConfig.Roll();
                        fishScale = species < 0 ? 1f : sizeRoll < castConfig.TrophyChance(lootRegion) ? 1.3f
                            : sizeRoll < .4 ? .82f : 1f;
                        session.ConfigureFish(species, fishScale, pacedEncounter: true);
                        runSpeed = session.RunSpeed;
                        session.SetHook(species >= 0);
                        Publish(immediate: true);
                    }
					break;
				case FishingAction.Reel:
					QueueReel(input.x);
					break;
				case FishingAction.Cancel:
					ResetSession(send: true);
					break;
				}
			}
		}

		private void StartCast(IPlayer sender, Controller hand, Vector3 input)
		{
			if (session != null || caught.Active || Time.unscaledTime < nextCast)
			{
				return;
			}
			nextCast = Time.unscaledTime + 0.7f;
			Vector3 tip = Tip;
			if (!FishingWater.Finite(tip) || hand.GripPoint == null || !FishingWater.Finite(hand.GripPoint.position) || (hand.GripPoint.position - tip).sqrMagnitude > 6.25f || input.sqrMagnitude < 0.16f || input.sqrMagnitude > 2500f)
			{
				return;
			}
			Vector3 normalized = input.normalized;
			Vector3 vector = Vector3.ProjectOnPlane(normalized, Vector3.up);
			if (vector.sqrMagnitude < 0.01f)
			{
				vector = Vector3.zero;
			}
			try
			{
				castConfig = FishingConfig.Current;
				water = new FishingWater(castConfig, tip, lava: FishingLava.Settings.enabled);
				session = new FishingSession(water.HasLava ? FishingLava.Settings.Rules(castConfig.rules) : castConfig.rules);
				nextId++;
				if (nextId == 0)
				{
					nextId = 1u;
				}
				session.BeginCast(nextId, FishingConfig.Roll());
                // Bait on the hook goes out with the cast; otherwise fall back to bait held in the free hand.
                bait = hookBait.TakeForCast() != 0 ? default(FishingBait) : FishingBait.FromOtherHand(hand, castConfig.useHeldBait);
				holder = sender;
				Vector3 point = (castOrigin = (floatPosition = tip));
				float magnitude = input.magnitude;
				float num = FishingCast.LaunchSpeed(magnitude);
				floatVelocity = ((vector.sqrMagnitude < 0.04f) ? (vector * num) : (vector.normalized * num));
				float min = ((vector.sqrMagnitude < 0.04f) ? 0.65f : Mathf.Lerp(0.65f, 6.8f, Mathf.InverseLerp(7f, 15f, magnitude)));
				floatVelocity.y = Mathf.Clamp(normalized.y * num, min, 8f);
				castReach = FishingCast.HorizontalLimit(magnitude, (float)castConfig.rules.MaximumCastDistance);
				castEnd = tip + vector.normalized * castReach;
				waterBelowCastEnd = water.TryContact(castEnd, castEnd + Vector3.down * 200000f, out point, out var _, out var _, out var _);
				reelDegrees = 0f;
				landedAtWaterExit = false;
				terminalUntil = 0f;
				Publish(immediate: true);
			}
			catch (Exception ex)
			{
				ResetSession(send: true);
				Core.Error("FISHING_CAST_FAILED " + ex.GetBaseException().Message);
			}
		}

		private void ServerUpdate()
		{
			if (session == null)
			{
				return;
			}
			if (!TryHolder(holder, out var hand))
			{
				ResetSession(send: true);
				return;
			}
			if (!session.IsActive)
			{
				if (caught.Active)
                {
                    caught.Follow(transform, Tip);
                    Publish(false);
                    return;
                }
                if (Time.unscaledTime >= terminalUntil)
				{
					ResetSession(send: true);
				}
				return;
			}
			try
			{
				float unscaledDeltaTime = Time.unscaledDeltaTime;
				if (!FishingWater.Finite(unscaledDeltaTime) || unscaledDeltaTime <= 0f)
				{
					return;
				}
				FishingPhase phase = session.Phase;
				if (phase == FishingPhase.Cast)
				{
					AdvanceFloat(Mathf.Min(unscaledDeltaTime, 0.1f), hand);
				}
				if (session == null)
				{
					return;
				}
				float num = HorizontalDistance(Tip, floatPosition);
				if (session.Phase == FishingPhase.Hooked)
				{
					session.Pull(Mathf.InverseLerp(1.25f, 4f, num - (float)session.LineRemaining));
				}
				if ((double)num > castConfig.rules.MaximumCastDistance + 2.0)
				{
					ResetSession(send: true);
					return;
				}
				session.Tick(unscaledDeltaTime, waterBelowCastEnd && phase == FishingPhase.Cast && floatVelocity.y < 0f);
				if (session.RunStrength > 0.0)
				{
					AdvanceFishRun(unscaledDeltaTime, hand);
				}
				else
				{
					runTravel = 0f;
				}
				if (session.IsActive && queuedReel > 0f)
				{
					DrainReel(unscaledDeltaTime);
				}
				if (session != null)
				{
					if (!session.IsActive)
					{
						Finish();
					}
					else
					{
						Publish(phase != session.Phase);
					}
				}
			}
			catch (Exception ex)
			{
				ResetSession(send: true);
				Core.Error("FISHING_SESSION_FAILED " + ex.GetBaseException().Message);
			}
		}

		private void AdvanceFloat(float dt, Controller hand)
		{
			Vector3 vector = floatPosition;
			Vector3 vector2 = vector + floatVelocity * dt + Vector3.down * (4.9f * dt * dt);
			floatVelocity += Vector3.down * (9.8f * dt);
			if (HorizontalDistance(castOrigin, vector2) >= castReach)
			{
				vector2.x = castEnd.x;
				vector2.z = castEnd.z;
				floatVelocity.x = (floatVelocity.z = 0f);
			}
			if (water.TryContact(vector, vector2, out var point, out var flightPoint, out var zone, out var region))
			{
				if (Blocked(vector, flightPoint, hand) || (point.y - flightPoint.y > 0.002f && Blocked(flightPoint, point, hand)) || !session.WaterContact(Mathf.Max((float)castConfig.rules.MinimumCastDistance, Mathf.Min((float)castConfig.rules.MaximumCastDistance, HorizontalDistance(castOrigin, point)))))
				{
					ResetSession(send: true);
					return;
				}
				floatPosition = point;
				lootRegion = region;
                landingSpot = zone;
                nightAtLanding = GameTimeManager.IsNight;
                landedAt = DateTimeOffset.UtcNow;
                // Bait only helps if it is actually used up: spend it as the float lands.
                double lure, guard;
                if (hookBait.OnLine != 0)
                {
                    FishingBait.Values(hookBait.OnLine, out baitPower, out lure, out guard);
                }
                else
                {
                    lure = bait.DelayReduction(hand);
                    guard = bait.LineProtection(hand);
                    baitPower = bait.TrySpend(hand);
                    if (baitPower <= 0) lure = guard = 0;
                }
                session.ConfigureTackle(lure + FishingTackle.DelayReduction, guard + FishingTackle.LineProtection);
			}
			else if (Blocked(vector, vector2, hand))
			{
				ResetSession(send: true);
			}
			else
			{
				floatPosition = vector2;
			}
		}

		private bool Blocked(Vector3 from, Vector3 to, Controller hand)
		{
			Vector3 vector = to - from;
			float magnitude = vector.magnitude;
			if (magnitude <= 1E-05f)
			{
				return false;
			}
			int num = Physics.RaycastNonAlloc(from, vector / magnitude, obstacleHits, magnitude, -21, QueryTriggerInteraction.Ignore);
			for (int i = 0; i < num; i++)
			{
				Transform transform = obstacleHits[i].transform;
				if (!(transform == null) && !transform.IsChildOf(base.transform) && !transform.IsChildOf(hand.PlayerController.transform))
				{
					return true;
				}
			}
			return false;
		}

		private void QueueReel(float radians)
		{
			if (!(radians <= 0f) && !(radians > 3f) && FishingSession.CanReel(session.Phase))
			{
				queuedReel = Mathf.Min(3f, queuedReel + radians);
				reelWindow = 1f / 12f;
			}
		}

		private void AdvanceFishRun(float elapsed, Controller hand)
		{
			runTravel += Mathf.Min(elapsed, 0.1f) * runSpeed * (float)session.RunStrength;
			if (runTravel < 0.045f)
			{
				return;
			}
			float num = (float)session.RunTravel(runTravel);
			runTravel = 0f;
			if (!(num <= 0f))
			{
				Vector3 tip = Tip;
				Vector3 normalized = Vector3.ProjectOnPlane(floatPosition - tip, Vector3.up).normalized;
				Vector3 vector = Vector3.Cross(Vector3.up, normalized) * session.RunSide;
				Vector3 vector2 = floatPosition + (normalized * 0.8f + vector * 0.6f) * num;
				if (!((double)HorizontalDistance(tip, vector2) > castConfig.rules.MaximumCastDistance) && water.TryReelSurface(vector2, out var surface) && !Blocked(floatPosition, surface, hand))
				{
					session.PayOutRun(HorizontalDistance(floatPosition, surface));
					floatPosition = surface;
				}
			}
		}

		private void DrainReel(float elapsed)
		{
			float num = ((reelWindow > elapsed) ? (elapsed / reelWindow) : 1f);
			reelWindow = Mathf.Max(0f, reelWindow - elapsed);
			float num2 = (float)castConfig.rules.MaximumReelRevolutionsPerSecond * 2f * (float)Math.PI;
			float num3 = Mathf.Min(queuedReel * num, num2 * Mathf.Min(elapsed, 1f / 12f));
			bool flag = session.Phase == FishingPhase.Hooked;
			double acceptedRadians;
			float num4 = (float)session.Reel(num3, out acceptedRadians);
			queuedReel = Mathf.Max(0f, queuedReel - (float)acceptedRadians);
			if (queuedReel < 0.0001f)
			{
				queuedReel = 0f;
			}
			if (num4 <= 0f)
			{
				return;
			}
			if (session.Phase == FishingPhase.Idle)
			{
				ResetSession(send: true);
				return;
			}
			Vector3 tip = Tip;
			Vector3 vector = new Vector3(tip.x, floatPosition.y, tip.z);
			Vector3 vector2 = Vector3.MoveTowards(floatPosition, vector, num4);
			float num5 = tip.y - floatPosition.y;
			if ((flag && num5 > 0.1f && Vector3.Distance(vector2, vector) <= Mathf.Min(num5, 2.5f)) || !water.TryReelSurface(vector2, out var surface))
			{
				if (!flag)
				{
					ResetSession(send: true);
					return;
				}
				// A fish held at the bank counts as landed there even when the minimum fight ends a moment later.
				session.LandAtWaterExit();
				landedAtWaterExit = true;
			}
			else
			{
				floatPosition = surface;
			}
			reelDegrees = Mathf.Repeat(reelDegrees + (float)acceptedRadians * Mathf.Rad2Deg, 360f);
			windingUntil = Time.unscaledTime + 0.18f;
			nextSnapshot = Mathf.Min(nextSnapshot, Time.unscaledTime + 0.08f);
		}

		private void Finish()
		{
			terminalUntil = Time.unscaledTime + 0.75f;
			if (session.EscapeReason == FishingEscapeReason.LineBroken)
			{
				Core.Log("FISHING_LINE_BROKE cast=" + session.CastId);
			}
			if (session.TryClaimCatch(out var castId))
			{
				try
				{
					if (!TryHolder(holder, out var hand) || hand.GripPoint == null || base.Entity.PositionChunk == null || (double)HorizontalDistance(Tip, floatPosition) > (landedAtWaterExit ? (castConfig.rules.MaximumCastDistance + 2.0) : 3.0))
					{
						ResetSession(send: true);
						return;
					}
					NetworkPrefab prefab = reward.Prefab;
					Vector3 vector = Tip + Vector3.down * .23f;
					if (prefab == null || !FishingWater.Finite(vector))
					{
						ResetSession(send: true);
						return;
					}
					var landed = reward.SpawnEntity(base.Entity.PositionChunk, vector, base.transform.rotation);
                    if (landed == null)
					{
						ResetSession(send: true);
						return;
					}
					if (species >= 0)
                    {
                        // Size is kept in the journal and the hooked-fish preview only. Scaling the landed
                        // entity here changed its collider on the server alone, so players never saw it.
                        FishingJournal.RecordCatch(holder, FishingConfig.Species[species], lootRegion, fishScale);
                    }
                    caught.Attach(landed);
                    caught.Follow(transform, Tip);
                    Core.Log("FISHING_CATCH region=" + lootRegion.ToString() + " category=" + reward.Category.ToString() + " item=" + prefab.name + " quantity=" + reward.Quantity + " material=" + ((reward.Material == null) ? "default" : reward.Material.name) + " cast=" + castId);
				}
				catch (Exception ex)
				{
					ResetSession(send: true);
					Core.Error("FISHING_CATCH_FAILED " + ex.GetBaseException().Message);
					return;
				}
			}
			Publish(immediate: true);
		}

		private void Publish(bool immediate)
		{
			float unscaledTime = Time.unscaledTime;
			if (immediate || !(unscaledTime < nextSnapshot))
			{
				nextSnapshot = unscaledTime + (((session.Phase == FishingPhase.Waiting || session.Phase == FishingPhase.Landed) && unscaledTime >= windingUntil) ? 1f : 0.08f);
				snapshot = new FishingSnapshot
				{
					Cast = (uint)session.CastId,
					Phase = session.Phase,
					FloatPosition = floatPosition,
					Tension = (float)session.Tension,
					ReelDegrees = reelDegrees,
					SecondsUntilBite = (float)session.SecondsUntilBite,
					RunStrength = (float)session.RunStrength,
                    CatchId = caught.Active ? caught.Identifier : 0, FishKind = (uint)(species + 1), FishScale = fishScale,
                    BaitId = hookBait.HangingId, BaitKind = hookBait.OnLine
				};
				Broadcast();
			}
		}

		private void Broadcast()
		{
			if (sync != null && base.Entity != null && base.Entity.IsSendingMessages && base.Entity.Chunk != null)
			{
				sync.SendToChunks();
			}
		}

		private void ResetSession(bool send)
		{
			if (send && hookBait.OnLine != 0)
			{
				// No fish took the bait: it comes back to the hook (or drops at the tip if the rod was let go).
				try
				{
					bool held = TryAnyHolder(out _);
					hookBait.ReturnFromLine(base.Entity != null && !base.Entity.IsBeingDestroyed ? base.Entity.PositionChunk : null, base.transform, Tip, held);
				}
				catch (Exception ex)
				{
					Core.Error("FISHING_BAIT_RETURN_FAILED " + ex.GetBaseException().Message);
				}
			}
			caught.Release();
            species = -1;
            fishScale = 1;
            bool num = session != null;
			session = null;
			holder = null;
			castConfig = null;
			water = null;
			queuedReel = (reelWindow = (windingUntil = (runTravel = 0f)));
            bait = default(FishingBait);
            baitPower = 0;
            landingSpot = null;
			reward = default(FishingLootReward);
			snapshot = IdleSnapshot();
			nextBaitSnapshot = Time.unscaledTime + 1f;
			if (num && send)
			{
				Broadcast();
			}
		}
	}
}
