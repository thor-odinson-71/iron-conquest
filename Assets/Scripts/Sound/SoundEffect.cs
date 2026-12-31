using UnityEngine;

public enum SoundEffect
{
    Click,
    Hover,
    Transition,
    Attack,
    RollDice,
    DiceWin,
    DiceLoss,
    TerritoryCaptured,
    PlayerDefeated,
    Victory
}
[System.Serializable]
public class SoundClip
{
    public SoundEffect Key;
    public AudioClip Sound;
    public bool IsUI;
}