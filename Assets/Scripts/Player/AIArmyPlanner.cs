using UnityEngine;

// Chooses placements, redistribution and post-conquest movements.
internal sealed class AIArmyPlanner
{
    private readonly Map map;
    private readonly AIPositionEvaluator evaluation;
    private readonly AIStrategicPlanner strategy;

    public AIArmyPlanner(Map map, AIPositionEvaluator evaluation, AIStrategicPlanner strategy)
    {
        this.map = map;
        this.evaluation = evaluation;
        this.strategy = strategy;
    }

    public TerritoryData FindBestInitialPlacementTerritory(Player player)
    {
        if (player.aiDifficulty != AIDifficulty.Easy)
            return strategy.FindPlacement(player, initial: true);
        TerritoryData best = null;
        int bestScore = int.MinValue;

        foreach (TerritoryData territory in map.GetAllTerritories())
        {
            if (territory.owner != player)
                continue;

            int score = ScoreInitialPlacement(player, territory);

            if (score > bestScore)
            {
                bestScore = score;
                best = territory;
            }
        }

        return best;
    }

    private int ScoreInitialPlacement(Player player, TerritoryData territory)
    {
        int score = 0;

        // Schwache eigene Gebiete bevorzugen
        score += Mathf.Max(0, 5 - territory.armyCount) * 10;

        // Grenzgebiete stärker bewerten
        int enemyNeighbors = evaluation.CountEnemyNeighbors(player, territory);
        score += enemyNeighbors * 20;

        // Mission bevorzugen
        if (evaluation.IsTerritoryRelevantForMission(player, territory))
            score += 40;

        // Kontinentfokus
        if (evaluation.WouldHelpSecureContinent(player, territory))
            score += 25;

        // Easy: sehr stur auf Mission
        if (player.aiDifficulty == AIDifficulty.Easy)
        {
            if (evaluation.IsTerritoryRelevantForMission(player, territory))
                score += 60;
        }

        // Normal: Grenzen wichtiger
        if (player.aiDifficulty >= AIDifficulty.Normal)
        {
            score += enemyNeighbors * 15;
        }

        // Hard: vermeidet extreme Klumpung etwas
        if (player.aiDifficulty == AIDifficulty.Hard)
        {
            score += evaluation.CountOwnedNeighbors(player, territory) * 5;
        }

        return score;
    }

    public TerritoryData FindBestArmyPlacementTerritory(Player player)
    {
        if (player.aiDifficulty != AIDifficulty.Easy)
            return strategy.FindPlacement(player, initial: false);
        TerritoryData best = null;
        int bestScore = int.MinValue;

        foreach (TerritoryData territory in map.GetAllTerritories())
        {
            if (territory.owner != player)
                continue;

            int score = ScoreArmyPlacement(player, territory);

            if (score > bestScore)
            {
                bestScore = score;
                best = territory;
            }
        }

        return best;
    }

    private int ScoreArmyPlacement(Player player, TerritoryData territory)
    {
        AIProfile profile = evaluation.GetProfile(player.aiDifficulty);

        int score = 0;

        if (evaluation.IsTerritoryRelevantForMission(player, territory))
            score += profile.missionWeight;

        score += evaluation.GetStrategicContinentValue(territory.continentEnum) * profile.strategicContinentWeight / 100;

        int enemyNeighbors = evaluation.CountEnemyNeighbors(player, territory);
        score += enemyNeighbors * profile.borderDefenseWeight;

        int ownedNeighbors = evaluation.CountOwnedNeighbors(player, territory);
        score += ownedNeighbors * profile.clusterWeight;

        if (evaluation.IsBorderTerritory(player, territory))
            score += profile.borderDefenseWeight;

        return score;
    }

    public RegroupOption FindBestRegroup(Player player)
    {
        if (player.aiDifficulty != AIDifficulty.Easy)
            return strategy.FindRegroup(player);
        RegroupOption best = null;

        foreach (TerritoryData source in map.GetAllTerritories())
        {
            if (source.owner != player || source.armyCount <= 1)
                continue;

            if (evaluation.IsBorderTerritory(player, source))
                continue; // Grenzgebiet nicht entblößen

            foreach (string neighborId in source.neighbors)
            {
                TerritoryData target = map.GetTerritoryById(neighborId);

                if (target == null || target.owner != player)
                    continue;

                if (!evaluation.IsBorderTerritory(player, target))
                    continue; // Ziel soll an der Front liegen

                int movable = source.armyCount - 1;
                int move = Mathf.Max(1, movable / 2);

                int score = ScoreRegroup(player, source, target, move);

                if (best == null || score > best.score)
                {
                    best = new RegroupOption
                    {
                        source = source,
                        target = target,
                        moveArmies = move,
                        score = score
                    };
                }
            }
        }

        return best;
    }

    private int ScoreRegroup(Player player, TerritoryData source, TerritoryData target, int moveArmies)
    {
        int score = 0;

        score += evaluation.CountEnemyNeighbors(player, target) * 30;
        score += moveArmies * 5;

        if (evaluation.IsTerritoryRelevantForMission(player, target))
            score += 40;

        if (evaluation.WouldHelpSecureContinent(player, target))
            score += 30;

        // keine Mini-Verschiebungen bevorzugen
        if (moveArmies <= 1)
            score -= 10;

        return score;
    }

    public int DecideArmyMove(TerritoryData source, TerritoryData target, int min, int max)
    {
        if (source == null || target == null)
            return min;

        if (source.owner != null && source.owner.aiDifficulty != AIDifficulty.Easy)
        {
            return strategy.ConquestMove(source.owner, source, target, min, max);
        }

        // Erste einfache Version:
        // Wenn Ziel an Feinde grenzt, möglichst viel rüber.
        if (evaluation.IsBorderTerritory(source.owner, target))
            return max;

        return Mathf.Clamp(max / 2, min, max);
    }
}
