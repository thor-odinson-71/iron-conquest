using System;
using System.Collections.Generic;
using IronConquest.Core.Simulation;

namespace IronConquest.Core.Strategy
{
    // RS-02.3a strategic decision policy, shared by live game and headless simulation.
    public sealed class StrategicDecisionEngine : IAIStrategy
    {
        private readonly PersonalityProfile personality;
        private readonly StrategicAssessment assessment;
        private readonly PersonalityBehavior behavior;
        private readonly int decisionSeed;

        // Optional observation of the exact candidate scan, never consulted by policy.
        public bool CaptureDiagnostics { get; set; }
        public AttackObservation LastAttackObservation { get; private set; }

        public StrategicDecisionEngine() : this(null) { }
        public StrategicDecisionEngine(PersonalityProfile personality) : this(personality, PersonalityVariant.Reference, 0) { }
        public StrategicDecisionEngine(PersonalityProfile personality, PersonalityVariant variant, int decisionSeed)
        {
            this.personality = personality;
            this.decisionSeed = decisionSeed;
            behavior = PersonalityBehavior.For(personality, variant);
            assessment = new StrategicAssessment(personality, behavior);
        }

        private uint Context(StrategyView view, string action)
            => behavior.Variation == 0 ? 0u : DecisionVariation.Context(decisionSeed, view, action);
        private readonly AttackMemory memory = new();

        public void ResetMatch() { assessment.ResetGoals(); memory.Clear(); LastAttackObservation = default; }
        public void ResetTurn() => memory.Clear();
        public void RecordAttack(string playerId, string sourceId, string targetId, int attackerLosses, int defenderLosses)
            => memory.RecordRoll(playerId, sourceId, targetId, attackerLosses, defenderLosses);

        public string SelectPlacement(StrategyView view, bool initial)
        {
            assessment.Refresh(view, remember: !initial, prepareCard: !initial);
            string best = null;
            long bestScore = long.MinValue;
            uint context = Context(view, initial ? "initial" : "placement");
            foreach (var territory in view.Territories)
            {
                if (territory.owner != view.PlayerId) continue;
                long rank = DecisionVariation.Rank(assessment.PlacementScore(territory), context, behavior.Variation, territory.id);
                if (rank > bestScore) { best = territory.id; bestScore = rank; }
            }
            return best;
        }

        public StrategyMove SelectAttack(StrategyView view)
        {
            assessment.Refresh(view);
            StrategyMove best = null;
            bool needsCard = assessment.NeedsCard;
            int threshold = PersonalityPolicy.AttackThreshold(view.IsHard, needsCard, personality);
            uint context = Context(view, "attack");
            long bestRank = long.MinValue;
            int legal = 0, riskQualified = 0, eligible = 0, selectedAvailable = 0, selectedDefenders = 0;
            bool selectedFocused = false;
            foreach (var source in view.Territories)
            {
                if (source.owner != view.PlayerId || source.armyCount <= 1) continue;
                foreach (var target in assessment.Neighbors(source))
                {
                    if (target.owner == view.PlayerId) continue;
                    if (CaptureDiagnostics) legal++;
                    int reserve = assessment.AttackReserve(source, target, needsCard);
                    bool focused = assessment.Focused(target);
                    int score = PersonalityPolicy.AttackScore(source.armyCount, target.armyCount,
                        reserve, focused, view.IsHard, assessment.TargetValue(target), needsCard,
                        memory.GetPenalty(view.PlayerId, source.id, target.id), personality);
                    if (score == int.MinValue) continue;
                    if (CaptureDiagnostics) riskQualified++;
                    if (behavior.BreakthroughSafety > 0 && focused && !needsCard)
                        score += behavior.BreakthroughAdjustment(
                            CombatOdds.ConquestChance(source.armyCount - Math.Max(1, reserve), Math.Max(1, target.armyCount)),
                            focused, needsCard);
                    // Variation never makes a rejected attack eligible and never decides to pass.
                    if (score < threshold) continue;
                    if (CaptureDiagnostics) eligible++;
                    long rank = DecisionVariation.Rank(score, context, behavior.Variation, source.id, target.id);
                    if (rank > bestRank)
                    {
                        bestRank = rank;
                        best = new StrategyMove(source.id, target.id, 0, score);
                        if (CaptureDiagnostics)
                        {
                            selectedAvailable = source.armyCount - Math.Max(1, reserve);
                            selectedDefenders = Math.Max(1, target.armyCount);
                            selectedFocused = focused;
                        }
                    }
                }
            }
            if (CaptureDiagnostics)
            {
                int chance = best == null ? 0 : (int)Math.Round(
                    10000 * CombatOdds.ConquestChance(selectedAvailable, selectedDefenders));
                LastAttackObservation = new AttackObservation(legal, riskQualified, eligible, best != null,
                    chance, selectedFocused, assessment.CurrentGoal, view.EarnedCardThisTurn);
            }
            return best;
        }

        public StrategyMove SelectRegroup(StrategyView view)
        {
            assessment.Refresh(view);
            StrategyMove best = null;
            uint context = Context(view, "regroup");
            long bestRank = long.MinValue;
            foreach (var source in view.Territories)
            {
                if (source.owner != view.PlayerId || source.armyCount <= 1) continue;
                foreach (var target in assessment.Neighbors(source))
                {
                    if (target.owner != view.PlayerId) continue;
                    int score = assessment.RegroupScore(source, target, out int move);
                    if (move <= 0 || score <= 0) continue;
                    long rank = DecisionVariation.Rank(score, context, behavior.Variation, source.id, target.id);
                    if (rank > bestRank)
                    {
                        bestRank = rank;
                        best = new StrategyMove(source.id, target.id, move, score);
                    }
                }
            }
            return best;
        }

        public int SelectOccupation(StrategyView view, string source, string target, int min, int max)
        {
            assessment.Refresh(view);
            return assessment.ConquestMove(view.GetTerritory(source), view.GetTerritory(target), min, max);
        }

        public IReadOnlyList<int> SelectTrade(StrategyView view)
        {
            var hand = view.OwnHand;
            for (int a = 0; a < hand.Count - 2; a++)
            for (int b = a + 1; b < hand.Count - 1; b++)
            for (int c = b + 1; c < hand.Count; c++)
                if (CardSetRules.IsValid(new[] { hand[a], hand[b], hand[c] }, SimulationCardType.Wildcard))
                    return new[] { a, b, c };
            return Array.Empty<int>();
        }
    }
}
