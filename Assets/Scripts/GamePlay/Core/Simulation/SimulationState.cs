using System.Collections.Generic;

namespace IronConquest.Core.Simulation
{
    public enum SimulationPhase { InitialPlacement, Allocating, Placing, Attacking, Occupying, Regrouping, FinishTurn, Completed }
    public enum SimulationEndReason { None, WorldDomination, MissionCompleted, TurnLimit }

    public sealed class SimulationCard
    {
        public string Id { get; }
        public string TerritoryId { get; }
        public SimulationCardType Type { get; }
        internal SimulationCard(string id, string territoryId, SimulationCardType type)
        { Id = id; TerritoryId = territoryId; Type = type; }
    }

    public sealed class SimulationTerritory
    {
        public SimulationTerritoryDefinition Definition { get; }
        public string Id => Definition.Id;
        public string OwnerId { get; internal set; }
        public int Armies { get; internal set; }
        internal SimulationTerritory(SimulationTerritoryDefinition definition) { Definition = definition; }
    }

    public sealed class SimulationPlayer
    {
        public SimulationPlayerDefinition Definition { get; }
        public string Id => Definition.Id;
        public bool Defeated { get; internal set; }
        public int InitialArmiesRemaining { get; internal set; }
        public int Turns { get; internal set; }
        public int Conquests { get; internal set; }
        public int CardsEarned { get; internal set; }
        public int CardsTraded { get; internal set; }
        public int AttackRolls { get; internal set; }
        public int ArmiesLost { get; internal set; }
        public int EnemyArmiesDestroyed { get; internal set; }
        internal readonly List<SimulationCard> MutableHand = new();
        public IReadOnlyList<SimulationCard> Hand { get; }

        internal SimulationPlayer(SimulationPlayerDefinition definition)
        { Definition = definition; Hand = MutableHand.AsReadOnly(); }
    }
}
