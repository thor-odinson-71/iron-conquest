using UnityEngine;
using IronConquest.Core.Strategy;
using System.Collections.Generic;

[System.Serializable]
public class Player
{
    public string id;
    public string displayName;
    public Color color;
    private PlayerState state;
    public PlayerControlType controlType;
    public AIDifficulty aiDifficulty;
    public OpponentMode opponentMode;
    public string aiPersonalityId;
    public int aiDecisionSeed;
    public List<BonusCard> bonusCards = new();
    [System.NonSerialized] public VictoryCondition victoryCondition;

    public PlayerState State
    {
        get => state;
        set
        {
            if (state != value)
            {
                state = value;
                Debug.Log($"Player '{displayName}' state changed to: {state}");
            }
        }
    }

    // Helper method to check on state flags
    public bool HasState(PlayerState checkState)
    {
        return (state & checkState) == checkState;
    }
    public void AddState(PlayerState newState)
    {
        State |= newState;
    }
    public void RemoveState(PlayerState removeState)
    {
        State &= ~removeState;
    }

}
