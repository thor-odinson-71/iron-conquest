using System.Text.Json;
using IronConquest.Core;
using IronConquest.Core.Simulation;
using IronConquest.Core.Strategy;
using IronConquest.SimulationLab;

if (args.Length > 0 && (args[0] == "tournament" || args[0] == "self-test" || args[0] == "--help"))
    return LabCli.Run(args);

// Shared strategic policy; headless match rules are still independently orchestrated.
if (args.Length > 0 && !int.TryParse(args[0], out _))
{
    Console.Error.WriteLine("Usage: dotnet run --project Tools/IronConquest.Simulation -- [seed] [maxTurns] [territories.json] [normal,hard,hard]");
    return 2;
}
int seed = args.Length > 0 ? int.Parse(args[0]) : 42;
int maxTurns = args.Length > 1 ? int.Parse(args[1]) : 100;
string mapPath = args.Length > 2 ? args[2] : "Assets/data/territories.json";
using var doc = JsonDocument.Parse(File.ReadAllText(mapPath));
var territories = doc.RootElement.GetProperty("territories").EnumerateArray().Select(t =>
    new SimulationTerritoryDefinition(t.GetProperty("id").GetString(),
        t.GetProperty("continent").GetString(),
        Enum.Parse<SimulationCardType>(t.GetProperty("cardType").GetString(), true),
        t.GetProperty("neighbors").EnumerateArray().Select(n => n.GetString()))).ToArray();
var profiles = (args.Length > 3 ? args[3] : "normal,hard,hard").ToLowerInvariant().Split(',');
if (profiles.Length < 2 || profiles.Length > 6 || profiles.Any(p => p != "normal" && p != "hard"))
{
    Console.Error.WriteLine("Choose 2–6 strategies: normal or hard.");
    return 2;
}
var definitions = profiles.Select((p, i) => new SimulationPlayerDefinition(
    ((char)('a' + i)).ToString(), (p == "hard" ? "Schwer " : "Normal ") + (char)('A' + i), p)).ToArray();
var scenario = new SimulationScenario(definitions,
    territories, new Dictionary<string, int> {
        ["NorthAmerica"] = 5, ["SouthAmerica"] = 2, ["Europe"] = 5,
        ["Africa"] = 3, ["Asia"] = 7, ["Australia"] = 2 },
    seed, maxTurns);
var game = new SimulationMatch(scenario);
Console.WriteLine("RS-02.4b shared Normal/Hard strategy — world domination, headless rules.");
var seats = definitions.ToDictionary(p => p.Id, p => new StrategySeat(
    new StrategicDecisionEngine(), p.StrategyId == "hard"), StringComparer.Ordinal);
StrategySimulationRunner.Run(game, seats);
Console.WriteLine($"Seed={seed}; Turns={game.TurnsStarted}; End={game.EndReason}; Winner={game.WinnerId ?? "none"}");
foreach (var p in game.Players.OrderBy(p => p.Id, StringComparer.Ordinal))
    Console.WriteLine($"{p.Definition.Name}: turns={p.Turns}; territories={game.OwnedCount(p.Id)}; conquests={p.Conquests}; cards={p.CardsEarned}; traded={p.CardsTraded}; losses={p.ArmiesLost}; enemy losses={p.EnemyArmiesDestroyed}");
return 0;
