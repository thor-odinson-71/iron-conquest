using System;
using System.Collections.Generic;

namespace IronConquest.Core
{
    // Pure policy for the AI. Scores are heuristic, not simulated dice probabilities.
    public sealed class ContinentOpportunity
    {
        public int Key, Owned, Total, EnemyArmies, ReachableTargets, FrontArmies, Bonus, MissionPriority, ExternalBorders;
    }

    public static class StrategicPolicy
    {
        public static int GoalScore(ContinentOpportunity c)
        {
            if (c.Total <= 0 || c.Owned >= c.Total || c.ReachableTargets <= 0)
                return int.MinValue;

            return 100 * c.Owned / c.Total
                + 14 * c.Bonus + c.MissionPriority
                + 3 * Math.Min(24, c.FrontArmies)
                + 4 * Math.Min(4, c.ReachableTargets)
                - 14 * (c.Total - c.Owned)
                - 4 * c.EnemyArmies
                - 8 * Math.Max(0, c.ExternalBorders - 1);
        }

        public static int? ChooseGoal(IEnumerable<ContinentOpportunity> candidates, int? previous, int switchMargin, Func<ContinentOpportunity, int> scoreGoal = null)
        {
            int? best = null;
            int bestScore = int.MinValue, previousScore = int.MinValue;
            foreach (var c in candidates)
            {
                int score = scoreGoal == null ? GoalScore(c) : scoreGoal(c);
                if (score == int.MinValue)
                    continue;
                if (score > bestScore || (score == bestScore && c.Key < best.GetValueOrDefault()))
                {
                    best = c.Key;
                    bestScore = score;
                }
                if (c.Key == previous)
                    previousScore = score;
            }

            return previousScore != int.MinValue && bestScore - previousScore <= Math.Max(0, switchMargin)
                ? previous : best;
        }

        public static int OpponentPressure(int ownTerritories, int ownArmies, int enemyTerritories, int enemyArmies)
        {
            int territoryLead = enemyTerritories - ownTerritories;
            int armyLead = enemyArmies - ownArmies;
            if (territoryLead < 3 && (armyLead < 10 || (long)enemyArmies * 4 < (long)ownArmies * 5))
                return 0;
            return 5 * Math.Max(0, territoryLead) + Math.Max(0, armyLead);
        }

        public static int DesiredGarrison(int strongestThreat, bool protectsBonus, int missionMinimum, bool hard)
        {
            int threat = Math.Max(0, strongestThreat);
            int desired = threat == 0 ? 1 : 2 + threat / (protectsBonus ? 2 : 3);
            return Math.Max(Math.Max(1, missionMinimum), Math.Min(hard ? 12 : 8, desired));
        }

        // A desired defensive garrison is not an absolute attack prohibition.
        // The mission minimum remains protected. Valuable continent bonuses retain extra cover.
        public static int OperationalReserve(int desired, int missionMinimum, bool protectsBonus, bool needsCard)
        {
            int reserve = protectsBonus
                ? (needsCard ? (desired + 1) / 2 : (2 * desired + 2) / 3)
                : (!needsCard && desired >= 6 ? 2 : 1);
            return Math.Max(Math.Max(1, missionMinimum), reserve);
        }

        public static double MinimumAttackChance(bool focused, bool hard, bool needsCard)
        {
            if (needsCard)
                return hard ? 0.58 : 0.63;
            if (focused)
                return hard ? 0.58 : 0.67;
            return hard ? 0.70 : 0.72;
        }

        public static bool CanAttack(int sourceArmies, int defenderArmies, int reserve, bool focused, bool hard,
            bool needsCard = false)
        {
            int available = sourceArmies - Math.Max(1, reserve);
            if (available < 2)
                return false; // no desperate one-army attack
            return CombatOdds.ConquestChance(available, Math.Max(1, defenderArmies))
                >= MinimumAttackChance(focused, hard, needsCard);
        }

        // Target a reliable first conquest, not an entire wall of defensive stacks.
        // Search a bounded amount of additional strength; difficult targets remain
        // candidates for the normal strategic planner, not the card preparation.
        public static int CardPreparationNeeded(int armies, int defenders, int reserve)
        {
            int available = Math.Max(0, armies - Math.Max(1, reserve));
            int d = Math.Max(1, defenders);
            if (available >= 2 && CombatOdds.ConquestChance(available, d) >= 0.85)
                return 0;
            for (int extra = 1; extra <= 8; extra++)
            {
                int committed = armies + extra - Math.Max(1, reserve);
                if (committed >= 2 && CombatOdds.ConquestChance(committed, d) >= 0.85)
                    return extra;
            }
            return int.MaxValue;
        }

        public static int CardPreparationRank(int needed, int defenders, int targetValue)
        {
            if (needed == int.MaxValue)
                return int.MinValue;
            return 500 - 80 * needed - 14 * Math.Min(20, Math.Max(1, defenders))
                + Math.Min(45, Math.Max(0, targetValue) / 4);
        }

        public static int PlacementScore(int currentArmies, int desiredReserve, int offensiveDemand, int priority)
        {
            int deficit = Math.Max(0, desiredReserve - currentArmies);
            int offensiveDeficit = Math.Max(0, offensiveDemand - Math.Max(0, currentArmies - desiredReserve));
            return 42 * Math.Min(6, deficit) + 52 * Math.Min(8, offensiveDeficit)
                + (offensiveDeficit > 0 || deficit > 0 ? priority : priority / 4)
                - Math.Max(0, currentArmies - desiredReserve - offensiveDemand) * 12;
        }

        public static int AttackScore(int sourceArmies, int defenderArmies, int reserve, bool focused,
            bool hard, int targetValue, bool needsCard, int failedAttackPenalty)
        {
            if (!CanAttack(sourceArmies, defenderArmies, reserve, focused, hard, needsCard))
                return int.MinValue;

            int defenders = Math.Max(1, defenderArmies);
            int available = sourceArmies - Math.Max(1, reserve);
            double chance = CombatOdds.ConquestChance(available, defenders);
            return EligibleAttackScore(defenders, chance, targetValue, needsCard, failedAttackPenalty);
        }

        internal static int EligibleAttackScore(int defenders, double chance, int targetValue,
            bool needsCard, int failedAttackPenalty)
        {
            // Before the card, prefer low-cost, high-probability conquests; after it,
            // prioritize the strategic objective and keep attacking when worthwhile.
            if (needsCard)
                return 100 + (int)(180 * chance) - 12 * Math.Min(20, defenders)
                    + Math.Min(45, Math.Max(0, targetValue) / 3) - failedAttackPenalty;

            return 15 + (int)(90 * chance) + targetValue
                - 4 * Math.Min(15, defenders) - failedAttackPenalty;
        }

        public static int RegroupScore(int sourceArmies, int sourceReserve, int sourceDemand,
            int targetArmies, int targetReserve, int targetDemand, int targetPriority,
            int sourceDistance, int targetDistance, out int move)
        {
            int surplus = Math.Max(0, sourceArmies - Math.Max(1, sourceReserve));
            int need = Math.Max(0, targetReserve - targetArmies);
            int defenseMove = Math.Min(surplus, need);
            int defenseScore = 80 * defenseMove;

            int mobileSurplus = Math.Max(0, surplus - sourceDemand);
            int advanceMove = 0;
            if (targetDistance < sourceDistance)
                advanceMove = targetDistance == 0
                    ? Math.Min(mobileSurplus, Math.Max(0, targetReserve + targetDemand - targetArmies))
                    : mobileSurplus;

            int advanceScore = 12 * advanceMove + (advanceMove > 0 ? targetPriority / 3 : 0);
            move = defenseScore > advanceScore ? defenseMove : advanceMove;
            return Math.Max(defenseScore, advanceScore);
        }

        // Deficit cost is piecewise linear; the optimal interval lies between the two
        // garrison requirements. Break ties in favor of the chosen operational front.
        public static int ChooseConquestMove(int total, int min, int max, int sourceNeed, int targetNeed, bool preferTarget)
        {
            if (max < min)
                return min;
            int sourceLimit = total - sourceNeed;
            int preferred = preferTarget ? Math.Max(sourceLimit, targetNeed) : Math.Min(sourceLimit, targetNeed);
            return Math.Max(min, Math.Min(max, preferred));
        }
    }
}
