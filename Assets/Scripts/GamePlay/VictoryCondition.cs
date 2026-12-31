using UnityEngine;

public abstract class VictoryCondition
{
    public string id;
    public string title;
    public string description;

    public abstract bool IsCompleted(Player player, Map map);
    public virtual bool IsTerritoryRelevant(Player player, TerritoryData territory, Map map)
    {
        return false;
    }
}
public class ConquerContinentsVictoryCondition : VictoryCondition
{
    public Continent[] requiredContinents;
    public int additionalContinentCount;

    public override bool IsCompleted(Player player, Map map)
    {
        foreach (Continent continent in requiredContinents)
        {
            if (!LogicHelper.PlayerControlsContinent(player, continent, map))
                return false;
        }

        if (additionalContinentCount <= 0)
            return true;

        int additionalControlled = 0;

        foreach (Continent continent in System.Enum.GetValues(typeof(Continent)))
        {
            bool alreadyRequired = false;

            foreach (Continent required in requiredContinents)
            {
                if (continent == required)
                {
                    alreadyRequired = true;
                    break;
                }
            }

            if (alreadyRequired)
                continue;

            if (LogicHelper.PlayerControlsContinent(player, continent, map))
                additionalControlled++;
        }

        return additionalControlled >= additionalContinentCount;
    }
    public override bool IsTerritoryRelevant(Player player, TerritoryData territory, Map map)
    {
        foreach (Continent continent in requiredContinents)
        {
            if (territory.continentEnum == continent)
                return true;
        }

        // Für "Europa + Australien + 1 weiterer Kontinent"
        if (additionalContinentCount > 0)
        {
            if (!LogicHelper.PlayerControlsContinent(player, territory.continentEnum, map))
                return GetStrategicAdditionalContinentCandidate(player, territory, map);
        }

        return false;
    }

    private bool GetStrategicAdditionalContinentCandidate(Player player, TerritoryData territory, Map map)
    {
        int ownedInContinent = 0;
        int totalInContinent = 0;

        foreach (TerritoryData t in map.GetAllTerritories())
        {
            if (t.continentEnum != territory.continentEnum)
                continue;

            totalInContinent++;

            if (t.owner == player)
                ownedInContinent++;
        }

        return totalInContinent > 0 && ownedInContinent >= totalInContinent / 2;
    }
}
public class DestroyPlayerVictoryCondition : VictoryCondition
{
    public Player targetPlayer;

    public override bool IsCompleted(Player player, Map map)
    {
        return targetPlayer != null && targetPlayer.HasState(PlayerState.Defeated);
    }
    public override bool IsTerritoryRelevant(Player player, TerritoryData territory, Map map)
    {
        return targetPlayer != null && territory.owner == targetPlayer;
    }
}
public class ConquerTerritoriesVictoryCondition : VictoryCondition
{
    public int requiredTerritoryCount;
    public int minimumArmiesPerTerritory;

    public override bool IsCompleted(Player player, Map map)
    {
        int count = 0;

        foreach (TerritoryData territory in map.GetAllTerritories())
        {
            if (territory.owner != player)
                continue;

            if (minimumArmiesPerTerritory > 0 &&
                territory.armyCount < minimumArmiesPerTerritory)
                continue;

            count++;
        }

        return count >= requiredTerritoryCount;
    }
    public override bool IsTerritoryRelevant(Player player, TerritoryData territory, Map map)
    {
        if (territory.owner != player)
            return true;

        if (minimumArmiesPerTerritory > 0 &&
            territory.armyCount < minimumArmiesPerTerritory)
            return true;

        return false;
    }
}
