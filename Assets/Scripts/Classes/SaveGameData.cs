using System;
using IronConquest.Core.Strategy;
using System.Collections.Generic;

[Serializable]
public class SaveGameData
{
    public GameState gameState;
    public int currentPlayerIndex;
    public int armiesToPlace;
    public int nextCardSetBonus;
    public bool earnedBonusCardThisRound;

    public List<PlayerSaveData> players = new();
    public List<TerritorySaveData> territories = new();

    public List<BonusCard> bonusDeck = new();
    public List<BonusCard> bonusDiscardPile = new();
}

[Serializable]
public class PlayerSaveData
{
    public string id;
    public string displayName;
    public float colorR;
    public float colorG;
    public float colorB;
    public float colorA;
    public PlayerControlType controlType;
    public AIDifficulty aiDifficulty;
    public OpponentMode opponentMode;
    public string aiPersonalityId;
    public int aiDecisionSeed;
    public PlayerState state;

    public List<BonusCard> bonusCards = new();

    public string victoryConditionId;
    public string destroyTargetPlayerId;
}

[Serializable]
public class TerritorySaveData
{
    public string territoryId;
    public string ownerPlayerId;
    public int armyCount;
}