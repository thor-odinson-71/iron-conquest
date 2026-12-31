using System;

namespace IronConquest.Core.Strategy
{
    // Trait translation, deliberately bounded. A null profile is the legacy V1 policy,
    // not a fifth character. The card-producing first conquest remains important to all.
    internal static class PersonalityPolicy
    {
        public static int GoalScore(ContinentOpportunity c, PersonalityProfile p)
        {
            int score = StrategicPolicy.GoalScore(c);
            if (p == null || score == int.MinValue) return score;
            return score
                + (p.Tactics - 5) * (c.Bonus * 2 + c.MissionPriority / 12)
                + (p.Expansion - 5) * Math.Min(4, c.ReachableTargets) * 2
                - (p.Defense - 5) * Math.Max(0, c.ExternalBorders - 1) * 3;
        }

        public static int SwitchMargin(int baseline, PersonalityProfile p)
            => p == null ? baseline : Math.Max(0, baseline + (p.Tactics - 5) * 3 - (p.Expansion - 5) * 2);

        public static int Garrison(int baseline, int threat, int missionMinimum, PersonalityProfile p)
        {
            if (p == null || threat <= 0) return baseline;
            int extra = baseline - missionMinimum;
            return Math.Max(missionMinimum, baseline + extra * (p.Defense - 5) / 10);
        }

        public static int OperationalReserve(int baseline, int desired, int missionMinimum, bool protectsBonus,
            bool needsCard, PersonalityProfile p)
        {
            if (p == null || needsCard || !protectsBonus) return baseline;
            return Math.Max(missionMinimum, Math.Min(desired, baseline + (p.Defense - 5) / 2));
        }

        public static int TargetBonus(PersonalityProfile p, bool focused, int missing, int bonus,
            int bonusAtRisk, bool leadingOpponent, int onwardEnemies, int defenders)
        {
            if (p == null) return 0;
            // Tactical characters prefer completing/interdicting bonuses or challenging the leader.
            // Expansionists prefer a weak target opening multiple further paths.
            int tactic = (focused ? 4 : 0) + (missing <= 2 ? bonus * 3 + 4 : 0)
                + 3 * bonusAtRisk + (leadingOpponent ? 5 : 0);
            int expansion = Math.Max(0, 5 - defenders) + 2 * Math.Min(4, onwardEnemies);
            return (p.Tactics - 5) * tactic + (p.Expansion - 5) * expansion;
        }

        public static int Demand(int baseline, PersonalityProfile p)
            => p == null || baseline == 0 ? baseline
                : Math.Max(2, baseline + baseline * (p.Aggression + p.Expansion - 10) / 30);

        public static double AttackChance(bool focused, bool hard, bool needsCard, PersonalityProfile p)
        {
            double baseline = StrategicPolicy.MinimumAttackChance(focused, hard, needsCard);
            if (p == null) return baseline;
            double adjustment = (5 - p.Risk) * (needsCard ? .0075 : .018);
            return Math.Max(.52, Math.Min(.82, baseline + adjustment));
        }

        public static int AttackScore(int source, int defenders, int reserve, bool focused, bool hard,
            int targetValue, bool needsCard, int failedPenalty, PersonalityProfile p)
        {
            if (p == null)
                return StrategicPolicy.AttackScore(source, defenders, reserve, focused, hard, targetValue, needsCard, failedPenalty);
            int available = source - Math.Max(1, reserve);
            if (available < 2) return int.MinValue;
            defenders = Math.Max(1, defenders);
            double chance = CombatOdds.ConquestChance(available, defenders);
            if (chance < AttackChance(focused, hard, needsCard, p)) return int.MinValue;
            // Preserve prioritization of the first conquest and penalize repeated failures.
            int score = StrategicPolicy.EligibleAttackScore(defenders, chance, targetValue, needsCard, failedPenalty);
            return score + (p.Aggression - 5) * (needsCard ? 2 : 8);
        }

        public static int AttackThreshold(bool hard, bool needsCard, PersonalityProfile p)
        {
            int baseline = hard ? 5 : 25;
            return p == null || needsCard ? baseline : baseline + (5 - p.Aggression) * 4;
        }
    }
}
