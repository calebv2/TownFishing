using Alta.Networking;
using UnityEngine;

namespace TownFishing
{
    internal readonly struct FishingBait
    {
        // Bait kinds as sent to clients: 1 brown mushroom, 2 cave mushroom, 3 dragonfly.
        internal const uint KindCount = 3;
        private static readonly uint[] Hashes = { 0u, 61666u, 58270u, 43552u };
        private static readonly double[] Powers = { 0, .25, .40, .60 };
        private static readonly double[] Lures = { 0, .18, .12, .25 };
        private static readonly double[] Protections = { 0, .03, .10, .12 };

        private readonly Pickup pickup;
        private readonly double power;
        private readonly double lure;
        private readonly double protection;

        private FishingBait(Pickup pickup, uint kind)
        {
            this.pickup = pickup;
            power = Powers[kind];
            lure = Lures[kind];
            protection = Protections[kind];
        }

        internal static uint Kind(Pickup item)
        {
            if (item == null || item.Entity == null || item.Entity.Prefab == null) return 0;
            uint hash = item.Entity.Prefab.Hash;
            for (uint kind = 1; kind <= KindCount; kind++)
                if (Hashes[kind] == hash) return kind;
            return 0;
        }

        internal static uint Hash(uint kind) => kind >= 1 && kind <= KindCount ? Hashes[kind] : 0u;

        internal static void Values(uint kind, out double power, out double lure, out double protection)
        {
            if (kind < 1 || kind > KindCount) kind = 0;
            power = Powers[kind];
            lure = Lures[kind];
            protection = Protections[kind];
        }

        internal static FishingBait FromOtherHand(Controller rodHand, bool enabled)
        {
            if (!enabled) return default;
            var bait = OtherPickup(rodHand);
            if (bait == null || bait.IsDocked || bait.IsCraftedChild) return default;
            uint kind = Kind(bait);
            return kind == 0 ? default : new FishingBait(bait, kind);
        }

        internal static Pickup OtherPickup(Controller hand)
        {
            var player = hand?.PlayerController;
            if (player == null) return null;
            var other = hand == player.LeftController ? player.RightController : player.LeftController;
            return other?.Interactor?.InteractingWith as Pickup;
        }

        private bool StillHeld(Controller hand) =>
            pickup != null && pickup.Entity != null && !pickup.Entity.IsBeingDestroyed &&
            !pickup.IsDocked && !pickup.IsCraftedChild && OtherPickup(hand) == pickup;

        internal double DelayReduction(Controller hand) => StillHeld(hand) ? lure : 0;
        internal double LineProtection(Controller hand) => StillHeld(hand) ? protection : 0;

        internal double TrySpend(Controller hand)
        {
            if (!StillHeld(hand)) return 0;
            NetworkEntity entity = pickup.Entity;
            entity.SceneDestroy();
            return entity == null || entity.IsBeingDestroyed ? power : 0;
        }
    }
}
