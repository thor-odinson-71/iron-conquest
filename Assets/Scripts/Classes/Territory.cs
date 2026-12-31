using System;
using System.Collections.Generic;

[Serializable]
public class MapPoint
{
    public float x;
    public float y;
}

[Serializable]
public class TerritoryDatabase
{
    public List<TerritoryData> territories;
}

[Serializable]
public class TerritoryData
{
    public string id;
    public string displayName;
    public string continent;
    [NonSerialized] public Continent continentEnum;
    public string color;
    public List<string> neighbors;
    public MapPoint namePosition;
    public MapPoint armyPosition;
    [NonSerialized] public List<int> fillIndices = new();
    [NonSerialized] public List<int> edgeIndices = new();

    // Später Gameplay
    [NonSerialized] public int armyCount = 0;
    [NonSerialized] public Player owner;
    public string cardType;

    [System.NonSerialized] public BonusCardType cardTypeEnum;
}

public class TerritoryPixelCache
{
    public List<int> fillIndices = new();
    public List<int> edgeIndices = new();
}