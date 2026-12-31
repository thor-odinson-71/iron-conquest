using UnityEngine;
using IronConquest.Core;

// Evaluates candidate attacks; never changes the game state.
internal sealed class AICombatPlanner
{
    private readonly GameManager gameManager;
    private readonly Map map;
    private readonly AIPositionEvaluator evaluation;
    private readonly AttackMemory memory;
    private readonly AIStrategicPlanner strategy;

    public AICombatPlanner(GameManager gameManager, Map map, AIPositionEvaluator evaluation, AttackMemory memory, AIStrategicPlanner strategy)
    {
        this.gameManager = gameManager;
        this.map = map;
        this.evaluation = evaluation;
        this.memory = memory;
        this.strategy = strategy;
    }

    public AttackOption FindBestAttack(Player player, AIDifficulty difficulty)
    {
        if (difficulty != AIDifficulty.Easy)
            return strategy.FindAttack(player, difficulty);
        AttackOption best = null;

        foreach (TerritoryData source in map.GetAllTerritories())
        {
            if (source.owner != player || source.armyCount <= 1 || source.neighbors == null)
                continue;

            foreach (string neighborId in source.neighbors)
            {
                TerritoryData target = map.GetTerritoryById(neighborId);

                if (target == null || target.owner == player)
                    continue;

                int score = ScoreAttack(player, source, target, difficulty);
                if (score == int.MinValue)
                    continue;

                if (best == null || score > best.score)
                {
                    best = new AttackOption
                    {
                        source = source,
                        target = target,
                        score = score
                    };
                }
            }
        }

        return best;
    }

    private int ScoreAttack(Player player, TerritoryData source, TerritoryData target, AIDifficulty difficulty)
    {
        AIProfile profile = evaluation.GetProfile(difficulty);

        int score = 0;

        int advantage = source.armyCount - target.armyCount;

        score += advantage * 20;
        bool completesContinent = CountMissingTerritoriesInContinent(player, target.continentEnum) == 1;

        if (advantage <= 0 && !completesContinent)
            score -= 80 * profile.riskPenaltyWeight / 100;

        if (evaluation.IsTerritoryRelevantForMission(player, target))
            score += profile.missionWeight;

        score += evaluation.GetStrategicContinentValue(target.continentEnum) * profile.strategicContinentWeight / 100;

        if (WouldCompleteContinent(player, target))
            score += 120;

        if (WouldBreakEnemyContinentBonus(target.owner, target))
            score += profile.sabotageWeight;

        if (IsStronghold(target))
            score += profile.sabotageWeight;

        if (advantage <= 0)
            score -= 80 * profile.riskPenaltyWeight / 100;

        if (source.armyCount <= 2)
            score -= 60;
        if (!gameManager.EarnedBonusCardThisRound)
        {
            if (target.armyCount <= 1)
                score += 120;

            if (advantage >= 2)
                score += 80;

            if (target.owner != player)
                score += 40;
        }
        score += GetContinentCompletionAttackScore(player, target);

        score -= memory.GetPenalty(player.id, source.id, target.id);
        score += GetBonusCardAttackScore(player, source, target);
        return score;
    }

    private bool WouldCompleteContinent(Player player, TerritoryData target)
    {
        Continent continent = target.continentEnum;

        foreach (TerritoryData territory in map.GetAllTerritories())
        {
            if (territory.continentEnum != continent)
                continue;

            if (territory == target)
                continue;

            if (territory.owner != player)
                return false;
        }

        return true;
    }

    private bool WouldBreakEnemyContinentBonus(Player enemy, TerritoryData target)
    {
        if (enemy == null)
            return false;
        return LogicHelper.PlayerControlsContinent(enemy, target.continentEnum, map);
    }

    private int CountMissingTerritoriesInContinent(Player player, Continent continent)
    {
        int missing = 0;

        foreach (TerritoryData territory in map.GetAllTerritories())
        {
            if (territory.continentEnum != continent)
                continue;

            if (territory.owner != player)
                missing++;
        }

        return missing;
    }

    private int GetContinentCompletionAttackScore(Player player, TerritoryData target)
    {
        if (target.owner == player)
            return 0;

        int missing = CountMissingTerritoriesInContinent(player, target.continentEnum);
        int continentValue = evaluation.GetStrategicContinentValue(target.continentEnum);

        int score = missing switch
        {
            1 => 300 + continentValue * 3,
            2 => 150 + continentValue * 2,
            3 => 75 + continentValue,
            _ => 0
        };

        if (missing <= 2 && target.armyCount <= 2)
            score += 100;

        return score;
    }

    private int GetBonusCardAttackScore(Player player, TerritoryData source, TerritoryData target)
    {
        if (gameManager.EarnedBonusCardThisRound)
            return 0;

        if (target.owner == player)
            return 0;

        int advantage = source.armyCount - target.armyCount;
        int score = 0;

        score += 100; // Eroberung überhaupt wertvoll
        score += Mathf.Max(0, advantage) * 25;
        score += Mathf.Max(0, 4 - target.armyCount) * 40;

        return score;
    }

    public int GetAttackThreshold(AIDifficulty difficulty)
    {
        return difficulty switch
        {
            AIDifficulty.Easy => 50,
            AIDifficulty.Normal => 25,
            AIDifficulty.Hard => 5,
            _ => 40
        };
    }

    private bool IsStronghold(TerritoryData territory)
    {
        if (territory == null)
            return false;

        int enemyNeighbors = evaluation.CountEnemyNeighbors(territory.owner, territory);

        return territory.armyCount >= 8 && enemyNeighbors <= 2;
    }
}
