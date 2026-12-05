using UnityEngine;
using System.Collections.Generic;

public class EuropeManager : MonoBehaviour
{
    private const int EUROPE_DISTANCE = 3;

    [SerializeField] //Ships To Europe
    private List<ShipInTransit> shipsToEurope = new List<ShipInTransit>();
    public List<ShipInTransit> ShipsToEurope { get { return shipsToEurope; } set { shipsToEurope = value; } }

    [SerializeField] //Ships From Europe
    private List<ShipInTransit> shipsFromEurope = new List<ShipInTransit>();
    public List<ShipInTransit> ShipsFromEurope { get { return shipsFromEurope; } set { shipsFromEurope = value; } }

    [SerializeField]
    private List<NavalUnit> shipsInEurope = new List<NavalUnit>();
    public List<NavalUnit> ShipsInEurope { get { return shipsInEurope; } set { shipsInEurope = value; } }

    [SerializeField]
    private EUStock[] europeStocks = new EUStock[16];
    public EUStock[] EuropeStocks { get { return europeStocks; } set { europeStocks = value; } }

    [SerializeField]
    private NavalUnit curShip;
    public NavalUnit CurShip { get { return curShip; } set { curShip = value; } }

    [SerializeField]
    private List<LandUnit> landUnitsInEurope; //people waiting at the port
    public List<LandUnit> LandUnitsInEurope { get { return landUnitsInEurope; } set { landUnitsInEurope = value; } }

    private int normalStock = 500;
    private readonly System.Random voyageRng = new System.Random();

    [SerializeField]
    private int crossesAccumulated = 0;
    public int CrossesAccumulated => crossesAccumulated;

    [SerializeField]
    private int immigrantsArrivedCount = 0;
    public int ImmigrantsArrivedCount => immigrantsArrivedCount;

    public int CrossesRequiredForNextImmigrant => 10 + (immigrantsArrivedCount * 8);

    public static EuropeManager instance;

    void Awake()
    {
        instance = this;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        InitStartPrice();
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void InitStartPrice()
    {
        GameManager gameMgr = GameManager.instance;

        for (int i = 0; i < europeStocks.Length; i++)
        {
            europeStocks[i] =
                new EUStock(i,
                gameMgr.ProductData[i].startBid, gameMgr.ProductData[i].startAsk,
                normalStock);
        }
    }

    public void QuestionGoToEurope(NavalUnit ship)
    {
        curShip = ship;
        DialogManager.instance.GoToEuropeQuestion();
    }

    public void AllowToGoToEurope()
    {
        AudioManager.Play(SfxId.Sail, 0.85f);
        ShipInTransit shipInTransit = new ShipInTransit(curShip, EUROPE_DISTANCE);
        shipsToEurope.Add(shipInTransit);

        GameManager.instance.LeaveSeenFogAroundUnit(curShip);
        curShip.CurHex.UnitsInHex.Remove(curShip);
        curShip.CurHex = null;
        curShip.gameObject.SetActive(false);
    }

    public void UpdateShipInTransitTurn()
    {
        //To Europe
        List<ShipInTransit> shipsReachEurope = new List<ShipInTransit>();
        bool eventTriggeredThisTurn = false;

        foreach (ShipInTransit shipInTransit in shipsToEurope)
        {
            if (shipInTransit.TurnLeft == 1)
            {
                shipsInEurope.Add(shipInTransit.Ship);
                shipsReachEurope.Add(shipInTransit);

                //Passenger arrives Europe
                foreach (LandUnit passenger in shipInTransit.Ship.Passengers)
                {
                    passenger.UnitStatus = UnitStatus.None;
                    landUnitsInEurope.Add(passenger);
                }
                shipInTransit.Ship.Passengers.Clear();
                AlertBannerController.Show(AlertSeverity.Success, "Ship Arrived in Europe", $"{shipInTransit.Ship.UnitName} docked in Europe. Press E to trade.");
            }
            else
            {
                shipInTransit.TurnLeft--;
                if (shipInTransit.TurnLeft < 1)
                    shipInTransit.TurnLeft = 1;

                if (!eventTriggeredThisTurn && shipInTransit.TurnLeft >= 1)
                    eventTriggeredThisTurn = TryTriggerVoyageEvent(shipInTransit, true);
            }
        }
        //Remove from Transit
        foreach (ShipInTransit shipReachEU in shipsReachEurope)
        {
            if (shipsToEurope.Contains(shipReachEU))
                shipsToEurope.Remove(shipReachEU);
        }
        shipsReachEurope.Clear();

        //--------------

        //From Europe
        List<ShipInTransit> shipsReachNewWorld = new List<ShipInTransit>();

        foreach (ShipInTransit shipInTransit in shipsFromEurope)
        {
            if (shipInTransit.TurnLeft == 1)
            {
                NavalUnit ship = shipInTransit.Ship;

                //Show up in Map01
                GameManager.instance.CheckToGenerateShipFromEurope(ship);
                shipsReachNewWorld.Add(shipInTransit);
                AlertBannerController.Show(AlertSeverity.Success, "Ship Reached New World", $"{ship.UnitName} arrived off the New World coast.");
            }
            else
            {
                shipInTransit.TurnLeft--;
                if (shipInTransit.TurnLeft < 1)
                    shipInTransit.TurnLeft = 1;

                if (!eventTriggeredThisTurn && shipInTransit.TurnLeft >= 1)
                    eventTriggeredThisTurn = TryTriggerVoyageEvent(shipInTransit, false);
            }
        }
        //Remove from Transit
        foreach (ShipInTransit shipReachNW in shipsReachNewWorld)
        {
            if (shipsFromEurope.Contains(shipReachNW))
                shipsFromEurope.Remove(shipReachNW);
        }
        shipsReachNewWorld.Clear();
    }

    public bool TryTriggerVoyageEvent(ShipInTransit transit, bool toEurope, VoyageEventType forcedType = VoyageEventType.None)
    {
        if (transit == null || transit.Ship == null)
            return false;

        VoyageEventType evt = forcedType != VoyageEventType.None
            ? forcedType
            : VoyageEventSystem.RollVoyageEvent(voyageRng, 0.25f);

        if (evt == VoyageEventType.None)
            return false;

        NavalUnit ship = transit.Ship;
        string direction = toEurope ? "to Europe" : "to the New World";

        switch (evt)
        {
            case VoyageEventType.AtlanticStorm:
                AudioManager.Play(SfxId.Storm, 0.85f);
                bool portugalImmune = GameManager.instance != null && GameManager.instance.PlayerFaction != null &&
                    NationBonusService.IsImmuneToStormCargoLoss(GameManager.instance.PlayerFaction.Nation);
                string stormNote = portugalImmune
                    ? "\n\n<color=#5FD18B>Portuguese Nau Immunity:</color> Your deep-ocean hull protects all cargo from storm loss!"
                    : string.Empty;
                ConfirmDialogController.ShowConfirm(
                    $"Atlantic Storm — {ship.UnitName}",
                    $"A violent gale strikes {ship.UnitName} while sailing {direction}. Drop anchor to ride it out safely (+1 turn), or push full sail at risk of cargo loss?{stormNote}",
                    "Ride Out Storm (+1 Turn)",
                    () => ApplyVoyageOutcome(transit, VoyageEventSystem.ResolveStorm(true, voyageRng), isStorm: true),
                    portugalImmune ? "Push Full Sail (Cargo Protected)" : "Push Full Sail (Risk Cargo)",
                    () => ApplyVoyageOutcome(transit, VoyageEventSystem.ResolveStorm(false, voyageRng), isStorm: true),
                    AlertSeverity.Warning);
                return true;

            case VoyageEventType.PirateAmbush:
                AudioManager.Play(SfxId.Alert, 0.85f);
                int money = GameManager.instance.PlayerFaction.Money;
                ConfirmDialogController.ShowThreeChoice(
                    $"Pirate Ambush — {ship.UnitName}",
                    $"A pirate sloop intercepts {ship.UnitName} (STR {ship.Strength}, MP {ship.MovePointMax}) while sailing {direction}!",
                    $"Fight (STR {ship.Strength})",
                    () => ApplyVoyageOutcome(transit, VoyageEventSystem.ResolvePirateAmbush(PirateResponse.Fight, ship.Strength, ship.Armed, ship.MovePointMax, money, voyageRng)),
                    $"Pay Tribute ({VoyageEventSystem.PIRATE_TRIBUTE_COST}g)",
                    () => ApplyVoyageOutcome(transit, VoyageEventSystem.ResolvePirateAmbush(PirateResponse.PayTribute, ship.Strength, ship.Armed, ship.MovePointMax, money, voyageRng)),
                    $"Outrun (MP {ship.MovePointMax})",
                    () => ApplyVoyageOutcome(transit, VoyageEventSystem.ResolvePirateAmbush(PirateResponse.Escape, ship.Strength, ship.Armed, ship.MovePointMax, money, voyageRng)),
                    AlertSeverity.Error);
                return true;

            case VoyageEventType.TradeWinds:
                AudioManager.Play(SfxId.Sail, 0.7f);
                ApplyVoyageOutcome(transit, VoyageEventSystem.ResolveTradeWinds());
                return true;

            case VoyageEventType.Castaways:
                AudioManager.Play(SfxId.ColonyBell, 0.65f);
                ApplyVoyageOutcome(transit, VoyageEventSystem.ResolveCastaways(ship.HasFreeSlot));
                return true;
        }
        return false;
    }

    private void ApplyVoyageOutcome(ShipInTransit transit, VoyageEventOutcome outcome, bool isStorm = false)
    {
        string summary = outcome.Summary;
        AlertSeverity severity = outcome.Severity;
        if (transit != null && transit.Ship != null)
        {
            transit.TurnLeft = Mathf.Max(1, transit.TurnLeft + outcome.TurnDelta);
            if (outcome.CargoLossFraction > 0f)
            {
                bool stormImmune = isStorm && GameManager.instance != null && GameManager.instance.PlayerFaction != null &&
                    NationBonusService.IsImmuneToStormCargoLoss(GameManager.instance.PlayerFaction.Nation);
                if (stormImmune)
                {
                    summary = "Portuguese Nau hull braved the Atlantic gale on schedule with zero cargo lost!";
                    severity = AlertSeverity.Success;
                }
                else
                {
                    transit.Ship.ApplyCargoLossFraction(outcome.CargoLossFraction);
                }
            }

            if (outcome.GrantCastawayColonist && transit.Ship.HasFreeSlot)
            {
                LandUnit rescued = GameManager.instance.GenerateHiddenLandUnit(0);
                rescued.BoardingShip(transit.Ship);
                rescued.gameObject.SetActive(false);
            }
        }

        if (outcome.GoldDelta != 0)
        {
            var pf = GameManager.instance.PlayerFaction;
            pf.Money = Mathf.Max(0, pf.Money + outcome.GoldDelta);
            UIManager.instance.UpdateMoneyText();
            UIManager.instance.UpdateMoneyEuropeText();
        }

        AlertBannerController.Show(severity, "Voyage Report", summary, 6f);
        GameManager.instance.NotifyGameStateChanged();
    }

    public void UpdateEuropePrice(int i, bool notify = true)
    {
        int diffStock = europeStocks[i].Quantity - normalStock;
        //Debug.Log($"Diff Stock-{i} = {diffStock}");

        int diffPrice = diffStock / -100;
        //Debug.Log($"Diff Price-{i} = {diffPrice}");

        europeStocks[i].UpdatePrice(diffPrice);

        if (notify && diffPrice != 0)
            DialogManager.instance.PriceChangeNotification(i, europeStocks[i].BidPrice, diffPrice);
    }

    public void AllowToGoToNewWorld(NavalUnit ship)
    {
        AudioManager.Play(SfxId.Sail, 0.85f);
        ShipInTransit shipInTransit = new ShipInTransit(ship, EUROPE_DISTANCE);

        if (!shipsFromEurope.Contains(shipInTransit))
            shipsFromEurope.Add(shipInTransit);

        shipsInEurope.Remove(ship);

        UIManager.instance.UpdateIconsFromEuropeToNewWorld();
    }

    public void CheckIfPassengerInEuropeReadyToBoardShip(NavalUnit ship)
    {
        List<LandUnit> unitsToRemove = new List<LandUnit>();

        foreach (LandUnit landUnit in landUnitsInEurope)
        {
            if (landUnit.UnitType == UnitType.Land && landUnit.UnitStatus == UnitStatus.ToBoard)
            {
                if (ship.HasFreeSlot)
                {
                    landUnit.BoardingShip(ship);
                    landUnit.gameObject.SetActive(false);
                    unitsToRemove.Add(landUnit);
                }
                else
                {
                    AlertBannerController.Show(ValidationService.ValidateBoardShip(
                        ship.CargoList.Count,
                        ship.Passengers.Count,
                        ship.CargoHoldNum,
                        ship.UnitName));
                }
            }
        }

        foreach (LandUnit unit in unitsToRemove)
            landUnitsInEurope.Remove(unit);
    }

    public void ConsumeEUStock()
    {
        for (int i = 0; i < europeStocks.Length; i++)
        {
            europeStocks[i].UpdateQuantity(Random.Range(-25, 0));
            UpdateEuropePrice(i, false);
        }
    }

    public void AddCrosses(int amount)
    {
        if (amount <= 0) return;
        crossesAccumulated += amount;

        while (crossesAccumulated >= CrossesRequiredForNextImmigrant)
        {
            crossesAccumulated -= CrossesRequiredForNextImmigrant;
            immigrantsArrivedCount++;
            SpawnAutomaticImmigrant();
        }
        GameManager.instance?.NotifyGameStateChanged();
    }

    public int SpawnAutomaticImmigrant()
    {
        // Weighted European colonist pool (excludes Native tribes 3 & 4)
        int[] pool = { 0, 0, 2, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 18, 19, 20, 21, 23 };
        int maxLen = GameManager.instance != null ? GameManager.instance.LandUnitData.Length : 12;
        int id = pool[Random.Range(0, pool.Length)];
        if (id >= maxLen) id = 0;

        UIManager.instance?.CreateRandomImmigrantsUnitDragInEuropePort(id);
        string unitName = GameManager.instance != null ? GameManager.instance.LandUnitData[id].unitName : "Colonist";
        AlertBannerController.Show(
            AlertSeverity.Success,
            "New Immigrant in Europe",
            $"Religious fervor drew a {unitName} to your European Port! Open Europe (E) to transport them.",
            6f);
        return id;
    }

    public void RandomImmigrantsToNewWorld()
    {
        // Baseline passive religious attraction (+2 crosses/turn) so immigration progresses even before Church is built
        AddCrosses(2);
    }
}
