using System.Collections.Generic;
using UnityEngine;
using IronConquest.Core;

internal sealed class InitialPlacementService
{
    private readonly Dictionary<Player, int> remainingArmies = new();
    private int playerIndex = -1;

    public void Prepare(List<Player> players, Map map)
    {
        remainingArmies.Clear();
        playerIndex = -1;
        int startingArmies = MatchEconomyRules.StartingArmies(players.Count);
        foreach (Player player in players)
        {
            int remaining = startingArmies - LogicHelper.CountTerritoriesOwnedBy(player, map);
            remainingArmies[player] = Mathf.Max(0, remaining);
            Debug.Log($"{player.displayName} hat noch {remaining} Startarmeen zu platzieren.");
        }
    }

    public int Remaining(Player player)
        => player != null && remainingArmies.TryGetValue(player, out int remaining) ? remaining : 0;

    public bool TryPlace(Player player, TerritoryData territory)
    {
        if (player == null || territory == null || territory.owner != player || Remaining(player) <= 0)
            return false;
        territory.armyCount++;
        remainingArmies[player]--;
        return true;
    }

    public bool AllPlaced()
    {
        foreach (int remaining in remainingArmies.Values)
            if (remaining > 0)
                return false;
        return true;
    }

    public Player NextPlayer(List<Player> players)
    {
        int next = TurnOrderRules.FindNext(players.Count, playerIndex,
            i => players[i] != null && !players[i].HasState(PlayerState.Defeated) && Remaining(players[i]) > 0);
        if (next < 0)
            return null;
        playerIndex = next;
        return players[next];
    }

    public void ResetOrder() => playerIndex = -1;
}
