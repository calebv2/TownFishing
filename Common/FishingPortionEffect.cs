using Alta.Alchemy;
using Alta.StatSystem;
using UnityEngine;

namespace TownFishing
{
    // Stock fullness normally replicates only at a whole-unit boundary.
    // Fish portions can also affect the next bite's acceptance between those boundaries.
    internal sealed class FishingPortionEffect : StatChangeEffect
    {
        internal static FishingPortionEffect From(StatChangeEffect source)
        {
            var effect = ScriptableObject.CreateInstance<FishingPortionEffect>();
            effect.name = source.name;
            effect.effectGlyph = source.effectGlyph;
            FishingNative.Set(effect, "statToAffect", source.StatToAffect);
            var hash = FishingNative.Field(source.GetType(), "hash");
            hash.SetValue(effect, hash.GetValue(source));
            return effect;
        }

        protected override void ModifyStat(Stat stat, float strength)
        {
            float before = stat.Value;
            base.ModifyStat(stat, strength);
            if (stat.Value != before && !stat.Definition.CheckSerialize(before, stat.Value))
                stat.ForceServerUpdate();
        }
    }
}
