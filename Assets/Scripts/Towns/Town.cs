using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class Town : MonoBehaviour, IPointerClickHandler
{
    private static readonly string[] ColonialTownNames =
    {
        "Jamestown", "Plymouth", "Roanoke", "Boston", "Charleston",
        "Quebec", "Montreal", "Port Royal", "Veracruz", "Havana",
        "New Amsterdam", "Fort Orange", "Bahia", "Recife", "Savannah", "Norfolk"
    };
    private static int nextTownNameIndex = 0;

    [SerializeField]
    private string townName = "New Colony";
    public string TownName { get { return townName; } set { townName = value; } }

    [SerializeField]
    protected Faction faction;
    public Faction Faction { get { return faction; } }

    [SerializeField]
    protected int visualRange;
    public int VisualRange { get { return visualRange; } }

    [SerializeField]
    private Vector2 curPos;
    public Vector2 CurPos { get { return curPos; } set { curPos = value; } }

    [SerializeField]
    protected Hex curHex;
    public Hex CurHex { get { return curHex; } set { curHex = value; } }

    [Header("Town")]
    [SerializeField]
    protected SpriteRenderer townSprite;
    public SpriteRenderer TownSprite { get { return townSprite; } }

    [Header("Border")]
    [SerializeField]
    protected SpriteRenderer borderSprite;

    [Header("Flag")]
    [SerializeField]
    protected SpriteRenderer flagSprite;

    [SerializeField]
    private int[] warehouse = new int[16];
    public int[] Warehouse { get { return warehouse; } set { warehouse = value; } }

    [SerializeField]
    private int[] totalYieldThisTurn = new int[16];
    public int[] TotalYieldThisTurn { get { return totalYieldThisTurn; } set { totalYieldThisTurn = value; } }

    [SerializeField]
    private int crossNum;
    public int CrossNum { get { return crossNum; } set { crossNum = value; } }

    [SerializeField]
    private int bellNum;
    public int BellNum { get { return bellNum; } set { bellNum = value; } }

    [SerializeField]
    private List<TownBuildingState> buildingStates = new List<TownBuildingState>();
    public List<TownBuildingState> BuildingStates => buildingStates;

    [SerializeField]
    private int starvationTurns = 0;
    public int StarvationTurns => starvationTurns;
    public bool IsStarving => starvationTurns > 0;

    private BuildingType? activeConstruction = BuildingType.Stockade;
    public BuildingType? ActiveConstruction { get => activeConstruction; set => activeConstruction = value; }

    [SerializeField]
    private int constructionProgress = 0;
    public int ConstructionProgress { get => constructionProgress; set => constructionProgress = value; }

    public TownTurnReport LastTurnReport { get; private set; }

    [SerializeField]
    protected GameManager gameManager;

    public void TownInit(GameManager gameMgr, Faction fact)
    {
        gameManager = gameMgr;
        faction = fact;
        flagSprite.sprite = fact.FlagIcon;
        townSprite.sprite = fact.TownIcon;

        if (fact.IsEuropean)
        {
            string[] nationNames = NationBonusService.GetColonialTownNames(fact.Nation);
            int idx = fact.Towns != null ? fact.Towns.Count : nextTownNameIndex;
            townName = idx < nationNames.Length
                ? nationNames[idx]
                : ColonialTownNames[nextTownNameIndex % ColonialTownNames.Length];
            nextTownNameIndex++;
        }
        else
        {
            townName = $"{fact.Nation} Village";
        }

        // Seed starter supplies so colonies can immediately begin refining and survive early turns
        warehouse[0] = 30; // Starter Food buffer
        warehouse[5] = 20; // Starter Lumber for Carpenters

        InitializeBuildings();

        // Kingdom of Portugal — First Colony Founding: 1 free sugar processing building
        bool isFirstColony = fact.IsEuropean && (fact.Towns == null || fact.Towns.Count == 0);
        var freeBuilding = NationBonusService.GetFirstColonyFreeBuilding(fact.Nation, isFirstColony);
        if (freeBuilding.HasValue)
        {
            var st = TownEconomyProcessor.FindState(buildingStates, freeBuilding.Value);
            if (st != null) st.isBuilt = true;
        }
    }

    private void InitializeBuildings()
    {
        buildingStates.Clear();
        var catalog = gameManager != null ? gameManager.BuildingDatabase : null;
        for (int i = 0; i < 16; i++)
        {
            BuildingType bt = (BuildingType)i;
            bool startsBuilt = i <= (int)BuildingType.FurTradersHouse; // Core workshops & Town Hall built on founding
            if (catalog != null)
            {
                var data = TownEconomyProcessor.FindData(catalog, bt);
                if (data != null) startsBuilt = data.startsBuilt;
            }
            buildingStates.Add(new TownBuildingState(bt, startsBuilt, i));
        }
        activeConstruction = BuildingType.Church;
        constructionProgress = 0;
    }

    public bool HasBuilding(BuildingType type) => TownEconomyProcessor.IsBuilt(buildingStates, type);

    public int GetWarehouseCap() =>
        HasBuilding(BuildingType.Warehouse)
            ? TownEconomyProcessor.UPGRADED_WAREHOUSE_CAP
            : TownEconomyProcessor.DEFAULT_WAREHOUSE_CAP;

    public int GetPopulationCount()
    {
        int pop = 0;
        if (curHex != null)
        {
            foreach (var u in curHex.UnitsInHex)
            {
                if (u != null && u.UnitType == UnitType.Land && u.Faction == faction && u.UnitStatus != UnitStatus.OnBoard)
                    pop++;
            }
            if (gameManager != null)
            {
                var around = HexCalculator.GetHexAround(gameManager.AllHexes, curHex);
                foreach (var h in around)
                {
                    if (h != null && h.Labor != null && h.Labor.Faction == faction)
                        pop++;
                }
            }
        }
        foreach (var st in buildingStates)
        {
            if (st.assignedWorkers != null)
                pop += st.assignedWorkers.Count;
        }
        return Mathf.Max(1, pop);
    }

    public int GetFoodConsumptionPerTurn() => GetPopulationCount() * TownEconomyProcessor.FOOD_PER_COLONIST;

    public bool IsCoastal()
    {
        if (curHex == null || gameManager == null) return false;
        var around = HexCalculator.GetHexAround(gameManager.AllHexes, curHex);
        foreach (var h in around)
            if (h != null && h.HexType == HexType.Ocean)
                return true;
        return false;
    }

    public bool AssignWorkerToBuilding(LandUnit unit, BuildingType type)
    {
        if (unit == null) return false;
        var st = TownEconomyProcessor.FindState(buildingStates, type);
        if (st == null || !st.isBuilt)
            return false;

        int maxWorkers = 3;
        var data = gameManager != null ? TownEconomyProcessor.FindData(gameManager.BuildingDatabase, type) : null;
        if (data != null) maxWorkers = data.maxWorkers;

        if (st.assignedWorkers.Contains(unit))
            return true;
        if (st.assignedWorkers.Count >= maxWorkers)
            return false;

        RemoveWorkerFromAllBuildings(unit);
        st.assignedWorkers.Add(unit);
        unit.UnitStatus = UnitStatus.WorkInTown;
        unit.gameObject.SetActive(false);

        if (curHex != null && curHex.UnitsInHex.Contains(unit))
            curHex.UnitsInHex.Remove(unit);

        gameManager?.NotifyGameStateChanged();
        return true;
    }

    public void RemoveWorkerFromAllBuildings(LandUnit unit)
    {
        if (unit == null) return;
        foreach (var st in buildingStates)
            st.assignedWorkers.Remove(unit);
    }

    public void ReturnWorkerOutside(LandUnit unit)
    {
        if (unit == null) return;
        RemoveWorkerFromAllBuildings(unit);
        unit.UnitStatus = UnitStatus.None;
        if (curHex != null && !curHex.UnitsInHex.Contains(unit))
            curHex.UnitsInHex.Add(unit);
        gameManager?.NotifyGameStateChanged();
    }

    public void SwapBuildingOrder(int indexA, int indexB)
    {
        if (indexA < 0 || indexB < 0 || indexA >= buildingStates.Count || indexB >= buildingStates.Count)
            return;
        var tmp = buildingStates[indexA];
        buildingStates[indexA] = buildingStates[indexB];
        buildingStates[indexB] = tmp;
        for (int i = 0; i < buildingStates.Count; i++)
            buildingStates[i].displayOrder = i;
    }

    public void AccumulateToWarehouse()
    {
        // Only run full colony economy for European colonies
        if (faction == null || !faction.IsEuropean)
        {
            for (int i = 0; i < 16; i++)
                warehouse[i] += totalYieldThisTurn[i];
            return;
        }

        if (buildingStates.Count == 0)
            InitializeBuildings();

        int pop = GetPopulationCount();
        var euMgr = EuropeManager.instance;

        bool isFirstColony = faction.Towns != null && faction.Towns.Count > 0 && faction.Towns[0] == this;
        var report = TownEconomyProcessor.ProcessTurn(
            townName,
            warehouse,
            totalYieldThisTurn,
            pop,
            ref starvationTurns,
            gameManager != null ? gameManager.BuildingDatabase : null,
            buildingStates,
            IsCoastal(),
            ref activeConstruction,
            ref constructionProgress,
            euMgr != null ? (pid => euMgr.EuropeStocks[pid].BidPrice) : null,
            faction.Nation,
            isFirstColony);

        LastTurnReport = report;
        crossNum = report.CrossesProduced;
        bellNum = report.BellsProduced;

        int totalGoldGain = report.GoldFromCustomHouse + report.GoldFromNationToll;
        if (totalGoldGain > 0)
            faction.Money += totalGoldGain;

        if (faction == gameManager.PlayerFaction)
        {
            if (report.CrossesProduced > 0 && euMgr != null)
                euMgr.AddCrosses(report.CrossesProduced);

            if (report.GrewNewColonist && curHex != null)
            {
                gameManager.SpawnFreeColonistInTown(this);
                AlertBannerController.Show(
                    AlertSeverity.Success,
                    $"{townName} Grew!",
                    $"Surplus Food (200) attracted a new Free Colonist to {townName}.");
            }

            if (report.IsStarving)
            {
                string detail = report.LostColonistToStarvation
                    ? $"{townName} ran out of food and lost 1 colonist! Assign a Farmer immediately."
                    : $"{townName} has a Food deficit ({report.FoodProduced} produced vs {report.FoodConsumed} consumed). Workshop output halved (-50%).";
                AlertBannerController.Show(AlertSeverity.Error, $"Starvation in {townName}", detail, 6f);
                DialogManager.instance?.ShowColonyStarvationAdvice(townName);
            }

            if (report.CompletedBuilding.HasValue)
            {
                var bData = TownEconomyProcessor.FindData(gameManager.BuildingDatabase, report.CompletedBuilding.Value);
                string bName = bData != null ? bData.buildingName : report.CompletedBuilding.Value.ToString();
                AlertBannerController.Show(
                    AlertSeverity.Success,
                    "Construction Complete",
                    $"{townName} finished building {bName}!");
                DialogManager.instance?.ShowFirstBuildingCompletedAdvice(townName, bName);
            }

            // Contextual Trade Advice if any export warehouse slot reaches >= 85% cap
            int whCap = GetWarehouseCap();
            int nearFullThreshold = Mathf.FloorToInt(whCap * 0.85f);
            for (int p = 1; p < 14; p++)
            {
                if (warehouse[p] >= nearFullThreshold && gameManager.ProductData != null && p < gameManager.ProductData.Length)
                {
                    DialogManager.instance?.ShowWarehouseNearFullAdvice(townName, gameManager.ProductData[p].productName);
                    break;
                }
            }

            if (report.TrainedExpert)
            {
                PromoteColonistInSchoolhouse();
            }
        }
    }

    private void PromoteColonistInSchoolhouse()
    {
        var school = TownEconomyProcessor.FindState(buildingStates, BuildingType.Schoolhouse);
        if (school == null || school.assignedWorkers.Count == 0) return;

        foreach (var w in school.assignedWorkers)
        {
            if (w != null && w.LandUnitType == LandUnitType.FreeColonists)
            {
                w.LandUnitType = LandUnitType.Farmers;
                AlertBannerController.Show(
                    AlertSeverity.Success,
                    "Schoolhouse Graduation",
                    $"A Free Colonist in {townName} graduated as an Expert Farmer (Food x2)!");
                break;
            }
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            if (faction == gameManager.PlayerFaction)
                gameManager.SetupCurrentTown(this);
        }

        if (eventData.button == PointerEventData.InputButton.Right)
        {
            if (gameManager.CurUnit != null && gameManager.CheckIfHexIsAdjacent(gameManager.CurUnit.CurHex, curHex))
            {
                if (faction == gameManager.PlayerFaction)
                    gameManager.CurUnit.PrepareMoveToHex(curHex);
            }
        }
    }
}
