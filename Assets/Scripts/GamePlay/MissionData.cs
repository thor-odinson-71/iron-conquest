using System;
using System.Collections.Generic;

[Serializable]
public class MissionDatabase
{
    public List<MissionData> missions;
}

[Serializable]
public class MissionData
{
    public string id;
    public string title;
    public string description;
    public string type;

    public List<string> continents;
    public int requiredTerritoryCount;
    public int minimumArmiesPerTerritory;
    public int additionalContinentCount;
}