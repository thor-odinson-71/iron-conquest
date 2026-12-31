using IronConquest.Core.Strategy;
using System.Diagnostics;
using System.Text.Json.Serialization;
using IronConquest.Core.Simulation;

namespace IronConquest.SimulationLab;

internal sealed record TournamentOptions(int Games, int Seed, int MaxTurns, int Workers, string[] Profiles, string Scenario, string Map, string ScenarioFile, string Output, bool Fingerprints = true)
{
    public int ActualGames => checked((Games + Profiles.Length - 1) / Profiles.Length * Profiles.Length);
}
internal sealed record PlayerResult(int Entrant, string Profile, string Seat, int StartOrder, int InitialTerritories,
    bool Won, bool MissionCompleted, bool Defeated, int Turns, int Territories, int Armies, int Conquests,
    int CardsEarned, int CardsTraded, int AttackRolls, int Losses, int EnemyLosses,
    int TurnSamples, int ContinentSamples, long ContinentTotal, long LargestStackBasisPoints,
    long StrategyCalls, [property: JsonIgnore] double StrategyMilliseconds, [property: JsonIgnore] FingerprintSample[] Fingerprints = null);
internal sealed record MatchResult(int Game, int Block, int Rotation, int Seed, int Turns, string End,
    string WinnerSeat, int? WinnerEntrant, long CheckedCommands, string InitialBoard, string FinalBoard,
    PlayerResult[] Players, [property: JsonIgnore] double WallMilliseconds);

internal static class TournamentRunner
{
    public static MatchResult[] Run(TournamentOptions options, ScenarioTemplate template, StrategyRegistry registry,
        Action<int, int> progress = null, CancellationToken cancellation = default)
    {
        if (options.Profiles.Length < 2 || options.Profiles.Length > 6 ||
            options.Profiles.Any(p => !registry.Contains(p))) throw new ArgumentException("Expected 2–6 registered strategies.");
        if (options.Games < 1 || options.Games > 100000 || options.Workers < 1 || options.MaxTurns < 1)
            throw new ArgumentException("Games must be 1–100000; max-turns and workers must be positive.");
        // Validate configuration before launching workers.
        template.Create(Definitions(options.Profiles, 0), options.Seed, options.MaxTurns);
        var results = new MatchResult[options.ActualGames];
        int done = 0;
        object gate = new();
        Parallel.For(0, results.Length, new ParallelOptions { MaxDegreeOfParallelism = options.Workers, CancellationToken = cancellation }, i =>
        {
            try { results[i] = Play(options, template, registry, i); }
            catch (Exception ex) { throw new InvalidOperationException($"Game {i+1}, seed {unchecked(options.Seed + i / options.Profiles.Length)} failed.", ex); }
            lock (gate) { done++; progress?.Invoke(done, results.Length); }
        });
        return results;
    }

    internal static SimulationPlayerDefinition[] Definitions(string[] profiles, int rotation)
        => Enumerable.Range(0, profiles.Length).Select(i =>
        {
            int entrant = (i + rotation) % profiles.Length;
            return new SimulationPlayerDefinition(((char)('a' + i)).ToString(), $"Entrant {entrant+1}", profiles[entrant]);
        }).ToArray();

    private static MatchResult Play(TournamentOptions o, ScenarioTemplate template, StrategyRegistry registry, int index)
    {
        var timer = Stopwatch.StartNew();
        int n = o.Profiles.Length, block = index / n, rotation = index % n;
        int seed = unchecked(o.Seed + block);
        var game = new SimulationMatch(template.Create(Definitions(o.Profiles, rotation), seed, o.MaxTurns));
        var order = game.Players.Select((p,i) => (p.Id, Index:i+1)).ToDictionary(x => x.Id, x => x.Index);
        var startCounts = game.Players.ToDictionary(p => p.Id, p => game.OwnedCount(p.Id));
        string initialBoard = Board(game);
        var audit = new MatchAudit(game);
        var seats = new Dictionary<string, StrategySeat>();
        var clocks = new Dictionary<string, TimedStrategy>();
        foreach (var p in game.Players)
        {
            seats.Add(p.Id, registry.Create(p.Definition.StrategyId, out var clock, seed, o.Fingerprints));
            clocks.Add(p.Id, clock);
        }
        StrategySimulationRunner.Run(game, seats, audit.After);
        int Entrant(string id) => (id[0] - 'a' + rotation) % n + 1;
        var players = game.Players.OrderBy(p=>p.Id).Select(p =>
        {
            var sample = audit.Samples[p.Id];
            var clock = clocks[p.Id];
            bool won = game.WinnerId == p.Id;
            return new PlayerResult(Entrant(p.Id), p.Definition.StrategyId, p.Id, order[p.Id], startCounts[p.Id], won,
                won && game.EndReason == SimulationEndReason.MissionCompleted, p.Defeated, p.Turns, game.OwnedCount(p.Id),
                game.Territories.Where(t => t.OwnerId == p.Id).Sum(t => t.Armies), p.Conquests, p.CardsEarned,
                p.CardsTraded, p.AttackRolls, p.ArmiesLost, p.EnemyArmiesDestroyed, sample.Samples,
                sample.ContinentSamples, sample.ContinentTotal, sample.LargestStackBasisPoints,
                clock.Calls, clock.Ticks * 1000.0 / Stopwatch.Frequency, clock.Fingerprints);
        }).ToArray();
        return new(index+1, block+1, rotation, seed, game.TurnsStarted, game.EndReason.ToString(), game.WinnerId,
            game.WinnerId == null ? null : Entrant(game.WinnerId), audit.CheckedCommands, initialBoard, Board(game), players,
            timer.Elapsed.TotalMilliseconds);
    }

    private static string Board(SimulationMatch game) => string.Join("|", game.Territories.Select(t => $"{t.Id}:{t.OwnerId}:{t.Armies}"));
}
