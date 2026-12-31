using UnityEngine;

// Shared position queries and difficulty profile. Policy tuning is a later step.
internal sealed class AIPositionEvaluator
{
    private readonly Map map;

    public AIPositionEvaluator(Map map)
    {
        this.map = map;
    }

    public bool IsTerritoryRelevantForMission(Player player, TerritoryData territory)
    {
        if (player == null || territory == null || player.victoryCondition == null)
            return false;

        return player.victoryCondition.IsTerritoryRelevant(player, territory, map);
    }

    public int CountEnemyNeighbors(Player player, TerritoryData territory)
    {
        int count = 0;

        if (territory.neighbors == null)
            return count;

        foreach (string neighborId in territory.neighbors)
        {
            TerritoryData neighbor = map.GetTerritoryById(neighborId);

            if (neighbor != null && neighbor.owner != null && neighbor.owner != player)
                count++;
        }

        return count;
    }

    public int CountOwnedNeighbors(Player player, TerritoryData territory)
    {
        int count = 0;

        if (territory.neighbors == null)
            return count;

        foreach (string neighborId in territory.neighbors)
        {
            TerritoryData neighbor = map.GetTerritoryById(neighborId);

            if (neighbor != null && neighbor.owner == player)
                count++;
        }

        return count;
    }

    public bool WouldHelpSecureContinent(Player player, TerritoryData territory)
    {
        return false; // später genauer
    }

    public bool IsBorderTerritory(Player player, TerritoryData territory)
    {
        if (territory.neighbors == null)
            return false;

        foreach (string neighborId in territory.neighbors)
        {
            TerritoryData neighbor = map.GetTerritoryById(neighborId);

            if (neighbor != null && neighbor.owner != player)
                return true;
        }

        return false;
    }

    public AIProfile GetProfile(AIDifficulty difficulty)
    {
        return difficulty switch
        {
            AIDifficulty.Easy => new AIProfile
            {
                missionWeight = 100,
                strategicContinentWeight = 0,
                borderDefenseWeight = 20,
                clusterWeight = 10,
                sabotageWeight = 0,
                riskPenaltyWeight = 10
            },

            AIDifficulty.Normal => new AIProfile
            {
                missionWeight = 70,
                strategicContinentWeight = 70,
                borderDefenseWeight = 60,
                clusterWeight = 40,
                sabotageWeight = 20,
                riskPenaltyWeight = 50
            },

            AIDifficulty.Hard => new AIProfile
            {
                missionWeight = 70,
                strategicContinentWeight = 90,
                borderDefenseWeight = 80,
                clusterWeight = 70,
                sabotageWeight = 100,
                riskPenaltyWeight = 70
            },

            _ => new AIProfile()
        };
    }

    public int GetStrategicContinentValue(Continent continent)
    {
        return continent switch
        {
            Continent.Australia => 100,
            Continent.SouthAmerica => 80,
            Continent.Africa => 60,
            _ => 20
        };
    }
}
