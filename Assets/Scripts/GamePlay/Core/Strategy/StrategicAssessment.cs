using System;
using System.Collections.Generic;
using System.Linq;
using IronConquest.Core.Simulation;

namespace IronConquest.Core.Strategy
{

    // A shared, live strategic assessment for all planners. Only public board state and the
    // acting player's own mission are used. Focus survives successive turns, not save files.
    internal sealed class StrategicAssessment
    {
        private readonly PersonalityProfile personality;
        private readonly PersonalityBehavior behavior;
        public StrategicAssessment(PersonalityProfile personality = null, PersonalityBehavior behavior = null)
        {
            this.personality = personality;
            this.behavior = behavior ?? PersonalityBehavior.For(personality, PersonalityVariant.Reference);
        }
        private StrategyView view;
        private readonly Dictionary<string, int> goals = new();
        private readonly Dictionary<int, ContinentOpportunity> opportunities = new();
        private readonly Dictionary<int, string> controllers = new();
        private readonly Dictionary<StrategyTerritory, int> frontDistances = new();
        private readonly Dictionary<string, (int Territories, int Armies)> standings = new();
        private readonly List<StrategyTerritory> territories = new();
        private string player;
        private int? focus;
        private string leadingOpponent;
        private StrategyTerritory cardPreparationSource;

        public void ResetGoals() => goals.Clear();

        public void Refresh(StrategyView acting, bool remember = true, bool prepareCard = false)
        {
            view = acting;
            player = view.PlayerId;
            territories.Clear();
            territories.AddRange(view.Territories);
            opportunities.Clear();
            controllers.Clear();
            frontDistances.Clear();
            focus = null;
            leadingOpponent = null;
            cardPreparationSource = null;
            standings.Clear();

            var reachable = new HashSet<StrategyTerritory>();
            foreach (StrategyTerritory t in territories)
            {
                if (!opportunities.TryGetValue(t.continentEnum, out var c))
                {
                    c = new ContinentOpportunity { Key = (int)t.continentEnum };
                    opportunities.Add(t.continentEnum, c);
                    controllers[t.continentEnum] = t.owner;
                }
                if (controllers[t.continentEnum] != t.owner)
                    controllers[t.continentEnum] = null;

                c.Total++;
                if (t.owner != null)
                {
                    standings.TryGetValue(t.owner, out var standing);
                    standings[t.owner] = (standing.Territories + 1, standing.Armies + Math.Max(0, t.armyCount));
                }
                if (t.owner == player)
                    c.Owned++;
                else
                    c.EnemyArmies += Math.Max(1, t.armyCount);

                foreach (StrategyTerritory n in Neighbors(t))
                {
                    if (n.continentEnum != t.continentEnum)
                    {
                        c.ExternalBorders++;
                        break;
                    }
                }

                if (t.owner != player)
                    continue;

                foreach (StrategyTerritory n in Neighbors(t))
                    if (n.owner != player)
                        reachable.Add(n);
            }

            foreach (StrategyTerritory n in reachable)
                opportunities[n.continentEnum].ReachableTargets++;

            foreach (StrategyTerritory t in territories)
            {
                if (t.owner != player)
                    continue;
                var counted = new HashSet<int>();
                foreach (StrategyTerritory n in Neighbors(t))
                    if (n.owner != player && counted.Add(n.continentEnum))
                        opportunities[n.continentEnum].FrontArmies += Math.Max(0, t.armyCount - 1);
            }

            foreach (var bonus in view.ContinentBonuses)
                if (opportunities.TryGetValue(bonus.Key, out var c))
                    c.Bonus += bonus.Value;

            ApplyMissionPriorities();
            FindLeadingOpponent();
            int? previous = remember && goals.TryGetValue(player, out int goal) ? goal : (int?)null;
            focus = StrategicPolicy.ChooseGoal(opportunities.Values, previous,
                PersonalityPolicy.SwitchMargin(IsHard ? 28 : 18, personality),
                personality == null ? (Func<ContinentOpportunity, int>)null : c =>
                {
                    int score = PersonalityPolicy.GoalScore(c, personality);
                    return score == int.MinValue ? score : score + behavior.GoalAdjustment(c);
                });
            if (remember)
            {
                if (focus.HasValue)
                    goals[player] = focus.Value;
                else
                    goals.Remove(player);
            }
            BuildFrontDistances();
            if (prepareCard && NeedsCard)
                FindCardPreparation();
        }

        private bool IsHard => view.IsHard;
        public bool NeedsCard => !view.EarnedCardThisTurn && view.OwnHand.Count < MatchEconomyRules.MaxBonusCards;

        private void ApplyMissionPriorities()
        {
            var mission = view.OwnMission;
            if (mission?.Kind == SimulationMissionKind.DestroyPlayer)
            {
                if (mission.TargetPlayerId != null && mission.TargetPlayerId != player)
                    foreach (var t in territories)
                        if (t.owner == mission.TargetPlayerId)
                        {
                            var c = opportunities[t.continentEnum];
                            c.MissionPriority = Math.Min(100, c.MissionPriority + 25);
                        }
                return;
            }
            if (mission?.Kind != SimulationMissionKind.Continents)
                return;
            var required = new HashSet<int>(mission.Continents.Select(view.ContinentKey));
            int additionalOwned = 0;
            foreach (var pair in opportunities)
                if (!required.Contains(pair.Key) && pair.Value.Owned == pair.Value.Total)
                    additionalOwned++;

            foreach (var pair in opportunities)
            {
                if (required.Contains(pair.Key))
                    pair.Value.MissionPriority = 125;
                else if (mission.AdditionalContinents > additionalOwned)
                    pair.Value.MissionPriority = 48;
            }
        }

        private void FindLeadingOpponent()
        {
            standings.TryGetValue(player, out var own);
            int bestPressure = 0;
            foreach (var pair in standings)
            {
                if (pair.Key == player)
                    continue;
                int pressure = StrategicPolicy.OpponentPressure(own.Territories, own.Armies,
                    pair.Value.Territories, pair.Value.Armies);
                if (pressure > bestPressure)
                {
                    bestPressure = pressure;
                    leadingOpponent = pair.Key;
                }
            }
        }

        public IEnumerable<StrategyTerritory> Neighbors(StrategyTerritory t)
        {
            if (t.neighbors == null)
                yield break;
            foreach (string id in t.neighbors)
            {
                StrategyTerritory n = view.GetTerritory(id);
                if (n != null)
                    yield return n;
            }
        }

        public bool IsFront(StrategyTerritory t)
        {
            foreach (var n in Neighbors(t))
                if (n.owner != player)
                    return true;
            return false;
        }

        internal int? CurrentGoal => focus;

        public bool Focused(StrategyTerritory t) => focus == (int)t.continentEnum;

        public int BonusAtRisk(StrategyTerritory t)
            => controllers.TryGetValue(t.continentEnum, out var owner) && owner != null && owner != player
                ? opportunities[t.continentEnum].Bonus : 0;

        private int MissionMinimum()
            => view.OwnMission?.Kind == SimulationMissionKind.Territories
                ? Math.Max(1, view.OwnMission.MinimumArmies) : 1;

        public int Reserve(StrategyTerritory t, StrategyTerritory excluded = null, bool applyConsolidation = true)
        {
            int strongest = 0;
            foreach (var n in Neighbors(t))
                if (n != excluded && n.owner != player)
                    strongest = Math.Max(strongest, n.armyCount);
            int baseline = StrategicPolicy.DesiredGarrison(strongest, ProtectsBonus(t), MissionMinimum(), IsHard);
            return PersonalityPolicy.Garrison(baseline, strongest, MissionMinimum(), personality)
                + (applyConsolidation ? behavior.GarrisonAdjustment(ProtectsBonus(t), strongest) : 0);
        }

        private bool ProtectsBonus(StrategyTerritory t)
            => controllers.TryGetValue(t.continentEnum, out var owner)
               && owner == player && opportunities[t.continentEnum].Bonus > 0;

        public int AttackReserve(StrategyTerritory t, StrategyTerritory excluded, bool needsCard)
        {
            int desired = Reserve(t, excluded, applyConsolidation: !needsCard);
            int baseline = StrategicPolicy.OperationalReserve(desired, MissionMinimum(), ProtectsBonus(t), needsCard);
            int reserve = PersonalityPolicy.OperationalReserve(baseline, desired, MissionMinimum(), ProtectsBonus(t), needsCard, personality);
            if (behavior.Consolidation == 0) return reserve;
            bool threatened = Neighbors(t).Any(n => n != excluded && n.owner != player);
            return behavior.ReserveAdjustment(reserve, desired, ProtectsBonus(t), needsCard, threatened);
        }

        private void FindCardPreparation()
        {
            int best = int.MinValue;
            foreach (StrategyTerritory source in territories)
            {
                if (source.owner != player) continue;
                foreach (StrategyTerritory target in Neighbors(source))
                {
                    if (target.owner == player) continue;
                    int needed = StrategicPolicy.CardPreparationNeeded(source.armyCount, target.armyCount,
                        AttackReserve(source, target, true));
                    // An already reliable attack means no special placement is needed.
                    if (needed == 0)
                    {
                        cardPreparationSource = null;
                        return;
                    }
                    int rank = StrategicPolicy.CardPreparationRank(needed, target.armyCount, TargetValue(target));
                    if (rank > best)
                    {
                        best = rank;
                        cardPreparationSource = source;
                    }
                }
            }
        }

        public int TargetValue(StrategyTerritory t)
        {
            var c = opportunities[t.continentEnum];
            int missing = c.Total - c.Owned;
            int value = Focused(t) ? 65 : 0;
            value += c.MissionPriority / 3;
            if (missing == 1)
                value += 65 + c.Bonus * 10;
            else if (missing == 2)
                value += 30 + c.Bonus * 5;

            value += BonusAtRisk(t) * (IsHard ? 24 : 14);
            if (leadingOpponent != null && t.owner == leadingOpponent)
                value += IsHard ? 25 : 10;
            if (view.OwnMission?.Kind == SimulationMissionKind.DestroyPlayer && t.owner == view.OwnMission.TargetPlayerId)
                value += 70;
            if (view.OwnMission?.Kind == SimulationMissionKind.Territories)
                value += 15;
            if (personality != null)
                value += PersonalityPolicy.TargetBonus(personality, Focused(t), missing, c.Bonus,
                    BonusAtRisk(t), leadingOpponent != null && t.owner == leadingOpponent,
                    Neighbors(t).Count(n => n.owner != player), t.armyCount);
            return value + behavior.TargetAdjustment(c.Owned, missing, c.Bonus, Focused(t));
        }

        private int OffensiveDemand(StrategyTerritory t, out int priority)
        {
            priority = 0;
            int demand = 0, best = int.MinValue;
            foreach (var n in Neighbors(t))
            {
                if (n.owner == player)
                    continue;
                int value = TargetValue(n);
                int needed = Math.Max(2, (3 * Math.Max(1, n.armyCount) + 1) / 2);
                int score = value - 5 * needed;
                if (score > best)
                {
                    best = score;
                    priority = Math.Min(150, value);
                    // Scale the requested mobile force to the actual opponent; large stacks need more troops.
                    demand = PersonalityPolicy.Demand(needed + (Focused(n) ? 4 : 1), personality);
                }
            }
            return demand;
        }

        public int PlacementScore(StrategyTerritory t)
        {
            int demand = OffensiveDemand(t, out int priority);
            // Prioritize completing one card-producing force before distributing normal reserves.
            // This is recalculated per army: once a reliable attack exists, the bonus disappears.
            int reserve = ProtectsBonus(t) ? Reserve(t) : AttackReserve(t, null, false);
            int score = StrategicPolicy.PlacementScore(t.armyCount, reserve, demand, priority);
            return t == cardPreparationSource ? score + 2000 : score;
        }

        private void BuildFrontDistances()
        {
            var queue = new Queue<StrategyTerritory>();
            foreach (var t in territories)
                if (t.owner == player && IsFront(t))
                {
                    frontDistances[t] = 0;
                    queue.Enqueue(t);
                }
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                foreach (var n in Neighbors(current))
                    if (n.owner == player && !frontDistances.ContainsKey(n))
                    {
                        frontDistances[n] = frontDistances[current] + 1;
                        queue.Enqueue(n);
                    }
            }
        }

        public int DistanceToFront(StrategyTerritory t)
            => frontDistances.TryGetValue(t, out int distance) ? distance : int.MaxValue;

        public int RegroupScore(StrategyTerritory source, StrategyTerritory target, out int move)
        {
            int targetDemand = OffensiveDemand(target, out int priority);
            int sourceDemand = OffensiveDemand(source, out _);
            int sourceReserve = ProtectsBonus(source) ? Reserve(source) : AttackReserve(source, null, false);
            int targetReserve = ProtectsBonus(target) ? Reserve(target) : AttackReserve(target, null, false);
            return StrategicPolicy.RegroupScore(source.armyCount, sourceReserve, sourceDemand,
                target.armyCount, targetReserve, targetDemand, priority,
                DistanceToFront(source), DistanceToFront(target), out move);
        }

        public int ConquestMove(StrategyTerritory source, StrategyTerritory target, int min, int max)
        {
            int sourceDemand = OffensiveDemand(source, out int sourcePriority);
            int targetDemand = OffensiveDemand(target, out int targetPriority);
            bool preferTarget = targetDemand > 0 && (sourceDemand == 0 || targetPriority >= sourcePriority);
            // Keep a useful mobile force together after conquest. Do not treat every
            // border's desired garrison as mandatory when exploiting a breakthrough.
            int sourceReserve = AttackReserve(source, null, false);
            int targetReserve = AttackReserve(target, null, false);
            int sourceNeed = sourceReserve + (preferTarget ? 0 : sourceDemand);
            int targetNeed = targetReserve + (preferTarget ? targetDemand : 0);
            return StrategicPolicy.ChooseConquestMove(source.armyCount, min, max, sourceNeed, targetNeed, preferTarget);
        }
    }
}
