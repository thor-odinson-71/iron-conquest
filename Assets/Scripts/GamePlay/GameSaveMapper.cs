using UnityEngine;
using IronConquest.Core.Strategy;
using System.Collections.Generic;

// Additive optional character fields; legacy saves still load as generic AI.
internal static class GameSaveMapper
{
    public static SaveGameData Capture(List<Player> players, IEnumerable<TerritoryData> territories,
        GameState state, int playerIndex, int armiesToPlace, bool earnedBonusCard)
    {
        var data = new SaveGameData
        {
            gameState = state,
            currentPlayerIndex = playerIndex,
            armiesToPlace = armiesToPlace,
            earnedBonusCardThisRound = earnedBonusCard
        };
        foreach (Player player in players)
        {
            PlayerSaveData p = new PlayerSaveData
            {
                id = player.id,
                displayName = player.displayName,
                colorR = player.color.r,
                colorG = player.color.g,
                colorB = player.color.b,
                colorA = player.color.a,
                controlType = player.controlType,
                aiDifficulty = player.aiDifficulty,
                opponentMode = player.opponentMode,
                aiPersonalityId = player.aiPersonalityId,
                aiDecisionSeed = player.aiDecisionSeed,
                state = player.State,
                bonusCards = new List<BonusCard>(player.bonusCards),
                victoryConditionId = player.victoryCondition?.id
            };

            if (player.victoryCondition is DestroyPlayerVictoryCondition destroyMission)
                p.destroyTargetPlayerId = destroyMission.targetPlayer?.id;

            data.players.Add(p);
        }

        foreach (TerritoryData territory in territories)
        {
            data.territories.Add(new TerritorySaveData
            {
                territoryId = territory.id,
                ownerPlayerId = territory.owner?.id,
                armyCount = territory.armyCount
            });
        }

        return data;
    }

    public static List<Player> RestorePlayers(SaveGameData data)
    {
        var players = new List<Player>();
        foreach (PlayerSaveData savedPlayer in data.players)
        {
            Player player = new Player
            {
                id = savedPlayer.id,
                displayName = savedPlayer.displayName,
                color = new Color(savedPlayer.colorR, savedPlayer.colorG, savedPlayer.colorB, savedPlayer.colorA),
                controlType = savedPlayer.controlType,
                aiDifficulty = savedPlayer.aiDifficulty,
                opponentMode = savedPlayer.opponentMode,
                aiPersonalityId = savedPlayer.aiPersonalityId,
                aiDecisionSeed = savedPlayer.aiDecisionSeed,
                bonusCards = new List<BonusCard>(savedPlayer.bonusCards)
            };

            // Unknown IDs fall back safely; never reroll opponents on load.
            if (player.controlType != PlayerControlType.AI || player.aiDifficulty == AIDifficulty.Easy ||
                !System.Enum.IsDefined(typeof(OpponentMode), player.opponentMode) ||
                player.opponentMode == OpponentMode.Classic || OpponentSelection.Find(player.aiPersonalityId) == null)
            {
                player.opponentMode = OpponentMode.Classic;
                player.aiPersonalityId = null;
                player.aiDecisionSeed = 0;
            }
            else
                player.displayName = OpponentSelection.PublicName(player.opponentMode, player.aiPersonalityId,
                    OpponentRoster.SlotLabel(player));

            player.State = savedPlayer.state;

            players.Add(player);
        }

        return players;
    }

    public static void RestoreTerritories(SaveGameData data, List<Player> players, Map map)
    {
        foreach (TerritorySaveData savedTerritory in data.territories)
        {
            TerritoryData territory = map.GetTerritoryById(savedTerritory.territoryId);
            if (territory == null)
                continue;
            territory.owner = MissionService.FindPlayer(players, savedTerritory.ownerPlayerId);
            territory.armyCount = savedTerritory.armyCount;
        }
    }
}
