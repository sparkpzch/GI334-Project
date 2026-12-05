using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShipDetailPanelController : MonoBehaviour
{
    public static ShipDetailPanelController Instance { get; private set; }

    private GameObject panelRoot;
    private Image shipIcon;
    private TMP_Text headerText;
    private TMP_Text statsText;
    private TMP_Text capacitySummaryText;
    private Image capacityFillBar;
    private TMP_Text manifestText;

    private NavalUnit boundShip;

    public static ShipDetailPanelController EnsureExists()
    {
        if (Instance != null) return Instance;
        var existing = Object.FindAnyObjectByType<ShipDetailPanelController>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }
        var canvas = UIThemePalette.FindMainOverlayCanvas();
        if (canvas == null) return null;

        var go = new GameObject("ShipDetailPanelController");
        go.transform.SetParent(canvas.transform, false);
        var ctrl = go.AddComponent<ShipDetailPanelController>();
        ctrl.BuildUI(canvas.transform);
        return ctrl;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        if (panelRoot == null)
            BuildUI(transform.parent != null ? transform.parent : transform);
    }

    private void BuildUI(Transform parent)
    {
        panelRoot = new GameObject("ShipDetailCard");
        panelRoot.transform.SetParent(parent, false);
        var rt = panelRoot.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-16f, 118f);
        rt.sizeDelta = new Vector2(330f, 198f);

        var bg = panelRoot.AddComponent<Image>();
        bg.color = UIThemePalette.PanelSurface;
        var outline = panelRoot.AddComponent<Outline>();
        outline.effectColor = UIThemePalette.BrushedGold;
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        var iconGo = new GameObject("ShipIcon");
        iconGo.transform.SetParent(panelRoot.transform, false);
        var iconRt = iconGo.AddComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0f, 1f);
        iconRt.anchorMax = new Vector2(0f, 1f);
        iconRt.pivot = new Vector2(0f, 1f);
        iconRt.anchoredPosition = new Vector2(12f, -12f);
        iconRt.sizeDelta = new Vector2(56f, 56f);
        shipIcon = iconGo.AddComponent<Image>();
        shipIcon.preserveAspect = true;

        headerText = CreateLabel(panelRoot.transform, "Header", new Vector2(76f, -10f), new Vector2(242f, 26f), 17, FontStyles.Bold, UIThemePalette.BrushedGold);
        statsText = CreateLabel(panelRoot.transform, "Stats", new Vector2(76f, -36f), new Vector2(242f, 24f), 13, FontStyles.Normal, UIThemePalette.Parchment);
        capacitySummaryText = CreateLabel(panelRoot.transform, "CapSummary", new Vector2(12f, -72f), new Vector2(306f, 22f), 13, FontStyles.Bold, UIThemePalette.Parchment);

        // Progress bar track
        var trackGo = new GameObject("CapacityTrack");
        trackGo.transform.SetParent(panelRoot.transform, false);
        var trackRt = trackGo.AddComponent<RectTransform>();
        trackRt.anchorMin = new Vector2(0f, 1f);
        trackRt.anchorMax = new Vector2(0f, 1f);
        trackRt.pivot = new Vector2(0f, 1f);
        trackRt.anchoredPosition = new Vector2(12f, -96f);
        trackRt.sizeDelta = new Vector2(306f, 10f);
        var trackImg = trackGo.AddComponent<Image>();
        trackImg.color = new Color32(8, 20, 26, 255);

        var fillGo = new GameObject("CapacityFill");
        fillGo.transform.SetParent(trackGo.transform, false);
        var fillRt = fillGo.AddComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = new Vector2(1f, 1f);
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;
        capacityFillBar = fillGo.AddComponent<Image>();
        capacityFillBar.color = UIThemePalette.StatusGreen;
        capacityFillBar.type = Image.Type.Filled;
        capacityFillBar.fillMethod = Image.FillMethod.Horizontal;

        manifestText = CreateLabel(panelRoot.transform, "Manifest", new Vector2(12f, -112f), new Vector2(306f, 78f), 12, FontStyles.Normal, UIThemePalette.ParchmentMuted);
        manifestText.textWrappingMode = TextWrappingModes.Normal;

        // Keep ShipDetailCard inside the HUD layer (below TownPanel, EuropePanel, Dialogs, and Splashes)
        panelRoot.transform.SetSiblingIndex(Mathf.Min(4, parent.childCount - 1));
        panelRoot.SetActive(false);
    }

    private static TMP_Text CreateLabel(Transform parent, string name, Vector2 pos, Vector2 size, int fontSize, FontStyles style, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var txt = go.AddComponent<TextMeshProUGUI>();
        txt.fontSize = fontSize;
        txt.fontStyle = style;
        txt.color = color;
        txt.alignment = TextAlignmentOptions.TopLeft;
        return txt;
    }

    public static void ShowShip(NavalUnit ship)
    {
        // Never float map HUD ShipDetailCard on top of full-screen EuropePanel or TownPanel
        var ui = UIManager.instance;
        if (ui != null && (ui.InEurope || (ui.TownPanel != null && ui.TownPanel.activeInHierarchy)))
        {
            HidePanel();
            return;
        }
        var inst = EnsureExists();
        if (inst == null) return;
        inst.Bind(ship);
    }

    public static void HidePanel()
    {
        if (Instance != null && Instance.panelRoot != null)
            Instance.panelRoot.SetActive(false);
    }

    public void Bind(NavalUnit ship)
    {
        boundShip = ship;
        if (ship == null)
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            return;
        }

        if (panelRoot == null)
            BuildUI(transform.parent != null ? transform.parent : transform);

        if (ship.UnitSprite != null)
            shipIcon.sprite = ship.UnitSprite.sprite;

        string armedTag = ship.Armed ? "Armed Warship" : "Merchant Vessel";
        headerText.text = $"{ship.UnitName}  <size=12><color=#C4BAA4>({armedTag})</color></size>";
        statsText.text = $"STR: {ship.Strength}   MP: {ship.MovePoint}/{ship.MovePointMax}   Hold: {ship.CargoHoldNum} slots";

        int used = ship.UsedSlots;
        int max = Mathf.Max(1, ship.CargoHoldNum);
        int free = ship.FreeSlots;
        float ratio = Mathf.Clamp01((float)used / max);

        Color capColor = free == 0 ? UIThemePalette.StatusRed : (free == 1 ? UIThemePalette.StatusAmber : UIThemePalette.StatusGreen);
        capacityFillBar.fillAmount = ratio;
        capacityFillBar.color = capColor;
        capacitySummaryText.text = $"Hold: {used}/{ship.CargoHoldNum}  (Cargo: {ship.CargoList.Count} | Crew: {ship.Passengers.Count} | Free: {free})";
        capacitySummaryText.color = capColor;

        var sb = new StringBuilder();
        if (ship.CargoList.Count == 0 && ship.Passengers.Count == 0)
        {
            sb.Append("Hold is empty. Ready to load goods or colonists.");
        }
        else
        {
            if (ship.Passengers.Count > 0)
            {
                sb.Append("Passengers: ");
                for (int i = 0; i < ship.Passengers.Count; i++)
                {
                    if (i > 0) sb.Append(", ");
                    sb.Append(ship.Passengers[i].UnitName);
                }
                sb.Append('\n');
            }
            if (ship.CargoList.Count > 0)
            {
                sb.Append("Cargo: ");
                var gm = GameManager.instance;
                for (int i = 0; i < ship.CargoList.Count; i++)
                {
                    if (i > 0) sb.Append(", ");
                    int pid = ship.CargoList[i].ProductID;
                    string pName = (gm != null && pid >= 0 && pid < gm.ProductData.Length) ? gm.ProductData[pid].productName : $"Good #{pid}";
                    sb.Append($"{pName} x{ship.CargoList[i].Quantity}");
                }
            }
        }
        manifestText.text = sb.ToString();

        if (panelRoot.transform.parent != null)
            panelRoot.transform.SetSiblingIndex(Mathf.Min(4, panelRoot.transform.parent.childCount - 1));
        panelRoot.SetActive(true);
    }

    public void RefreshIfBound(NavalUnit ship)
    {
        if (boundShip == ship && panelRoot != null && panelRoot.activeSelf)
            Bind(ship);
    }
}
