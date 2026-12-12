using System;
using Alta;
using Alta.Alchemy;
using Alta.StatSystem;
using UnityEngine;

namespace TownFishing
{
    internal static class FishingMeal
    {
        private static StatChangeEffect feed;
        private static StatChangeEffect nourish;
        private static FishingPortionEffect smallNourishment;
        private static IndirectStatModifierDefinition[] speed;
        private static IndirectStatModifierDefinition[] damage;

        internal static void Prepare()
        {
            feed = HashedGeneralValue<EffectDefinition>.Get(3280u) as StatChangeEffect;
            nourish = HashedGeneralValue<EffectDefinition>.Get(20046u) as StatChangeEffect;
            if (!feed || !nourish)
                throw new InvalidOperationException("Native Feed or Nourish effect missing.");
            feed = FishingPortionEffect.From(feed);
            smallNourishment = FishingPortionEffect.From(nourish);
            speed = PrepareTimedBonus(6764u, "Swiftfin speed");
            damage = PrepareTimedBonus(654u, "Copperfin strength");
        }

        // Raw slice, raw whole, cooked slice, cooked whole.
        private static readonly uint[] BonusSeconds = { 15u, 65u, 35u, 150u };
        private static readonly float[] BonusStrength = { .25f, .50f, .45f, .90f };

        private static IndirectStatModifierDefinition[] PrepareTimedBonus(uint hash, string effectName)
        {
            var source = HashedGeneralValue<EffectDefinition>.Get(hash) as IndirectStatModifierDefinition;
            if (!source || !source.TargetStat)
                throw new InvalidOperationException("Native effect unavailable for " + effectName);

            var effects = new IndirectStatModifierDefinition[BonusSeconds.Length];
            for (int i = 0; i < effects.Length; i++)
            {
                var effect = UnityEngine.Object.Instantiate(source);
                effect.name = effectName;
                FishingNative.Set(effect, "duration", BonusSeconds[i]);
                effects[i] = effect;
            }
            return effects;
        }

        internal static EffectDefinitionApplication[] Effects(string species, bool cooked, bool sliced)
        {
            float meal;
            switch (species)
            {
                case "Copperfin": meal = .34f; break;
                case "Cavefin": meal = .39f; break;
                case "RiverPerch":
                case "MoonTrout": meal = .24f; break;
                case "Swiftfin": meal = .20f; break;
                default: throw new ArgumentException("Unknown fish " + species);
            }
            float food = meal * FishingFoodValues.Nourishment(cooked, sliced);
            // Native cooked venison supplies 3 fullness for .5 nourishment.
            var fullness = new EffectDefinitionApplication(feed, food * 6f);
            var hunger = new EffectDefinitionApplication(nourish, food);
            float dose = FishingFoodValues.Buff(cooked, sliced);
            if (species == "MoonTrout")
            {
                int seconds = cooked ? (sliced ? 20 : 75) : (sliced ? 12 : 35);
                return new[] { fullness, hunger, new EffectDefinitionApplication(sliced ? smallNourishment : nourish, .80f * dose, seconds) };
            }
            if (species == "Swiftfin" || species == "Copperfin")
            {
                int variant = (cooked ? 2 : 0) + (sliced ? 0 : 1);
                var bonus = species == "Swiftfin" ? speed[variant] : damage[variant];
                return new[] { fullness, hunger, new EffectDefinitionApplication(bonus, BonusStrength[variant]) };
            }
            return new[] { fullness, hunger };
        }
    }
}
