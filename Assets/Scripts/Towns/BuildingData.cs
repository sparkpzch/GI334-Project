using UnityEngine;

public enum BuildingType
{
    TownHall = 0,
    CarpentersShop = 1,
    BlacksmithsHouse = 2,
    RumDistillersHouse = 3,
    TobacconistsHouse = 4,
    WeaversHouse = 5,
    FurTradersHouse = 6,
    Armory = 7,
    Church = 8,
    Dock = 9,
    Warehouse = 10,
    Stable = 11,
    Stockade = 12,
    Schoolhouse = 13,
    PrintingPress = 14,
    CustomHouse = 15
}

[CreateAssetMenu(fileName = "BuildingData", menuName = "Scriptable Objects/BuildingData")]
public class BuildingData : ScriptableObject
{
    public BuildingType buildingType;
    public string buildingName;
    public string shortDescription;
    public Sprite isolatedSprite;
    public Sprite bannerSprite;

    public bool startsBuilt;
    public int hammerCost = 40;
    public int toolCost = 0;

    [Header("Production Chain (-1 = none)")]
    public int inputProductId = -1;
    public int outputProductId = -1;
    public bool producesHammers;
    public bool producesCrosses;
    public bool producesBells;
    public int baseOutputPerWorker = 3;
    public int maxWorkers = 3;
    public LandUnitType expertJob = LandUnitType.FreeColonists;
    public bool hasExpertJob;

    [Header("Passive Effects")]
    public int defenseBonusPercent;
    public int warehouseCapOverride;
    public int coastalFoodBonus;
    public int bellsPercentBonus;
    public bool breedsHorses;
    public bool autoSellsSurplus;
    public bool trainsExperts;
}
