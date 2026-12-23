using UnityEngine;
using UnityEngine.Rendering;

namespace TownFishing
{
    internal sealed class FishingWaterVisuals
    {
        readonly Transform parent;
        readonly LineRenderer ripple;
        readonly Vector3[] ring = new Vector3[25];
        readonly LineRenderer[] splashes = new LineRenderer[3];
        readonly Vector3[] splashArc = new Vector3[4];
        GameObject fish;
        uint cast;
        uint kind;

        internal FishingWaterVisuals(Transform parent, Material material)
        {
            this.parent = parent;
            var root = new GameObject("Fishing surface ripple");
            root.transform.SetParent(parent, false);
            ripple = root.AddComponent<LineRenderer>();
            ripple.useWorldSpace = true;
            ripple.positionCount = ring.Length;
            ripple.startWidth = ripple.endWidth = .009f;
            ripple.sharedMaterial = material;
            ripple.shadowCastingMode = ShadowCastingMode.Off;
            ripple.receiveShadows = false;
            for (int i = 0; i < splashes.Length; i++)
            {
                var spray = new GameObject("Fishing splash");
                spray.transform.SetParent(root.transform, false);
                var arc = spray.AddComponent<LineRenderer>();
                arc.useWorldSpace = true;
                arc.positionCount = splashArc.Length;
                arc.sharedMaterial = material;
                arc.startWidth = .010f;
                arc.endWidth = .004f;
                arc.startColor = arc.endColor = new Color(.52f, .68f, .68f);
                arc.shadowCastingMode = ShadowCastingMode.Off;
                arc.receiveShadows = false;
                arc.enabled = false;
                splashes[i] = arc;
            }
        }

        internal void Update(FishingSnapshot snapshot, Vector3 point, Vector3 tip, float phaseAge)
        {
            bool onWater = snapshot.Phase == FishingPhase.Waiting || snapshot.Phase == FishingPhase.Bite || snapshot.Phase == FishingPhase.Hooked;
            ripple.enabled = onWater;
            bool lava = onWater && FishingLavaSea.Floating(point);
            var spray = lava ? new Color(1f, .80f, .38f) : new Color(.52f, .68f, .68f);
            float splashAge = Mathf.Repeat(phaseAge, .8f);
            bool sprayActive = snapshot.Phase == FishingPhase.Hooked && snapshot.RunStrength > .45f && splashAge < .32f;
            for (int i = 0; i < splashes.Length; i++)
            {
                splashes[i].enabled = sprayActive;
                if (!sprayActive) continue;
                splashes[i].startColor = splashes[i].endColor = spray;
                float angle = (i * 2.1f) + phaseAge;
                var outward = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                for (int j = 0; j < splashArc.Length; j++)
                {
                    float t = splashAge + j * .025f;
                    splashArc[j] = point + outward * (.04f + t * .45f) +
                        Vector3.up * Mathf.Max(.025f, .035f + t * 1.05f - 2.6f * t * t);
                }
                splashes[i].SetPositions(splashArc);
            }
            if (onWater)
            {
                float progress = Mathf.Repeat(phaseAge * (snapshot.Phase == FishingPhase.Hooked ? 2.2f : .9f), 1f);
                float radius = Mathf.Lerp(.04f, snapshot.Phase == FishingPhase.Hooked ? .36f : .18f, progress);
                float fade = 1f - progress;
                var tint = (lava ? new Color(1f, .86f, .50f) : new Color(.52f, .70f, .70f)) * (.28f + fade * .4f);
                tint.a = 1;
                ripple.startColor = ripple.endColor = tint;
                for (int i = 0; i < ring.Length; i++)
                {
                    float angle = i * Mathf.PI * 2 / (ring.Length - 1);
                    ring[i] = point + new Vector3(Mathf.Cos(angle) * radius, .025f, Mathf.Sin(angle) * radius);
                }
                ripple.SetPositions(ring);
            }
            if (cast != snapshot.Cast || kind != snapshot.FishKind)
            {
                if (fish != null) Object.Destroy(fish);
                fish = null;
                cast = snapshot.Cast;
                kind = snapshot.FishKind;
            }
            bool showFish = snapshot.Phase == FishingPhase.Hooked && kind > 0 &&
                Vector3.ProjectOnPlane(point - tip, Vector3.up).sqrMagnitude < 20.25f;
            if (showFish && fish == null) fish = FishingRegistry.CreateFishPreview((int)kind - 1, parent);
            if (fish == null) return;
            fish.SetActive(showFish);
            if (!showFish) return;
            fish.transform.position = point + Vector3.down * .07f + Vector3.up * (Mathf.Sin(phaseAge * 9) * .025f);
            var direction = Vector3.ProjectOnPlane(point - tip, Vector3.up);
            fish.transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up) * Quaternion.Euler(0, Mathf.Sin(phaseAge * 7) * 18, 0);
            fish.transform.localScale = Vector3.one * Mathf.Max(.5f, snapshot.FishScale);
        }

        internal void Hide()
        {
            ripple.enabled = false;
            foreach (var arc in splashes) arc.enabled = false;
            if (fish != null) fish.SetActive(false);
        }

        internal void Dispose()
        {
            if (fish != null) Object.Destroy(fish);
            if (ripple != null) Object.Destroy(ripple.gameObject);
        }
    }
}
