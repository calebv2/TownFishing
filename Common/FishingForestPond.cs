using System.Collections.Generic;
using Alta.Forests;
using UnityEngine;

namespace TownFishing
{
    internal sealed partial class FishingWater
    {
        private readonly List<ForestPond> forestPonds = new List<ForestPond>();

        private void AddForestPond(ForestGenerator forest, Vector3 origin, float reach)
        {
            AddPond(forest.transform.Find("ForestRewrite Lake Water"), origin, reach);
            AddPond(forest.transform.Find("Redwoods Hollow/Fishing pond"), origin, reach);
        }

        private void AddPond(Transform water, Vector3 origin, float reach)
        {
            // Both forest triggers use an upper ring that matches the
            // visible shoreline, including any changes to the pond's location or size.

            if (water == null || !water.gameObject.activeInHierarchy) return;
            var collider = water.GetComponent<MeshCollider>();
            if (collider == null || !collider.enabled || !collider.isTrigger) return;
            var bounds = collider.bounds;
            if (origin.x < bounds.min.x - reach || origin.x > bounds.max.x + reach ||
                origin.z < bounds.min.z - reach || origin.z > bounds.max.z + reach) return;
            var mesh = collider.sharedMesh;
            if (mesh == null || !mesh.isReadable) return;

            var shore = new List<Vector2>();
            float top = mesh.bounds.max.y;
            foreach (var vertex in mesh.vertices)
            {
                if (Mathf.Abs(vertex.y - top) > 0.001f) continue;
                var point = water.TransformPoint(vertex);
                shore.Add(new Vector2(point.x, point.z));
            }
            if (shore.Count >= 3)
                forestPonds.Add(new ForestPond(shore.ToArray(), water.TransformPoint(Vector3.up * top).y));
        }

        private bool TryForestPondContact(Vector3 from, Vector3 to, out float earliest, out float height)
        {
            earliest = 2f;
            height = 0f;
            foreach (var pond in forestPonds)
            {
                if (!pond.TryContact(from, to, out var entry) || entry >= earliest) continue;
                earliest = entry;
                height = pond.Height;
            }
            return earliest <= 1f;
        }

        private struct ForestPond
        {
            private readonly Vector2[] shore;
            private readonly float winding;
            internal readonly float Height;

            internal ForestPond(Vector2[] shore, float height)
            {
                this.shore = shore;
                Height = height;
                float area = 0f;
                for (int i = 1; i + 1 < shore.Length; i++)
                    area += Cross(shore[i] - shore[0], shore[i + 1] - shore[0]);
                winding = area < 0f ? -1f : 1f;
            }

            internal bool TryContact(Vector3 from, Vector3 to, out float entry)
            {
                entry = 0f;
                float exit = 1f;
                if (!ClipSurface(Height - from.y, Height - to.y, ref entry, ref exit)) return false;
                var start = new Vector2(from.x, from.z);
                var end = new Vector2(to.x, to.z);
                for (int i = 0; i < shore.Length; i++)
                {
                    var edge = shore[(i + 1) % shore.Length] - shore[i];
                    if (!Clip(winding * Cross(edge, start - shore[i]), winding * Cross(edge, end - shore[i]),
                              ref entry, ref exit)) return false;
                }
                return true;
            }

            private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
        }
    }
}
