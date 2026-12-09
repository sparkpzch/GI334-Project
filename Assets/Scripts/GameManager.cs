using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

public class GameManager : MonoBehaviour
{
    [SerializeField]
    private Grid grid;

    [SerializeField]
    private Transform hexParent;

    [SerializeField]
    private GameObject hexPrefab;

    public const int WIDTH = 50; //no. of Column in this map
    public const int HEIGHT = 60; //no. of Row in this map

    [SerializeField]
    private Hex[,] allHexes = new Hex[WIDTH, HEIGHT];
    public Hex[,] AllHexes { get { return allHexes; } }

    [SerializeField]
    private HexData[] hexData;
    public HexData[] HexData { get { return hexData; } }

    [SerializeField]
    private bool showingText;

    [SerializeField]
    private int oceanEdgeIndex;
    public int OceanEdgeIndex { get { return oceanEdgeIndex; } set { oceanEdgeIndex = value; } }

    [SerializeField]
    private Faction playerFaction;
    public Faction PlayerFaction { get { return playerFaction; } }

    [SerializeField]
    private Faction[] factions; //England, France, Spain, Netherland, Portugal
    public Faction[] Factions { get { return factions; } }

    [SerializeField]
    private FactionData[] factionData;
    public FactionData[] FactionData { get { return factionData; } }

    [SerializeField]
    private GameObject landUnitPrefab;

    [SerializeField]
    private GameObject navalUnitPrefab;

    [SerializeField]
    private GameObject townPrefab;

    [SerializeField]
    private Unit curUnit;
    public Unit CurUnit { get { return curUnit; } set { curUnit = value; } }

    [SerializeField]
    private Unit curTarget;
    public Unit CurTarget { get { return curTarget; } set { curTarget = value; } }

    [SerializeField]
    private Unit curAiUnit;
    public Unit CurAiUnit { get { return curAiUnit; } set { curAiUnit = value; } }

    [SerializeField]
    private LandUnitData[] landUnitData;
    public LandUnitData[] LandUnitData { get { return landUnitData; } }

    [SerializeField]
    private NavalUnitData[] navalUnitData;
    public NavalUnitData[] NavalUnitData { get { return navalUnitData; } }

    [SerializeField]
    private bool playerTurn = true;
    public bool PlayerTurn { get { return playerTurn; } set { playerTurn = value; } }

    [SerializeField]
    private int gameTurn = 1;
    public int GameTurn { get { return gameTurn; } set { gameTurn = value; } }

    [SerializeField]
    private int nativeTownNum;

    [SerializeField]
    private Town curTown;
    public Town CurTown { get { return curTown; } set { curTown = value; } }

    public const int ARCTICNORTH = HEIGHT - 2; //58
    public const int ARCTICSOUTH = 2;

    public const int TUNDRANORTH = HEIGHT - 6; //54
    public const int TUNDRASOUTH = 6;

    public const int GRASSNORTH = HEIGHT - 12; //48
    public const int GRASSSOUTH = 12;

    public const int PRAIRIENORTH = HEIGHT - 20; //40
    public const int PRAIRIESOUTH = 20;

    public const int SAVANNANORTH = HEIGHT - 24; //36
    public const int SAVANNASOUTH = 24;

    public const int TROPICALNORTH = HEIGHT - 30; //30
    public const int TROPICALSOUTH = 30;

    [SerializeField]
    private ProductData[] productData;
    public ProductData[] ProductData { get { return productData; } }

    [SerializeField]
    private BuildingData[] buildingDatabase;
    public BuildingData[] BuildingDatabase { get { return buildingDatabase; } }

    [SerializeField]
    private int year = 1600;
    public int Year { get { return year; } set { year = value; } }

    [SerializeField]
    private Unit winner;

    [SerializeField]
    private Unit loser;

    [SerializeField]
    private Faction curForeignFaction; //cur Faction that player's meeting
    public Faction CurForeignFaction { get { return curForeignFaction; } set { curForeignFaction = value; } }

    private bool foundNewLand = false; //has player found a new world?
    public bool FoundNewLand { get { return foundNewLand; } set { foundNewLand = value; } }

    private bool firstTimeMakeLandfall = false;
    public bool FirstTimeMakeLandfall { get { return firstTimeMakeLandfall; } set { firstTimeMakeLandfall = value; } }

    private bool firstColonyFounded = false;
    public bool FirstColonyFounded { get { return firstColonyFounded; } set { firstColonyFounded = value; } }

    private bool firstSaleCompleted = false;
    public bool FirstSaleCompleted { get { return firstSaleCompleted; } set { firstSaleCompleted = value; } }

    public event Action OnGameStateChanged;
    public event Action<Unit> OnUnitSelected;
    public event Action<Unit> OnUnitMoved;
    public event Action<Unit> OnForestCleared;
    public event Action<Town> OnColonyFounded;
    public event Action<int, int, int> OnFirstSaleCompleted;
    public event Action<int> OnTurnEnded;

    public void NotifyGameStateChanged() => OnGameStateChanged?.Invoke();
    public void NotifyUnitMoved(Unit unit) { OnUnitMoved?.Invoke(unit); OnGameStateChanged?.Invoke(); }
    public void NotifyForestClearedOrder(Unit unit) { OnForestCleared?.Invoke(unit); OnGameStateChanged?.Invoke(); }
    public void NotifyBuildSettlementOrder(Unit unit) { OnGameStateChanged?.Invoke(); }
    public void NotifyFirstSaleCompleted(int productId, int qty, int earned)
    {
        if (!firstSaleCompleted)
        {
            firstSaleCompleted = true;
            OnFirstSaleCompleted?.Invoke(productId, qty, earned);
        }
        OnGameStateChanged?.Invoke();
    }

    public static GameManager instance;

    void Awake()
    {
        instance = this;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        SetUpFaction();
        if (Settings.loadSavedGameOnStart && SaveGameManager.HasSaveFile())
        {
            Settings.loadSavedGameOnStart = false;
            if (SaveGameManager.LoadIntoGame(this))
                return;
        }

        SelectPlayerFaction();
        DetermineOcean();
        GenerateAllHexes();

        GenerateAllEuropeanShips();
        GenerateAllEuropeanExplorerUnits();
        GenerateAllNativeTowns();
        GenerateAllNativeUnits();

        ShowFirstKingDialogText();
        OnGameStateChanged?.Invoke();
    }

    // Update is called once per frame
    void Update()
    {
        if (Keyboard.current.iKey.wasPressedThisFrame)
            ToggleHexText();

        if (Keyboard.current.tabKey.wasPressedThisFrame)
            SelectNextPlayerUnit();

        if (Keyboard.current.backspaceKey.wasPressedThisFrame)
            RequestEndTurn();

        if (Keyboard.current.eKey.wasPressedThisFrame)
            EuropePanel();

        if (Keyboard.current.fKey.wasPressedThisFrame && curUnit != null)
            FortifySelectedUnit();
    }

    private void GenerateAllHexes()
    {
        for (int x = 0; x < WIDTH; x++)
        {
            for (int y = 0; y < HEIGHT; y++)
            {
                Vector3 hexPos = grid.GetCellCenterWorld(new Vector3Int(x, y));
                //Debug.Log(hexPos);

                GameObject hexObj = Instantiate(hexPrefab, hexPos, Quaternion.identity, hexParent);
                Hex hex = hexObj.GetComponent<Hex>();

                int n = Random.Range(oceanEdgeIndex - 3, oceanEdgeIndex + 4);

                if (x >= n)
                    hex.HexInit(x, y, hexPos, this, 0);//Ocean
                else
                {
                    /*int i = Random.Range(1, hexData.Length);
                    hex.HexInit(x, y, hexPos, this, i);//Land*/
                    GenerateAllBiomes(x, y, hex, hexPos);//Land
                }

                //Debug.Log($"{x}:{y}");
                allHexes[x, y] = hex;
            }
        }
    }

    private void ToggleHexText()
    {
        foreach (Hex hex in allHexes)
            hex.ToggleAllBasicText(!showingText);

        showingText = !showingText;
    }

    private void DetermineOcean()
    {
        oceanEdgeIndex = WIDTH - Random.Range(7, 10);
        //Debug.Log($"min:{oceanEdgeIndex}");
    }

    private void SetUpFaction()
    {
        for (int i = 0; i < factions.Length; i++)
        {
            factions[i].FactionInit(factionData[i]);
        }
    }

    public void SelectPlayerFaction()
    {
        int i = Settings.playerNationId;
        playerFaction = factions[i];
    }

    private void GenerateEuropeanShip(Faction faction, int yPos)
    {
        int x = WIDTH - 2; //near right edge of a map
        int y = yPos;
        Hex hex = allHexes[x, y];

        GameObject obj = Instantiate(navalUnitPrefab, hex.Pos, Quaternion.identity, faction.UnitParent);
        NavalUnit ship = obj.GetComponent<NavalUnit>();

        ship.UnitInit(this, faction, navalUnitData[0]); //Caravel
        ship.SetupPosition(hex);
        faction.Units.Add(ship); //First Unit of European nations is a ship

        if (faction == playerFaction)
        {
            ClearDarkFogAroundUnit(ship);
            SelectPlayerUnit(ship);
            CameraController.instance.MoveCamera(ship.CurPos);
            ship.Visible = true;
        }
        else
        {
            Hex destinationHex = FindNearestLandHexToLand(yPos);
            if (destinationHex != null)
                ship.SetUnitDestination(destinationHex);
        }
    }

    private void GenerateAllEuropeanShips()
    {
        int interval = HEIGHT / 5;
        int n = HEIGHT;

        List<int> spots = new List<int>();

        for (int i = 0; i < 5; i++)
        {
            n -= Random.Range(5, interval);
            spots.Add(n);
        }

        for (int i = 0; i < 5; i++)
        {
            int index = Random.Range(0, spots.Count);
            int yPosition = spots[index];
            spots.RemoveAt(index);
            GenerateEuropeanShip(factions[i], yPosition);
        }
    }

    public void ShowToggleBorder(Unit unit)
    {
        if (unit.Faction == playerFaction)
            unit.ToggleBorder(true, Color.green);
        else
            unit.ToggleBorder(true, Color.red);
    }

    public void ClearToggleBorder(Unit unit)
    {
        unit.ToggleBorder(false, Color.green);
    }

    public void FocusPlayerUnit(Unit unit)
    {
        ShowToggleBorder(unit);
    }

    public void ClearDarkFogAroundUnit(Unit unit)
    {
        if (unit == null)
            return;

        if (unit.CurHex == null)
            return;

        unit.CurHex.DiscoverHex();

        List<Hex> adjHexes = HexCalculator.GetHexAround(allHexes, unit.CurHex);

        //Debug.Log(adjHexes.Count);

        foreach (Hex hex in adjHexes)
        {
            hex.DiscoverHex();
        }
    }

    public void SelectPlayerUnit(Unit unit)
    {
        if (curUnit != null)
        {
            ClearToggleBorder(curUnit);
            curUnit.SetUnitToNormalLayerOrder();

            if (curUnit.UnitStatus == UnitStatus.OnBoard)
                curUnit.gameObject.SetActive(false);
        }

        if (unit.UnitType == UnitType.Land && unit.UnitStatus != UnitStatus.WorkInField && unit.UnitStatus != UnitStatus.Hidden)
        {
            unit.gameObject.SetActive(true);
            unit.SetUnitToFrontLayerOrder();
        }

        curUnit = unit;

        if (unit.UnitStatus != UnitStatus.Hidden)
            CameraController.instance.MoveCamera(curUnit.transform.position);

        HideOtherLandUnits(curUnit);
        FocusPlayerUnit(curUnit);

        if (curUnit is NavalUnit selectedShip)
            ShipDetailPanelController.ShowShip(selectedShip);
        else
            ShipDetailPanelController.HidePanel();

        OnUnitSelected?.Invoke(curUnit);
        OnGameStateChanged?.Invoke();
    }

    public bool CheckIfHexIsAdjacent(Hex centerHex, Hex targetHex)
    {
        List<Hex> adjHexes = HexCalculator.GetHexAround(allHexes, centerHex);

        return (adjHexes.Contains(targetHex)) ? true : false;
    }

    public void LeaveSeenFogAroundUnit(Unit unit)
    {
        unit.CurHex.SeenHex();

        List<Hex> adjHexes = HexCalculator.GetHexAround(allHexes, unit.CurHex);

        //Debug.Log(adjHexes.Count);

        foreach (Hex hex in adjHexes)
        {
            hex.SeenHex();
        }
    }

    public void ClearDarkFogAroundEveryUnit(Faction faction)
    {
        foreach (Unit unit in faction.Units)
        {
            //Debug.Log($"{unit.UnitName} discovers:");
            ClearDarkFogAroundUnit(unit);
        }
    }

    private void GenerateBiome(int x, int y, Hex hex, Vector3 hexPos, int defaultTerrain, List<int> otherTerrain)
    {
        int n = Random.Range(1, 101);

        if (n <= 50)
            hex.HexInit(x, y, hexPos, this, defaultTerrain);//Main Biome Land
        else
        {
            int i = Random.Range(0, otherTerrain.Count);
            hex.HexInit(x, y, hexPos, this, otherTerrain[i]);//Other Biome Land
        }
    }

    private void GenerateAllBiomes(int x, int y, Hex hex, Vector3 hexPos)
    {
        int n = Random.Range(1, 101);

        //Arctic
        if ((y >= 0 && y < ARCTICSOUTH) || (y >= ARCTICNORTH && y < HEIGHT))
        {
            GenerateBiome(x, y, hex, hexPos, 8, new List<int> { 5 });//Tundra
        }

        //Tundra
        else if ((y >= ARCTICSOUTH && y < TUNDRASOUTH) || (y >= TUNDRANORTH && y < ARCTICNORTH))
        {
            GenerateBiome(x, y, hex, hexPos, 5, new List<int> { 1 });//Grassland
        }

        //Grassland
        else if ((y >= TUNDRASOUTH && y < GRASSSOUTH) || (y >= GRASSNORTH && y < TUNDRANORTH))
        {
            GenerateBiome(x, y, hex, hexPos, 1, new List<int> { 2, 5 });//Prairie, Tundra
        }

        //Prairie
        else if ((y >= GRASSSOUTH && y < PRAIRIESOUTH) || (y >= PRAIRIENORTH && y < GRASSNORTH))
        {
            GenerateBiome(x, y, hex, hexPos, 2, new List<int> { 1, 3, 4 });//Grassland, Savanna, Plain
        }

        //Savanna
        else if ((y >= PRAIRIESOUTH && y < SAVANNASOUTH) || (y >= SAVANNANORTH && y < PRAIRIENORTH))
        {
            GenerateBiome(x, y, hex, hexPos, 3, new List<int> { 1, 2, 4, 6 });//Grassland, Prairie, Plain, Desert
        }

        //Tropical
        else if ((y >= SAVANNASOUTH && y < TROPICALSOUTH) || (y >= 30 && y < SAVANNANORTH))
        {
            GenerateBiome(x, y, hex, hexPos, 4, new List<int> { 1, 7 });//Plain, Swamp
        }

        //**Special Conditions**
        //Hills
        if (n > 80)
        {
            hex.ClearForest();
            GenerateBiome(x, y, hex, hexPos, 9, new List<int> { 10 });//Mountains
        }
    }

    private void GeneratePassengerUnit(Faction faction, Hex hex, int unitId, bool show, NavalUnit ship)//ship passengers
    {
        GameObject obj = Instantiate(landUnitPrefab, hex.Pos, Quaternion.identity, ship.PassengerParent.transform);
        LandUnit unit = obj.GetComponent<LandUnit>();

        unit.UnitInit(this, UIManager.instance, faction, landUnitData[unitId]);
        unit.SetupPosition(hex);

        unit.UnitStatus = UnitStatus.OnBoard;
        unit.TransportShip = ship;
        obj.SetActive(false);

        faction.Units.Add(unit);
        ship.Passengers.Add(unit);
    }

    private void GenerateAllEuropeanExplorerUnits()
    {
        for (int i = 0; i < 5; i++)
        {
            NavalUnit firstShip = factions[i].Units[0].gameObject.GetComponent<NavalUnit>();

            GeneratePassengerUnit(factions[i], firstShip.CurHex, 1, false, firstShip); //Veteran Soldiers
            GeneratePassengerUnit(factions[i], firstShip.CurHex, 2, false, firstShip); //Hardy Pioneers
        }
    }

    private int FindIndexOfCurUnit()
    {
        if (playerFaction.Units.Contains(curUnit))
        {
            for (int i = 0; i < playerFaction.Units.Count; i++)
            {
                if (curUnit == playerFaction.Units[i])
                    return i;
            }
            return -1;
        }
        else
            return -1;
    }

    public void SelectNextPlayerUnit()
    {
        if (playerFaction == null || playerFaction.Units.Count == 0)
            return;

        int i = FindIndexOfCurUnit();
        int count = playerFaction.Units.Count;
        for (int step = 1; step <= count; step++)
        {
            int idx = (i + step) % count;
            Unit candidate = playerFaction.Units[idx];
            if (candidate != null && candidate.UnitStatus != UnitStatus.Hidden && candidate.UnitStatus != UnitStatus.WorkInField && candidate.UnitStatus != UnitStatus.WorkInTown)
            {
                SelectPlayerUnit(candidate);
                return;
            }
        }
    }

    public void FortifySelectedUnit()
    {
        if (curUnit == null || curUnit.Faction != playerFaction || curUnit.UnitType != UnitType.Land)
            return;

        curUnit.UnitStatus = UnitStatus.Fortified;
        curUnit.MovePoint = 0;
        AlertBannerController.Show(AlertSeverity.Info, "Unit Fortified", $"{curUnit.UnitName} fortified (+50% combat defense).");
        OnGameStateChanged?.Invoke();
    }

    public void RequestDisbandSelectedUnit()
    {
        if (curUnit == null || curUnit.Faction != playerFaction)
            return;

        Unit target = curUnit;
        if (playerFaction.Units.Count <= 1)
        {
            AlertBannerController.Show(AlertSeverity.Warning, "Cannot Disband", "You cannot disband your last remaining unit.");
            return;
        }

        string extra = target is NavalUnit ship && (ship.CargoList.Count > 0 || ship.Passengers.Count > 0)
            ? $" WARNING: {ship.CargoList.Count} cargo stack(s) and {ship.Passengers.Count} passenger(s) aboard will also be lost!"
            : string.Empty;

        ConfirmDialogController.ShowConfirm(
            "Confirm Disband Unit",
            $"Permanently disband {target.UnitName}? This action cannot be undone.{extra}",
            "Disband Unit",
            () =>
            {
                SetupDeadUnit(target);
                curUnit = null;
                SelectPlayerFirstUnit();
                AlertBannerController.Show(AlertSeverity.Warning, "Unit Disbanded", $"{target.UnitName} has been removed from service.");
                OnGameStateChanged?.Invoke();
            },
            "Cancel",
            null,
            AlertSeverity.Error);
    }

    public int CountUnitsWithRemainingMoves()
    {
        if (playerFaction == null) return 0;
        int ready = 0;
        foreach (Unit u in playerFaction.Units)
        {
            if (u == null) continue;
            if (u.UnitStatus == UnitStatus.None && u.MovePoint > 0 && u.CurHex != null && u.gameObject.activeInHierarchy)
                ready++;
        }
        return ready;
    }

    public void RequestEndTurn()
    {
        if (!playerTurn) return;

        int readyUnits = CountUnitsWithRemainingMoves();
        if (readyUnits > 0)
        {
            ConfirmDialogController.ShowConfirm(
                "Confirm End Turn",
                $"You still have {readyUnits} active unit(s) with unused movement points this turn. End turn anyway?",
                "End Turn",
                () => Endturn(),
                "Keep Playing",
                null,
                AlertSeverity.Warning);
            return;
        }
        Endturn();
    }

    public void GenerateTown(Faction faction, Hex curHex)
    {
        GameObject obj = Instantiate(townPrefab, curHex.Pos, Quaternion.identity, faction.TownParent);
        Town town = obj.GetComponent<Town>();

        town.TownInit(this, faction);
        town.CurHex = curHex;
        town.CurPos = town.CurHex.Pos;
        faction.Towns.Add(town);

        curHex.HasTown = true;
        curHex.Town = town;

        curTown = town;

        if (faction == playerFaction)
        {
            bool wasFirst = !firstColonyFounded;
            if (!firstColonyFounded)
                firstColonyFounded = true;

            // Nation Passive: Great Britain (+2 starting colonists on first colony)
            int bonusColonists = NationBonusService.GetFirstColonyBonusColonists(faction.Nation, wasFirst);
            for (int c = 0; c < bonusColonists; c++)
                SpawnFreeColonistInTown(town);
            if (bonusColonists > 0)
            {
                AlertBannerController.Show(
                    AlertSeverity.Success,
                    "Roanoke Pioneer Charter",
                    $"{town.TownName} started with +{bonusColonists} bonus Free Colonists!",
                    6f);
            }

            // Nation Passive: Portugal (free Rum Distiller's House on first colony)
            if (NationBonusService.GetFirstColonyFreeBuilding(faction.Nation, wasFirst).HasValue)
            {
                AlertBannerController.Show(
                    AlertSeverity.Success,
                    "First Colony Founding",
                    $"{town.TownName} received a free Rum Distiller's House and +30% faster construction!",
                    6f);
            }

            OnColonyFounded?.Invoke(town);
            OnGameStateChanged?.Invoke();
        }
    }

    public LandUnit SpawnFreeColonistInTown(Town town)
    {
        if (town == null || town.CurHex == null || town.Faction == null)
            return null;

        GameObject obj = Instantiate(landUnitPrefab, town.CurHex.Pos, Quaternion.identity, town.Faction.UnitParent);
        LandUnit unit = obj.GetComponent<LandUnit>();
        unit.UnitInit(this, UIManager.instance, town.Faction, landUnitData[0]); // Free Colonists
        unit.SetupPosition(town.CurHex);
        town.CurHex.UnitsInHex.Add(unit);
        town.Faction.Units.Add(unit);
        OnGameStateChanged?.Invoke();
        return unit;
    }

    private void GenerateAllNativeTowns()
    {
        for (int i = 5; i < factions.Length; i++)
        {
            nativeTownNum = Random.Range(5, 10);

            for (int j = 0; j < nativeTownNum; j++)
            {
                int landEdge = oceanEdgeIndex - 1;

                int x = Random.Range(0, landEdge);
                int y = Random.Range(0, HEIGHT);
                Hex hex = allHexes[x, y];

                if (HexCalculator.CheckIfHexAroundHasTown(allHexes, hex))
                    continue;

                if (hex.HexType == HexType.Mountains || hex.HexType == HexType.Ocean)
                    continue;

                if (hex.HexType != HexType.Ocean)
                    GenerateTown(factions[i], hex);
            }
        }
    }

    private void GenerateLandUnit(Faction faction, Hex hex, int unitId, bool show)//normal land units
    {
        GameObject obj = Instantiate(landUnitPrefab, hex.Pos, Quaternion.identity, faction.UnitParent);
        LandUnit unit = obj.GetComponent<LandUnit>();

        unit.UnitInit(this, UIManager.instance, faction, landUnitData[unitId]);
        unit.SetupPosition(hex);
        unit.ShowHideSprite(show);

        faction.Units.Add(unit);
    }

    private void GenerateAllNativeUnits()
    {
        for (int i = 5; i < factions.Length; i++)
        {
            foreach (Town town in factions[i].Towns)
            {
                int id = factions[i].IsTropicalNatives ? 4 : 3;  //Tropical or Plain Indians

                for (int j = 0; j < 2; j++)
                {
                    GenerateLandUnit(factions[i], town.CurHex, id, false);
                }
            }
        }
    }

    public void CheckUnitClearingLand(Faction faction, Unit unit)
    {
        if (unit.UnitStatus == UnitStatus.Clearing)
        {
            unit.CurHex.ClearForest();
            unit.UnitStatus = UnitStatus.None;
            unit.ChangeStatusIcon();
        }
    }

    public void CheckUnitBuildingSettlement(Faction faction, Unit unit)
    {
        if (unit.UnitStatus == UnitStatus.Building)
        {
            GenerateTown(faction, unit.CurHex);
            unit.UnitStatus = UnitStatus.None;
            unit.ChangeStatusIcon();
        }
    }

    public void ResetAllUnits(Faction faction)
    {
        var unitsSnapshot = new List<Unit>(faction.Units);
        foreach (Unit unit in unitsSnapshot)
        {
            if (unit == null) continue;
            CheckUnitClearingLand(faction, unit);
            CheckUnitBuildingSettlement(faction, unit);
            unit.MovePoint = unit.MovePointMax;
        }
    }

    public void SelectAiUnit(Unit unit)
    {
        //Debug.Log($"{unit.Faction}:{unit.UnitName}");

        if (curUnit != null)
            ClearToggleBorder(curUnit);

        curAiUnit = unit;
        //UpdateCanGoHex();

        FocusPlayerUnit(curAiUnit);
        //Debug.Log($"{curAiUnit.Faction}:{curAiUnit.UnitName}");
    }

    public void SelectPlayerFirstUnit()
    {
        if (playerFaction.Units.Count > 0)
        {
            Unit firstUnit = playerFaction.Units[0];
            SelectPlayerUnit(firstUnit);
            CameraController.instance.MoveCamera(firstUnit.CurPos);
        }
    }

    public void Endturn()
    {
        if (playerTurn == false)
            return;

        if (curUnit != null)
            curUnit.ToggleBorder(false, Color.green);

        year++;
        DialogManager.instance.ToggleAiMoveDialog(true);

        UIManager.instance.CheckActiveUIPanel();
        EuropeManager.instance.UpdateShipInTransitTurn();

        Debug.Log("End Turn");
        AudioManager.Play(SfxId.EndTurn, 0.75f);
        playerTurn = false;
        OnTurnEnded?.Invoke(gameTurn);
        OnGameStateChanged?.Invoke();
        AIManager.instance.StartAITurn();
    }

    public NavalUnit CheckIfHexHasOurShipToBoard(Hex hex)
    {
        bool foundFullShip = false;
        NavalUnit fullShip = null;

        foreach (Unit unit in hex.UnitsInHex)
        {
            if (unit.UnitType == UnitType.Naval && unit.Faction == playerFaction)
            {
                NavalUnit ship = (NavalUnit)unit;
                if (ship.HasFreeSlot)
                    return ship;
                foundFullShip = true;
                fullShip = ship;
            }
        }

        if (foundFullShip && fullShip != null)
        {
            AlertBannerController.Show(ValidationService.ValidateBoardShip(
                fullShip.CargoList.Count,
                fullShip.Passengers.Count,
                fullShip.CargoHoldNum,
                fullShip.UnitName));
        }
        return null;
    }

    public void SetupCurrentTown(Town town)//setup town panel
    {
        curTown = town;
        Hex[] aroundHexes = HexCalculator.GetHexAroundToArray(allHexes, curTown.CurHex);

        UIManager.instance.ToggleTownPanel(true);
        UIManager.instance.SetupCurrentTown(curTown.CurHex, aroundHexes);
    }

    public void AccumulateStockAllTowns()
    {
        for (int i = 0; i < factions.Length; i++)
        {
            for (int j = 0; j < factions[i].Towns.Count; j++)
            {
                factions[i].Towns[j].AccumulateToWarehouse();
            }
        }
    }

    public void StartNewTurn()
    {
        playerTurn = true;
        SelectPlayerFirstUnit();
        AccumulateStockAllTowns();

        EuropeManager.instance.RandomImmigrantsToNewWorld();

        EuropeManager.instance.ConsumeEUStock();

        DialogManager.instance.ToggleAiMoveDialog(false);
    }

    public void HideOtherLandUnits(Unit thisUnit)
    {
        if (thisUnit.CurHex == null)
            return;

        foreach (Unit other in thisUnit.CurHex.UnitsInHex)
        {
            if (other.UnitType == UnitType.Land && other.Faction == playerFaction)
            {
                if (other != thisUnit)
                    other.gameObject.SetActive(false);
            }
        }
    }

    public void ShowOtherLandUnits(Unit thisUnit)
    {
        if (thisUnit.CurHex == null)
            return;

        foreach (Unit other in thisUnit.CurHex.UnitsInHex)
        {
            if (other.UnitType == UnitType.Land && other.Faction == playerFaction)
            {
                if (other != thisUnit && (other.UnitStatus != UnitStatus.WorkInField && other.UnitStatus != UnitStatus.OnBoard))
                {
                    other.gameObject.SetActive(true);
                    return;
                }
            }
        }
    }

    public void EuropePanel()
    {
        UIManager.instance.CheckEuropePanel();
    }

    public void CheckShipToEurope()
    {
        //Debug.Log("Checking Ship");
        foreach (Unit unit in playerFaction.Units)
        {
            if (unit.UnitType == UnitType.Naval && unit.CurHex != null)
            {
                if (unit.CurHex.X == WIDTH - 1)
                {
                    NavalUnit ship = (NavalUnit)unit;
                    CameraController.instance.MoveCamera(unit.CurPos);

                    //Debug.Log("Go to Europe?");
                    EuropeManager.instance.QuestionGoToEurope(ship);
                }
            }
        }
    }

    private void MoveEuropeanShip(NavalUnit ship)
    {
        int x = WIDTH - 2; //near right edge of a map
        int y = Random.Range(0, HEIGHT);
        Hex hex = allHexes[x, y];

        Debug.Log($"Position: {hex.Pos}");

        ship.SetupPosition(hex);
        ship.gameObject.SetActive(true);
        ship.gameObject.transform.position = ship.CurPos;

        ClearDarkFogAroundUnit(ship);
        SelectPlayerUnit(ship);
        CameraController.instance.MoveCamera(ship.CurPos);
        ship.Visible = true;
    }

    public void CheckToGenerateShipFromEurope(NavalUnit ship)
    {
        int y = Random.Range(0, HEIGHT);

        if (!playerFaction.Units.Contains(ship))
        {
            Debug.Log("New Ship");
            GenerateEuropeanShip(playerFaction, y);
        }
        else
        {
            Debug.Log("Old Ship");
            MoveEuropeanShip(ship);
        }
    }

    public void SetupDeadUnit(Unit deadUnit)
    {
        if (deadUnit == null) return;
        Faction faction = deadUnit.Faction;
        Hex hex = deadUnit.CurHex;

        if (deadUnit.UnitType == UnitType.Naval)
        {
            NavalUnit ship = (NavalUnit)deadUnit;

            foreach (LandUnit passenger in ship.Passengers)
            {
                if (passenger == null) continue;
                if (hex != null && hex.UnitsInHex.Contains(passenger))
                    hex.UnitsInHex.Remove(passenger);

                if (faction != null) faction.Units.Remove(passenger);
                Destroy(passenger.gameObject);
            }
        }

        if (hex != null && hex.UnitsInHex.Contains(deadUnit))
            hex.UnitsInHex.Remove(deadUnit);

        if (faction != null) faction.Units.Remove(deadUnit);

        if (deadUnit.gameObject != null)
            Destroy(deadUnit.gameObject);
    }

    private void ShowMilitaryResultDialog(Unit winnerUnit, Unit loserUnit)
    {
        if (winnerUnit == null || loserUnit == null) return;
        Unit playerUnit = null;

        if (winnerUnit.Faction == playerFaction)
            playerUnit = winnerUnit;
        else if (loserUnit.Faction == playerFaction)
            playerUnit = loserUnit;

        if (playerUnit != null)
        {
            if (playerUnit.UnitType == UnitType.Naval)
                DialogManager.instance.ShowNavalCombatResult(winnerUnit, loserUnit);
            else
                DialogManager.instance.ShowArmyCombatResult(winnerUnit, loserUnit);
        }
        else if (winnerUnit.Faction.MetByPlayer || loserUnit.Faction.MetByPlayer)
            DialogManager.instance.ShowScoutCombatResult(winnerUnit, loserUnit);
    }

    private void ExecuteCombatResolved(Unit attacker, Unit defender, CombatPreviewData preview)
    {
        bool attackerWins = CombatCalculator.ResolveAttackerWins(preview);
        winner = attackerWins ? attacker : defender;
        loser = attackerWins ? defender : attacker;

        attacker.MovePoint = Mathf.Max(0, attacker.MovePoint - (defender.CurHex != null ? defender.CurHex.MoveCost : 1));

        bool involvesPlayer = attacker.Faction == playerFaction || defender.Faction == playerFaction;
        if (involvesPlayer)
        {
            CombatAnimator.EnsureExists().PlayCombatSequence(attacker, defender, winner, loser, () =>
            {
                ApplyNationCombatVictoryBounties(winner, loser);
                SetupDeadUnit(loser);
                ShowMilitaryResultDialog(winner, loser);
                OnGameStateChanged?.Invoke();
            });
        }
        else
        {
            SetupDeadUnit(loser);
            ShowMilitaryResultDialog(winner, loser);
        }
    }

    private void ApplyNationCombatVictoryBounties(Unit winnerUnit, Unit loserUnit)
    {
        if (winnerUnit == null || loserUnit == null || winnerUnit.Faction != playerFaction)
            return;

        // Spanish Empire: Ransom Room of Cajamarca (+150 Gold vs indigenous forces)
        bool defeatedNative = loserUnit.Faction != null && !loserUnit.Faction.IsEuropean;
        int ransomGold = NationBonusService.GetNativeCombatRansomGold(playerFaction.Nation, defeatedNative);
        if (ransomGold > 0)
        {
            playerFaction.Money += ransomGold;
            AudioManager.Play(SfxId.Coin, 0.85f);
            AlertBannerController.Show(
                AlertSeverity.Success,
                "Ransom Room of Cajamarca",
                $"Victory over {loserUnit.Faction.Nation} yielded +{ransomGold} Gold ransom!",
                5.5f);
        }

        // Kingdom of Portugal: Anti-Corsair Coastal Patrol (+100 Gold & +20 Lumber vs ships)
        var (bountyGold, bountyLumber) = NationBonusService.GetNavalVictoryBounty(playerFaction.Nation, loserUnit.UnitType == UnitType.Naval);
        if (bountyGold > 0)
        {
            playerFaction.Money += bountyGold;
            if (playerFaction.Towns != null && playerFaction.Towns.Count > 0 && playerFaction.Towns[0] != null)
                playerFaction.Towns[0].Warehouse[NationBonusService.PRODUCT_LUMBER] += bountyLumber;
            AudioManager.Play(SfxId.Coin, 0.85f);
            AlertBannerController.Show(
                AlertSeverity.Success,
                "Anti-Corsair Coastal Patrol",
                $"Sinking the enemy vessel awarded +{bountyGold} Gold and +{bountyLumber} Lumber!",
                5.5f);
        }
    }

    public void StartCombat(Unit attacker, Unit defender)
    {
        if (attacker == null || defender == null)
            return;

        var preview = CombatCalculator.Evaluate(attacker, defender);

        // For player-initiated attacks, show interactive pre-combat Combat Analysis preview first (Feedback #5)
        if (attacker.Faction == playerFaction)
        {
            AudioManager.Play(SfxId.Click, 0.7f);
            CombatAnalysisPanelController.Show(attacker, defender, preview, () =>
            {
                ExecuteCombatResolved(attacker, defender, preview);
            });
            return;
        }

        ExecuteCombatResolved(attacker, defender, preview);
    }

    public void ShowFirstKingDialogText()
    {
        DialogManager.instance.ShowFirstKingQuestDialogText();
    }

    public bool CheckIfAroundHexHasTown(Hex hex)
    {
        return HexCalculator.CheckIfHexAroundHasTown(allHexes, hex);
    }

    public void CheckUnmetFaction(Unit unit)
    {
        Faction faction = null;

        if (unit.Faction == playerFaction)
            faction = HexCalculator.CheckNeverMetFaction(allHexes, unit);
        else if (unit.Faction.MetByPlayer == false)
            faction = HexCalculator.UnMetFactionCheckForPlayer(allHexes, unit);

        if (faction != null)
        {
            curForeignFaction = faction;
            DialogManager.instance.ToggleForeignDialog(true);
        }
    }

    //Ship bought from Europe in Map01 as hidden ship at x, y (0, 0)
    public NavalUnit GenerateHiddenShip(int id)
    {
        Hex hex = allHexes[0, 0];

        GameObject obj = Instantiate(navalUnitPrefab, hex.Pos, Quaternion.identity, playerFaction.UnitParent);
        NavalUnit ship = obj.GetComponent<NavalUnit>();

        ship.UnitInit(this, playerFaction, navalUnitData[id]);
        ship.SetupPosition(hex);
        playerFaction.Units.Add(ship);
        ship.UnitStatus = UnitStatus.Hidden;

        return ship;
    }

    public bool CheckShipPriceAndMoney(int i)
    {
        if (playerFaction.Money < navalUnitData[i].price)
            return false;
        else
            return true;
    }

    public void PayShipPrice(int i)
    {
        playerFaction.Money -= navalUnitData[i].price;
    }

    public bool CheckLandUnitPriceAndMoney(int i)
    {
        if (playerFaction.Money < landUnitData[i].price)
            return false;
        else
            return true;
    }

    //Land Unit bought from Europe in Map01 as hidden land unit at x, y (0, 0)
    public LandUnit GenerateHiddenLandUnit(int id)
    {
        Hex hex = allHexes[0, 0];

        GameObject obj = Instantiate(landUnitPrefab, hex.Pos, Quaternion.identity, playerFaction.UnitParent);
        LandUnit unit = obj.GetComponent<LandUnit>();

        unit.UnitInit(this, UIManager.instance, playerFaction, landUnitData[id]);
        unit.SetupPosition(hex);
        playerFaction.Units.Add(unit);
        unit.UnitStatus = UnitStatus.Hidden;

        return unit;
    }

    public void PayUnitPrice(int i)
    {
        playerFaction.Money -= landUnitData[i].price;
    }

    public void CheckIfPassengerReadyToBoardShip(NavalUnit ship, Hex hex, Faction faction)
    {
        List<Unit> unitsToRemove = new List<Unit>();

        foreach (Unit unit in hex.UnitsInHex)
        {
            if (unit.UnitType == UnitType.Land && unit.UnitStatus == UnitStatus.ToBoard)
            {
                if (ship.HasFreeSlot)
                {
                    LandUnit landUnit = (LandUnit)unit;
                    landUnit.BoardingShip(ship);
                    landUnit.gameObject.SetActive(false);
                    unitsToRemove.Add(unit);
                }
                else if (faction == playerFaction)
                {
                    AlertBannerController.Show(ValidationService.ValidateBoardShip(
                        ship.CargoList.Count,
                        ship.Passengers.Count,
                        ship.CargoHoldNum,
                        ship.UnitName));
                }
            }
        }

        foreach (Unit unit in unitsToRemove)
            hex.UnitsInHex.Remove(unit);
    }

    public void CheckPassengerArriving(NavalUnit ship, Hex hex, Faction faction)
    {
        foreach (LandUnit unit in ship.Passengers)
        {
            //ArriveAtPort
            unit.UnitStatus = UnitStatus.None;
            unit.ChangeStatusIcon();
            unit.transform.parent = faction.UnitParent.transform;
            unit.TransportShip = null;
        }
        ship.Passengers.Clear();
    }

    private Hex FindNearestLandHexToLand(int y)
    {
        int min = oceanEdgeIndex - 3;
        int max = oceanEdgeIndex + 4;

        Hex destHex = null;

        for (int x = min; x <= max; x++)
        {
            //Debug.Log($"checking:{x},{y}");
            if (allHexes[x, y].HexType != HexType.Ocean)
            {
                //Debug.Log($"found:{x},{y}");
                destHex = allHexes[x, y];
            }
        }
        return destHex;
    }

    public int GetIfProductIDDoubledFromExpert(Hex hex)
    {
        LandUnit landUnit = (LandUnit)hex.Labor;
        if (landUnit == null)
            return -1;

        int productID = -1;

        switch (landUnit.LandUnitType)
        {
            case LandUnitType.Farmers:
                if (hex.HexType != HexType.Ocean)
                    productID = 0;//Corn
                break;
            case LandUnitType.Fishermen:
                if (hex.HexType == HexType.Ocean)
                    productID = 0;//Fish
                break;
            case LandUnitType.SugarPlanters:
                productID = 1;
                break;
            case LandUnitType.TobaccoPlanters:
                productID = 2;
                break;
            case LandUnitType.CottonPlanters:
                productID = 3;
                break;
            case LandUnitType.FurTrappers:
                productID = 4;
                break;
            case LandUnitType.Lumberjacks:
                productID = 5;
                break;
            case LandUnitType.OreMiners:
                productID = 6;
                break;
            case LandUnitType.SilverMiners:
                productID = 7;
                break;
            case LandUnitType.Ranchers:
                productID = 8;
                break;
            case LandUnitType.RumDistillers:
                productID = 9;
                break;
            case LandUnitType.Tobacconists:
                productID = 10;
                break;
            case LandUnitType.CottonWeavers:
                productID = 11;
                break;
            case LandUnitType.FurTraders:
                productID = 12;
                break;
            case LandUnitType.Blacksmiths:
                productID = 14;
                break;
            case LandUnitType.Gunsmiths:
                productID = 15;
                break;
            case LandUnitType.Carpenters:
                productID = 16;//Hammers
                break;
            case LandUnitType.FirebrandPreachers:
                productID = 17;//Crosses
                break;
            case LandUnitType.Statesmen:
                productID = 18;//Bells
                break;
        }
        return productID;
    }

    public void ToAttackNationAtPeace(Unit defender)
    {
        if (defender.Faction != null)
        {
            curForeignFaction = defender.Faction;
            curTarget = defender;
            DialogManager.instance.ToggleArmyDialog(true);
            DialogManager.instance.WhetherToDeclareWarOnNation();
        }
    }

    public bool CheckIfHexAroundHasLand(Hex hex)
    {
        return HexCalculator.CheckIfHexAroundHasLand(allHexes, hex);
    }

    public void CheckIfFoundNewLand(Hex hex)
    {
        if (foundNewLand == false)
        {
            if (CheckIfHexAroundHasLand(hex))
            {
                DialogManager.instance.ToggleNewLandEvent(true);
                foundNewLand = true;
            }
        }
    }

    public void CheckIfFirstTimeMakeLandfall(Hex hex)
    {
        if (firstTimeMakeLandfall == false && hex.HexType != HexType.Ocean)
        {
            DialogManager.instance.ToggleMakeLandfallEvent(true);
            firstTimeMakeLandfall = true;
        }
    }

    public void RebuildHexesFromSave(List<HexSaveRecord> records)
    {
        foreach (var rec in records)
        {
            if (rec.x < 0 || rec.x >= WIDTH || rec.y < 0 || rec.y >= HEIGHT) continue;
            Vector3 hexPos = grid.GetCellCenterWorld(new Vector3Int(rec.x, rec.y));
            GameObject hexObj = Instantiate(hexPrefab, hexPos, Quaternion.identity, hexParent);
            Hex hex = hexObj.GetComponent<Hex>();
            int dataIdx = Mathf.Clamp(rec.hexType, 0, hexData.Length - 1);
            hex.HexInit(rec.x, rec.y, hexPos, this, dataIdx);
            if (rec.hasForest && !hex.HasForest)
                hex.SetForest(true);
            else if (!rec.hasForest && hex.HasForest)
                hex.ClearForest();
            if (rec.isDiscovered)
                hex.DiscoverHex();
            allHexes[rec.x, rec.y] = hex;
        }
    }

    public void RestorePlayerTownFromSave(TownSaveRecord rec)
    {
        if (rec.x < 0 || rec.x >= WIDTH || rec.y < 0 || rec.y >= HEIGHT) return;
        Hex hex = allHexes[rec.x, rec.y];
        if (hex == null) return;

        GameObject obj = Instantiate(townPrefab, hex.Pos, Quaternion.identity, playerFaction.TownParent);
        Town town = obj.GetComponent<Town>();
        town.TownInit(this, playerFaction);
        town.TownName = rec.townName;
        town.CurHex = hex;
        town.CurPos = hex.Pos;
        hex.HasTown = true;
        hex.Town = town;

        if (rec.warehouse != null)
            Array.Copy(rec.warehouse, town.Warehouse, Mathf.Min(16, rec.warehouse.Length));
        town.CrossNum = rec.crossNum;
        town.BellNum = rec.bellNum;
        town.ActiveConstruction = rec.activeConstruction >= 0 ? (BuildingType?)((BuildingType)rec.activeConstruction) : null;
        town.ConstructionProgress = rec.constructionProgress;

        if (rec.builtBuildingTypes != null)
        {
            var builtSet = new HashSet<int>(rec.builtBuildingTypes);
            foreach (var bs in town.BuildingStates)
                bs.isBuilt = builtSet.Contains((int)bs.buildingType);
        }

        playerFaction.Towns.Add(town);
        hex.DiscoverHex();
        foreach (Hex adj in HexCalculator.GetHexAround(allHexes, hex))
            adj.DiscoverHex();
    }

    public NavalUnit RestorePlayerNavalUnitFromSave(UnitSaveRecord rec)
    {
        if (rec.x < 0 || rec.x >= WIDTH || rec.y < 0 || rec.y >= HEIGHT) return null;
        Hex hex = allHexes[rec.x, rec.y];
        if (hex == null) return null;

        int idx = Mathf.Clamp(rec.subTypeIndex, 0, navalUnitData.Length - 1);
        GameObject obj = Instantiate(navalUnitPrefab, hex.Pos, Quaternion.identity, playerFaction.UnitParent);
        NavalUnit ship = obj.GetComponent<NavalUnit>();
        ship.UnitInit(this, playerFaction, navalUnitData[idx]);
        ship.SetupPosition(hex);
        ship.MovePoint = rec.movePoint;
        ship.UnitStatus = (UnitStatus)rec.unitStatus;
        ship.Visible = true;
        if (rec.cargoProductIds != null && rec.cargoAmounts != null)
        {
            int count = Mathf.Min(rec.cargoProductIds.Count, rec.cargoAmounts.Count);
            for (int i = 0; i < count; i++)
                ship.CargoList.Add(new Cargo(rec.cargoProductIds[i], rec.cargoAmounts[i]));
        }
        playerFaction.Units.Add(ship);
        ClearDarkFogAroundUnit(ship);
        return ship;
    }

    public LandUnit RestorePlayerLandUnitFromSave(UnitSaveRecord rec, NavalUnit hostShip)
    {
        if (rec.x < 0 || rec.x >= WIDTH || rec.y < 0 || rec.y >= HEIGHT) return null;
        Hex hex = allHexes[rec.x, rec.y];
        if (hex == null) return null;

        int idx = Mathf.Clamp(rec.subTypeIndex, 0, landUnitData.Length - 1);
        Transform parent = hostShip != null ? hostShip.PassengerParent.transform : playerFaction.UnitParent;
        GameObject obj = Instantiate(landUnitPrefab, hex.Pos, Quaternion.identity, parent);
        LandUnit unit = obj.GetComponent<LandUnit>();
        unit.UnitInit(this, UIManager.instance, playerFaction, landUnitData[idx]);
        unit.SetupPosition(hex);
        unit.MovePoint = rec.movePoint;
        unit.ToolsNum = rec.toolsNum;
        unit.HasMusket = rec.hasMusket;
        unit.HasHorse = rec.hasHorse;
        unit.UnitStatus = (UnitStatus)rec.unitStatus;
        unit.Visible = true;

        if (hostShip != null && unit.UnitStatus == UnitStatus.OnBoard)
        {
            unit.TransportShip = hostShip;
            hostShip.Passengers.Add(unit);
            obj.SetActive(false);
        }
        else if (unit.UnitStatus == UnitStatus.WorkInTown || unit.UnitStatus == UnitStatus.WorkInField || unit.UnitStatus == UnitStatus.Hidden)
        {
            obj.SetActive(false);
        }

        playerFaction.Units.Add(unit);
        ClearDarkFogAroundUnit(unit);
        return unit;
    }

    public void PopulateRivalAndNativeFactionsForLoadedGame()
    {
        int interval = HEIGHT / 5;
        int n = HEIGHT;
        for (int i = 0; i < 5; i++)
        {
            n -= Random.Range(5, interval);
            int yPos = Mathf.Clamp(n, 2, HEIGHT - 3);
            if (factions[i] == playerFaction) continue;
            GenerateEuropeanShip(factions[i], yPos);
            if (factions[i].Units.Count > 0 && factions[i].Units[0] is NavalUnit rivalShip)
            {
                GeneratePassengerUnit(factions[i], rivalShip.CurHex, 1, false, rivalShip);
                GeneratePassengerUnit(factions[i], rivalShip.CurHex, 2, false, rivalShip);
            }
        }
        GenerateAllNativeTowns();
        GenerateAllNativeUnits();
    }
}
