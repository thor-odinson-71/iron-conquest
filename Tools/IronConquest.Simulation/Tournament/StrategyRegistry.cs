using System.Diagnostics;
using IronConquest.Core.Strategy;

namespace IronConquest.SimulationLab;

// New personalities are registered here without changing the tournament scheduler.
internal sealed class StrategyRegistry
{
    private readonly Dictionary<string, (Func<int, IAIStrategy> Factory, bool Hard)> entries =
        new(StringComparer.OrdinalIgnoreCase);
    public StrategyRegistry()
    {
        Register("normal", () => new StrategicDecisionEngine(), false);
        Register("hard", () => new StrategicDecisionEngine(), true);
        foreach (var character in PersonalityCatalog.All)
        {
            Register(character.Id, () => new StrategicDecisionEngine(character), true);
            Register(character.Id + "-normal", () => new StrategicDecisionEngine(character), false);
            RegisterVariant(character, "balanced", PersonalityVariant.Balanced);
            RegisterVariant(character, "adaptive", PersonalityVariant.Adaptive);
        }
    }
    private void RegisterVariant(PersonalityProfile character, string suffix, PersonalityVariant variant)
    {
        entries.Add(character.Id + "-" + suffix, (seed => new StrategicDecisionEngine(character, variant, seed), true));
        entries.Add(character.Id + "-" + suffix + "-normal", (seed => new StrategicDecisionEngine(character, variant, seed), false));
    }
    public void Register(string id, Func<IAIStrategy> factory, bool hard)
        => entries.Add(id, (_ => factory(), hard));
    public bool Contains(string id) => entries.ContainsKey(id);
    public StrategySeat Create(string id, out TimedStrategy timed, int seed = 0, bool fingerprints = true)
    {
        var entry = entries[id];
        timed = new TimedStrategy(entry.Factory(seed), fingerprints);
        return new StrategySeat(timed, entry.Hard);
    }
}

internal sealed class TimedStrategy : IAIStrategy
{
    private readonly IAIStrategy inner;
    private readonly StrategicDecisionEngine observedEngine;
    private FingerprintTracker tracker;

    public TimedStrategy(IAIStrategy inner, bool fingerprints)
    {
        this.inner = inner;
        if (fingerprints && inner is StrategicDecisionEngine engine)
        {
            observedEngine = engine;
            observedEngine.CaptureDiagnostics = true;
            tracker = new FingerprintTracker();
        }
    }

    public FingerprintSample[] Fingerprints => tracker?.Snapshot() ?? Array.Empty<FingerprintSample>();
    public long Calls { get; private set; }
    public long Ticks { get; private set; }

    private T Measure<T>(Func<T> action)
    {
        long start = Stopwatch.GetTimestamp();
        try { return action(); }
        finally { Calls++; Ticks += Stopwatch.GetTimestamp() - start; }
    }
    private void MeasureAction(Action action) => Measure(() => { action(); return true; });
    public void ResetMatch()
    {
        MeasureAction(inner.ResetMatch);
        if (tracker != null) tracker = new FingerprintTracker();
    }
    public void ResetTurn()
    {
        MeasureAction(inner.ResetTurn);
        tracker?.BeginTurn();
    }
    public void RecordAttack(string playerId, string sourceId, string targetId, int attackerLosses, int defenderLosses)
        => MeasureAction(() => inner.RecordAttack(playerId, sourceId, targetId, attackerLosses, defenderLosses));
    public string SelectPlacement(StrategyView view, bool initial)
    {
        var result = Measure(() => inner.SelectPlacement(view, initial));
        tracker?.Placement(view, result, initial);
        return result;
    }
    public StrategyMove SelectAttack(StrategyView view)
    {
        var result = Measure(() => inner.SelectAttack(view));
        if (tracker != null) tracker.Attack(view, observedEngine.LastAttackObservation);
        return result;
    }
    public StrategyMove SelectRegroup(StrategyView view)
    {
        var result = Measure(() => inner.SelectRegroup(view));
        tracker?.Regroup(view, result);
        return result;
    }
    public int SelectOccupation(StrategyView view, string source, string target, int min, int max)
        => Measure(() => inner.SelectOccupation(view, source, target, min, max));
    public IReadOnlyList<int> SelectTrade(StrategyView view) => Measure(() => inner.SelectTrade(view));
}
