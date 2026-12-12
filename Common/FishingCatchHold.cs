using System;
using System.Collections.Generic;
using Alta.Networking;
using UnityEngine;

namespace TownFishing
{
    // Hold the pickup without changing its network parent or making it a rod part.
    internal sealed class FishingCatchHold
    {
        // Catches currently hanging from a rod tip, so world cleanup can leave them alone.
        static readonly List<NetworkEntity> hanging = new List<NetworkEntity>();
        internal static bool IsHanging(NetworkEntity value) => value != null && hanging.Contains(value);

        NetworkEntity entity;
        Pickup pickup;
        Rigidbody body;
        bool gravity, kinematic, networkActive;
        public uint Identifier => entity != null ? entity.Identifier : 0;
        internal NetworkEntity Entity => entity;
        internal uint LastTaken { get; private set; }
        public bool Active => entity != null && !entity.IsBeingDestroyed && pickup != null &&
            !pickup.IsDocked && pickup.Interactors.Count == 0;

        internal void Attach(NetworkEntity value)
        {
            if (entity == value) return;
            Release();
            if (value == null || value.IsBeingDestroyed) return;
            var item = value.CommonPickup;
            var rigidbody = value.GetComponent<Rigidbody>();
            if (item == null || rigidbody == null || item.IsDocked || item.Interactors.Count != 0) return;
            entity = value;
            hanging.RemoveAll(e => e == null || e.IsBeingDestroyed);
            if (!hanging.Contains(value)) hanging.Add(value);
            pickup = item;
            body = rigidbody;
            gravity = body.useGravity;
            kinematic = body.isKinematic;
            networkActive = pickup.NetworkRigidbody != null && pickup.NetworkRigidbody.IsActive;
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.useGravity = false;
            body.isKinematic = true;
            pickup.NetworkRigidbody?.SetActive(false);
            pickup.InteractionStarted += Taken;
        }

        void Taken(Interactable target, Interactor interactor)
        {
            LastTaken = Identifier;
            Release();
        }

        internal void Follow(Transform rod, Vector3 tip)
        {
            if (!Active) { Release(); return; }
            float sway = Mathf.Sin(Time.unscaledTime * 2.4f) * .025f;
            body.position = tip + Vector3.down * .23f + rod.right * sway;
            body.rotation = rod.rotation * Quaternion.Euler(0, 0, Mathf.Sin(Time.unscaledTime * 2.4f) * 7f);
        }

        internal void Release()
        {
            if (pickup != null) pickup.InteractionStarted -= Taken;
            if (body != null)
            {
                body.useGravity = gravity;
                body.isKinematic = kinematic;
            }
            if (pickup != null && pickup.NetworkRigidbody != null)
                pickup.NetworkRigidbody.SetActive(NetworkSceneManager.IsServer || networkActive);
            if (entity != null) hanging.Remove(entity);
            entity = null;
            pickup = null;
            body = null;
        }
    }
}
