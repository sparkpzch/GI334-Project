using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class TownBuildingState
{
    public BuildingType buildingType;
    public bool isBuilt;
    public int displayOrder;
    public List<LandUnit> assignedWorkers = new List<LandUnit>();
    public int schoolProgressTurns;

    public TownBuildingState(BuildingType type, bool built, int order)
    {
        buildingType = type;
        isBuilt = built;
        displayOrder = order;
    }
}

public struct TownTurnReport
{
    public string TownName;
    public int Population;
    public int FoodProduced;
    public int FoodConsumed;
    public int NetFood;
    public bool GrewNewColonist;
    public bool IsStarving;
    public bool LostColonistToStarvation;
    public int HammersProduced;
    public int CrossesProduced;
    public int BellsProduced;
    public int GoldFromCustomHouse;
    public int GoldFromNationToll;
    public BuildingType? CompletedBuilding;
    public bool TrainedExpert;
}

public static class TownEconomyProcessor
{
    public const int FOOD_PER_COLONIST = 2;
    public const int FOOD_FOR_GROWTH = 200;
    public const int DEFAULT_WAREHOUSE_CAP = 100;
    public const int UPGRADED_WAREHOUSE_CAP = 200;

    public static int GetWorkerOutput(BuildingData data, LandUnitType workerType, bool isStarving)
    {
        if (data == null || data.baseOutputPerWorker <= 0)
            return 0;

        int output = data.baseOutputPerWorker;
        if (data.hasExpertJob && workerType == data.expertJob)
            output *= 2; // Expert X2 production (Rubric #7)

        if (isStarving)
            output = Mathf.Max(1, Mathf.FloorToInt(output * 0.5f));

        return output;
    }

    public static TownTurnReport ProcessTurn(
        string townName,
        int[] warehouse,
        int[] rawYieldThisTurn,
        int population,
        ref int starvationTurns,
        IReadOnlyList<BuildingData> catalog,
        IReadOnlyList<TownBuildingState> states,
        bool isCoastal,
        ref BuildingType? activeConstruction,
        ref int constructionProgress,
        Func<int, int> getEuropeBidPrice = null,
        Nation? nation = null,
        bool isFirstColony = false)
    {
        var report = new TownTurnReport
        {
            TownName = townName,
            Population = Mathf.Max(1, population),
            FoodProduced = rawYieldThisTurn[0],
            FoodConsumed = Mathf.Max(1, population) * FOOD_PER_COLONIST
        };

        bool hasWarehouse = IsBuilt(states, BuildingType.Warehouse);
        bool hasDock = IsBuilt(states, BuildingType.Dock);
        bool hasPrintingPress = IsBuilt(states, BuildingType.PrintingPress);
        bool hasStable = IsBuilt(states, BuildingType.Stable);
        bool hasCustomHouse = IsBuilt(states, BuildingType.CustomHouse);
        int cap = hasWarehouse ? UPGRADED_WAREHOUSE_CAP : DEFAULT_WAREHOUSE_CAP;

        // 1. Gather raw field yields (Food + raw materials 0..7)
        if (hasDock && isCoastal)
            report.FoodProduced += 2;

        warehouse[0] += report.FoodProduced;
        float silverMult = nation.HasValue ? NationBonusService.GetSilverYieldMultiplier(nation.Value) : 1f;
        for (int i = 1; i < 8; i++)
        {
            int rawAmt = rawYieldThisTurn[i];
            if (i == NationBonusService.PRODUCT_SILVER && rawAmt > 0 && silverMult > 1f)
                rawAmt = Mathf.CeilToInt(rawAmt * silverMult);
            warehouse[i] = Mathf.Min(cap, warehouse[i] + rawAmt);
        }

        if (nation.HasValue)
        {
            report.GoldFromNationToll = NationBonusService.GetPassiveColonyTollGold(nation.Value, isCoastal || hasDock);
        }

        // 2. Food Consumption, Colony Growth & Starvation
        report.NetFood = report.FoodProduced - report.FoodConsumed;
        warehouse[0] -= report.FoodConsumed;

        if (warehouse[0] < 0)
        {
            warehouse[0] = 0;
            report.IsStarving = true;
            starvationTurns++;
            if (starvationTurns >= 2 && report.Population > 1)
            {
                report.LostColonistToStarvation = true;
                starvationTurns = 0;
            }
        }
        else
        {
            starvationTurns = 0;
            if (warehouse[0] >= FOOD_FOR_GROWTH)
            {
                warehouse[0] -= FOOD_FOR_GROWTH;
                report.GrewNewColonist = true;
            }
            warehouse[0] = Mathf.Min(cap, warehouse[0]);
        }

        // 3. Process Buildings (Workshops + Civic)
        if (catalog != null && states != null)
        {
            for (int i = 0; i < states.Count; i++)
            {
                var st = states[i];
                if (!st.isBuilt) continue;

                BuildingData data = FindData(catalog, st.buildingType);
                if (data == null) continue;

                // Passive Town Hall base +1 bell so colonies slowly generate liberty
                if (data.buildingType == BuildingType.TownHall)
                    report.BellsProduced += 1;

                // Passive Church base +1 cross so building a Church immediately draws immigrants
                if (data.buildingType == BuildingType.Church)
                    report.CrossesProduced += 1;

                if (st.assignedWorkers == null || st.assignedWorkers.Count == 0)
                    continue;

                int totalPotential = 0;
                for (int w = 0; w < st.assignedWorkers.Count; w++)
                {
                    var worker = st.assignedWorkers[w];
                    if (worker == null) continue;
                    totalPotential += GetWorkerOutput(data, worker.LandUnitType, report.IsStarving);
                }

                if (data.producesBells)
                {
                    int bells = totalPotential;
                    if (hasPrintingPress)
                        bells = Mathf.CeilToInt(bells * 1.5f);
                    report.BellsProduced += bells;
                }
                else if (data.producesCrosses)
                {
                    report.CrossesProduced += totalPotential;
                }
                else if (data.producesHammers && data.inputProductId >= 0)
                {
                    int consumed = Mathf.Min(totalPotential, warehouse[data.inputProductId]);
                    warehouse[data.inputProductId] -= consumed;
                    report.HammersProduced += consumed;
                }
                else if (data.inputProductId >= 0 && data.outputProductId >= 0)
                {
                    int availableIn = warehouse[data.inputProductId];
                    int roomOut = Mathf.Max(0, cap - warehouse[data.outputProductId]);
                    int produced = Mathf.Min(totalPotential, Mathf.Min(availableIn, roomOut));
                    if (produced > 0)
                    {
                        warehouse[data.inputProductId] -= produced;
                        warehouse[data.outputProductId] += produced;
                    }
                }
                else if (data.trainsExperts)
                {
                    st.schoolProgressTurns++;
                    if (st.schoolProgressTurns >= 3)
                    {
                        st.schoolProgressTurns = 0;
                        report.TrainedExpert = true;
                    }
                }
            }
        }

        // 4. Passive Stable horse breeding
        if (hasStable && warehouse[0] >= 40 && warehouse[8] < cap)
        {
            warehouse[8] = Mathf.Min(cap, warehouse[8] + 2);
        }

        // 5. Passive Custom House auto-sale of surplus finished goods (> 50)
        if (hasCustomHouse && getEuropeBidPrice != null)
        {
            int[] exportIds = { 9, 10, 11, 12, 7 }; // Rum, Cigar, Cloth, Coat, Silver
            foreach (int pid in exportIds)
            {
                if (warehouse[pid] > 50)
                {
                    int excess = warehouse[pid] - 50;
                    warehouse[pid] = 50;
                    float saleMult = nation.HasValue ? NationBonusService.GetEuropeSaleMultiplier(nation.Value, pid) : 1f;
                    int unitGold = Mathf.Max(1, getEuropeBidPrice(pid));
                    report.GoldFromCustomHouse += Mathf.RoundToInt(excess * unitGold * saleMult);
                }
            }
        }

        // 6. Apply Hammers to Active Construction
        if (activeConstruction.HasValue && report.HammersProduced > 0 && catalog != null && states != null)
        {
            BuildingData targetData = FindData(catalog, activeConstruction.Value);
            TownBuildingState targetState = FindState(states, activeConstruction.Value);
            if (targetData != null && targetState != null && !targetState.isBuilt)
            {
                float buildMult = nation.HasValue
                    ? NationBonusService.GetConstructionHammerMultiplier(nation.Value, activeConstruction.Value, isFirstColony)
                    : 1f;
                int effectiveHammers = Mathf.CeilToInt(report.HammersProduced * buildMult);
                constructionProgress += effectiveHammers;
                bool hasTools = targetData.toolCost <= 0 || warehouse[14] >= targetData.toolCost;
                if (constructionProgress >= targetData.hammerCost && hasTools)
                {
                    if (targetData.toolCost > 0)
                        warehouse[14] -= targetData.toolCost;

                    targetState.isBuilt = true;
                    report.CompletedBuilding = activeConstruction.Value;
                    activeConstruction = null;
                    constructionProgress = 0;
                }
            }
        }

        return report;
    }

    public static bool IsBuilt(IReadOnlyList<TownBuildingState> states, BuildingType type)
    {
        if (states == null) return false;
        for (int i = 0; i < states.Count; i++)
            if (states[i].buildingType == type)
                return states[i].isBuilt;
        return false;
    }

    public static BuildingData FindData(IReadOnlyList<BuildingData> catalog, BuildingType type)
    {
        if (catalog == null) return null;
        for (int i = 0; i < catalog.Count; i++)
            if (catalog[i] != null && catalog[i].buildingType == type)
                return catalog[i];
        return null;
    }

    public static TownBuildingState FindState(IReadOnlyList<TownBuildingState> states, BuildingType type)
    {
        if (states == null) return null;
        for (int i = 0; i < states.Count; i++)
            if (states[i].buildingType == type)
                return states[i];
        return null;
    }
}
