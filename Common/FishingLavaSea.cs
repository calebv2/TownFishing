using System;
using System.Reflection;
using UnityEngine;

namespace TownFishing
{
    // The lava sea of the Cinderdeep mod (the nether). Read by name, so either mod loads without the other:
    // no Cinderdeep, or a different one, means no lava fishing and nothing else changes.
    internal static class FishingLavaSea
    {
        private static bool looked;
        private static FieldInfo world;
        private static Func<Vector3, bool> inArea;
        private static Func<float, float, float> ground;

        internal static float Surface { get; private set; }

        private static bool Found()
        {
            if (looked) return ground != null;
            looked = true;
            try
            {
                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    var mod = assembly.GetType("Cinderdeep.CinderdeepMod", false);
                    if (mod == null) continue;
                    const BindingFlags any = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                    world = mod.GetField("World", any);
                    Surface = (float)mod.GetField("Lava", any).GetValue(null);
                    inArea = (Func<Vector3, bool>)Delegate.CreateDelegate(typeof(Func<Vector3, bool>), mod.GetMethod("InArea", any));
                    var height = assembly.GetType("Cinderdeep.Flats", true).GetMethod("Height", any);
                    if (world == null) throw new MissingFieldException("World");
                    ground = (Func<float, float, float>)Delegate.CreateDelegate(typeof(Func<float, float, float>), height);
                    Core.Log("FISHING_LAVA_FOUND Cinderdeep lava sea at y=" + Surface);
                    return true;
                }
            }
            catch (Exception ex)
            {
                ground = null;
                Core.Error("FISHING_LAVA_UNAVAILABLE This Cinderdeep version is not recognised: " + ex.GetBaseException().Message);
            }
            return false;
        }

        // Inside the built nether.
        internal static bool Contains(Vector3 point) =>
            Found() && world.GetValue(null) is GameObject built && built && inArea(point);

        // Open lava rather than an island, causeway or ramp. Columns and buildings stop the float by their colliders.
        internal static bool Open(float x, float z) => ground(x, z) < -.05f;

        // A float resting on the lava.
        internal static bool Floating(Vector3 point) => Found() && Mathf.Abs(point.y - Surface) < .6f && Contains(point);
    }

    internal sealed partial class FishingWater
    {
        // Set only for a line cast inside the nether.
        internal bool HasLava { get; private set; }

        private bool TryLavaContact(Vector3 from, Vector3 to, out float entry)
        {
            entry = 0f;
            float exit = 1f, surface = FishingLavaSea.Surface;
            if (!HasLava || !ClipSurface(surface - from.y, surface - to.y, ref entry, ref exit)) return false;
            var point = Vector3.Lerp(from, to, entry);
            return FishingLavaSea.Open(point.x, point.z);
        }
    }
}
