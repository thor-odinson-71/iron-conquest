using UnityEngine;
using System.Collections.Generic;
using System.Data;
using IronConquest.Core;

public class LogicHelper
{
    public static int CalculateReinforcements(Player player, Map map, List<ContinentBonus> continentBonuses)
    {
        if (player == null || map == null)
            return 0;

        int ownedTerritories = 0;

        foreach (TerritoryData territory in map.GetAllTerritories())
        {
            if (territory.owner == player)
                ownedTerritories++;
        }

        int territoryArmies = MatchEconomyRules.TerritoryReinforcements(ownedTerritories);
        int continentArmies = CalculateContinentBonus(player, continentBonuses, map);

        int total = territoryArmies + continentArmies;

        GameHelper.Log(
            $"{player.displayName} erhält {total} Armeen " +
            $"({territoryArmies} durch Territorien, {continentArmies} durch Kontinente)"
        );

        return total;
    }
    public static int CalculateContinentBonus(Player player, List<ContinentBonus> continentBonuses, Map map)
    {
        int totalBonus = 0;

        foreach (ContinentBonus bonus in continentBonuses)
        {
            if (PlayerControlsContinent(player, bonus.continent, map))
            {
                totalBonus += bonus.bonusArmies;
                GameHelper.Log($"{player.displayName} kontrolliert {bonus.continent}: +{bonus.bonusArmies}");
            }
        }

        return totalBonus;
    }
    public static bool PlayerControlsContinent(Player player, Continent continent, Map map)
    {
        bool foundTerritoryInContinent = false;

        foreach (TerritoryData territory in map.GetAllTerritories())
        {
            if (territory.continentEnum != continent)
                continue;

            foundTerritoryInContinent = true;

            if (territory.owner != player)
                return false;
        }

        return foundTerritoryInContinent;
    }
    public static int CountTerritoriesOwnedBy(Player player, Map map)
    {
        int count = 0;

        foreach (TerritoryData territory in map.GetAllTerritories())
        {
            if (territory.owner == player)
                count++;
        }

        return count;
    }
    public static string BuildReinforcementInfoText(Player player, Map map, List<ContinentBonus> continentBonuses)
    {
        int ownedTerritories = CountTerritoriesOwnedBy(player, map);
        int territoryArmies = MatchEconomyRules.TerritoryReinforcements(ownedTerritories);

        int continentArmies = 0;
        string continentText = "";

        foreach (ContinentBonus bonus in continentBonuses)
        {
            if (LogicHelper.PlayerControlsContinent(player, bonus.continent, map))
            {
                continentArmies += bonus.bonusArmies;
                continentText += $"\n{bonus.continent}: +{bonus.bonusArmies}";
            }
        }

        int total = territoryArmies + continentArmies;

        if (string.IsNullOrWhiteSpace(continentText))
            continentText = "\nKeine Kontinentboni";

        return
            $"Territorien: {ownedTerritories} → +{territoryArmies}\n" +
            $"Kontinente:{continentText}\n\n" +
            $"Gesamt: {total} Armeen";
    }
}
