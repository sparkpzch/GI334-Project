using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class BuildingDropSlot : MonoBehaviour, IDropHandler
{
    public BuildingType BuildingType;
    public TownBuildingPanelController Controller;

    public void OnDrop(PointerEventData eventData)
    {
        if (Controller == null || eventData.pointerDrag == null)
            return;

        var unitDrag = eventData.pointerDrag.GetComponent<UnitDrag>();
        if (unitDrag == null || unitDrag.LandUnit == null)
            return;

        Controller.OnDropWorkerOnBuilding(unitDrag, BuildingType);
    }
}

public class TownBuildingPanelController : MonoBehaviour
{
    public static TownBuildingPanelController Instance { get; private set; }

    private RectTransform containerRoot;
    private RectTransform viewportRect;
    private GridLayoutGroup gridLayout;
    private Transform scrollContent;
    private TMP_Text summaryHeaderText;
    private TMP_Text constructionStatusText;

    private Town activeTown;
    private readonly List<GameObject> spawnedCards = new List<GameObject>();

    public static TownBuildingPanelController EnsureMountedIn(Transform townPanelRoot)
    {
        if (Instance != null && Instance.containerRoot != null)
            return Instance;

        var existing = Object.FindAnyObjectByType<TownBuildingPanelController>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        var go = new GameObject("TownBuildingPanelController");
        go.transform.SetParent(townPanelRoot, false);
        var ctrl = go.AddComponent<TownBuildingPanelController>();
        ctrl.BuildUI(townPanelRoot);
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
    }

    private void BuildUI(Transform parent)
    {
        // Hide legacy BuildingPanel underneath so old mockups never bleed through ColonyBuildingsPanel
        var contentPanel = parent.Find("ContentPanel");
        if (contentPanel != null)
        {
            var oldBld = contentPanel.Find("BuildingPanel");
            if (oldBld != null) oldBld.gameObject.SetActive(false);

            // Replace harsh pure-black TerrainPanel backdrop with warm DeepTeal + BrushedGold frame
            var terrainPanel = contentPanel.Find("TerrainPanel");
            if (terrainPanel != null)
            {
                var tpImg = terrainPanel.GetComponent<Image>();
                if (tpImg != null) tpImg.color = new Color32(12, 34, 46, 232);
                var tpOutl = terrainPanel.GetComponent<Outline>();
                if (tpOutl == null) tpOutl = terrainPanel.gameObject.AddComponent<Outline>();
                tpOutl.effectColor = UIThemePalette.BrushedGold;
                tpOutl.effectDistance = new Vector2(1.5f, -1.5f);
            }
        }

        var panelGo = new GameObject("ColonyBuildingsPanel");
        panelGo.transform.SetParent(parent, false);
        containerRoot = panelGo.AddComponent<RectTransform>();
        // Occupies the left ~56% of TownPanel (matching Town Panel layout without overlapping the 7-hex terrain cluster on right)
        containerRoot.anchorMin = new Vector2(0.015f, 0.25f);
        containerRoot.anchorMax = new Vector2(0.575f, 0.91f);
        containerRoot.offsetMin = Vector2.zero;
        containerRoot.offsetMax = Vector2.zero;

        var bg = panelGo.AddComponent<Image>();
        bg.color = UIThemePalette.DeepTeal;
        var outline = panelGo.AddComponent<Outline>();
        outline.effectColor = UIThemePalette.BrushedGold;
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        // Header bar
        var headerGo = new GameObject("HeaderBar");
        headerGo.transform.SetParent(panelGo.transform, false);
        var hRt = headerGo.AddComponent<RectTransform>();
        hRt.anchorMin = new Vector2(0f, 1f);
        hRt.anchorMax = new Vector2(1f, 1f);
        hRt.pivot = new Vector2(0.5f, 1f);
        hRt.sizeDelta = new Vector2(0f, 44f);
        var hImg = headerGo.AddComponent<Image>();
        hImg.color = UIThemePalette.PanelCard;

        summaryHeaderText = CreateText(headerGo.transform, "SummaryText", new Vector2(0.02f, 0f), new Vector2(0.58f, 1f), 15, FontStyles.Bold, UIThemePalette.BrushedGold, TextAlignmentOptions.MidlineLeft);
        constructionStatusText = CreateText(headerGo.transform, "ConstructionText", new Vector2(0.58f, 0f), new Vector2(0.98f, 1f), 13, FontStyles.Normal, UIThemePalette.Parchment, TextAlignmentOptions.MidlineRight);

        // ScrollView for all 16 buildings (2-column grid with arrange buttons & drag-drop)
        var scrollGo = new GameObject("BuildingsScrollView");
        scrollGo.transform.SetParent(panelGo.transform, false);
        var sRt = scrollGo.AddComponent<RectTransform>();
        sRt.anchorMin = Vector2.zero;
        sRt.anchorMax = Vector2.one;
        sRt.offsetMin = new Vector2(8f, 8f);
        sRt.offsetMax = new Vector2(-8f, -50f);

        var scrollRect = scrollGo.AddComponent<ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.scrollSensitivity = 28f;

        var viewportGo = new GameObject("Viewport");
        viewportGo.transform.SetParent(scrollGo.transform, false);
        var vpRt = viewportGo.AddComponent<RectTransform>();
        vpRt.anchorMin = Vector2.zero;
        vpRt.anchorMax = Vector2.one;
        vpRt.offsetMin = Vector2.zero;
        vpRt.offsetMax = Vector2.zero;
        viewportGo.AddComponent<RectMask2D>();
        var vpImg = viewportGo.AddComponent<UnityEngine.UI.Image>();
        vpImg.color = new Color(0, 0, 0, 0.01f);
        scrollRect.viewport = vpRt;
        viewportRect = vpRt;

        var contentGo = new GameObject("Content");
        contentGo.transform.SetParent(viewportGo.transform, false);
        var cRt = contentGo.AddComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0f, 1f);
        cRt.anchorMax = new Vector2(1f, 1f);
        cRt.pivot = new Vector2(0.5f, 1f);
        cRt.sizeDelta = new Vector2(0f, 900f);

        gridLayout = contentGo.AddComponent<GridLayoutGroup>();
        gridLayout.cellSize = new Vector2(460f, 94f);
        gridLayout.spacing = new Vector2(10f, 8f);
        gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        gridLayout.constraintCount = 2;
        gridLayout.padding = new RectOffset(6, 6, 6, 6);

        var fitter = contentGo.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scrollRect.content = cRt;
        scrollContent = contentGo.transform;
    }

    private void UpdateResponsiveGridCellWidth()
    {
        if (gridLayout == null || viewportRect == null) return;
        Canvas.ForceUpdateCanvases();
        float available = viewportRect.rect.width - gridLayout.padding.left - gridLayout.padding.right - gridLayout.spacing.x;
        if (available > 300f)
        {
            float cellW = Mathf.Floor(available * 0.5f);
            gridLayout.cellSize = new Vector2(cellW, 96f);
        }
    }

    public void BindTown(Town town)
    {
        activeTown = town;
        Refresh();
    }

    public void Refresh()
    {
        if (activeTown == null || scrollContent == null)
            return;

        UpdateResponsiveGridCellWidth();

        foreach (var go in spawnedCards)
            Destroy(go);
        spawnedCards.Clear();

        var gm = GameManager.instance;
        var catalog = gm != null ? gm.BuildingDatabase : null;
        int pop = activeTown.GetPopulationCount();
        int foodProd = activeTown.TotalYieldThisTurn[0];
        int foodCons = activeTown.GetFoodConsumptionPerTurn();
        int netFood = foodProd - foodCons;
        string foodColor = netFood < 0 ? "#E05252" : (netFood == 0 ? "#F0B429" : "#5FD18B");

        summaryHeaderText.text = $"{activeTown.TownName} (Pop {pop})  |  Food: <color={foodColor}>{(netFood >= 0 ? "+" : "")}{netFood}/turn</color>  |  Cap: {activeTown.GetWarehouseCap()}";

        if (activeTown.ActiveConstruction.HasValue && catalog != null)
        {
            var targetData = TownEconomyProcessor.FindData(catalog, activeTown.ActiveConstruction.Value);
            string bName = targetData != null ? targetData.buildingName : activeTown.ActiveConstruction.Value.ToString();
            int cost = targetData != null ? targetData.hammerCost : 40;
            constructionStatusText.text = $"Building: <color=#D9B46E>{bName}</color> ({activeTown.ConstructionProgress}/{cost} Hammers)";
        }
        else
        {
            constructionStatusText.text = "Construction: <color=#C4BAA4>Select a building</color>";
        }

        for (int i = 0; i < activeTown.BuildingStates.Count; i++)
        {
            var st = activeTown.BuildingStates[i];
            var data = catalog != null ? TownEconomyProcessor.FindData(catalog, st.buildingType) : null;
            CreateBuildingCard(i, st, data);
        }
    }

    private void CreateBuildingCard(int listIndex, TownBuildingState state, BuildingData data)
    {
        var card = new GameObject($"BldCard_{state.buildingType}");
        card.transform.SetParent(scrollContent, false);
        spawnedCards.Add(card);

        var bg = card.AddComponent<Image>();
        bg.color = state.isBuilt ? UIThemePalette.PanelCard : new Color32(18, 30, 38, 220);

        var outline = card.AddComponent<Outline>();
        bool isConstructing = activeTown.ActiveConstruction.HasValue && activeTown.ActiveConstruction.Value == state.buildingType;
        outline.effectColor = isConstructing ? UIThemePalette.StatusAmber : (state.isBuilt ? UIThemePalette.WarmGoldDark : new Color32(60, 72, 80, 180));
        outline.effectDistance = new Vector2(1.2f, -1.2f);

        var dropSlot = card.AddComponent<BuildingDropSlot>();
        dropSlot.BuildingType = state.buildingType;
        dropSlot.Controller = this;

        // Building Painted Icon
        var iconGo = new GameObject("Icon");
        iconGo.transform.SetParent(card.transform, false);
        var iRt = iconGo.AddComponent<RectTransform>();
        iRt.anchorMin = new Vector2(0f, 0.5f);
        iRt.anchorMax = new Vector2(0f, 0.5f);
        iRt.pivot = new Vector2(0f, 0.5f);
        iRt.anchoredPosition = new Vector2(6f, 0f);
        iRt.sizeDelta = new Vector2(74f, 74f);
        var iconImg = iconGo.AddComponent<Image>();
        iconImg.preserveAspect = true;
        if (data != null && data.isolatedSprite != null)
            iconImg.sprite = data.isolatedSprite;
        iconImg.color = state.isBuilt ? Color.white : new Color(0.55f, 0.55f, 0.55f, 0.85f);

        string title = data != null ? data.buildingName : state.buildingType.ToString();
        var titleTxt = CreateText(card.transform, "Title", new Vector2(0.28f, 0.64f), new Vector2(0.84f, 0.96f), 14, FontStyles.Bold,
            state.isBuilt ? UIThemePalette.Parchment : UIThemePalette.ParchmentMuted, TextAlignmentOptions.MidlineLeft);
        titleTxt.text = title;

        string subLine = BuildSubLine(state, data);
        var subTxt = CreateText(card.transform, "Desc", new Vector2(0.28f, 0.30f), new Vector2(0.96f, 0.66f), 11, FontStyles.Normal,
            UIThemePalette.ParchmentMuted, TextAlignmentOptions.MidlineLeft);
        subTxt.text = subLine;

        // Arrange buttons (< / >) to reorder buildings in TownPanel (Rubric #6)
        CreateMiniButton(card.transform, "<", new Vector2(0.84f, 0.68f), new Vector2(0.91f, 0.94f), new Color32(34, 58, 70, 230), () =>
        {
            if (listIndex > 0)
            {
                activeTown.SwapBuildingOrder(listIndex, listIndex - 1);
                Refresh();
            }
        });
        CreateMiniButton(card.transform, ">", new Vector2(0.92f, 0.68f), new Vector2(0.99f, 0.94f), new Color32(34, 58, 70, 230), () =>
        {
            if (listIndex < activeTown.BuildingStates.Count - 1)
            {
                activeTown.SwapBuildingOrder(listIndex, listIndex + 1);
                Refresh();
            }
        });

        // Bottom Action Controls
        if (state.isBuilt)
        {
            int maxW = data != null ? data.maxWorkers : 0;
            if (maxW > 0)
            {
                string workerBadge = $"Workers: {state.assignedWorkers.Count}/{maxW}";
                var wTxt = CreateText(card.transform, "Workers", new Vector2(0.28f, 0.04f), new Vector2(0.64f, 0.30f), 11, FontStyles.Bold,
                    state.assignedWorkers.Count > 0 ? UIThemePalette.StatusGreen : UIThemePalette.ParchmentMuted, TextAlignmentOptions.MidlineLeft);
                wTxt.text = workerBadge;

                CreateMiniButton(card.transform, "+Assign", new Vector2(0.64f, 0.05f), new Vector2(0.83f, 0.30f), new Color32(45, 92, 76, 240), () =>
                {
                    AssignFirstAvailableColonist(state.buildingType);
                });
                if (state.assignedWorkers.Count > 0)
                {
                    CreateMiniButton(card.transform, "-Free", new Vector2(0.84f, 0.05f), new Vector2(0.98f, 0.30f), new Color32(95, 52, 52, 240), () =>
                    {
                        var last = state.assignedWorkers[state.assignedWorkers.Count - 1];
                        activeTown.ReturnWorkerOutside(last);
                        RefreshAllTownUI();
                    });
                }
            }
            else
            {
                var passiveTxt = CreateText(card.transform, "Passive", new Vector2(0.28f, 0.04f), new Vector2(0.96f, 0.30f), 11, FontStyles.Bold,
                    UIThemePalette.StatusGreen, TextAlignmentOptions.MidlineLeft);
                passiveTxt.text = "ACTIVE";
            }
        }
        else
        {
            string label = isConstructing ? "Building..." : $"Build ({(data != null ? data.hammerCost : 40)}H)";
            Color btnCol = isConstructing ? UIThemePalette.StatusAmber : UIThemePalette.BrushedGold;
            CreateMiniButton(card.transform, label, new Vector2(0.28f, 0.05f), new Vector2(0.76f, 0.31f), btnCol, () =>
            {
                activeTown.ActiveConstruction = state.buildingType;
                activeTown.ConstructionProgress = 0;
                AlertBannerController.Show(AlertSeverity.Info, "Construction Queued", $"{activeTown.TownName} is now building {title}. Assign Carpenters to produce Hammers.");
                Refresh();
            }, UIThemePalette.InkDark);
        }
    }

    private string BuildSubLine(TownBuildingState state, BuildingData data)
    {
        if (data == null) return string.Empty;
        if (!state.isBuilt) return data.shortDescription;

        int output = 0;
        bool anyExpert = false;
        foreach (var w in state.assignedWorkers)
        {
            if (w == null) continue;
            if (data.hasExpertJob && w.LandUnitType == data.expertJob) anyExpert = true;
            output += TownEconomyProcessor.GetWorkerOutput(data, w.LandUnitType, activeTown.IsStarving);
        }

        if (output > 0)
        {
            string expertTag = anyExpert ? " <color=#D9B46E>[Expert x2]</color>" : string.Empty;
            return $"{data.shortDescription} | <color=#5FD18B>+{output}/turn</color>{expertTag}";
        }
        return data.shortDescription;
    }

    public void OnDropWorkerOnBuilding(UnitDrag unitDrag, BuildingType type)
    {
        if (activeTown == null || unitDrag == null || unitDrag.LandUnit == null)
            return;

        unitDrag.QuitOldTerrainSlot();
        if (activeTown.AssignWorkerToBuilding(unitDrag.LandUnit, type))
        {
            RefreshAllTownUI();
            AlertBannerController.Show(AlertSeverity.Success, "Worker Assigned", $"{unitDrag.LandUnit.UnitName} assigned to {type}.");
        }
        else
        {
            AlertBannerController.Show(AlertSeverity.Warning, "Cannot Assign Worker", $"{type} is not built yet or already at maximum workers.");
        }
    }

    private void AssignFirstAvailableColonist(BuildingType type)
    {
        if (activeTown == null || activeTown.CurHex == null) return;
        LandUnit candidate = null;
        foreach (var u in activeTown.CurHex.UnitsInHex)
        {
            if (u is LandUnit lu && lu.Faction == activeTown.Faction && lu.UnitStatus == UnitStatus.None)
            {
                candidate = lu;
                break;
            }
        }
        if (candidate == null)
        {
            AlertBannerController.Show(AlertSeverity.Warning, "No Idle Colonists", "No idle colonists outside this colony. Drag one from a terrain tile or bring colonists from Europe.");
            return;
        }
        if (activeTown.AssignWorkerToBuilding(candidate, type))
            RefreshAllTownUI();
        else
            AlertBannerController.Show(AlertSeverity.Warning, "Building Full", $"{type} already has the maximum number of workers.");
    }

    private void RefreshAllTownUI()
    {
        Refresh();
        var ui = UIManager.instance;
        if (ui != null && activeTown != null)
        {
            ui.DestroyOldUnitDrag();
            ui.SetupUnitDragOutsideTown(activeTown.CurHex);
            ui.SetupUnitDragWorkingInTerrain();
            ui.UpdateTotalFoodIcons();
        }
    }

    private static TMP_Text CreateText(Transform parent, string name, Vector2 aMin, Vector2 aMax, int size, FontStyles style, Color color, TextAlignmentOptions align)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        var txt = go.AddComponent<TextMeshProUGUI>();
        txt.fontSize = size;
        txt.fontStyle = style;
        txt.color = color;
        txt.alignment = align;
        txt.overflowMode = TextOverflowModes.Truncate;
        return txt;
    }

    private static void CreateMiniButton(Transform parent, string label, Vector2 aMin, Vector2 aMax, Color bgColor, UnityEngine.Events.UnityAction onClick, Color? textColor = null)
    {
        var go = new GameObject($"Btn_{label}");
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        var img = go.AddComponent<Image>();
        img.color = bgColor;
        var btn = go.AddComponent<Button>();
        btn.onClick.AddListener(onClick);
        var txt = CreateText(go.transform, "Lbl", Vector2.zero, Vector2.one, 11, FontStyles.Bold, textColor ?? UIThemePalette.Parchment, TextAlignmentOptions.Center);
        txt.text = label;
    }
}
