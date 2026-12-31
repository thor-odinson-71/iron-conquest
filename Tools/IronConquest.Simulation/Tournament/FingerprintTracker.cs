using IronConquest.Core.Strategy;

namespace IronConquest.SimulationLab;

// Every metric preserves its numerator and denominator; empty samples are missing, not zero.
internal enum FingerprintMetric
{
    AttackWhenLegal, RiskQualifiedCandidates, EligibleCandidates, FirstDecisionAttack,
    AttackRoundsPerPhase, AfterCardAttackWhenLegal, AttackRoundsPerCardPhase,
    MeanSelectedConquestChance, SelectedBelow75Percent, FocusedAttack,
    GoalPresent, GoalChanged, UnfinishedGoalChanged, BonusBorderPlacement, FrontPlacement,
    TerritoryRetention, BonusContinentRetention,
    FrontArmyShareBeforeRegroup, LargestStackShareBeforeRegroup, Regroup,
    RegroupTowardFront, FirstAttackAfterTerritoryLoss, FirstAttackWithoutTerritoryLoss
}
internal sealed record FingerprintSample(string Window, FingerprintMetric Metric, long Numerator, long Denominator);

internal sealed class FingerprintTracker
{
    private static readonly FingerprintMetric[] Metrics = Enum.GetValues<FingerprintMetric>();
    private readonly long[,] numerators = new long[2, Metrics.Length];
    private readonly long[,] denominators = new long[2, Metrics.Length];
    private int turn;
    private bool firstAttack, firstCardAttack;
    private int? previousGoal;
    private HashSet<string> previousOwned;
    private HashSet<int> previousBonuses;
    private HashSet<string> placementFronts, placementBonusBorders;

    public void BeginTurn()
    {
        turn++;
        firstAttack = true;
        firstCardAttack = true;
        placementFronts = null;
        placementBonusBorders = null;
    }

    private void Add(FingerprintMetric metric, long numerator, long denominator)
    {
        if (turn < 1) return;
        int i = (int)metric;
        numerators[0,i] += numerator; denominators[0,i] += denominator;
        if (turn <= 5)
        {
            numerators[1,i] += numerator; denominators[1,i] += denominator;
        }
    }

    private void Flag(FingerprintMetric metric, bool value) => Add(metric, value ? 1 : 0, 1);

    public void Attack(StrategyView view, AttackObservation observation)
    {
        var o = observation;
        if (firstAttack)
        {
            // Previous own regroup position has the same ownership as the previous turn end.
            // Comparing IDs (not just counts) also detects exchanged territories.
            var owned = view.Territories.Where(t=>t.owner==view.PlayerId).Select(t=>t.id).ToHashSet();
            if (previousOwned != null)
            {
                bool lostTerritory = previousOwned.Except(owned).Any();
                Flag(lostTerritory ? FingerprintMetric.FirstAttackAfterTerritoryLoss :
                    FingerprintMetric.FirstAttackWithoutTerritoryLoss, o.Selected);
                Add(FingerprintMetric.TerritoryRetention, previousOwned.Count(owned.Contains), previousOwned.Count);
            }
            if (previousBonuses != null)
            {
                var bonuses = OwnedBonuses(view);
                Add(FingerprintMetric.BonusContinentRetention, previousBonuses.Count(bonuses.Contains), previousBonuses.Count);
            }
            Flag(FingerprintMetric.FirstDecisionAttack, o.Selected);
            Add(FingerprintMetric.AttackRoundsPerPhase, 0, 1);
            firstAttack = false;
        }
        if (o.LegalCandidates > 0)
        {
            Flag(FingerprintMetric.AttackWhenLegal, o.Selected);
            Add(FingerprintMetric.RiskQualifiedCandidates, o.RiskQualifiedCandidates, o.LegalCandidates);
            Add(FingerprintMetric.EligibleCandidates, o.EligibleCandidates, o.LegalCandidates);
            if (o.HasCard) Flag(FingerprintMetric.AfterCardAttackWhenLegal, o.Selected);
        }
        if (o.HasCard && firstCardAttack)
        {
            Add(FingerprintMetric.AttackRoundsPerCardPhase, 0, 1);
            firstCardAttack = false;
        }
        Flag(FingerprintMetric.GoalPresent, o.Goal.HasValue);
        if (previousGoal.HasValue && o.Goal.HasValue)
        {
            bool changed = previousGoal.Value != o.Goal.Value;
            Flag(FingerprintMetric.GoalChanged, changed);
            if (view.Territories.Any(t=>t.continentEnum==previousGoal.Value && t.owner!=view.PlayerId))
                Flag(FingerprintMetric.UnfinishedGoalChanged, changed);
        }
        previousGoal = o.Goal;
        if (o.Selected)
        {
            Add(FingerprintMetric.AttackRoundsPerPhase, 1, 0);
            if (o.HasCard) Add(FingerprintMetric.AttackRoundsPerCardPhase, 1, 0);
            Add(FingerprintMetric.MeanSelectedConquestChance, o.SelectedChanceBasisPoints, 1);
            Flag(FingerprintMetric.SelectedBelow75Percent, o.SelectedChanceBasisPoints < 7500);
            if (o.Goal.HasValue) Flag(FingerprintMetric.FocusedAttack, o.SelectedFocused);
        }
    }

    private static bool Front(StrategyView view, StrategyTerritory t)
        => t != null && t.neighbors.Any(id => view.GetTerritory(id) is StrategyTerritory neighbor && neighbor.owner != view.PlayerId);

    private static HashSet<int> OwnedBonuses(StrategyView view)
        => view.Territories.GroupBy(t=>t.continentEnum)
            .Where(g=>view.ContinentBonuses.TryGetValue(g.Key,out int bonus) && bonus>0 &&
                g.All(t=>t.owner==view.PlayerId)).Select(g=>g.Key).ToHashSet();

    public void Placement(StrategyView view, string chosen, bool initial)
    {
        if (initial || chosen == null) return;
        // Ownership cannot change during placement: cache classifications once per own turn.
        if (placementFronts == null)
        {
            var bonuses = OwnedBonuses(view);
            var fronts = view.Territories.Where(t=>t.owner==view.PlayerId && Front(view,t)).ToArray();
            placementFronts = fronts.Select(t=>t.id).ToHashSet();
            placementBonusBorders = fronts.Where(t=>bonuses.Contains(t.continentEnum)).Select(t=>t.id).ToHashSet();
        }
        Flag(FingerprintMetric.FrontPlacement, placementFronts.Contains(chosen));
        if (placementBonusBorders.Count>0)
            Flag(FingerprintMetric.BonusBorderPlacement, placementBonusBorders.Contains(chosen));
    }

    public void Regroup(StrategyView view, StrategyMove move)
    {
        var owned = view.Territories.Where(t=>t.owner==view.PlayerId).ToArray();
        previousOwned = owned.Select(t=>t.id).ToHashSet();
        previousBonuses = OwnedBonuses(view);
        long total = owned.Sum(t=>(long)t.armyCount);
        if (total > 0)
        {
            Add(FingerprintMetric.FrontArmyShareBeforeRegroup,
                owned.Where(t=>Front(view,t)).Sum(t=>(long)t.armyCount)*10000/total,1);
            Add(FingerprintMetric.LargestStackShareBeforeRegroup, owned.Max(t=>(long)t.armyCount)*10000/total,1);
        }
        Flag(FingerprintMetric.Regroup, move != null);
        if (move != null)
            Flag(FingerprintMetric.RegroupTowardFront, Front(view,view.GetTerritory(move.TargetId)));
    }

    public FingerprintSample[] Snapshot()
        => Enumerable.Range(0,2).SelectMany(w=>Metrics.Select(m=>new FingerprintSample(
            w==0 ? "all" : "first5",m,numerators[w,(int)m],denominators[w,(int)m]))).ToArray();
}
