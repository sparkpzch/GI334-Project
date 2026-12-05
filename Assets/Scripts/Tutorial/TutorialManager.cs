using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public class TutorialManager : MonoBehaviour
{
    public static TutorialManager Instance { get; private set; }

    public TutorialStateMachine Machine { get; private set; } = new TutorialStateMachine();

    private GameObject cardRoot;
    private TMP_Text stepBadgeText;
    private TMP_Text titleText;
    private TMP_Text bodyText;
    private TMP_Text hintText;
    private Image progressFill;
    private Button primaryActionBtn;
    private TMP_Text primaryActionLabel;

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
        if (canvas != null)
            BuildUI(canvas.transform);

        Machine.OnStepChanged += RenderStep;
        Machine.OnTutorialFinished += OnFinished;

        CrownCompassHUDController.OnHelpRequested += RestartTutorial;

        var gm = GameManager.instance;
        if (gm != null)
        {
            gm.OnUnitMoved += OnUnitMoved;
            gm.OnForestCleared += OnForestCleared;
            gm.OnColonyFounded += OnColonyFounded;
            gm.OnTurnEnded += OnTurnEnded;
            gm.OnGameStateChanged += OnGameStateChanged;
        }

        RenderStep(Machine.GetCurrentInfo());
        OnGameStateChanged();
    }

    void OnDestroy()
    {
        CrownCompassHUDController.OnHelpRequested -= RestartTutorial;
        var gm = GameManager.instance;
        if (gm != null)
        {
            gm.OnUnitMoved -= OnUnitMoved;
            gm.OnForestCleared -= OnForestCleared;
            gm.OnColonyFounded -= OnColonyFounded;
            gm.OnTurnEnded -= OnTurnEnded;
            gm.OnGameStateChanged -= OnGameStateChanged;
        }
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame)
            RestartTutorial();
    }

    public void RestartTutorial()
    {
        Machine.Restart();
        if (cardRoot != null)
        {
            cardRoot.SetActive(true);
            // Keep below full-screen TownPanel/EuropePanel/Dialogs instead of SetAsLastSibling()
            if (cardRoot.transform.parent != null)
                cardRoot.transform.SetSiblingIndex(Mathf.Min(4, cardRoot.transform.parent.childCount - 1));
        }
    }

    private void OnUnitMoved(Unit unit)
    {
        if (unit == null) return;
        if (unit.UnitType == UnitType.Naval)
            Machine.TryAdvancePast(TutorialStepId.SailWestDiscoverLand);
        else if (unit.UnitType == UnitType.Land && unit.CurHex != null && unit.CurHex.HexType != HexType.Ocean)
        {
            Machine.TryAdvancePast(TutorialStepId.DisembarkPioneer);
            if (!unit.CurHex.HasForest)
                Machine.TryAdvancePast(TutorialStepId.ClearForestOrMoveClear);
        }
    }

    private void OnForestCleared(Unit unit)
    {
        Machine.TryAdvancePast(TutorialStepId.ClearForestOrMoveClear);
    }

    private void OnColonyFounded(Town town)
    {
        Machine.TryAdvancePast(TutorialStepId.FoundFirstColony);
    }

    private void OnTurnEnded(int turn)
    {
        if (Machine.CurrentStep == TutorialStepId.EndFirstTurn)
            Machine.TryAdvanceIf(TutorialStepId.EndFirstTurn);
    }

    private void OnGameStateChanged()
    {
        var ui = UIManager.instance;
        if (ui != null)
        {
            if (ui.TownPanel != null && ui.TownPanel.activeInHierarchy)
                Machine.TryAdvancePast(TutorialStepId.OpenColonyAndProduce);
            if (ui.InEurope)
                Machine.TryAdvancePast(TutorialStepId.VisitEuropeanPort);
        }

        var gm = GameManager.instance;
        if (gm != null)
        {
            if (gm.FoundNewLand)
                Machine.TryAdvancePast(TutorialStepId.SailWestDiscoverLand);
            if (gm.FirstTimeMakeLandfall)
                Machine.TryAdvancePast(TutorialStepId.DisembarkPioneer);
            if (gm.FirstColonyFounded || (gm.CurUnit is LandUnit lu && lu.UnitStatus == UnitStatus.Building))
                Machine.TryAdvancePast(TutorialStepId.FoundFirstColony);
        }
    }

    private void OnFinished()
    {
        if (cardRoot != null)
            cardRoot.SetActive(false);
        AlertBannerController.Show(AlertSeverity.Success, "Tutorial Complete", "You are ready to command your colony! Press H anytime to replay the guide.");
    }

    private void RenderStep(TutorialStepInfo info)
    {
        if (cardRoot == null) return;

        cardRoot.SetActive(Machine.IsActive);
        stepBadgeText.text = $"STEP {info.StepNumber} / {info.TotalSteps}  •  GOVERNOR'S GUIDE";
        titleText.text = info.Title;
        bodyText.text = info.Instruction;
        hintText.text = info.ControlHint;
        progressFill.fillAmount = (float)info.StepNumber / info.TotalSteps;

        primaryActionLabel.text = info.StepId == TutorialStepId.WelcomeCamera ? "Start Tutorial" : "Next Step";
    }

    private void BuildUI(Transform parent)
    {
        cardRoot = new GameObject("TutorialGuideCard");
        cardRoot.transform.SetParent(parent, false);
        var rt = cardRoot.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(16f, -64f);
        rt.sizeDelta = new Vector2(390f, 198f);

        cardRoot.AddComponent<Image>().color = UIThemePalette.DeepTeal;
        var outl = cardRoot.AddComponent<Outline>();
        outl.effectColor = UIThemePalette.BrushedGold;
        outl.effectDistance = new Vector2(1.5f, -1.5f);

        // Progress bar at top
        var track = new GameObject("ProgressTrack");
        track.transform.SetParent(cardRoot.transform, false);
        var trRt = track.AddComponent<RectTransform>();
        trRt.anchorMin = new Vector2(0f, 1f);
        trRt.anchorMax = new Vector2(1f, 1f);
        trRt.pivot = new Vector2(0.5f, 1f);
        trRt.sizeDelta = new Vector2(0f, 5f);
        track.AddComponent<Image>().color = new Color32(10, 20, 26, 255);

        var fill = new GameObject("ProgressFill");
        fill.transform.SetParent(track.transform, false);
        var fRt = fill.AddComponent<RectTransform>();
        fRt.anchorMin = Vector2.zero;
        fRt.anchorMax = Vector2.one;
        fRt.offsetMin = Vector2.zero;
        fRt.offsetMax = Vector2.zero;
        progressFill = fill.AddComponent<Image>();
        progressFill.color = UIThemePalette.BrushedGold;
        progressFill.type = Image.Type.Filled;
        progressFill.fillMethod = Image.FillMethod.Horizontal;

        stepBadgeText = MakeTxt(cardRoot.transform, "Badge", new Vector2(14f, -10f), new Vector2(362f, 18f), 11, FontStyles.Bold, UIThemePalette.BrushedGold);
        titleText = MakeTxt(cardRoot.transform, "Title", new Vector2(14f, -28f), new Vector2(362f, 24f), 16, FontStyles.Bold, UIThemePalette.Parchment);
        bodyText = MakeTxt(cardRoot.transform, "Body", new Vector2(14f, -54f), new Vector2(362f, 64f), 12, FontStyles.Normal, UIThemePalette.Parchment);
        hintText = MakeTxt(cardRoot.transform, "Hint", new Vector2(14f, -120f), new Vector2(362f, 34f), 11, FontStyles.Italic, UIThemePalette.StatusAmber);

        // Buttons row
        primaryActionBtn = MakeBtn(cardRoot.transform, "NextStepBtn", "Next Step", new Vector2(14f, -160f), new Vector2(160f, 28f), UIThemePalette.BrushedGold, UIThemePalette.InkDark, () =>
        {
            AudioManager.Play(SfxId.Click, 0.7f);
            Machine.SkipStep();
        });
        primaryActionLabel = primaryActionBtn.GetComponentInChildren<TMP_Text>();

        MakeBtn(cardRoot.transform, "SkipAllBtn", "Skip Tutorial", new Vector2(216f, -160f), new Vector2(160f, 28f), UIThemePalette.PanelCard, UIThemePalette.ParchmentMuted, () =>
        {
            AudioManager.Play(SfxId.Click, 0.6f);
            Machine.SkipAll();
        });

        // Keep below full-screen TownPanel/EuropePanel modals so those panels remain unobstructed
        cardRoot.transform.SetSiblingIndex(Mathf.Min(4, parent.childCount - 1));
    }

    private static TMP_Text MakeTxt(Transform parent, string name, Vector2 pos, Vector2 size, int fontSize, FontStyles style, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var t = go.AddComponent<TextMeshProUGUI>();
        t.fontSize = fontSize;
        t.fontStyle = style;
        t.color = color;
        t.alignment = TextAlignmentOptions.TopLeft;
        t.textWrappingMode = TextWrappingModes.Normal;
        return t;
    }

    private static Button MakeBtn(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bg, Color fg, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        go.AddComponent<Image>().color = bg;
        var btn = go.AddComponent<Button>();
        btn.onClick.AddListener(onClick);
        var lblGo = new GameObject("Lbl");
        lblGo.transform.SetParent(go.transform, false);
        var lRt = lblGo.AddComponent<RectTransform>();
        lRt.anchorMin = Vector2.zero;
        lRt.anchorMax = Vector2.one;
        lRt.offsetMin = Vector2.zero;
        lRt.offsetMax = Vector2.zero;
        var txt = lblGo.AddComponent<TextMeshProUGUI>();
        txt.text = label;
        txt.fontSize = 12;
        txt.fontStyle = FontStyles.Bold;
        txt.color = fg;
        txt.alignment = TextAlignmentOptions.Center;
        return btn;
    }
}
