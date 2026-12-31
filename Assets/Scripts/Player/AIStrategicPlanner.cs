using System;
using System.Collections.Generic;
using System.Linq;
using IronConquest.Core.Simulation;
using IronConquest.Core.Strategy;

// Unity adapter: copies only public board information and the acting player's secrets.
internal sealed class AIStrategicPlanner
{
    private readonly GameManager gameManager;
    private readonly Map map;
    private readonly Dictionary<Player, IAIStrategy> engines = new();
    private readonly HashSet<Player> roster = new();
    public AIStrategicPlanner(GameManager gameManager, Map map)
    { this.gameManager = gameManager; this.map = map; }

    public void ResetGoals() => engines.Clear();
    public void ResetTurn()
    {
        foreach (var engine in engines.Values) engine.ResetTurn();
    }
    public void RecordAttack(Player player, AttackRollResult result)
        => Engine(player).RecordAttack(player.id, result.source.id, result.target.id, result.sourceLosses, result.targetLosses);

    private IAIStrategy Engine(Player player)
    {
        if (!roster.SetEquals(gameManager.Players))
        {
            engines.Clear();
            roster.Clear();
            roster.UnionWith(gameManager.Players);
        }
        if (!engines.TryGetValue(player, out var engine))
        {
            engine = OpponentSelection.CreateEngine(player.aiPersonalityId, player.aiDecisionSeed);
            engines.Add(player, engine);
        }
        return engine;
    }

    private StrategyView View(Player player, AIDifficulty difficulty)
    {
        var keys = StrategyView.BuildContinentKeys(Enum.GetNames(typeof(Continent)));
        var bonuses = new Dictionary<int, int>();
        foreach (var bonus in gameManager.ContinentBonuses)
            if (bonus != null)
            {
                int key = (int)bonus.continent;
                bonuses.TryGetValue(key, out int sum);
                bonuses[key] = sum + bonus.bonusArmies;
            }
        SimulationMission mission = null;
        if (player.victoryCondition is DestroyPlayerVictoryCondition destroy)
            mission = SimulationMission.DestroyPlayer(destroy.targetPlayer?.id);
        else if (player.victoryCondition is ConquerContinentsVictoryCondition continents)
            mission = SimulationMission.ConquerContinents(
                (continents.requiredContinents ?? Array.Empty<Continent>()).Select(c => c.ToString()),
                continents.additionalContinentCount);
        else if (player.victoryCondition is ConquerTerritoriesVictoryCondition territories)
            mission = SimulationMission.ConquerTerritories(territories.requiredTerritoryCount, territories.minimumArmiesPerTerritory);
        return new StrategyView(player.id, difficulty == AIDifficulty.Hard, gameManager.EarnedBonusCardThisRound, mission,
            player.bonusCards?.Select(c => (SimulationCardType)c.type),
            map.GetAllTerritories().Select(t => new StrategyTerritory(t.id, t.owner?.id, (int)t.continentEnum, t.armyCount, t.neighbors)),
            keys, bonuses);
    }

    public TerritoryData FindPlacement(Player player, bool initial)
    {
        var id = Engine(player).SelectPlacement(View(player, player.aiDifficulty), initial);
        return id == null ? null : map.GetTerritoryById(id);
    }

    public AttackOption FindAttack(Player player, AIDifficulty difficulty)
    {
        var move = Engine(player).SelectAttack(View(player, difficulty));
        return move == null ? null : new AttackOption
        {
            source = map.GetTerritoryById(move.SourceId), target = map.GetTerritoryById(move.TargetId), score = move.Score
        };
    }

    public RegroupOption FindRegroup(Player player)
    {
        var move = Engine(player).SelectRegroup(View(player, player.aiDifficulty));
        return move == null ? null : new RegroupOption
        {
            source = map.GetTerritoryById(move.SourceId), target = map.GetTerritoryById(move.TargetId),
            moveArmies = move.Armies, score = move.Score
        };
    }

    public int ConquestMove(Player player, TerritoryData source, TerritoryData target, int min, int max)
        => Engine(player).SelectOccupation(View(player, player.aiDifficulty), source.id, target.id, min, max);

    public List<BonusCard> FindTrade(Player player)
    {
        var indices = Engine(player).SelectTrade(View(player, player.aiDifficulty));
        return indices.Count == 0 ? null : indices.Select(i => player.bonusCards[i]).ToList();
    }
}
