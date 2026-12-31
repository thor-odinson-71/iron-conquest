using UnityEngine;

public enum BonusCardType
{
    Infantry,
    Cavalry,
    Artillery,
    Wildcard
}

[System.Serializable]
public class BonusCardIconEntry
{
    public BonusCardType type;
    public Sprite icon;
}