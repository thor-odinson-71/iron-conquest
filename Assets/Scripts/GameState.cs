using UnityEngine;

[System.Flags]
public enum GameState
{
    Undefined = 0,

    Initializing = 1 << 0,
    MenuMode = 1 << 1,
    GameOver = 1 << 2,

    AllocatingArmies = 1 << 3,
    PlacingArmies = 1 << 4,
    Attacking = 1 << 5,
    Regrouping = 1 << 6,
    FinishRound = 1 << 7,
    InitialPlacement = 1 << 8,
    Paused = 1 << 9
}

[System.Flags]
public enum PlayerState
{
    None = 0,
    Active = 1 << 0,
    Defeated = 1 << 1,
    Won = 1 << 2
}

[System.Serializable]
public class GameStateIconEntry
{
    public GameState state;
    public Sprite icon;
}