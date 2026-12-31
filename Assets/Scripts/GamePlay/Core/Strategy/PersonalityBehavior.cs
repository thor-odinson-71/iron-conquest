using System;

namespace IronConquest.Core.Strategy
{
    // Reference = measured RS-02.5a behavior. Balanced = targeted changes only.
    // Adaptive = balanced plus bounded, seeded variation in candidate ranking.
    public enum PersonalityVariant { Reference, Balanced, Adaptive }

    public sealed class PersonalityBehavior
    {
        public PersonalityVariant Variant { get; }
        public int Consolidation { get; }
        public int Completion { get; }
        public int Focus { get; }
        public int BreakthroughSafety { get; }
        public int Variation { get; }

        private PersonalityBehavior(PersonalityVariant variant, int consolidation, int completion,
            int focus, int breakthroughSafety, int variation)
        {
            Variant = variant; Consolidation = consolidation; Completion = completion;
            Focus = focus; BreakthroughSafety = breakthroughSafety; Variation = variation;
        }

        public static PersonalityBehavior For(PersonalityProfile profile, PersonalityVariant variant)
        {
            if (variant != PersonalityVariant.Reference && variant != PersonalityVariant.Balanced &&
                variant != PersonalityVariant.Adaptive)
                throw new ArgumentOutOfRangeException(nameof(variant));
            if (profile == null || variant == PersonalityVariant.Reference)
                return new PersonalityBehavior(PersonalityVariant.Reference, 0, 0, 0, 0, 0);
            int variation = variant == PersonalityVariant.Adaptive ? 12 : 0;
            switch (profile.Id)
            {
                case "genghis": return new PersonalityBehavior(variant, 2, 6, 0, 0, variation);
                case "napoleon": return new PersonalityBehavior(variant, 1, 18, 8, 0, variation);
                case "alexander": return new PersonalityBehavior(variant, 1, 8, 22, 36, variation);
                default: return new PersonalityBehavior(variant, 0, 0, 0, 0, variation);
            }
        }

        internal int GoalAdjustment(ContinentOpportunity c)
            => c.Owned > 0 && c.Total - c.Owned <= 2 && c.Bonus > 0
                ? Completion * (3 - (c.Total - c.Owned)) : 0;

        internal int TargetAdjustment(int owned, int missing, int bonus, bool focused)
            => (owned > 0 && missing > 0 && missing <= 2 && bonus > 0 ? Completion * (3 - missing) : 0)
                + (focused ? Focus : 0);

        // Only threatened, bonus-producing friendly borders; do not obstruct the first card.
        internal int GarrisonAdjustment(bool protectsBonus, int threat)
            => protectsBonus && threat > 0 ? Consolidation : 0;

        internal int ReserveAdjustment(int reserve, int desired, bool protectsBonus, bool needsCard, bool threatened)
            => protectsBonus && threatened && !needsCard && Consolidation > 0
                ? Math.Min(desired, reserve + Consolidation) : reserve;

        internal int BreakthroughAdjustment(double chance, bool focused, bool needsCard)
            => focused && !needsCard && BreakthroughSafety > 0
                ? (int)((chance - .65) * BreakthroughSafety) : 0;
    }
}
