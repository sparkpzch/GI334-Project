using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.UI;

public class StockSlot : MonoBehaviour, IDropHandler
{
    [SerializeField]
    private Town town;

    [SerializeField]
    private int productId;
    public int ProductId { get { return productId; } }

    [SerializeField]
    private int quantity;
    public int Quantity { get { return quantity; } set { quantity = value; } }

    [SerializeField]
    private TMP_Text stockText;
    public TMP_Text StockText { get { return stockText; } set { stockText = value; } }

    [SerializeField]
    private Image image;
    public Image Image { get { return image; } }

    [SerializeField]
    private StockDrag stockDrag;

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

    public void OnDrop(PointerEventData eventData)
    {
        GameObject obj = eventData.pointerDrag;
        if (obj == null)
            return;

        CargoDrag cargoDrag = obj.GetComponent<CargoDrag>();

        if (cargoDrag == null)
            return;

        if (cargoDrag.Cargo.ProductID != productId)
            return;

        int qty = cargoDrag.Cargo.Quantity;
        NavalUnit ship = cargoDrag.Ship;

        if (uiMgr.InEurope && qty >= 50)
        {
            int bidPrice = EUMgr.EuropeStocks[productId].BidPrice;
            float mult = NationBonusService.GetEuropeSaleMultiplier(gameMgr.PlayerFaction.Nation, productId);
            int totalGold = Mathf.RoundToInt(qty * bidPrice * mult);
            string bonusTag = NationBonusService.GetEuropeSaleBonusLabel(gameMgr.PlayerFaction.Nation, productId);
            string bonusNote = string.IsNullOrEmpty(bonusTag) ? string.Empty : $"\nIncludes {bonusTag}!";
            string productName = gameMgr.ProductData[productId].productName;
            // Restore quantity temporarily while waiting for player confirmation
            ConfirmDialogController.ShowConfirm(
                "Confirm Bulk Cargo Sale",
                $"Sell {qty} {productName} at {bidPrice} gold each for a total of {totalGold} gold?{bonusNote}",
                $"Sell (+{totalGold}g)",
                () => CompleteDropSell(ship, productId, qty, cargoDrag, obj),
                "Cancel",
                null,
                AlertSeverity.Info);
            return;
        }

        CompleteDropSell(ship, productId, qty, cargoDrag, obj);
    }

    private void CompleteDropSell(NavalUnit ship, int pid, int qty, CargoDrag cargoDrag, GameObject dragObj)
    {
        UpdateQuantityStock(qty);

        if (cargoDrag != null)
            cargoDrag.RemoveCargoListFromShip();

        if (uiMgr.InEurope)
        {
            float mult = NationBonusService.GetEuropeSaleMultiplier(gameMgr.PlayerFaction.Nation, pid);
            int earned = Mathf.RoundToInt(qty * EUMgr.EuropeStocks[pid].BidPrice * mult);
            string bonusTag = NationBonusService.GetEuropeSaleBonusLabel(gameMgr.PlayerFaction.Nation, pid);
            string bonusSuffix = string.IsNullOrEmpty(bonusTag) ? string.Empty : $" ({bonusTag})";
            gameMgr.PlayerFaction.Money += earned;
            uiMgr.UpdateCargoSlots(ship, uiMgr.CargoSlotsEurope);
            uiMgr.UpdateMoneyEuropeText();
            EUMgr.UpdateEuropePrice(pid, false);

            stockText.text =
                $"{EUMgr.EuropeStocks[pid].BidPrice}/{EUMgr.EuropeStocks[pid].AskPrice}";

            string productName = gameMgr.ProductData[pid].productName;
            AudioManager.Play(SfxId.Coin, 0.8f);
            AlertBannerController.Show(
                AlertSeverity.Success,
                "Cargo Sold",
                $"Sold {qty} {productName} for +{earned} gold{bonusSuffix}.");

            gameMgr.NotifyFirstSaleCompleted(pid, qty, earned);
        }
        else
        {
            uiMgr.UpdateCargoSlots(ship, uiMgr.CargoSlots);
        }

        ShipDetailPanelController.ShowShip(ship);
        uiMgr.ToggleStockDragRaycast(true);
        gameMgr.NotifyGameStateChanged();

        if (dragObj != null)
            Destroy(dragObj);
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void StockInit(int i, Town t, bool Europe)
    {
        //Debug.Log($"stock Init:{i}");

        town = t;
        productId = i;
        quantity = town.Warehouse[productId];
        
        image.sprite = gameMgr.ProductData[i].icons[0];

        if (Europe)
            stockText.text = 
                $"{EUMgr.EuropeStocks[i].BidPrice}/{EUMgr.EuropeStocks[i].AskPrice}";
        else
            stockText.text = quantity.ToString();

        if (stockDrag == null)
        {
            stockDrag = GenerateStockDrag(productId, this);
        }
    }

    public void UpdateStockText()
    {
        stockText.text = town.Warehouse[productId].ToString();
    }

    public void UpdateQuantityStock(int n)
    {
        if (uiMgr.InEurope)
        {
            EUMgr.EuropeStocks[productId].Quantity += n;
            quantity = EUMgr.EuropeStocks[productId].Quantity;

            stockText.text =
                 $"{EUMgr.EuropeStocks[productId].BidPrice}/{EUMgr.EuropeStocks[productId].AskPrice}";

        }
        else
        {
            town.Warehouse[productId] += n;
            quantity = town.Warehouse[productId];
            stockText.text = quantity.ToString();
        }
    }

    public StockDrag GenerateStockDrag(int id, StockSlot slot)
    {
        //Debug.Log($"Generate Cargo Init:{id}");

        GameObject stockDragObj =
            Instantiate(uiMgr.StockDragPrefab, slot.Image.transform.position, Quaternion.identity, slot.transform);

        StockDrag stockDrag = stockDragObj.GetComponent<StockDrag>();
        stockDrag.StockDragInit(slot);

        return stockDrag;
    }

    public void ToggleRayCastStockDrag(bool flag)
    {
        if (stockDrag != null)
            stockDrag.Image.raycastTarget = flag;
    }

    public void StockInitEurope(int i)
    {
        //Debug.Log($"stock Init Europe:{i}");

        productId = i;
        image.sprite = gameMgr.ProductData[i].icons[0];

        quantity = EUMgr.EuropeStocks[productId].Quantity;
        stockText.text = $"{EUMgr.EuropeStocks[productId].BidPrice}/{EUMgr.EuropeStocks[productId].AskPrice}";

        if (stockDrag == null)
        {
            stockDrag = GenerateStockDrag(productId, this);
        }
    }
}
