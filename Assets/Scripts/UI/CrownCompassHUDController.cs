using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public class CrownCompassHUDController : MonoBehaviour
{
    public static CrownCompassHUDController Instance { get; private set; }

    private static readonly string[] Seasons = { "Spring", "Summer", "Autumn", "Winter" };

    private GameObject topBarRoot;
    private Image nationCrestImg;
    private TMP_Text nationLabel;
    private TMP_Text yearTurnText;
    private TMP_Text goldText;
    private TMP_Text popFoodText;
    private TMP_Text militaryColonyText;
    private TMP_Text crossesText;
    private TMP_Text audioBtnLabel;

    private GameObject inspectorRoot;
    private Image unitPortraitImg;
    private Image unitStatusDot;
    private TMP_Text unitNameText;
    private TMP_Text unitStatsText;
    private TMP_Text unitAbilityText;
    private TMP_Text tileCityInfoText;

    private GameObject colonyListDrawer;
    private Transform colonyListContent;
    private readonly List<GameObject> colonyRows = new List<GameObject>();
    private GameObject nationBonusPopover;
    private TMP_Text nationBonusText;

    public static event System.Action OnHelpRequested;

    public Button EuropeQuickBtn { get; private set; }
    public Button HelpTutorialBtn { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        var canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas != null && topBarRoot == null)
        {
            BuildHUD(canvas.transform);
            EnsureSiblingController<UnitActionBarController>(canvas.transform, "UnitActionBarController");
            EnsureSiblingController<EndTurnWheelController>(canvas.transform, "EndTurnWheelController");
            EnsureSiblingController<TutorialManager>(canvas.transform, "TutorialManager");
            EnsureSiblingController<VictoryConditionController>(canvas.transform, "VictoryConditionController");
        }

        var gm = GameManager.instance;
        if (gm != null)
        {
            gm.OnGameStateChanged += RefreshAll;
            gm.OnUnitSelected += HandleUnitSelected;
            gm.OnTurnEnded += HandleTurnEnded;
        }
        AudioManager.OnAudioSettingsChanged += RefreshAudioButton;

        RefreshAll();
    }

    void Update()
    {
        if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            HandleEscapeKey();
        }
    }

    private void HandleEscapeKey()
    {
        if (AudioSettingsModalController.Instance != null && AudioSettingsModalController.Instance.IsOpen)
            return; // AudioSettingsModal handles its own Escape
        if (ConfirmDialogController.Instance != null && ConfirmDialogController.Instance.IsOpen)
        {
            ConfirmDialogController.Instance.Close();
            return;
        }
        if (CombatAnalysisPanelController.Instance != null && CombatAnalysisPanelController.Instance.IsOpen)
        {
            CombatAnalysisPanelController.Instance.Close();
            return;
        }
        if (nationBonusPopover != null && nationBonusPopover.activeSelf)
        {
            nationBonusPopover.SetActive(false);
            return;
        }
        if (colonyListDrawer != null && colonyListDrawer.activeSelf)
        {
            colonyListDrawer.SetActive(false);
            return;
        }
        var ui = UIManager.instance;
        if (ui != null)
        {
            if (ui.InEurope) { ui.ToggleEuropePanel(false); return; }
            if (ui.TownPanel != null && ui.TownPanel.activeInHierarchy) { ui.ToggleTownPanel(false); return; }
            if (ui.OrderPanel != null && ui.OrderPanel.activeInHierarchy) { ui.ToggleOrderPanel(false); return; }
        }
        AudioSettingsModalController.OpenModal();
    }

    private void HandleUnitSelected(Unit _) => RefreshInspector();
    private void HandleTurnEnded(int _) => RefreshAll();

    void OnDestroy()
    {
        var gm = GameManager.instance;
        if (gm != null)
        {
            gm.OnGameStateChanged -= RefreshAll;
            gm.OnUnitSelected -= HandleUnitSelected;
            gm.OnTurnEnded -= HandleTurnEnded;
        }
        AudioManager.OnAudioSettingsChanged -= RefreshAudioButton;
    }

    private static void EnsureSiblingController<T>(Transform canvasTransform, string name) where T : Component
    {
        if (Object.FindAnyObjectByType<T>() != null) return;
        var go = new GameObject(name);
        go.transform.SetParent(canvasTransform, false);
        go.AddComponent<T>();
    }

    private void BuildHUD(Transform canvasTransform)
    {
        // --- 1. CIV VI/VII TOP EMPIRE STATUS BAR ---
        topBarRoot = new GameObject("TopEmpireStatusBar");
        topBarRoot.transform.SetParent(canvasTransform, false);
        var tRt = topBarRoot.AddComponent<RectTransform>();
        tRt.anchorMin = new Vector2(0f, 1f);
        tRt.anchorMax = new Vector2(1f, 1f);
        tRt.pivot = new Vector2(0.5f, 1f);
        tRt.anchoredPosition = Vector2.zero;
        tRt.sizeDelta = new Vector2(0f, 52f);

        topBarRoot.AddComponent<Image>().color = UIThemePalette.DeepTeal;
        var lineGo = new GameObject("GoldBottomBorder");
        lineGo.transform.SetParent(topBarRoot.transform, false);
        var lRt = lineGo.AddComponent<RectTransform>();
        lRt.anchorMin = new Vector2(0f, 0f);
        lRt.anchorMax = new Vector2(1f, 0f);
        lRt.pivot = new Vector2(0.5f, 0f);
        lRt.sizeDelta = new Vector2(0f, 2f);
        lineGo.AddComponent<Image>().color = UIThemePalette.BrushedGold;

        // Nation Crest
        var crestGo = new GameObject("NationCrest");
        crestGo.transform.SetParent(topBarRoot.transform, false);
        var crRt = crestGo.AddComponent<RectTransform>();
        crRt.anchorMin = new Vector2(0f, 0.5f);
        crRt.anchorMax = new Vector2(0f, 0.5f);
        crRt.pivot = new Vector2(0f, 0.5f);
        crRt.anchoredPosition = new Vector2(12f, 0f);
        crRt.sizeDelta = new Vector2(36f, 36f);
        nationCrestImg = crestGo.AddComponent<Image>();
        nationCrestImg.preserveAspect = true;

        nationLabel = CreateTopText(topBarRoot.transform, "NationText", 0.036f, 0.215f, 14, FontStyles.Bold, UIThemePalette.BrushedGold);
        yearTurnText = CreateTopText(topBarRoot.transform, "YearTurnText", 0.22f, 0.33f, 14, FontStyles.Bold, UIThemePalette.Parchment);
        goldText = CreateTopText(topBarRoot.transform, "GoldText", 0.335f, 0.42f, 14, FontStyles.Bold, UIThemePalette.BrushedGold);
        popFoodText = CreateTopText(topBarRoot.transform, "PopFoodText", 0.425f, 0.555f, 14, FontStyles.Bold, UIThemePalette.StatusGreen);
        militaryColonyText = CreateTopText(topBarRoot.transform, "MilitaryText", 0.56f, 0.675f, 13, FontStyles.Normal, UIThemePalette.Parchment);
        crossesText = CreateTopText(topBarRoot.transform, "CrossesText", 0.68f, 0.76f, 13, FontStyles.Normal, UIThemePalette.ParchmentMuted);

        EuropeQuickBtn = CreateTopButton(topBarRoot.transform, "EuropeBtn", "Europe [E]", 0.765f, 0.835f, UIThemePalette.PanelCard, () =>
        {
            AudioManager.Play(SfxId.Click, 0.7f);
            GameManager.instance?.EuropePanel();
        });
        CreateTopButton(topBarRoot.transform, "ColoniesBtn", "Colonies", 0.84f, 0.90f, UIThemePalette.PanelCard, () =>
        {
            AudioManager.Play(SfxId.Click, 0.7f);
            ToggleColonyDrawer();
        });
        HelpTutorialBtn = CreateTopButton(topBarRoot.transform, "HelpBtn", "Guide [H]", 0.905f, 0.955f, UIThemePalette.WarmGoldDark, () =>
        {
            AudioManager.Play(SfxId.Click, 0.7f);
            OnHelpRequested?.Invoke();
        });
        var audioBtn = CreateTopButton(topBarRoot.transform, "AudioBtn", "AUDIO", 0.955f, 0.996f, UIThemePalette.PanelCard, () =>
        {
            AudioManager.Play(SfxId.Click, 0.7f);
            AudioSettingsModalController.Toggle();
        });
        audioBtnLabel = audioBtn.GetComponentInChildren<TMP_Text>();

        // Clickable overlay on Nation Crest + Label to inspect Nation Passive Bonuses
        var nationClickBtnGo = new GameObject("NationBonusTrigger");
        nationClickBtnGo.transform.SetParent(topBarRoot.transform, false);
        var ncRt = nationClickBtnGo.AddComponent<RectTransform>();
        ncRt.anchorMin = new Vector2(0f, 0f);
        ncRt.anchorMax = new Vector2(0.215f, 1f);
        ncRt.offsetMin = Vector2.zero;
        ncRt.offsetMax = Vector2.zero;
        var ncImg = nationClickBtnGo.AddComponent<UnityEngine.UI.Image>();
        ncImg.color = new Color(0f, 0f, 0f, 0f);
        var ncBtn = nationClickBtnGo.AddComponent<UnityEngine.UI.Button>();
        ncBtn.onClick.AddListener(() =>
        {
            AudioManager.Play(SfxId.ParchmentOpen, 0.65f);
            ToggleNationBonusPopover();
        });

        // --- 2. CIV VI/VII BOTTOM-LEFT UNIT / CITY INSPECTOR CARD ---
        inspectorRoot = new GameObject("UnitCityInspectorCard");
        inspectorRoot.transform.SetParent(canvasTransform, false);
        var iRt = inspectorRoot.AddComponent<RectTransform>();
        iRt.anchorMin = new Vector2(0f, 0f);
        iRt.anchorMax = new Vector2(0f, 0f);
        iRt.pivot = new Vector2(0f, 0f);
        iRt.anchoredPosition = new Vector2(16f, 76f);
        iRt.sizeDelta = new Vector2(390f, 168f);

        inspectorRoot.AddComponent<Image>().color = UIThemePalette.PanelSurface;
        var iOut = inspectorRoot.AddComponent<Outline>();
        iOut.effectColor = UIThemePalette.BrushedGold;
        iOut.effectDistance = new Vector2(1.5f, -1.5f);

        // Portrait Frame
        var pFrame = new GameObject("PortraitFrame");
        pFrame.transform.SetParent(inspectorRoot.transform, false);
        var pfRt = pFrame.AddComponent<RectTransform>();
        pfRt.anchorMin = new Vector2(0f, 1f);
        pfRt.anchorMax = new Vector2(0f, 1f);
        pfRt.pivot = new Vector2(0f, 1f);
        pfRt.anchoredPosition = new Vector2(12f, -12f);
        pfRt.sizeDelta = new Vector2(82f, 82f);
        pFrame.AddComponent<Image>().color = UIThemePalette.DeepTeal;
        var pfOut = pFrame.AddComponent<Outline>();
        pfOut.effectColor = UIThemePalette.WarmGoldDark;

        var pGo = new GameObject("PortraitImg");
        pGo.transform.SetParent(pFrame.transform, false);
        var pRt = pGo.AddComponent<RectTransform>();
        pRt.anchorMin = Vector2.zero;
        pRt.anchorMax = Vector2.one;
        pRt.offsetMin = new Vector2(4f, 4f);
        pRt.offsetMax = new Vector2(-4f, -4f);
        unitPortraitImg = pGo.AddComponent<Image>();
        unitPortraitImg.preserveAspect = true;

        // Status indicator dot
        var dotGo = new GameObject("StatusDot");
        dotGo.transform.SetParent(inspectorRoot.transform, false);
        var dRt = dotGo.AddComponent<RectTransform>();
        dRt.anchorMin = new Vector2(1f, 1f);
        dRt.anchorMax = new Vector2(1f, 1f);
        dRt.pivot = new Vector2(1f, 1f);
        dRt.anchoredPosition = new Vector2(-12f, -14f);
        dRt.sizeDelta = new Vector2(14f, 14f);
        unitStatusDot = dotGo.AddComponent<Image>();
        unitStatusDot.color = UIThemePalette.StatusGreen;

        unitNameText = CreateCardText(inspectorRoot.transform, "UnitName", new Vector2(104f, -10f), new Vector2(256f, 26f), 17, FontStyles.Bold, UIThemePalette.BrushedGold);
        unitStatsText = CreateCardText(inspectorRoot.transform, "UnitStats", new Vector2(104f, -38f), new Vector2(274f, 24f), 13, FontStyles.Bold, UIThemePalette.Parchment);
        unitAbilityText = CreateCardText(inspectorRoot.transform, "UnitAbility", new Vector2(104f, -64f), new Vector2(274f, 42f), 12, FontStyles.Normal, UIThemePalette.ParchmentMuted);
        tileCityInfoText = CreateCardText(inspectorRoot.transform, "TileCityInfo", new Vector2(12f, -108f), new Vector2(366f, 52f), 12, FontStyles.Normal, UIThemePalette.Parchment);

        // --- 3. COLONY QUICK-JUMP DRAWER & NATION BONUS POPOVER ---
        BuildColonyDrawer(canvasTransform);
        BuildNationBonusPopover(canvasTransform);

        // Keep topBar below modal overlays/TownPanel/EuropePanel so full-screen screens cover cleanly
        topBarRoot.transform.SetSiblingIndex(0);
        inspectorRoot.transform.SetSiblingIndex(1);
    }

    private void BuildNationBonusPopover(Transform canvasTransform)
    {
        nationBonusPopover = new GameObject("NationBonusPopover");
        nationBonusPopover.transform.SetParent(canvasTransform, false);
        var rt = nationBonusPopover.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(14f, -58f);
        rt.sizeDelta = new Vector2(460f, 195f);

        nationBonusPopover.AddComponent<UnityEngine.UI.Image>().color = UIThemePalette.DeepTeal;
        var outl = nationBonusPopover.AddComponent<Outline>();
        outl.effectColor = UIThemePalette.BrushedGold;
        outl.effectDistance = new Vector2(1.5f, -1.5f);

        nationBonusText = CreateCardText(nationBonusPopover.transform, "BonusBody", new Vector2(14f, -12f), new Vector2(432f, 170f), 14, FontStyles.Normal, UIThemePalette.Parchment);
        nationBonusText.lineSpacing = 4f;
        nationBonusPopover.SetActive(false);
    }

    public void HidePopovers()
    {
        if (nationBonusPopover != null) nationBonusPopover.SetActive(false);
        if (colonyListDrawer != null) colonyListDrawer.SetActive(false);
    }

    private void ToggleNationBonusPopover()
    {
        if (nationBonusPopover == null) return;
        bool next = !nationBonusPopover.activeSelf;
        nationBonusPopover.SetActive(next);
        if (next)
        {
            var gm = GameManager.instance;
            if (gm != null && gm.PlayerFaction != null && nationBonusText != null)
                nationBonusText.text = NationBonusService.GetHudSummaryTooltip(gm.PlayerFaction.Nation)
                    + "\n\n" + VictoryConditionController.BuildVictoryProgressSummary(gm.PlayerFaction);
            nationBonusPopover.transform.SetAsLastSibling();
        }
    }

    private void BuildColonyDrawer(Transform canvasTransform)
    {
        colonyListDrawer = new GameObject("ColonyQuickJumpDrawer");
        colonyListDrawer.transform.SetParent(canvasTransform, false);
        var rt = colonyListDrawer.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-16f, -58f);
        rt.sizeDelta = new Vector2(300f, 320f);

        colonyListDrawer.AddComponent<Image>().color = UIThemePalette.DeepTeal;
        var outl = colonyListDrawer.AddComponent<Outline>();
        outl.effectColor = UIThemePalette.BrushedGold;

        var title = CreateCardText(colonyListDrawer.transform, "Title", new Vector2(12f, -10f), new Vector2(276f, 26f), 15, FontStyles.Bold, UIThemePalette.BrushedGold);
        title.text = "YOUR COLONIES";

        var listGo = new GameObject("ListContent");
        listGo.transform.SetParent(colonyListDrawer.transform, false);
        var lRt = listGo.AddComponent<RectTransform>();
        lRt.anchorMin = Vector2.zero;
        lRt.anchorMax = Vector2.one;
        lRt.offsetMin = new Vector2(10f, 10f);
        lRt.offsetMax = new Vector2(-10f, -42f);
        var vlg = listGo.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 6f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        colonyListContent = listGo.transform;

        colonyListDrawer.SetActive(false);
    }

    private void ToggleColonyDrawer()
    {
        if (colonyListDrawer == null) return;
        bool next = !colonyListDrawer.activeSelf;
        colonyListDrawer.SetActive(next);
        if (next)
        {
            colonyListDrawer.transform.SetAsLastSibling();
            RefreshColonyDrawer();
        }
    }

    private void RefreshColonyDrawer()
    {
        if (colonyListContent == null) return;
        foreach (var r in colonyRows) Destroy(r);
        colonyRows.Clear();

        var gm = GameManager.instance;
        if (gm == null || gm.PlayerFaction == null) return;

        if (gm.PlayerFaction.Towns.Count == 0)
        {
            var empty = new GameObject("EmptyNote");
            empty.transform.SetParent(colonyListContent, false);
            var le = empty.AddComponent<LayoutElement>();
            le.preferredHeight = 40f;
            var txt = empty.AddComponent<TextMeshProUGUI>();
            txt.text = "No colonies founded yet.\nMove a Hardy Pioneer onto clear land and press B.";
            txt.fontSize = 12;
            txt.color = UIThemePalette.ParchmentMuted;
            colonyRows.Add(empty);
            return;
        }

        foreach (var town in gm.PlayerFaction.Towns)
        {
            if (town == null) continue;
            var row = new GameObject($"Colony_{town.TownName}");
            row.transform.SetParent(colonyListContent, false);
            colonyRows.Add(row);

            var le = row.AddComponent<LayoutElement>();
            le.preferredHeight = 44f;
            row.AddComponent<Image>().color = UIThemePalette.PanelCard;
            var btn = row.AddComponent<Button>();
            Town captured = town;
            btn.onClick.AddListener(() =>
            {
                AudioManager.Play(SfxId.Click, 0.7f);
                colonyListDrawer.SetActive(false);
                CameraController.instance?.MoveCamera(captured.CurPos);
                gm.SetupCurrentTown(captured);
            });

            int pop = town.GetPopulationCount();
            int netFood = town.TotalYieldThisTurn[0] - town.GetFoodConsumptionPerTurn();
            string foodHex = netFood < 0 ? "#E05252" : (netFood == 0 ? "#F0B429" : "#5FD18B");
            var txtGo = new GameObject("Label");
            txtGo.transform.SetParent(row.transform, false);
            var tRt = txtGo.AddComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = new Vector2(10f, 4f);
            tRt.offsetMax = new Vector2(-10f, -4f);
            var txt = txtGo.AddComponent<TextMeshProUGUI>();
            txt.fontSize = 13;
            txt.color = UIThemePalette.Parchment;
            txt.alignment = TextAlignmentOptions.MidlineLeft;
            txt.text = $"<b>{town.TownName}</b> (Pop {pop})  Food <color={foodHex}>{(netFood >= 0 ? "+" : "")}{netFood}</color>";
        }
    }

    public void RefreshAll()
    {
        var gm = GameManager.instance;
        if (gm == null || gm.PlayerFaction == null || topBarRoot == null)
            return;

        var pf = gm.PlayerFaction;
        if (pf.ShieldIcon != null) nationCrestImg.sprite = pf.ShieldIcon;

        string leader = string.IsNullOrEmpty(pf.LeaderName) ? pf.DisplayNationName : $"{pf.DisplayNationName} • {pf.LeaderName}";
        nationLabel.text = leader;

        string season = Seasons[(Mathf.Max(1, gm.GameTurn) - 1) % Seasons.Length];
        yearTurnText.text = $"{season}, {gm.Year}  •  Turn {gm.GameTurn}";

        goldText.text = $"Gold: {pf.Money:N0}";
        goldText.color = pf.Money < 200 ? UIThemePalette.StatusAmber : UIThemePalette.BrushedGold;

        int totalPop = 0;
        int totalNetFood = 0;
        bool anyStarving = false;
        foreach (var t in pf.Towns)
        {
            if (t == null) continue;
            totalPop += t.GetPopulationCount();
            totalNetFood += (t.TotalYieldThisTurn[0] - t.GetFoodConsumptionPerTurn());
            if (t.IsStarving) anyStarving = true;
        }
        if (pf.Towns.Count == 0)
            totalPop = pf.Units.Count;

        string sign = totalNetFood >= 0 ? "+" : "";
        popFoodText.text = pf.Towns.Count > 0
            ? $"Pop: {totalPop}  (Food {sign}{totalNetFood}/t)"
            : $"Units: {pf.Units.Count}  (No Colony)";
        popFoodText.color = anyStarving || totalNetFood < 0 ? UIThemePalette.StatusRed : (totalNetFood == 0 ? UIThemePalette.StatusAmber : UIThemePalette.StatusGreen);

        int ships = 0;
        int soldiers = 0;
        foreach (var u in pf.Units)
        {
            if (u == null) continue;
            if (u.UnitType == UnitType.Naval) ships++;
            else if (u is LandUnit lu && (lu.Armed || lu.HasMusket)) soldiers++;
        }
        militaryColonyText.text = $"Colonies: {pf.Towns.Count}  |  Ships: {ships}  |  Military: {soldiers}";

        var eu = EuropeManager.instance;
        if (eu != null)
            crossesText.text = $"Immigrants: {eu.CrossesAccumulated}/{eu.CrossesRequiredForNextImmigrant} Crosses";

        RefreshAudioButton();
        RefreshInspector();
    }

    private void RefreshAudioButton()
    {
        if (audioBtnLabel == null) return;
        bool muted = AudioManager.Instance != null && AudioManager.Instance.IsMuted;
        audioBtnLabel.text = muted ? "MUTE" : "AUDIO";
        audioBtnLabel.color = muted ? UIThemePalette.StatusRed : UIThemePalette.BrushedGold;
    }

    public void RefreshInspector()
    {
        var gm = GameManager.instance;
        if (gm == null || inspectorRoot == null) return;

        var u = gm.CurUnit;
        if (u == null)
        {
            inspectorRoot.SetActive(false);
            return;
        }

        inspectorRoot.SetActive(true);
        if (u.UnitSprite != null)
            unitPortraitImg.sprite = u.UnitSprite.sprite;

        Color statusColor = u.MovePoint > 0 && u.UnitStatus == UnitStatus.None
            ? UIThemePalette.StatusGreen
            : (u.UnitStatus == UnitStatus.Fortified || u.UnitStatus == UnitStatus.Clearing || u.UnitStatus == UnitStatus.Building
                ? UIThemePalette.StatusAmber
                : UIThemePalette.StatusRed);
        unitStatusDot.color = statusColor;

        string statusLabel = u.UnitStatus == UnitStatus.None
            ? (u.MovePoint > 0 ? "Ready" : "Exhausted")
            : u.UnitStatus.ToString();

        unitNameText.text = $"{u.UnitName}  <size=12><color=#{ColorUtility.ToHtmlStringRGB(statusColor)}>[{statusLabel}]</color></size>";

        if (u is NavalUnit ship)
        {
            unitStatsText.text = $"STR {ship.Strength}  |  MP {ship.MovePoint}/{ship.MovePointMax}  |  Hold {ship.UsedSlots}/{ship.CargoHoldNum}";
            unitAbilityText.text = ship.Armed
                ? $"Armed Warship • Cargo {ship.CargoList.Count}, Passengers {ship.Passengers.Count}, Free {ship.FreeSlots}"
                : $"Trade & Transport • Cargo {ship.CargoList.Count}, Passengers {ship.Passengers.Count}, Free {ship.FreeSlots}";
        }
        else if (u is LandUnit lu)
        {
            var sb = new StringBuilder();
            sb.Append($"STR {lu.Strength}  |  MP {lu.MovePoint}/{lu.MovePointMax}");
            if (lu.ToolsNum > 0) sb.Append($"  |  Tools {lu.ToolsNum}");
            if (lu.HasMusket) sb.Append("  |  Musket +50%");
            if (lu.HasHorse) sb.Append("  |  Mounted");
            unitStatsText.text = sb.ToString();
            unitAbilityText.text = DescribeLandAbility(lu.LandUnitType);
        }

        if (u.CurHex != null)
        {
            string forestTag = u.CurHex.HasForest ? " (Forested, +50% Def)" : string.Empty;
            string townTag = string.Empty;
            if (u.CurHex.HasTown && u.CurHex.Town != null)
            {
                var t = u.CurHex.Town;
                int netF = t.TotalYieldThisTurn[0] - t.GetFoodConsumptionPerTurn();
                string stockade = t.HasBuilding(BuildingType.Stockade) ? " • Stockade +75%" : string.Empty;
                townTag = $"\n<color=#D9B46E>Colony: {t.TownName}</color> (Pop {t.GetPopulationCount()}, Food {(netF >= 0 ? "+" : "")}{netF}{stockade})";
            }
            tileCityInfoText.text = $"Tile: {u.CurHex.HexName}{forestTag}  •  Move Cost {u.CurHex.MoveCost}{townTag}";
        }
        else
        {
            tileCityInfoText.text = "At Sea — En route to Europe";
        }
    }

    private static string DescribeLandAbility(LandUnitType type)
    {
        switch (type)
        {
            case LandUnitType.HardyPioneers: return "Ability: Clear Forest [P] & Found Colony [B] (20 Tools each).";
            case LandUnitType.VeteranSoldiers: return "Ability: Elite Infantry (+50% Veteran Combat, +50% Musket).";
            case LandUnitType.SeasonedScouts: return "Ability: Mounted Recon (6 MP, Vision 2, +25% open combat).";
            case LandUnitType.Farmers: return "Expert x2: Double Food on land tiles.";
            case LandUnitType.Fishermen: return "Expert x2: Double Food on coastal Ocean tiles.";
            case LandUnitType.Lumberjacks: return "Expert x2: Double Lumber from forests.";
            case LandUnitType.Carpenters: return "Expert x2: Double Hammers in Carpenter's Shop.";
            case LandUnitType.OreMiners: return "Expert x2: Double Iron Ore on Hills & Mountains.";
            case LandUnitType.Blacksmiths: return "Expert x2: Double Tools in Blacksmith's House.";
            case LandUnitType.SugarPlanters: return "Expert x2: Double Sugar on Savanna tiles.";
            case LandUnitType.TobaccoPlanters: return "Expert x2: Double Tobacco on Grassland tiles.";
            case LandUnitType.CottonPlanters: return "Expert x2: Double Cotton on Prairie tiles.";
            case LandUnitType.FurTrappers: return "Expert x2: Double Furs from forests.";
            case LandUnitType.RumDistillers: return "Expert x2: Double Rum in Distiller's House.";
            case LandUnitType.Tobacconists: return "Expert x2: Double Cigars in Tobacconist's House.";
            case LandUnitType.CottonWeavers: return "Expert x2: Double Cloth in Weaver's House.";
            case LandUnitType.FurTraders: return "Expert x2: Double Coats in Fur Trader's House.";
            case LandUnitType.Gunsmiths: return "Expert x2: Double Muskets in Armory.";
            case LandUnitType.FirebrandPreachers: return "Expert x2: Double Crosses in Church (faster immigrants).";
            case LandUnitType.Statesmen: return "Expert x2: Double Liberty Bells in Town Hall.";
            default: return "Colonist: Assign to a terrain tile or colony workshop.";
        }
    }

    private static TMP_Text CreateTopText(Transform parent, string name, float xMin, float xMax, int size, FontStyles style, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(xMin, 0.08f);
        rt.anchorMax = new Vector2(xMax, 0.92f);
        rt.offsetMin = new Vector2(4f, 0f);
        rt.offsetMax = new Vector2(-4f, 0f);
        var txt = go.AddComponent<TextMeshProUGUI>();
        txt.fontSize = size;
        txt.fontStyle = style;
        txt.color = color;
        txt.alignment = TextAlignmentOptions.MidlineLeft;
        txt.overflowMode = TextOverflowModes.Truncate;
        return txt;
    }

    private static Button CreateTopButton(Transform parent, string name, string label, float xMin, float xMax, Color bg, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(xMin, 0.14f);
        rt.anchorMax = new Vector2(xMax, 0.86f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        go.AddComponent<Image>().color = bg;
        var outl = go.AddComponent<Outline>();
        outl.effectColor = UIThemePalette.BrushedGold;
        var btn = go.AddComponent<Button>();
        btn.onClick.AddListener(onClick);
        var txtGo = new GameObject("Label");
        txtGo.transform.SetParent(go.transform, false);
        var tRt = txtGo.AddComponent<RectTransform>();
        tRt.anchorMin = Vector2.zero;
        tRt.anchorMax = Vector2.one;
        tRt.offsetMin = Vector2.zero;
        tRt.offsetMax = Vector2.zero;
        var txt = txtGo.AddComponent<TextMeshProUGUI>();
        txt.text = label;
        txt.fontSize = 12;
        txt.fontStyle = FontStyles.Bold;
        txt.color = UIThemePalette.Parchment;
        txt.alignment = TextAlignmentOptions.Center;
        return btn;
    }

    private static TMP_Text CreateCardText(Transform parent, string name, Vector2 pos, Vector2 size, int fontSize, FontStyles style, Color color)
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
        txt.textWrappingMode = TextWrappingModes.Normal;
        return txt;
    }
}
