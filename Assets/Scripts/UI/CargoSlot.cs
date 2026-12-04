using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;

public class CargoSlot : MonoBehaviour, IDropHandler
{
    [SerializeField]
    private NavalUnit ship;

    [SerializeField]
    private int holdId;

    [SerializeField]
    private CargoDrag cargoDrag;
    public CargoDrag CargoDrag { get { return cargoDrag; } set { cargoDrag = value; } }

    [SerializeField]
    private UIManager uiMgr;

    [SerializeField]
    private GameManager gameMgr;

    [SerializeField]
    private EuropeManager EUMgr;

    void Awake()
    {
        uiMgr = UIManager.instance;
        gameMgr = GameManager.instance;
        EUMgr = EuropeManager.instance;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void SlotInit(NavalUnit ship, int holdId)
    {
        this.ship = ship;
        this.holdId = holdId;
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (ship == null)
            return;

        GameObject obj = eventData.pointerDrag;
        if (obj == null)
            return;

        StockDrag stockDrag = obj.GetComponent<StockDrag>();
        if (stockDrag == null || stockDrag.Cargo == null)
            return;

        int productId = stockDrag.Cargo.ProductID;
        int qty = stockDrag.Cargo.Quantity;
        string productName = (productId >= 0 && productId < gameMgr.ProductData.Length)
            ? gameMgr.ProductData[productId].productName
            : $"Good #{productId}";

        bool canMerge = ship.CanMergeCargo(productId);

        if (uiMgr.InEurope)
        {
            int askPrice = EUMgr.EuropeStocks[productId].AskPrice;
            var check = ValidationService.ValidateEuropeCargoPurchase(
                gameMgr.PlayerFaction.Money,
                askPrice,
                qty,
                productName,
                ship.CargoList.Count,
                ship.Passengers.Count,
                ship.CargoHoldNum,
                canMerge);

            if (!check.Allowed)
            {
                AlertBannerController.Show(check);
                return;
            }
        }
        else if (!canMerge && !ship.HasFreeSlot)
        {
            AlertBannerController.Show(ValidationService.ValidateBoardShip(
                ship.CargoList.Count,
                ship.Passengers.Count,
                ship.CargoHoldNum,
                ship.UnitName));
            return;
        }

        int loadedBefore = qty;
        int cargoLeft = ship.AddCargo(holdId, stockDrag.Cargo);
        int actuallyLoaded = loadedBefore - cargoLeft;

        if (actuallyLoaded <= 0)
        {
            AlertBannerController.Show(ValidationService.ValidateBoardShip(
                ship.CargoList.Count,
                ship.Passengers.Count,
                ship.CargoHoldNum,
                ship.UnitName));
            return;
        }

        if (uiMgr.InEurope)
        {
            int totalCost = actuallyLoaded * EUMgr.EuropeStocks[productId].AskPrice;
            gameMgr.PlayerFaction.Money = Mathf.Max(0, gameMgr.PlayerFaction.Money - totalCost);
            uiMgr.UpdateCargoSlots(ship, uiMgr.CargoSlotsEurope);
            uiMgr.UpdateMoneyEuropeText();
            EUMgr.UpdateEuropePrice(productId, false);
            AlertBannerController.Show(
                AlertSeverity.Success,
                "Cargo Purchased",
                $"Loaded {actuallyLoaded} {productName} for {totalCost} gold.");
        }
        else
        {
            uiMgr.UpdateCargoSlots(ship, uiMgr.CargoSlots);
        }

        stockDrag.Cargo.Quantity = cargoLeft;
        ShipDetailPanelController.ShowShip(ship);
        gameMgr.NotifyGameStateChanged();
    }
}
