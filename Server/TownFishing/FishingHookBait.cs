using Alta;
using Alta.Chunks;
using Alta.Networking;
using UnityEngine;

namespace TownFishing
{
    // Bait put on the hook. Touch a bait item to the hook under the rod tip and let go: it hangs there,
    // flies out with the next cast, is eaten when a fish is hooked, and comes back to the hook when
    // the line is reeled in without a fish. Dropping or storing the rod lets a hanging bait fall off.
    internal sealed class FishingHookBait
    {
        private const float AttachReach = .2f;
        private const float ReleaseReach = .6f;
        private const float CandidateSeconds = .6f;
        private const float PollSeconds = .1f;

        private readonly FishingCatchHold hold = new FishingCatchHold();
        private Pickup candidate;
        private float candidateUntil;
        private float nextPoll;
        private uint hangingKind;

        // The bait kind travelling with the current cast, or 0.
        internal uint OnLine { get; private set; }

        // The entity hanging under the rod tip, or 0.
        internal uint HangingId => hold.Active ? hold.Identifier : 0;

        internal static Vector3 HookPoint(Vector3 tip) => tip + Vector3.down * .23f;

        // Anywhere along the short line from the rod tip down to the hook counts.
        internal static bool NearHook(Vector3 point, Vector3 tip, float reach)
        {
            Vector3 hook = HookPoint(tip);
            float along = Mathf.Clamp(point.y, hook.y, tip.y);
            Vector3 closest = new Vector3(tip.x, along, tip.z);
            return (point - closest).sqrMagnitude <= reach * reach;
        }

        // Keeps a hanging bait under the tip and looks for a new one. Returns true when the hanging bait changed.
        internal bool Update(Transform rod, Vector3 tip, Controller rodHand, bool canLoad)
        {
            uint before = HangingId;
            if (hold.Identifier != 0)
            {
                if (rodHand == null || !hold.Active) Drop();
                else hold.Follow(rod, tip);
            }
            else
            {
                hangingKind = 0;
                if (rodHand != null && canLoad && Time.unscaledTime >= nextPoll)
                {
                    nextPoll = Time.unscaledTime + PollSeconds;
                    TryLoad(rodHand, tip);
                }
                else if (rodHand == null)
                {
                    candidate = null;
                }
            }
            return before != HangingId;
        }

        private void TryLoad(Controller rodHand, Vector3 tip)
        {
            var held = FishingBait.OtherPickup(rodHand);
            if (held != null && !held.IsDocked && !held.IsCraftedChild && FishingBait.Kind(held) != 0 &&
                NearHook(held.transform.position, tip, AttachReach))
            {
                candidate = held;
                candidateUntil = Time.unscaledTime + CandidateSeconds;
                return;
            }
            if (candidate == null) return;
            if (Time.unscaledTime > candidateUntil || candidate.Entity == null || candidate.Entity.IsBeingDestroyed)
            {
                candidate = null;
                return;
            }
            // Still in a hand: wait for the player to let go.
            if (candidate.Interactors.Count != 0) return;
            var item = candidate;
            candidate = null;
            if (item.IsDocked || item.IsCraftedChild || !NearHook(item.transform.position, tip, ReleaseReach))
                return;
            uint kind = FishingBait.Kind(item);
            hold.Attach(item.Entity);
            if (hold.Identifier == 0) return;
            hangingKind = kind;
            Core.Log("FISHING_BAIT_ON kind=" + kind + " item=" + item.Entity.Identifier);
        }

        // Removes the hanging bait for a cast. Returns its kind, or 0 if there was none.
        internal uint TakeForCast()
        {
            if (!hold.Active)
            {
                Drop();
                return 0;
            }
            uint kind = hangingKind;
            NetworkEntity entity = hold.Entity;
            hold.Release();
            hangingKind = 0;
            if (kind == 0 || entity == null) return 0;
            entity.SceneDestroy();
            if (!(entity == null || entity.IsBeingDestroyed)) return 0;
            OnLine = kind;
            return kind;
        }

        // A fish took the bait.
        internal void Eat() => OnLine = 0;

        // The cast ended without a fish: put the bait back on the hook, or drop it under the tip if the rod is no longer held.
        internal void ReturnFromLine(Chunk chunk, Transform rod, Vector3 tip, bool rodHeld)
        {
            uint kind = OnLine;
            OnLine = 0;
            if (kind == 0 || chunk == null || !FishingWater.Finite(tip)) return;
            NetworkPrefab prefab = PrefabManager.GetPrefab(FishingBait.Hash(kind));
            if (prefab == null) return;
            NetworkEntity entity = SpawnHelper.Spawn(prefab, SpawnData.DontGenerate, chunk, HookPoint(tip), rod.rotation, null);
            if (entity == null || entity.IsBeingDestroyed) return;
            if (!rodHeld) return;
            hold.Attach(entity);
            if (hold.Identifier == 0) return;
            hangingKind = kind;
            hold.Follow(rod, tip);
        }

        // Lets a hanging bait fall as a normal item.
        internal void Drop()
        {
            hold.Release();
            hangingKind = 0;
            candidate = null;
        }

        // The rod is going away: the bait on the line is lost.
        internal void Clear()
        {
            Drop();
            OnLine = 0;
        }
    }
}
