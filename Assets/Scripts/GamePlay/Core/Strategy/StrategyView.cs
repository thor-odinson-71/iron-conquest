using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using IronConquest.Core.Simulation;

namespace IronConquest.Core.Strategy
{
    // Immutable, public board information. No player objects or hidden opponent data.
    public sealed class StrategyTerritory
    {
        public readonly string id, owner;
        public readonly int continentEnum, armyCount;
        public readonly IReadOnlyList<string> neighbors;
        public StrategyTerritory(string id, string owner, int continent, int armies, IEnumerable<string> neighbors)
        {
            this.id = id; this.owner = owner; continentEnum = continent; armyCount = armies;
            this.neighbors = new List<string>(neighbors ?? Array.Empty<string>()).AsReadOnly();
        }
    }

    public sealed class StrategyView
    {
        private readonly Dictionary<string, StrategyTerritory> board;
        private readonly Dictionary<string, int> continentKeys;
        public string PlayerId { get; }
        public bool IsHard { get; }
        public bool EarnedCardThisTurn { get; }
        public SimulationMission OwnMission { get; }
        public IReadOnlyList<SimulationCardType> OwnHand { get; }
        public IReadOnlyList<StrategyTerritory> Territories { get; }
        public IReadOnlyDictionary<int, int> ContinentBonuses { get; }

        public StrategyView(string playerId, bool hard, bool earned, SimulationMission mission,
            IEnumerable<SimulationCardType> hand, IEnumerable<StrategyTerritory> territories,
            IDictionary<string, int> keys, IDictionary<int, int> bonuses)
        {
            PlayerId = playerId; IsHard = hard; EarnedCardThisTurn = earned; OwnMission = mission;
            OwnHand = new List<SimulationCardType>(hand ?? Array.Empty<SimulationCardType>()).AsReadOnly();
            Territories = new List<StrategyTerritory>(territories).AsReadOnly();
            board = Territories.ToDictionary(t => t.id, StringComparer.Ordinal);
            continentKeys = new Dictionary<string, int>(keys, StringComparer.Ordinal);
            ContinentBonuses = new ReadOnlyDictionary<int, int>(new Dictionary<int, int>(bonuses));
        }

        public StrategyTerritory GetTerritory(string id) => board.TryGetValue(id, out var t) ? t : null;
        public int ContinentKey(string name) => continentKeys[name];

        // Preserve the established Unity enum order for tie-breaking.
        public static Dictionary<string, int> BuildContinentKeys(IEnumerable<string> names)
        {
            var keys = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var name in new[] { "NorthAmerica", "SouthAmerica", "Europe", "Africa", "Asia", "Australia" })
                keys.Add(name, keys.Count);
            foreach (var name in names.Distinct().OrderBy(n => n, StringComparer.Ordinal))
                if (!keys.ContainsKey(name)) keys.Add(name, keys.Count);
            return keys;
        }
    }
}
