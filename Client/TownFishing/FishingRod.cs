using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using Alta.Character;
using Alta.Networking;
using Alta.Networking.Scripts.Player;
using Alta.QuickAccessActions;
using Alta.Serialization;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR;
using Valve.VR;

namespace TownFishing
{
	internal sealed class FishingRod : NetworkEntityBehaviour
	{
		private enum TriggerGate
		{
			NeutralRequired,
			Ready,
			Armed
		}

		private enum SteamTriggerBinding
		{
			Unknown,
			Assist,
			Squeeze,
			ViveWand
		}

		private const uint Protocol = 1u;

		private const uint SnapshotProtocol = 3u;

		private const EntityMessageType Topic = EntityMessageType.SyncMaterial;

		private MethodSync sync;

		private Pickup pickup;

		private FishingSnapshot snapshot;
        private readonly FishingCatchHold caught = new FishingCatchHold();

		private float receivedAt = -10f;
        private FishingWaterVisuals waterVisuals;
        private uint takenCatchId;
        private float nextCatchLookup;
        private readonly FishingCatchHold baitHold = new FishingCatchHold();
        private uint shownBaitId;
        private float nextBaitLookup;
        private GameObject baitBlob;
        private Material baitMaterial;
        private Mesh baitMesh;
        private uint baitBlobKind;
        private float crankClickDegrees;

		public Transform Art;

		private FishingAction pendingAction;

		private uint pendingCast;

		private Vector3 pendingInput;

		private const float SnapshotTimeout = 2f;

		private const float ReelInterval = 1f / 12f;

		private const float KnobReach = 0.08f;

		private const float HeldReach = 0.22f;

		private const float PullAwayReach = 0.42f;

		private const float PullAwayHold = 0.24f;

		private const float GripReleaseGrace = 0.08f;

		private const float CrankTrackingGrace = 0.23f;

		private const float ReelVisualInterval = 0.095f;

		private const int LinePoints = 13;

		private const float TriggerPress = 0.75f;

		private const float TriggerRelease = 0.25f;

		private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

		private static readonly FieldInfo steamPoseAction = typeof(SteamVRInputController).GetField("poseAction", BindingFlags.Instance | BindingFlags.NonPublic);

		private static readonly FieldInfo steamAssistAction = typeof(SteamVRInputController).GetField("assistGrabAction", BindingFlags.Instance | BindingFlags.NonPublic);

		private static readonly FieldInfo quickMenuOpen = typeof(QuickAccessMenuController).GetField("isOpen", BindingFlags.Instance | BindingFlags.NonPublic);

		private static readonly uint steamStateSize = (uint)Marshal.SizeOf(typeof(VRControllerState_t));

		private static readonly StringBuilder steamProfileBuffer = new StringBuilder(256);

		private static readonly Color LooseLine = new Color(0.79f, 0.71f, 0.52f);

		private static readonly Color LoadedLine = new Color(1f, 0.57f, 0.15f);

		private static readonly Color StrainedLine = new Color(1f, 0.26f, 0.14f);

		private Transform preparedArt;

		private Transform rodTip;

		private Transform crank;

		private Transform crankGripPoint;

		private FishingRodBend rodBend;

		private Quaternion crankHome;

		private float crankKnobAngle;

		private Alta.Character.Hand crankHand;

		private Vector3 crankWristOffset;

		private Quaternion crankWristRotation;

		private bool ownsCrankFingerGrip;

		private LineRenderer line;

		private Vector3[] linePositions;

		private Material lineMaterial;

		private GameObject bobber;

		private bool rendering;

		private uint renderedCast;

		private FishingPhase renderedPhase;

		private float renderedPhaseAt;

		private float crankDegrees;

		private Vector3 renderedFloat;

		private Vector3 reelVisualFrom;

		private Vector3 reelVisualTarget;

		private float reelVisualStart;

		private float renderedTension;

		private float renderedRun;

		private float crankTargetDegrees;

		private bool runHapticSent;

		private Controller localRodHand;

		private QuickAccessMenuController rodQuickMenu;

		private QuickAccessMenuController freeQuickMenu;

		private DeviceInputController castDevice;

		private SteamVR_Action_Pose cachedSteamPose;

		private SteamVR_Action_Boolean cachedSteamAssist;

		private TriggerGate castTrigger;

		private uint reelCast;

		private uint biteCast;

		private uint acknowledgedCast;

		private bool freeGripWasDown;

		private bool crankHeld;

		private bool crankHasAngle;

		private bool crankNeedsRelease;

		private bool hookSent;

		private Vector3 lastTip;

		private Vector3 tipVelocity;

		private Vector3 armTip;
		private Vector3 armHand;

		private Vector3 castVelocity;

		private float lastTipAt;

		private float castVelocityAt;

		private float nextCastAt;

		private float biteHeight;

		private float reelAngle;

		private float pendingReel;

		private float nextReelAt;

		private float lastCrankTrackingAt;

		private float gripLastSeenAt;

		private float pullAwayAt = -1f;

		private FishingCrankMotion crankMotion;

		private uint steamDeviceIndex = uint.MaxValue;

		private float steamProfileReadAt;

		private SteamTriggerBinding steamTriggerBinding;
        private uint freeSteamIndex = uint.MaxValue;
        private float freeSteamProfileReadAt;
        private SteamTriggerBinding freeSteamBinding;

		public override void Initialize()
		{
			base.Initialize();
			pickup = GetComponent<Pickup>();
			pickup.InteractionFilter -= PreferCrankGrip;
			pickup.InteractionFilter += PreferCrankGrip;
			sync = new MethodSync(base.Entity, EntityMessageType.SyncMaterial, Serialize);
		}

		public override void OnConnected(Player player)
		{
			base.OnConnected(player);
		}

		public override void OnDisconnected(Player player)
		{
			base.OnDisconnected(player);
		}

		private void Update()
		{
			if (sync != null && !(pickup == null))
			{
				ClientUpdate();
			}
		}

		private void OnDisable()
		{
            caught.Release();
			snapshot = default(FishingSnapshot);
			receivedAt = -10f;
			ClientReset();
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
			if (!stream.IsReading)
			{
				return;
			}
			uint value = 0u;
			uint phase = 0u;
			uint cast = 0u;
			stream.SerializeUnsignedInt(ref value);
			if (player != null || value != 3)
			{
				return;
			}
			Vector3 point = Vector3.zero;
			float tension = 0f;
			float reel = 0f;
			float biteLead = 0f;
			float run = 0f;
			SerializeSnapshot(stream, ref phase, ref cast, ref point, ref tension, ref reel, ref biteLead, ref run);
            uint catchId = 0, fishKind = 0;
            float fishScale = 1;
            stream.SerializeUnsignedInt(ref catchId);
            stream.SerializeUnsignedInt(ref fishKind);
            stream.SerializeFloat(ref fishScale);
            uint baitId = 0, baitKind = 0;
            stream.SerializeUnsignedInt(ref baitId);
            stream.SerializeUnsignedInt(ref baitKind);
            if (fishKind > (uint)FishingConfig.Species.Length || !FishingWater.Finite(fishScale) || fishScale < 0 || fishScale > 2 || baitKind > 3u) return;
			switch (phase)
			{
			case 1u:
			case 2u:
			case 3u:
			case 4u:
			case 5u:
			case 6u:
				if (cast == 0)
				{
					break;
				}
				goto case 0u;
			case 0u:
				if (FishingWater.Finite(point) && !(point.sqrMagnitude > 1E+10f) && FishingWater.Finite(tension) && !(tension < 0f) && !(tension > 1f) && FishingWater.Finite(reel) && !(reel < 0f) && !(reel >= 360f) && FishingWater.Finite(biteLead) && !(biteLead < 0f) && FishingWater.Finite(run) && !(run < 0f) && !(run > 1f))
				{
					snapshot = new FishingSnapshot
					{
						Cast = cast,
						Phase = (FishingPhase)phase,
						FloatPosition = point,
						Tension = tension,
						ReelDegrees = reel,
						SecondsUntilBite = biteLead,
						RunStrength = run, CatchId = catchId, FishKind = fishKind, FishScale = fishScale,
						BaitId = baitId, BaitKind = baitKind
					};
					receivedAt = Time.unscaledTime;
				}
				break;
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

		private void Send(FishingAction action, uint cast, Vector3 input)
		{
			if (sync != null && !(base.Entity == null) && base.Entity.IsSendingMessages && TryHolder(Player.Current, out var hand) && hand.PlayerController.IsLocalPlayer && FishingWater.Finite(input))
			{
				pendingAction = action;
				pendingCast = cast;
				pendingInput = input;
				InternalMessage.SendToServer(base.Entity, EntityMessageType.SyncMaterial, WriteRequest, NetworkEntity.SyncChannel);
			}
		}

		private void WriteRequest(IPlayer player, Stream stream)
		{
			uint value = 1u;
			uint value2 = (uint)pendingAction;
			uint value3 = pendingCast;
			Vector3 value4 = pendingInput;
			stream.SerializeUnsignedInt(ref value);
			stream.SerializeUnsignedInt(ref value2);
			stream.SerializeUnsignedInt(ref value3);
			Vector(stream, ref value4);
		}

		private void ClientUpdate()
		{
			if (!PrepareArt())
			{
				return;
			}
			float unscaledTime = Time.unscaledTime;
			float num = unscaledTime - receivedAt;
			bool flag = num >= 0f && num <= 2f;
			bool flag2 = flag && snapshot.Active;
			if (!flag2 || snapshot.Phase != FishingPhase.Bite)
			{
				biteCast = 0u;
			}
			if (!flag2 || snapshot.Phase != FishingPhase.Hooked || snapshot.RunStrength < 0.2f)
			{
				runHapticSent = false;
			}
			UpdateFishingVisuals(unscaledTime, flag2);
            UpdateCatchVisuals(unscaledTime);
            UpdateBaitVisuals(unscaledTime);
			PlayerController current = PlayerController.Current;
			if (current == null || !current.IsLocalPlayer || !TryHolder(current.NetworkPlayer, out var hand))
			{
				if (localRodHand != null || castDevice != null)
				{
					localRodHand = null;
					rodQuickMenu = (freeQuickMenu = null);
					BindCastDevice(null);
					ReleaseCrank();
				}
				return;
			}
			Controller controller = ((hand == current.LeftController) ? current.RightController : current.LeftController);
			PlayerInput playerInput = hand.PlayerInput;
			PlayerInput playerInput2 = ((controller != null) ? controller.PlayerInput : null);
			ControllerInput raw = ((playerInput2 != null) ? playerInput2.RawInput : null);
			bool flag3 = ReadFreeGrip(playerInput2, unscaledTime);
			Vector3 tip = current.transform.InverseTransformPoint(rodTip.position);
			if (hand != localRodHand)
			{
				localRodHand = hand;
				biteCast = 0u;
				acknowledgedCast = 0u;
				rodQuickMenu = FindQuickMenu(hand);
				freeQuickMenu = FindQuickMenu(controller);
				lastTip = tip;
				lastTipAt = unscaledTime;
				tipVelocity = Vector3.zero;
				ResetCastInput();
				ReleaseCrank();
			}
			freeGripWasDown = flag3;
			DeviceInputController deviceInputController = ((playerInput != null) ? playerInput.InputController : null);
			if (deviceInputController != castDevice)
			{
				BindCastDevice(deviceInputController);
			}
			UpdateTipVelocity(unscaledTime, tip);
			if (flag2 && acknowledgedCast != snapshot.Cast)
			{
				acknowledgedCast = snapshot.Cast;
				if (snapshot.Phase == FishingPhase.Cast || snapshot.Phase == FishingPhase.Waiting)
				{
					hand.TriggerHaptic(0.16f, 0.04f);
				}
			}
			bool flag4 = ControlsBlocked(playerInput) || RawControlsBusy(raw) || IsQuickMenuOpen(rodQuickMenu) || IsQuickMenuOpen(freeQuickMenu);
			if (snapshot.Active && !flag)
			{
				ResetCastInput();
				ReleaseCrank(flag3);
				return;
			}
			if (!flag4 && !flag2 && (!flag || snapshot.Phase == FishingPhase.Idle))
			{
				UpdateCastInput(unscaledTime, playerInput, tip);
			}
			else
			{
				ResetCastInput();
			}
			if (flag4)
			{
				ReleaseCrank(flag3);
				return;
			}
			if (flag2 && snapshot.Phase == FishingPhase.Bite)
			{
				UpdateHook(tip);
			}
			if (flag2 && snapshot.Phase == FishingPhase.Hooked && snapshot.RunStrength >= 0.45f && !runHapticSent)
			{
				runHapticSent = true;
				hand.TriggerHaptic(0.3f, 0.1f, 65f);
			}
			FishingPhase phase = (flag2 ? snapshot.Phase : FishingPhase.Idle);
			UpdateCrankInput(unscaledTime, controller, flag3, phase);
			if (crankHeld)
			{
				SetCrankAngle(Mathf.LerpAngle(crankDegrees, crankTargetDegrees, 1f - Mathf.Exp((0f - Time.unscaledDeltaTime) * 36f)));
			}
		}

		private bool PrepareArt()
		{
			if (Art == null)
			{
				if (crankHeld)
				{
					ReleaseCrank();
				}
				return false;
			}
			if (preparedArt == Art)
			{
				return crankGripPoint != null;
			}
			ReleaseCrank();
			rodBend?.Dispose();
			rodBend = null;
			crankGripPoint = null;
			preparedArt = Art;
			rodTip = Art.Find("Rod tip");
			crank = Art.Find("Reel crank");
			Transform transform = Art.Find("Reel handle");
			if (rodTip == null || crank == null || transform == null)
			{
				crank = null;
				Core.Error("FISHING_ART_ANCHORS_MISSING Fishing rod needs tip, crank and handle anchors.");
				return false;
			}
			crankHome = crank.localRotation;
			Vector3 localPosition = crank.InverseTransformPoint(transform.position);
			crankGripPoint = new GameObject("Reel grip point").transform;
			crankGripPoint.SetParent(crank, worldPositionStays: false);
			crankGripPoint.localPosition = localPosition;
			crankKnobAngle = CrankAngle(localPosition);
			return true;
		}

		private bool IsCrankGripPosition(Vector3 grip)
		{
			if (!FishingWater.Finite(grip))
			{
				return false;
			}
			Vector3 vector = crank.parent.InverseTransformPoint(grip) - crank.localPosition;
			if ((Quaternion.Inverse(crankHome) * vector).x <= -0.024f)
			{
				return (grip - crankGripPoint.position).sqrMagnitude <= 0.0064f;
			}
			return false;
		}

		private void PreferCrankGrip(Interactor interactor, Interactable target, ref bool allowed)
		{
			Controller controller = interactor?.Controller;
			PlayerController current = PlayerController.Current;
			if (allowed && !(controller == null) && !(controller.GripPoint == null) && !(current == null) && current.IsLocalPlayer && !(controller.PlayerController != current) && (!snapshot.Active || !(Time.unscaledTime - receivedAt > 2f)) && TryHolder(current.NetworkPlayer, out var hand) && !(controller == hand) && PrepareArt() && IsCrankGripPosition(controller.GripPoint.position))
			{
				allowed = false;
			}
		}

		private void OnDestroy()
		{
            caught.Release();
            waterVisuals?.Dispose();
			ReleaseCrank();
			rodBend?.Dispose();
			if (pickup != null)
			{
				pickup.InteractionFilter -= PreferCrankGrip;
			}
		}

		private void UpdateTipVelocity(float now, Vector3 tip)
		{
			float num = now - lastTipAt;
			if (num <= 0f)
			{
				return;
			}
			Vector3 vector = tip - lastTip;
			if (num <= 0.12f && vector.sqrMagnitude < 0.5625f)
			{
				tipVelocity = Vector3.Lerp(tipVelocity, Vector3.ClampMagnitude(vector / num, 15f), 1f - Mathf.Exp((0f - num) * 28f));
			}
			else
			{
				tipVelocity = Vector3.zero;
				if (castTrigger == TriggerGate.Armed)
				{
					ResetCastInput();
				}
			}
			lastTip = tip;
			lastTipAt = now;
		}

		private void UpdateHook(Vector3 tip)
		{
			if (biteCast != snapshot.Cast)
			{
				biteCast = snapshot.Cast;
				biteHeight = tip.y;
				hookSent = false;
				localRodHand.TriggerHaptic(0.78f, 0.19f);
				return;
			}
			float num = tip.y - biteHeight;
			if (!hookSent && (num >= 0.12f || (num >= 0.045f && tipVelocity.y >= 0.65f)))
			{
				Send(FishingAction.Hook, biteCast, Vector3.zero);
				hookSent = true;
			}
		}

		private bool ReadFreeGrip(PlayerInput input, float now)
		{
			if (input == null || !input.isActiveAndEnabled || input.RawInput == null)
			{
				return false;
			}
			ControllerInput rawInput = input.RawInput;
			float num = (freeGripWasDown ? 0.3f : 0.48f);
			bool flag = input.InputController is SteamVRInputController;
			CVRSystem cVRSystem = (flag ? OpenVR.System : null);
			if (cVRSystem != null && !cVRSystem.IsInputAvailable())
			{
				return false;
			}
			bool flag2 = input.HandIndex == HandIndex.Left;
			InputDevice deviceAtXRNode = InputDevices.GetDeviceAtXRNode(flag2 ? XRNode.LeftHand : XRNode.RightHand);
			uint index = cVRSystem == null ? uint.MaxValue : cVRSystem.GetTrackedDeviceIndexForControllerRole(
                flag2 ? ETrackedControllerRole.LeftHand : ETrackedControllerRole.RightHand);
            if (index != freeSteamIndex || now >= freeSteamProfileReadAt)
            {
                freeSteamIndex = index;
                freeSteamBinding = cVRSystem == null ? SteamTriggerBinding.Unknown : ReadSteamBinding(cVRSystem, index);
                freeSteamProfileReadAt = now + 1f;
            }
            if (IsViveWand(deviceAtXRNode) || (cVRSystem != null && freeSteamBinding == SteamTriggerBinding.ViveWand))
                return ReadWandGrip(input, deviceAtXRNode, cVRSystem, index, freeGripWasDown) == true;
            bool flag3 = input.InputController is OpenXRInputController || (flag && castDevice is SteamVRInputController && steamTriggerBinding == SteamTriggerBinding.Assist);
			if (cVRSystem != null && (rawInput.Grab.State || (flag3 && rawInput.GrabAxis >= num)))
			{
				return true;
			}
			if (deviceAtXRNode.isValid)
			{
				if (deviceAtXRNode.TryGetFeatureValue(CommonUsages.isTracked, out var value) && !value)
				{
					return false;
				}
				if ((deviceAtXRNode.TryGetFeatureValue(CommonUsages.grip, out var value2) && value2 >= num) || (deviceAtXRNode.TryGetFeatureValue(CommonUsages.gripButton, out var value3) && value3))
				{
					return true;
				}
			}
			if (!rawInput.Grab.State)
			{
				if (flag3)
				{
					return rawInput.GrabAxis >= num;
				}
				return false;
			}
			return true;
		}

		private void UpdateCastInput(float now, PlayerInput input, Vector3 tip)
		{
			if (localRodHand == null || localRodHand.GripPoint == null || now < nextCastAt || !ReadCastTrigger(now, input, out var trigger))
			{
				ResetCastInput();
				return;
			}
			if (castTrigger == TriggerGate.NeutralRequired)
			{
				if (trigger <= 0.25f)
				{
					castTrigger = TriggerGate.Ready;
				}
				return;
			}
			if (castTrigger == TriggerGate.Ready)
			{
				if (trigger >= 0.75f)
				{
					castTrigger = TriggerGate.Armed;
					armTip = tip;
					armHand = localRodHand.PlayerController.transform.InverseTransformPoint(localRodHand.GripPoint.position);
				}
				return;
			}
			RecordCastSwing(now, tip);
			if (!(trigger > 0.25f))
			{
				if (now - castVelocityAt <= .14f && castVelocity.sqrMagnitude >= .30f)
				{
					Send(FishingAction.Cast, 0u, Vector3.ClampMagnitude(castVelocity, 15f));
					nextCastAt = now + 0.75f;
				}
				ResetCastInput();
			}
		}

		private void RecordCastSwing(float now, Vector3 tip)
		{
            var body = localRodHand.PlayerController.transform;
            Vector3 hand = body.InverseTransformPoint(localRodHand.GripPoint.position);
            Vector3 velocity = body.TransformDirection(tipVelocity);
            Vector3 forward = Vector3.ProjectOnPlane(Art.forward, Vector3.up);
            if (forward.sqrMagnitude < .04f) forward = Vector3.ProjectOnPlane(body.forward, Vector3.up);
            forward.Normalize();
            if (Vector3.Dot(velocity, forward) < -.35f)
            {
                armTip = tip;
                armHand = hand;
                castVelocityAt = -10f;
                return;
            }
            float strength = FishingCast.Strength(velocity.magnitude, (tip - armTip).magnitude, (hand - armHand).magnitude);
            if (strength <= 0f) return;
            // Blend a few recent forward samples so single-frame tracking spikes
            // do not overpower the intended release direction.
            float age = now - castVelocityAt;
            Vector3 direction = velocity.normalized;
            bool underhand = Art.forward.y < -.75f && velocity.y < -1.1f;
            if (!underhand && Vector3.Dot(direction, forward) < .20f)
                direction = (forward + Vector3.up * .18f).normalized;
            Vector3 sample = direction * strength;
            castVelocity = age > .09f ? sample : Vector3.Lerp(castVelocity, sample, .55f);
            castVelocityAt = now;
		}

		private void ResetCastInput()
		{
			castTrigger = TriggerGate.NeutralRequired;
			castVelocity = Vector3.zero;
			castVelocityAt = -10f;
		}

		private static QuickAccessMenuController FindQuickMenu(Controller hand)
		{
			if (hand == null)
			{
				return null;
			}
			foreach (ControllerExtension allExtension in hand.AllExtensions)
			{
				QuickAccessMenuController quickAccessMenuController = allExtension as QuickAccessMenuController;
				if (quickAccessMenuController != null)
				{
					return quickAccessMenuController;
				}
			}
			return null;
		}

		private static bool IsQuickMenuOpen(QuickAccessMenuController menu)
		{
			if (menu != null && quickMenuOpen != null)
			{
				return (bool)quickMenuOpen.GetValue(menu);
			}
			return false;
		}

		private static bool ControlsBlocked(PlayerInput input)
		{
			if (!(input == null) && input.isActiveAndEnabled && input.RawInput != null)
			{
				return RawControlsBusy(input.RawInput);
			}
			return true;
		}

		private static bool RawControlsBusy(ControllerInput raw)
		{
			if (raw != null)
			{
				if (!raw.MetaMenu.State && !raw.ToggleMetaMenu.State && !raw.Teleport.State && !raw.SnapTurnLeft.State)
				{
					return raw.SnapTurnRight.State;
				}
				return true;
			}
			return false;
		}

		private void BindCastDevice(DeviceInputController device)
		{
			castDevice = device;
			SteamVRInputController steamVRInputController = device as SteamVRInputController;
			cachedSteamPose = ((steamVRInputController != null && steamPoseAction != null) ? (steamPoseAction.GetValue(steamVRInputController) as SteamVR_Action_Pose) : null);
			cachedSteamAssist = ((steamVRInputController != null && steamAssistAction != null) ? (steamAssistAction.GetValue(steamVRInputController) as SteamVR_Action_Boolean) : null);
			steamDeviceIndex = uint.MaxValue;
			steamProfileReadAt = 0f;
            steamTriggerBinding = SteamTriggerBinding.Unknown;
			ResetCastInput();
		}

		private bool ReadCastTrigger(float now, PlayerInput input, out float trigger)
		{
			trigger = 0f;
			if (input == null || !input.isActiveAndEnabled || input.RawInput == null) return false;
			bool flag = input.HandIndex == HandIndex.Left;
			InputDevice deviceAtXRNode = InputDevices.GetDeviceAtXRNode(flag ? XRNode.LeftHand : XRNode.RightHand);
			if (castDevice is OpenXRInputController)
			{
				if (deviceAtXRNode.isValid && deviceAtXRNode.TryGetFeatureValue(CommonUsages.isTracked, out var value) && !value)
				{
					return false;
				}
				if (IsViveWand(deviceAtXRNode))
                    return TryReadWandCast(input, deviceAtXRNode, null, uint.MaxValue, out trigger);
                trigger = input.RawInput.SecondaryAxis;
				if (FishingWater.Finite(trigger))
				{
					if (!deviceAtXRNode.isValid)
					{
						return Application.isFocused;
					}
					return true;
				}
				return false;
			}
			CVRSystem cVRSystem = ((castDevice is SteamVRInputController) ? OpenVR.System : null);
			uint num = uint.MaxValue;
			if (cVRSystem != null)
			{
				if (!cVRSystem.IsInputAvailable())
				{
					return false;
				}
				SteamVR_Input_Sources inputSource = (flag ? SteamVR_Input_Sources.LeftHand : SteamVR_Input_Sources.RightHand);
				if (cachedSteamPose != null && cachedSteamPose[inputSource].active)
				{
					if (!cachedSteamPose[inputSource].poseIsValid)
					{
						return false;
					}
					num = cachedSteamPose[inputSource].trackedDeviceIndex;
				}
				if (num == uint.MaxValue)
				{
					num = cVRSystem.GetTrackedDeviceIndexForControllerRole(flag ? ETrackedControllerRole.LeftHand : ETrackedControllerRole.RightHand);
				}
				if (num != steamDeviceIndex || now >= steamProfileReadAt)
				{
					steamDeviceIndex = num;
					steamTriggerBinding = ReadSteamBinding(cVRSystem, num);
					steamProfileReadAt = now + 1f;
				}
				if (steamTriggerBinding == SteamTriggerBinding.ViveWand || IsViveWand(deviceAtXRNode))
				{
					return TryReadWandCast(input, deviceAtXRNode, cVRSystem, num, out trigger);
				}
				if ((steamTriggerBinding == SteamTriggerBinding.Assist || steamTriggerBinding == SteamTriggerBinding.Unknown) && cachedSteamAssist != null && cachedSteamAssist[inputSource].active)
				{
					trigger = (cachedSteamAssist.GetState(inputSource) ? 1f : 0f);
					return true;
				}
				if (steamTriggerBinding == SteamTriggerBinding.Squeeze)
				{
					trigger = input.RawInput.GrabAxis;
					if (FishingWater.Finite(trigger))
					{
						return true;
					}
				}
			}
            if (IsViveWand(deviceAtXRNode))
                return TryReadWandCast(input, deviceAtXRNode, cVRSystem, num, out trigger);
            if (deviceAtXRNode.isValid)
			{
				if (deviceAtXRNode.TryGetFeatureValue(CommonUsages.isTracked, out var value2) && !value2)
				{
					return false;
				}
				if (deviceAtXRNode.TryGetFeatureValue(CommonUsages.trigger, out trigger) && FishingWater.Finite(trigger))
				{
					return true;
				}
				if (deviceAtXRNode.TryGetFeatureValue(CommonUsages.triggerButton, out var value3))
				{
					trigger = (value3 ? 1f : 0f);
					return true;
				}
			}
			if (cVRSystem == null || num == uint.MaxValue || steamTriggerBinding == SteamTriggerBinding.Unknown)
			{
				return false;
			}
			VRControllerState_t pControllerState = default(VRControllerState_t);
			if (!cVRSystem.GetControllerState(num, ref pControllerState, steamStateSize))
			{
				return false;
			}
			trigger = (((pControllerState.ulButtonPressed & 0x200000000L) != 0L) ? 1f : pControllerState.rAxis1.x);
			return FishingWater.Finite(trigger);
		}

		private static SteamTriggerBinding ReadSteamBinding(CVRSystem system, uint index)
		{
			if (index == uint.MaxValue)
			{
				return SteamTriggerBinding.Unknown;
			}
			steamProfileBuffer.Length = 0;
			ETrackedPropertyError pError = ETrackedPropertyError.TrackedProp_Success;
			system.GetStringTrackedDeviceProperty(index, ETrackedDeviceProperty.Prop_ControllerType_String, steamProfileBuffer, 256u, ref pError);
			if (pError != ETrackedPropertyError.TrackedProp_Success)
			{
				return SteamTriggerBinding.Unknown;
			}
			string text = steamProfileBuffer.ToString();
			if (text == "oculus_touch" || text == "vive_cosmos_controller" || text.IndexOf("knuckles", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return SteamTriggerBinding.Assist;
			}
			if (FishingWandInput.MatchesProfile(text))
			{
				return SteamTriggerBinding.ViveWand;
			}
			if (text == "holographic_controller")
			{
				return SteamTriggerBinding.Squeeze;
			}
			return SteamTriggerBinding.Unknown;
		}

		private static bool IsViveWand(InputDevice device) => device.isValid && FishingWandInput.MatchesProfile(device.name);

        private bool TryReadWandCast(PlayerInput input, InputDevice device, CVRSystem system, uint index, out float trigger)
        {
            bool? grip = ReadWandGrip(input, device, system, index, castTrigger == TriggerGate.Armed);
            trigger = grip == true ? 1f : 0f;
            return grip.HasValue;
        }

        private static bool? ReadWandGrip(PlayerInput input, InputDevice device, CVRSystem system, uint index, bool wasDown)
        {
            if (system != null && !system.IsInputAvailable()) return null;
            if (device.isValid && device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) && !tracked)
                return null;

            bool? steamAssist = null;
            if (input.InputController is SteamVRInputController steam)
            {
                var action = steamAssistAction?.GetValue(steam) as SteamVR_Action_Boolean;
                var source = input.HandIndex == HandIndex.Left ? SteamVR_Input_Sources.LeftHand : SteamVR_Input_Sources.RightHand;
                if (action != null && action[source].active)
                    steamAssist = action.GetState(source);
            }
            if (steamAssist.HasValue)
                return FishingWandInput.Grip(null, null, null, null, wasDown, steamAssist);

            if (system != null && index != uint.MaxValue)
            {
                var state = default(VRControllerState_t);
                if (system.GetControllerState(index, ref state, steamStateSize))
                    return FishingWandInput.Grip((state.ulButtonPressed & 4UL) != 0, null, null, null, wasDown);
            }

            bool? button = device.isValid && device.TryGetFeatureValue(CommonUsages.gripButton, out bool pressed)
                ? (bool?)pressed : null;
            float? axis = device.isValid && device.TryGetFeatureValue(CommonUsages.grip, out float value)
                ? (float?)value : null;
            bool? xrAssist = input.InputController is OpenXRInputController && device.isValid
                ? (bool?)input.RawInput.GrabAssist.State : null;
            return FishingWandInput.Grip(null, button, axis, xrAssist, wasDown);
        }

        private void UpdateCrankInput(float now, Controller free, bool gripDown, FishingPhase phase)
		{
			if (!gripDown)
			{
				if (!crankHeld || !(now - gripLastSeenAt < 0.08f))
				{
					FlushReel(now, phase, force: true);
					ReleaseCrank();
				}
				return;
			}
			gripLastSeenAt = now;
			if (crankNeedsRelease)
			{
				return;
			}
			if (free == null || free.GripPoint == null || free.Interactor == null || free.Interactor.InteractingWith != null)
			{
				ReleaseCrank(waitForRelease: true);
				return;
			}
			if (crankHeld && (crankHand == null || crankHand != free.Hand || crankHand.HandIKTarget == null || crankHand.HandIKTarget.parent != crankGripPoint))
			{
				ReleaseCrank(waitForRelease: true);
				return;
			}
			Vector3 position = free.GripPoint.position;
			if (!FishingWater.Finite(position))
			{
				ReleaseCrank(waitForRelease: true);
				return;
			}
			Vector3 vector = crank.parent.InverseTransformPoint(position) - crank.localPosition;
			Vector3 vector2 = Quaternion.Inverse(crankHome) * vector;
			float sqrMagnitude = vector2.sqrMagnitude;
			if (!crankHeld)
			{
				if (!IsCrankGripPosition(position) || !AttachCrankHand(free))
				{
					return;
				}
				crankHeld = true;
				crankTargetDegrees = crankDegrees;
				lastCrankTrackingAt = now;
				nextReelAt = now;
				free.TriggerHaptic(0.27f, 0.055f);
			}
			uint num = ((phase != FishingPhase.Idle) ? snapshot.Cast : 0u);
			if (reelCast != num)
			{
				reelCast = num;
				pendingReel = 0f;
				crankHasAngle = false;
				crankMotion.Reset();
			}
			if (sqrMagnitude > 0.17639999f && CanRetract(phase))
			{
				if (pullAwayAt < 0f)
				{
					pullAwayAt = now;
				}
				if (now - pullAwayAt >= 0.24f)
				{
					Send(FishingAction.Cancel, reelCast, Vector3.zero);
					ReleaseCrank(waitForRelease: true);
				}
				return;
			}
			pullAwayAt = -1f;
			if (sqrMagnitude > 0.0484f)
			{
				crankHasAngle = false;
				if (now - lastCrankTrackingAt > 0.23f)
				{
					FlushReel(now, phase, force: true);
					ReleaseCrank(waitForRelease: true);
				}
				return;
			}
			lastCrankTrackingAt = now;
			if (vector2.y * vector2.y + vector2.z * vector2.z < 0.000144f)
			{
				crankHasAngle = false;
				FlushReel(now, phase, force: false);
				return;
			}
			float num2 = CrankAngle(vector2);
			if (!crankHasAngle)
			{
				reelAngle = num2;
				crankHasAngle = true;
				crankMotion.Reset();
				crankTargetDegrees = Mathf.Repeat(num2 - crankKnobAngle, 360f);
				return;
			}
			float num3 = Mathf.DeltaAngle(reelAngle, num2);
			reelAngle = num2;
			if (Mathf.Abs(num3) <= 95f)
			{
				crankTargetDegrees = Mathf.Repeat(crankTargetDegrees + num3, 360f);
				if (FishingSession.CanReel(phase))
				{
					float winding = (float)crankMotion.WindPhysicalTurn(num3);
                    pendingReel = Mathf.Min(3f, pendingReel + winding);
                    crankClickDegrees += winding * Mathf.Rad2Deg;
                    if (crankClickDegrees >= 90)
                    {
                        crankClickDegrees %= 90;
                        free.TriggerHaptic(.06f + .10f * renderedTension, .025f, 70);
                    }
				}
			}
			FlushReel(now, phase, force: false);
		}

		private void FlushReel(float now, FishingPhase phase, bool force)
		{
			if (FishingSession.CanReel(phase) && reelCast != 0 && reelCast == snapshot.Cast && !(pendingReel < 0.005f) && (force || !(now < nextReelAt)))
			{
				Send(FishingAction.Reel, reelCast, new Vector3(pendingReel, 0f, 0f));
				pendingReel = 0f;
				nextReelAt = now + 1f / 12f;
			}
		}

		private static bool CanRetract(FishingPhase phase)
		{
			if (phase != FishingPhase.Cast && phase != FishingPhase.Waiting)
			{
				return phase == FishingPhase.Bite;
			}
			return true;
		}

		private static float CrankAngle(Vector3 crankLocalPosition)
        {
            // Measure about the outward (left) axle so counterclockwise still winds.
            return Mathf.Atan2(-crankLocalPosition.z, crankLocalPosition.y) * Mathf.Rad2Deg;
        }

        private void SetCrankAngle(float degrees)
		{
			crankDegrees = Mathf.Repeat(degrees, 360f);
			crank.localRotation = crankHome * Quaternion.AngleAxis(crankDegrees, Vector3.left);
			if (crankHand != null && crankHand.HandIKTarget != null && crankHand.HandIKTarget.parent == crankGripPoint && crankHand.MasterHand != null)
			{
				Transform masterHandRoot = crankHand.MasterHand.MasterHandRoot;
				if (masterHandRoot != null)
				{
					crankHand.HandIKTarget.SetPositionAndRotation(crankGripPoint.position + masterHandRoot.TransformVector(crankWristOffset), masterHandRoot.rotation * crankWristRotation);
				}
			}
		}

		private bool AttachCrankHand(Controller controller)
		{
			Alta.Character.Hand hand = controller.Hand;
			if (hand == null || hand.MasterHand == null || hand.MasterHand.MasterHandRoot == null || hand.IKWrist == null || hand.HandIKTarget == null)
			{
				return false;
			}
			Transform masterHandRoot = hand.MasterHand.MasterHandRoot;
			Transform iKWrist = hand.IKWrist;
			Vector3 vector = iKWrist.position - controller.GripPoint.position;
			crankWristOffset = masterHandRoot.InverseTransformVector(vector);
			crankWristRotation = Quaternion.Inverse(masterHandRoot.rotation) * iKWrist.rotation;
			hand.MoveGripPoint(isToMaster: true);
			hand.AttachTo(crankGripPoint.position + vector, iKWrist.rotation, crankGripPoint);
			crankHand = hand;
			HandGrip gripAnimator = hand.GripAnimator;
			ownsCrankFingerGrip = gripAnimator != null && !gripAnimator.IsGripping;
			if (ownsCrankFingerGrip)
			{
				gripAnimator.IsGripping = true;
			}
			return true;
		}

		private void ReleaseCrank(bool waitForRelease = false)
		{
			if (crankGripPoint != null && crankHand != null && crankHand.HandIKTarget != null && crankHand.HandIKTarget.parent == crankGripPoint)
			{
				HandGrip gripAnimator = crankHand.GripAnimator;
				if (ownsCrankFingerGrip && gripAnimator != null)
				{
					gripAnimator.IsGripping = false;
				}
				crankHand.Detach();
			}
			crankHand = null;
			ownsCrankFingerGrip = false;
			crankHeld = false;
			crankHasAngle = false;
			crankMotion.Reset();
			pullAwayAt = -1f;
			crankNeedsRelease = waitForRelease;
			reelCast = 0u;
			pendingReel = 0f;
		}

		private bool EnsureFishingVisuals()
		{
			if (bobber != null && line != null)
			{
				return true;
			}
			GameObject bobberVisual = FishingRegistry.BobberVisual;
			if (bobberVisual == null)
			{
				return false;
			}
			Material material = null;
			Renderer[] componentsInChildren = Art.GetComponentsInChildren<Renderer>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				Material[] sharedMaterials = componentsInChildren[i].sharedMaterials;
				foreach (Material material2 in sharedMaterials)
				{
					if (!(material2 == null) && !(material2.shader == null) && !(material2.shader.name != "ATT_TownFishing/Lit"))
					{
						material = material2;
						break;
					}
				}
				if (material != null)
				{
					break;
				}
			}
			if (material == null)
			{
				return false;
			}
			bobber = UnityEngine.Object.Instantiate(bobberVisual, base.transform, worldPositionStays: false);
			bobber.name = "Fishing float";
			GameObject gameObject = new GameObject("Fishing line");
			gameObject.transform.SetParent(base.transform, worldPositionStays: false);
			line = gameObject.AddComponent<LineRenderer>();
			line.useWorldSpace = true;
			line.positionCount = 13;
			if (linePositions == null)
			{
				linePositions = new Vector3[13];
			}
			line.generateLightingData = true;
			line.shadowCastingMode = ShadowCastingMode.Off;
			line.receiveShadows = false;
			line.startWidth = 0.007f;
			line.endWidth = 0.005f;
			line.numCapVertices = 2;
			lineMaterial = new Material(material)
			{
				name = "Fishing line material",
				color = Color.white
			};
			lineMaterial.mainTexture = Texture2D.whiteTexture;
			lineMaterial.SetFloat("_UseAtlas", 0f);
			lineMaterial.SetFloat("_UseVertexColor", 1f);
			lineMaterial.SetFloat("_Glow", 0f);
			lineMaterial.SetFloat("_Cutoff", 0f);
			FishingStereo.Register(lineMaterial);
			line.sharedMaterial = lineMaterial;
			return true;
		}

		private void UpdateFishingVisuals(float now, bool active)
		{
			if (!active)
			{
                waterVisuals?.Hide();
				rodBend?.Follow(Vector3.zero, 1f - Mathf.Exp((0f - Time.unscaledDeltaTime) * 9f));
				if (rendering)
				{
					if (bobber != null)
					{
						bobber.SetActive(value: false);
					}
					if (line != null)
					{
						line.enabled = false;
					}
					if (!crankHeld)
					{
						SetCrankAngle(0f);
					}
					rendering = false;
				}
			}
			else
			{
				if (!EnsureFishingVisuals())
				{
					return;
				}
				bool flag = !rendering || renderedCast != snapshot.Cast;
				bool flag2 = renderedPhase == FishingPhase.Cast;
				bool flag3 = flag || renderedPhase != snapshot.Phase;
				if (flag3)
				{
					renderedCast = snapshot.Cast;
					renderedPhase = snapshot.Phase;
					renderedPhaseAt = now;
				}
				if (!rendering)
				{
					bobber.SetActive(value: true);
					line.enabled = true;
					rendering = true;
				}
				float t = 1f - Mathf.Exp((0f - Time.unscaledDeltaTime) * 18f);
				if (flag || (flag3 && flag2))
				{
					renderedFloat = (reelVisualFrom = (reelVisualTarget = snapshot.FloatPosition));
					reelVisualStart = now;
					renderedTension = snapshot.Tension;
					renderedRun = snapshot.RunStrength;
				}
				else if (snapshot.Phase == FishingPhase.Cast)
				{
					renderedFloat = Vector3.Lerp(renderedFloat, snapshot.FloatPosition, t);
				}
				else
				{
					if (reelVisualTarget != snapshot.FloatPosition)
					{
						reelVisualFrom = renderedFloat;
						reelVisualTarget = snapshot.FloatPosition;
						reelVisualStart = now;
					}
					renderedFloat = Vector3.Lerp(reelVisualFrom, reelVisualTarget, (now - reelVisualStart) / 0.095f);
				}
				renderedTension = Mathf.Lerp(renderedTension, snapshot.Tension, t);
				renderedRun = Mathf.Lerp(renderedRun, snapshot.RunStrength, t);
				if (!crankHeld && (localRodHand == null || flag))
				{
					float num = 0f - snapshot.ReelDegrees;
					SetCrankAngle(flag ? num : Mathf.LerpAngle(crankDegrees, num, t));
				}
				float num2 = now - renderedPhaseAt;
				Vector3 vector = renderedFloat;
				bool flag4 = snapshot.Phase != FishingPhase.Cast;
				if (flag4)
				{
					vector.y += 0.015f;
				}
				if (snapshot.Phase == FishingPhase.Waiting)
				{
					float num3 = snapshot.SecondsUntilBite - (now - receivedAt);
					vector.y += Mathf.Sin(num2 * 4f) * 0.009f - (float)FishingBiteCue.NibbleDip(num3);
				}
				else if (snapshot.Phase == FishingPhase.Bite)
				{
					vector.y -= (float)FishingBiteCue.StrikeDip(num2);
				}
				else if (snapshot.Phase == FishingPhase.Hooked)
				{
					vector.y += Mathf.Sin(num2 * 16f) * (0.008f + 0.012f * renderedRun) - 0.025f * renderedRun;
				}
				if (waterVisuals == null) waterVisuals = new FishingWaterVisuals(transform, lineMaterial);
                waterVisuals.Update(snapshot, renderedFloat, rodTip.position, num2);
                bobber.transform.position = vector;
				bobber.transform.rotation = Quaternion.identity;
				Vector3 target = Vector3.zero;
				if (snapshot.Phase == FishingPhase.Hooked)
				{
					if (rodBend == null)
					{
						rodBend = new FishingRodBend(Art, rodTip);
					}
					target = Vector3.ProjectOnPlane(Art.InverseTransformDirection((vector - rodTip.position).normalized), Vector3.forward) * (0.23f * Mathf.Clamp01(renderedTension * 0.9f + renderedRun * 0.65f));
				}
				rodBend?.Follow(target, 1f - Mathf.Exp((0f - Time.unscaledDeltaTime) * 12f));
				Vector3 position = rodTip.position;
				Vector3 b = vector + Vector3.up * (flag4 ? 0.052f : (-0.034f));
				float num4 = Mathf.Min(Vector3.Distance(position, b) * 0.055f, 0.42f) * (flag4 ? (1f - renderedTension) : 0.2f);
				float num5 = Mathf.Min(renderedFloat.y, Mathf.Min(position.y, b.y));
				if (flag4)
				{
					num4 = Mathf.Min(num4, Mathf.Max(0f, position.y - num5) * 0.22f + 0.015f);
				}
				for (int i = 0; i < 13; i++)
				{
					float num6 = (float)i / 12f;
					Vector3 vector2 = Vector3.Lerp(position, b, num6) - Vector3.up * (num4 * 4f * num6 * (1f - num6));
					if (flag4)
					{
						vector2.y = Mathf.Max(vector2.y, num5);
					}
					linePositions[i] = vector2;
				}
				line.SetPositions(linePositions);
				Color color = ((renderedTension < 0.65f) ? Color.Lerp(LooseLine, LoadedLine, renderedTension / 0.65f) : Color.Lerp(LoadedLine, StrainedLine, (renderedTension - 0.65f) / 0.35f));
				line.startColor = color;
				line.endColor = color;
			}
		}

        private void UpdateCatchVisuals(float now)
        {
            if (snapshot.CatchId == 0 || now - receivedAt > SnapshotTimeout)
            {
                caught.Release();
                if (!snapshot.Active && line != null) line.enabled = false;
                return;
            }
            if (caught.Identifier != 0 && !caught.Active)
            {
                takenCatchId = snapshot.CatchId;
                caught.Release();
            }
            if (snapshot.CatchId == takenCatchId || snapshot.CatchId == caught.LastTaken)
            {
                if (line != null) line.enabled = false;
                return;
            }
            if (caught.Identifier != snapshot.CatchId && now >= nextCatchLookup)
            {
                nextCatchLookup = now + .1f;
                caught.Attach(NetworkSceneManager.Current?.GetEntity(snapshot.CatchId));
            }
            if (!caught.Active) return;
            caught.Follow(transform, rodTip.position);
            if (!EnsureFishingVisuals()) return;
            bobber.SetActive(false);
            line.enabled = true;
            for (int i = 0; i < LinePoints; i++)
                linePositions[i] = rodTip.position + Vector3.down * (.17f * i / (LinePoints - 1));
            line.SetPositions(linePositions);
            line.startColor = line.endColor = LooseLine;
        }

        // Bait on the hook: the real item hangs under the tip while idle, and a small bead rides under
        // the float while the bait is out on the line.
        private void UpdateBaitVisuals(float now)
        {
            bool fresh = now - receivedAt <= SnapshotTimeout;
            uint id = fresh ? snapshot.BaitId : 0;
            if (id == 0)
            {
                baitHold.Release();
                shownBaitId = 0;
            }
            else
            {
                if (id != shownBaitId)
                {
                    shownBaitId = id;
                    PlayerController current = PlayerController.Current;
                    if (current != null && current.IsLocalPlayer && TryHolder(current.NetworkPlayer, out var rodHand))
                        rodHand.TriggerHaptic(0.22f, 0.05f);
                }
                if (baitHold.Identifier != id && now >= nextBaitLookup)
                {
                    nextBaitLookup = now + .1f;
                    baitHold.Attach(NetworkSceneManager.Current?.GetEntity(id));
                }
                if (baitHold.Active && rodTip != null)
                {
                    baitHold.Follow(transform, rodTip.position);
                    if (!snapshot.Active && snapshot.CatchId == 0 && EnsureFishingVisuals())
                    {
                        bobber.SetActive(false);
                        line.enabled = true;
                        for (int i = 0; i < LinePoints; i++)
                            linePositions[i] = rodTip.position + Vector3.down * (.17f * i / (LinePoints - 1));
                        line.SetPositions(linePositions);
                        line.startColor = line.endColor = LooseLine;
                    }
                }
            }
            uint kind = fresh && snapshot.Active ? snapshot.BaitKind : 0;
            if (kind == 0 || bobber == null || !bobber.activeSelf || !EnsureBaitBlob(kind))
            {
                if (baitBlob != null) baitBlob.SetActive(false);
                return;
            }
            baitBlob.SetActive(true);
            baitBlob.transform.position = bobber.transform.position + Vector3.down * .07f;
        }

        private bool EnsureBaitBlob(uint kind)
        {
            if (baitBlob == null)
            {
                if (lineMaterial == null) return false;
                GameObject primitive = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Mesh source = primitive.GetComponent<MeshFilter>().sharedMesh;
                UnityEngine.Object.DestroyImmediate(primitive);
                if (source == null) return false;
                baitMesh = UnityEngine.Object.Instantiate(source);
                baitMesh.name = "Fishing bait bead";
                baitBlob = new GameObject("Fishing bait");
                baitBlob.transform.SetParent(base.transform, worldPositionStays: false);
                baitBlob.transform.localScale = Vector3.one * .028f;
                baitBlob.AddComponent<MeshFilter>().sharedMesh = baitMesh;
                var renderer = baitBlob.AddComponent<MeshRenderer>();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                baitMaterial = new Material(lineMaterial) { name = "Fishing bait material" };
                FishingStereo.Register(baitMaterial);
                renderer.sharedMaterial = baitMaterial;
                baitBlobKind = 0;
            }
            if (baitBlobKind != kind)
            {
                // The material uses vertex colours, like the fishing line.
                Color color = kind == 1 ? new Color(.55f, .38f, .22f) : kind == 2 ? new Color(.55f, .75f, .85f) : new Color(.15f, .55f, .5f);
                var colors = new Color[baitMesh.vertexCount];
                for (int i = 0; i < colors.Length; i++) colors[i] = color;
                baitMesh.colors = colors;
                baitBlobKind = kind;
            }
            return true;
        }

		private void ClientReset()
		{
            caught.Release();
            baitHold.Release();
            shownBaitId = 0;
            if (baitBlob != null)
            {
                UnityEngine.Object.Destroy(baitBlob);
                baitBlob = null;
            }
            if (baitMesh != null)
            {
                UnityEngine.Object.Destroy(baitMesh);
                baitMesh = null;
            }
            if (baitMaterial != null)
            {
                UnityEngine.Object.Destroy(baitMaterial);
                baitMaterial = null;
            }
            baitBlobKind = 0;
            waterVisuals?.Dispose();
            waterVisuals = null;
			localRodHand = null;
			rodQuickMenu = (freeQuickMenu = null);
			BindCastDevice(null);
			biteCast = 0u;
			runHapticSent = false;
			nextCastAt = 0f;
			ReleaseCrank();
			rendering = false;
			rodBend?.Reset();
			if (crank != null)
			{
				SetCrankAngle(0f);
			}
			if (bobber != null)
			{
				bobber.SetActive(value: false);
				UnityEngine.Object.Destroy(bobber);
				bobber = null;
			}
			if (line != null)
			{
				line.enabled = false;
				UnityEngine.Object.Destroy(line.gameObject);
				line = null;
			}
			if (lineMaterial != null)
			{
				UnityEngine.Object.Destroy(lineMaterial);
				lineMaterial = null;
			}
		}
	}
}
