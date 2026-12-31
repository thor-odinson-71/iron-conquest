using System.Text.Json;
using IronConquest.Core.Simulation;

namespace IronConquest.SimulationLab;

internal sealed record ScenarioTemplate(string Name, SimulationTerritoryDefinition[] Territories,
    Dictionary<string, int> Bonuses, SimulationPosition[] Positions,
    Dictionary<string, SimulationMission> Missions, int RequiredPlayers = 0)
{
    public SimulationScenario Create(SimulationPlayerDefinition[] seats, int seed, int maxTurns)
    {
        if (RequiredPlayers != 0 && seats.Length != RequiredPlayers)
            throw new ArgumentException($"Scenario {Name} requires exactly {RequiredPlayers} players.");
        var players = seats.Select(p => new SimulationPlayerDefinition(p.Id, p.Name, p.StrategyId,
            Missions.GetValueOrDefault(p.Id))).ToArray();
        if (Missions.Keys.Any(id => !players.Any(p => p.Id == id)))
            throw new ArgumentException("Mission assigned to an unknown seat.");
        return new SimulationScenario(players, Territories, Bonuses, seed, maxTurns, Positions);
    }
}

internal static class LabScenarios
{
    public static ScenarioTemplate World(string mapPath)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(mapPath));
        var territories = doc.RootElement.GetProperty("territories").EnumerateArray().Select(t =>
            new SimulationTerritoryDefinition(t.GetProperty("id").GetString(),
                t.GetProperty("continent").GetString(),
                Enum.Parse<SimulationCardType>(t.GetProperty("cardType").GetString(), true),
                t.GetProperty("neighbors").EnumerateArray().Select(n => n.GetString()))).ToArray();
        return new("world", territories, new() {
            ["NorthAmerica"] = 5, ["SouthAmerica"] = 2, ["Europe"] = 5,
            ["Africa"] = 3, ["Asia"] = 7, ["Australia"] = 2 }, [], new());
    }

    // Fictional miniature boards, independent of production map and Unity assets.
    public static ScenarioTemplate BuiltIn(string name, string mapPath)
    {
        if (name == "world") return World(mapPath);
        if (name != "breakthrough" && name != "defense" && name != "mission")
            throw new ArgumentException("Unknown scenario. Choose world, breakthrough, defense or mission.");
        SimulationTerritoryDefinition T(string id, string c, SimulationCardType type, params string[] n)
            => new(id, c, type, n);
        var board = new[] {
            T("w1","west",SimulationCardType.Infantry,"w2","e1"),
            T("w2","west",SimulationCardType.Cavalry,"w1","w3"),
            T("w3","west",SimulationCardType.Artillery,"w2","e3"),
            T("e1","east",SimulationCardType.Artillery,"w1","e2"),
            T("e2","east",SimulationCardType.Infantry,"e1","e3"),
            T("e3","east",SimulationCardType.Cavalry,"e2","w3") };
        int[] armies = name switch {
            "breakthrough" => [18, 2, 1, 2, 5, 5],
            "defense" => [6, 2, 6, 12, 1, 3],
            _ => [8, 2, 3, 5, 3, 3]
        };
        var positions = board.Select((t,i) => new SimulationPosition(t.Id, i < 3 ? "a" : "b", armies[i])).ToArray();
        var missions = new Dictionary<string, SimulationMission>();
        if (name == "mission")
        {
            missions["a"] = SimulationMission.ConquerTerritories(4, 2);
            missions["b"] = SimulationMission.ConquerTerritories(4, 2);
        }
        return new(name, board, new() { ["west"] = 2, ["east"] = 2 }, positions, missions, 2);
    }

    public static ScenarioTemplate FromFile(string path)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var r = doc.RootElement;
        var territories = r.GetProperty("territories").EnumerateArray().Select(t => new SimulationTerritoryDefinition(
            t.GetProperty("id").GetString(), t.GetProperty("continent").GetString(),
            Enum.Parse<SimulationCardType>(t.GetProperty("cardType").GetString(), true),
            t.GetProperty("neighbors").EnumerateArray().Select(n => n.GetString()))).ToArray();
        var bonuses = r.GetProperty("bonuses").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetInt32());
        var positions = r.TryGetProperty("positions", out var pos) ? pos.EnumerateArray().Select(p =>
            new SimulationPosition(p.GetProperty("territoryId").GetString(), p.GetProperty("ownerId").GetString(),
                p.GetProperty("armies").GetInt32())).ToArray() : [];
        var missions = new Dictionary<string, SimulationMission>();
        if (r.TryGetProperty("missions", out var ms))
            foreach (var m in ms.EnumerateObject())
            {
                var v = m.Value;
                missions.Add(m.Name, v.GetProperty("kind").GetString() switch {
                    "territories" => SimulationMission.ConquerTerritories(v.GetProperty("count").GetInt32(),
                        v.TryGetProperty("minimumArmies", out var min) ? min.GetInt32() : 1),
                    "continents" => SimulationMission.ConquerContinents(
                        v.GetProperty("continents").EnumerateArray().Select(x=>x.GetString()),
                        v.TryGetProperty("additional", out var extra) ? extra.GetInt32() : 0),
                    "destroyPlayer" => SimulationMission.DestroyPlayer(v.GetProperty("targetPlayerId").GetString()),
                    _ => throw new ArgumentException("Unknown mission kind.")
                });
            }
        return new(r.TryGetProperty("name", out var n) ? n.GetString() : Path.GetFileNameWithoutExtension(path),
            territories, bonuses, positions, missions,
            r.TryGetProperty("players", out var players) ? players.GetInt32() : 0);
    }
}
