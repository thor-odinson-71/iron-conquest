using UnityEngine;
using Newtonsoft.Json;
using System.Collections.Generic;

internal sealed class MissionService
{
    public void Assign(List<Player> players, TextAsset missionJson)
    {
        List<VictoryCondition> missions = CreateVictoryConditionDeck(players, missionJson);
        GameHelper.ShuffleDeck(missions);

        foreach (Player player in players)
        {
            VictoryCondition mission = DrawValidMissionForPlayer(player, missions);

            if (mission == null)
            {
                Debug.LogError($"Keine gültige Mission für {player.displayName} gefunden.");
                continue;
            }

            player.victoryCondition = mission;

            Debug.Log($"{player.displayName} erhält Mission: {mission.title}");
        }
    }

    private VictoryCondition DrawValidMissionForPlayer(Player player, List<VictoryCondition> missions)
    {
        for (int i = 0; i < missions.Count; i++)
        {
            VictoryCondition mission = missions[i];

            if (mission is DestroyPlayerVictoryCondition destroyMission &&
                destroyMission.targetPlayer == player)
            {
                continue;
            }

            missions.RemoveAt(i);
            return mission;
        }

        return null;
    }

    private List<VictoryCondition> CreateVictoryConditionDeck(List<Player> players, TextAsset missionJson)
    {
        List<VictoryCondition> result = new();

        if (missionJson == null)
        {
            Debug.LogError("Keine missionJson zugewiesen.");
            return result;
        }

        string json = missionJson.text.Trim();

        // BOM entfernen, falls vorhanden
        if (!string.IsNullOrEmpty(json) && json[0] == '\uFEFF')
            json = json.Substring(1);

        MissionDatabase db;

        try
        {
            // db = JsonUtility.FromJson<MissionDatabase>(json);
            db = JsonConvert.DeserializeObject<MissionDatabase>(json);
        }
        catch (JsonReaderException ex)
        {
            Debug.LogError(
                $"JSON Fehler in Zeile {ex.LineNumber}, Position {ex.LinePosition}: {ex.Message}"
            );
            return result;
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"JSON Fehler: {ex.Message}");
            return result;
        }

        if (db == null || db.missions == null)
        {
            Debug.LogError("Mission JSON konnte nicht geladen werden.");
            return result;
        }

        foreach (MissionData mission in db.missions)
        {
            if (mission.type == "DestroyPlayer")
            {
                AddDestroyPlayerMissions(result, mission, players);
                continue;
            }
            VictoryCondition condition = CreateVictoryConditionFromData(mission);

            if (condition != null)
                result.Add(condition);
        }

        return result;
    }

    private VictoryCondition CreateVictoryConditionFromData(MissionData mission)
    {
        switch (mission.type)
        {
            case "ConquerContinents":
                return CreateConquerContinentsMission(mission);

            case "ConquerTerritories":
                return new ConquerTerritoriesVictoryCondition
                {
                    id = mission.id,
                    title = mission.title,
                    description = mission.description,
                    requiredTerritoryCount = mission.requiredTerritoryCount,
                    minimumArmiesPerTerritory = mission.minimumArmiesPerTerritory
                };

            case "DestroyPlayer":
                return new DestroyPlayerVictoryCondition
                {
                    id = mission.id,
                    title = mission.title,
                    description = mission.description
                };

            default:
                Debug.LogWarning($"Unbekannter Missionstyp: {mission.type}");
                return null;
        }
    }

    private VictoryCondition CreateConquerContinentsMission(MissionData mission)
    {
        List<Continent> parsedContinents = new();

        if (mission.continents != null)
        {
            foreach (string continentName in mission.continents)
            {
                if (System.Enum.TryParse(continentName, true, out Continent continent))
                {
                    parsedContinents.Add(continent);
                }
                else
                {
                    Debug.LogWarning($"Ungültiger Kontinent in Mission {mission.id}: {continentName}");
                }
            }
        }

        return new ConquerContinentsVictoryCondition
        {
            id = mission.id,
            title = mission.title,
            description = mission.description,
            requiredContinents = parsedContinents.ToArray(),
            additionalContinentCount = mission.additionalContinentCount
        };
    }

    private void AddDestroyPlayerMissions(List<VictoryCondition> result, MissionData template, List<Player> players)
    {
        foreach (Player target in players)
        {
            if (target == null)
                continue;

            result.Add(new DestroyPlayerVictoryCondition
            {
                id = $"{template.id}_{target.id}",
                title = $"Vernichte {target.displayName}",
                description = $"Vernichte {target.displayName}.",
                targetPlayer = target
            });
        }
    }

    public void Clear(List<Player> players)
    {
        foreach (Player player in players)
            player.victoryCondition = null;
    }

    public void Restore(SaveGameData data, List<Player> players, TextAsset missionJson)
    {
        List<VictoryCondition> missionDeck = CreateVictoryConditionDeck(players, missionJson);

        foreach (PlayerSaveData savedPlayer in data.players)
        {
            Player player = FindPlayer(players, savedPlayer.id);

            if (player == null)
                continue;

            VictoryCondition mission = null;

            foreach (VictoryCondition candidate in missionDeck)
            {
                if (candidate.id == savedPlayer.victoryConditionId)
                {
                    mission = candidate;
                    break;
                }
            }

            if (mission is DestroyPlayerVictoryCondition destroyMission)
            {
                destroyMission.targetPlayer = FindPlayer(players, savedPlayer.destroyTargetPlayerId);
            }

            player.victoryCondition = mission;
        }
    }

    public static Player FindPlayer(List<Player> players, string playerId)
    {
        if (string.IsNullOrWhiteSpace(playerId))
            return null;

        foreach (Player player in players)
        {
            if (player != null && player.id == playerId)
                return player;
        }

        return null;
    }
}
