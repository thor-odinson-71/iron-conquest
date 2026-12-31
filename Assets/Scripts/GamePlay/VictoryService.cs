using UnityEngine;
using System.Collections.Generic;

internal static class VictoryService
{
    public static bool MarkDefeated(Player player, Map map)
    {
        if (player == null || player.HasState(PlayerState.Defeated))
            return false;
        int ownedCount = GameHelper.CountTerritoriesOwnedBy(player, map);
        Debug.Log($"{player.displayName} besitzt noch {ownedCount} Territorien.");
        if (ownedCount > 0)
            return false;
        player.AddState(PlayerState.Defeated);
        Debug.Log($"{player.displayName} wurde besiegt.");
        return true;
    }

    public static Player FindWinner(List<Player> players, Map map, VictoryMode mode, out string reason)
    {
        reason = null;
        if (mode == VictoryMode.Missions)
        {
            foreach (Player player in players)
            {
                if (player == null || player.HasState(PlayerState.Defeated))
                    continue;
                if (player.victoryCondition != null && player.victoryCondition.IsCompleted(player, map))
                {
                    reason = $"Mission erfüllt: {player.victoryCondition.title}";
                    return player;
                }
            }
        }
        Player winner = null;
        foreach (TerritoryData territory in map.GetAllTerritories())
        {
            if (territory.owner == null)
                return null;
            if (winner == null)
                winner = territory.owner;
            else if (territory.owner != winner)
                return null;
        }
        if (winner != null)
            reason = "Weltherrschaft errungen";
        return winner;
    }
}
