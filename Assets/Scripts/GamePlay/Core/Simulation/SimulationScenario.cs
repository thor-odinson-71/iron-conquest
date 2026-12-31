using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace IronConquest.Core.Simulation
{
    public enum SimulationCardType { Infantry, Cavalry, Artillery, Wildcard }
    public enum SimulationMissionKind { Territories, Continents, DestroyPlayer }

    public sealed class SimulationMission
    {
        public SimulationMissionKind Kind { get; }
        public int TerritoryCount { get; }
        public int MinimumArmies { get; }
        public IReadOnlyList<string> Continents { get; }
        public int AdditionalContinents { get; }
        public string TargetPlayerId { get; }

        private SimulationMission(SimulationMissionKind kind, int count, int minimum,
            IEnumerable<string> continents, int additional, string target)
        {
            Kind = kind; TerritoryCount = count; MinimumArmies = minimum;
            Continents = new List<string>(continents ?? Array.Empty<string>()).AsReadOnly();
            AdditionalContinents = additional; TargetPlayerId = target;
        }

        public static SimulationMission ConquerTerritories(int count, int minimumArmies = 1)
            => new SimulationMission(SimulationMissionKind.Territories, count, minimumArmies, null, 0, null);

        public static SimulationMission ConquerContinents(IEnumerable<string> required, int additional = 0)
            => new SimulationMission(SimulationMissionKind.Continents, 0, 0, required, additional, null);

        public static SimulationMission DestroyPlayer(string targetId)
            => new SimulationMission(SimulationMissionKind.DestroyPlayer, 0, 0, null, 0, targetId);
    }

    public sealed class SimulationPlayerDefinition
    {
        public string Id { get; }
        public string Name { get; }
        public string StrategyId { get; }
        public SimulationMission Mission { get; }

        public SimulationPlayerDefinition(string id, string name, string strategyId = "reference", SimulationMission mission = null)
        {
            Id = id; Name = name; StrategyId = strategyId; Mission = mission;
        }
    }

    public sealed class SimulationTerritoryDefinition
    {
        public string Id { get; }
        public string Continent { get; }
        public SimulationCardType CardType { get; }
        public IReadOnlyList<string> Neighbors { get; }

        public SimulationTerritoryDefinition(string id, string continent, SimulationCardType cardType, IEnumerable<string> neighbors)
        {
            Id = id; Continent = continent; CardType = cardType;
            Neighbors = new List<string>(neighbors ?? throw new ArgumentNullException(nameof(neighbors))).AsReadOnly();
        }
    }

    // Optional explicit setup for repeatable tactical scenarios. No random initial placement in this mode.
    public sealed class SimulationPosition
    {
        public string TerritoryId { get; }
        public string OwnerId { get; }
        public int Armies { get; }
        public SimulationPosition(string territoryId, string ownerId, int armies)
        { TerritoryId = territoryId; OwnerId = ownerId; Armies = armies; }
    }

    public sealed class SimulationScenario
    {
        public IReadOnlyList<SimulationPlayerDefinition> Players { get; }
        public IReadOnlyList<SimulationTerritoryDefinition> Territories { get; }
        public IReadOnlyDictionary<string, int> ContinentBonuses { get; }
        public IReadOnlyList<SimulationPosition> Positions { get; }
        public int Seed { get; }
        public int MaxTurns { get; }

        public SimulationScenario(IEnumerable<SimulationPlayerDefinition> players,
            IEnumerable<SimulationTerritoryDefinition> territories, IDictionary<string, int> bonuses,
            int seed, int maxTurns = 500, IEnumerable<SimulationPosition> positions = null)
        {
            Players = new List<SimulationPlayerDefinition>(players ?? throw new ArgumentNullException(nameof(players))).AsReadOnly();
            Territories = new List<SimulationTerritoryDefinition>(territories ?? throw new ArgumentNullException(nameof(territories))).AsReadOnly();
            ContinentBonuses = new ReadOnlyDictionary<string, int>(new Dictionary<string, int>(bonuses ?? throw new ArgumentNullException(nameof(bonuses)), StringComparer.Ordinal));
            Positions = new List<SimulationPosition>(positions ?? Array.Empty<SimulationPosition>()).AsReadOnly();
            Seed = seed; MaxTurns = maxTurns;
            Validate();
        }

        private void Validate()
        {
            if (Players.Count < 2 || Players.Count > 6) throw new ArgumentException("Expected 2–6 players.");
            if (MaxTurns < 1) throw new ArgumentOutOfRangeException(nameof(MaxTurns));
            if (Territories.Count < Players.Count) throw new ArgumentException("Each player needs at least one territory.");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var p in Players)
                if (p == null || string.IsNullOrWhiteSpace(p.Id) || !ids.Add(p.Id) ||
                    string.IsNullOrWhiteSpace(p.Name) || string.IsNullOrWhiteSpace(p.StrategyId))
                    throw new ArgumentException("Unique player IDs, names and strategy IDs are required.");
            var territoryIds = new HashSet<string>(StringComparer.Ordinal);
            var continents = new HashSet<string>(StringComparer.Ordinal);
            foreach (var t in Territories)
            {
                if (t == null || string.IsNullOrWhiteSpace(t.Id) || !territoryIds.Add(t.Id)
                    || string.IsNullOrWhiteSpace(t.Continent) || !Enum.IsDefined(typeof(SimulationCardType), t.CardType)
                    || t.CardType == SimulationCardType.Wildcard)
                    throw new ArgumentException("Invalid territory definition.");
                continents.Add(t.Continent);
            }
            foreach (var t in Territories)
            {
                var neighbors = new HashSet<string>(StringComparer.Ordinal);
                foreach (string n in t.Neighbors)
                    if (n == t.Id || !territoryIds.Contains(n) || !neighbors.Add(n))
                        throw new ArgumentException("Invalid neighbor: " + t.Id + " -> " + n);
                // Directed edges are deliberate: use exactly the adjacency supplied by the scenario.
            }
            foreach (var bonus in ContinentBonuses)
                if (!continents.Contains(bonus.Key) || bonus.Value < 0)
                    throw new ArgumentException("Invalid continent bonus: " + bonus.Key);

            foreach (var p in Players)
            {
                var m = p.Mission;
                if (m == null) continue;
                if (m.Kind == SimulationMissionKind.Territories && (m.TerritoryCount < 1 ||
                    m.TerritoryCount > Territories.Count || m.MinimumArmies < 1))
                    throw new ArgumentException("Invalid territory mission.");
                if (m.Kind == SimulationMissionKind.Continents)
                {
                    var required = new HashSet<string>(StringComparer.Ordinal);
                    foreach (string c in m.Continents)
                        if (!continents.Contains(c) || !required.Add(c))
                            throw new ArgumentException("Invalid mission continent.");
                    if (m.AdditionalContinents < 0 || required.Count + m.AdditionalContinents < 1 ||
                        required.Count + m.AdditionalContinents > continents.Count)
                        throw new ArgumentException("Invalid continent mission.");
                }
                if (m.Kind == SimulationMissionKind.DestroyPlayer &&
                    (m.TargetPlayerId == p.Id || !ids.Contains(m.TargetPlayerId)))
                    throw new ArgumentException("Invalid elimination mission.");
            }
            if (Positions.Count == 0) return;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var owners = new HashSet<string>(StringComparer.Ordinal);
            foreach (var pos in Positions)
            {
                if (pos == null || !territoryIds.Contains(pos.TerritoryId) || !seen.Add(pos.TerritoryId) ||
                    !ids.Contains(pos.OwnerId) || pos.Armies < 1)
                    throw new ArgumentException("Invalid starting position.");
                owners.Add(pos.OwnerId);
            }
            if (seen.Count != Territories.Count || owners.Count != Players.Count)
                throw new ArgumentException("Explicit positions must cover all territories and players.");
        }
    }
}
