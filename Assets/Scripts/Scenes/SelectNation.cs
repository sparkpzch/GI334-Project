using System.Collections;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public class SelectNation : MonoBehaviour
{
    public enum DetailTab
    {
        LeaderTraits = 0,
        Economy = 1,
        UniqueUnit = 2
    }

    [Header("Data (5 European Nations from National.pdf)")]
    [SerializeField] private FactionData[] nationProfiles;
    [SerializeField] private Sprite[] leaderSprites;
    [SerializeField] private Sprite[] flagSprites;

    [Header("Crown & Compass Backdrops")]
    [SerializeField] private Sprite selectionBackdrop;
    [SerializeField] private Sprite royalCommissionBg;
    [SerializeField] private Sprite prepareToLeaveBg;
    [SerializeField] private Sprite leftThePortBg;

    [Header("Scene Flow")]
    [SerializeField] private string nextScene = "Map01";
    [SerializeField] private string mainMenuScene = "MainMenu";
    [SerializeField] private int index = 0;

    // Legacy scene references (hidden/replaced at runtime by responsive layout)
    [SerializeField] private UnityEngine.UI.Image leaderImage;
    [SerializeField] private GameObject blackPanel;
    [SerializeField] private GameObject[] panels;

    // Runtime Responsive UI Elements
    private GameObject selectionRoot;
    private UnityEngine.UI.Image accentBarImg;
    private UnityEngine.UI.Image portraitGlowImg;
    private UnityEngine.UI.Image mainLeaderPortrait;
    private CanvasGroup portraitCanvasGroup;
    private CanvasGroup tabContentCanvasGroup;

    private TMP_Text nationTitleText;
    private TMP_Text leaderSubtitleText;
    private TMP_Text playstyleBadgeText;
    private TMP_Text difficultyText;
    private TMP_Text biographyText;
    private TMP_Text homePortBadgeText;
    private TMP_Text tabDetailHeading;
    private TMP_Text tabDetailBody;

    private readonly UnityEngine.UI.Button[] tabButtons = new UnityEngine.UI.Button[3];
    private readonly UnityEngine.UI.Image[] tabButtonBgs = new UnityEngine.UI.Image[3];
    private readonly UnityEngine.UI.Image[] tabActiveBars = new UnityEngine.UI.Image[3];
    private readonly TMP_Text[] tabButtonLabels = new TMP_Text[3];

    // Bottom Flag Carousel
    private UnityEngine.UI.Image prevFlagImg;
    private UnityEngine.UI.Image activeFlagImg;
    private UnityEngine.UI.Image nextFlagImg;
    private UnityEngine.UI.Outline activeFlagOutline;
    private TMP_Text carouselNationCounter;
    private readonly UnityEngine.UI.Image[] paginationDots = new UnityEngine.UI.Image[5];

    // Fullscreen 3-Step Departure Intro Overlay
    private GameObject introOverlayRoot;
    private UnityEngine.UI.Image introBgImage;
    private AspectRatioFitter introBgFitter;
    private TMP_Text introKickerText;
    private TMP_Text introTitleText;
    private TMP_Text introBodyText;
    private TMP_Text introContinueLabel;
    private TMP_Text introStepIndicatorText;
    private readonly UnityEngine.UI.Image[] introStepDots = new UnityEngine.UI.Image[3];

    private DetailTab activeTab = DetailTab.LeaderTraits;
    private int introStep = -1; // -1 = Nation Select, 0 = Royal Commission, 1 = Prepare to Leave, 2 = Left Port
    private Coroutine portraitFadeRoutine;
    private Coroutine tabFadeRoutine;
    private Coroutine typewriterRoutine;
    private string fullIntroBody = string.Empty;
    private bool isTypingIntro;

    public int CurrentNationIndex => index;
    public DetailTab CurrentTab => activeTab;
    public int CurrentIntroStep => introStep;

    private static readonly Regex BonusNumberRx = new Regex(
        @"([+-]\d+%?|[+-]\d+\s+(?:Population|Naval Movement|Range|Gold|Defense|additional types of Luxury Resources|free sugar processing/agricultural building|infantry divisions)|\d+%)",
        RegexOptions.Compiled);

    void Start()
    {
        AudioManager.EnsureExists();
        SceneTransitionController.EnsureExists();

        int initialIdx = Mathf.Clamp(Settings.playerNationId, 0, Mathf.Max(0, GetNationCount() - 1));
        index = initialIdx;

        var canvas = UIThemePalette.FindMainOverlayCanvas();
        if (canvas != null)
        {
            EnsureResponsiveCanvasScaler(canvas);
            HideLegacyPanels(canvas.transform);
            BuildResponsiveUI(canvas.transform);
        }

        ApplyNationSelection(index, playAudio: false, animate: false);
        SelectTab(DetailTab.LeaderTraits, playAudio: false, animate: false);
    }

    void Update()
    {
        if (Keyboard.current == null) return;
        if (AudioSettingsModalController.Instance != null && AudioSettingsModalController.Instance.IsOpen)
            return;

        if (introStep >= 0)
        {
            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                StartGame();
                return;
            }
            if (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame)
            {
                if (isTypingIntro)
                    CompleteIntroTypewriterImmediately();
                else
                    AdvanceIntroStep();
            }
            return;
        }

        if (Keyboard.current.leftArrowKey.wasPressedThisFrame || Keyboard.current.aKey.wasPressedThisFrame)
            PrevNation();
        else if (Keyboard.current.rightArrowKey.wasPressedThisFrame || Keyboard.current.dKey.wasPressedThisFrame)
            NextNation();
        else if (Keyboard.current.digit1Key.wasPressedThisFrame)
            SelectTab(DetailTab.LeaderTraits, true, true);
        else if (Keyboard.current.digit2Key.wasPressedThisFrame)
            SelectTab(DetailTab.Economy, true, true);
        else if (Keyboard.current.digit3Key.wasPressedThisFrame)
            SelectTab(DetailTab.UniqueUnit, true, true);
        else if (Keyboard.current.enterKey.wasPressedThisFrame)
            ShowKingsCommand();
        else if (Keyboard.current.escapeKey.wasPressedThisFrame)
            ReturnToMainMenu();
    }

    private int GetNationCount()
    {
        if (nationProfiles != null && nationProfiles.Length > 0) return nationProfiles.Length;
        if (leaderSprites != null && leaderSprites.Length > 0) return leaderSprites.Length;
        return 5;
    }

    private static void EnsureResponsiveCanvasScaler(Canvas canvas)
    {
        var scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
    }

    private void HideLegacyPanels(Transform canvasTransform)
    {
        // Hide old fixed-pixel scene children cleanly without destroying serialized references
        for (int i = 0; i < canvasTransform.childCount; i++)
        {
            var child = canvasTransform.GetChild(i).gameObject;
            if (child.name == "NationSelectRoot" || child.name == "IntroSequenceOverlay" ||
                child.name == "AudioSettingsModalController" || child.name == "AudioSettingsOverlay")
                continue;
            child.SetActive(false);
        }
        if (blackPanel != null) blackPanel.SetActive(false);
        if (panels != null)
        {
            foreach (var p in panels)
                if (p != null) p.SetActive(false);
        }
    }

    private void BuildResponsiveUI(Transform canvasRoot)
    {
        // ==================== 1. FULLSCREEN NATION SELECTION ROOT ====================
        selectionRoot = CreateStretchedObject("NationSelectRoot", canvasRoot);

        // Backdrop Image
        var bgGo = CreateStretchedObject("Backdrop", selectionRoot.transform);
        var bgImg = bgGo.AddComponent<UnityEngine.UI.Image>();
        bgImg.sprite = selectionBackdrop;
        bgImg.color = selectionBackdrop != null ? new Color32(195, 210, 218, 255) : UIThemePalette.DeepTeal;
        bgImg.preserveAspect = false;
        bgImg.raycastTarget = false;

        // Atmospheric Dark Overlay (ensures crisp 4.5:1+ text readability across entire screen)
        var scrimGo = CreateStretchedObject("AtmosphereScrim", selectionRoot.transform);
        var scrimImg = scrimGo.AddComponent<UnityEngine.UI.Image>();
        scrimImg.color = new Color32(7, 20, 27, 224);
        scrimImg.raycastTarget = false;

        // Subtle Decorative Outer Gold Hairline Frame (matching 01_Main_Menu.png aesthetic)
        var frameGo = new GameObject("GoldOuterFrame");
        frameGo.transform.SetParent(selectionRoot.transform, false);
        var fRt = frameGo.AddComponent<RectTransform>();
        fRt.anchorMin = Vector2.zero;
        fRt.anchorMax = Vector2.one;
        fRt.offsetMin = new Vector2(18f, 18f);
        fRt.offsetMax = new Vector2(-18f, -18f);
        var fImg = frameGo.AddComponent<UnityEngine.UI.Image>();
        fImg.color = new Color(0f, 0f, 0f, 0f);
        fImg.raycastTarget = false;
        var fOut = frameGo.AddComponent<Outline>();
        fOut.effectColor = new Color32(217, 180, 110, 110);
        fOut.effectDistance = new Vector2(1.5f, -1.5f);

        // ==================== TOP BAR ====================
        var topBar = CreateAnchoredRect("TopBar", selectionRoot.transform, new Vector2(0.03f, 0.905f), new Vector2(0.97f, 0.968f));

        // Top-Left Home Button (matches National.pdf Home icon + Crown & Compass style)
        var homeBtn = CreateStyledButton(topBar.transform, "HomeButton", "<  HOME  [Esc]",
            new Vector2(0f, 0.08f), new Vector2(0.115f, 0.92f),
            UIThemePalette.PanelCard, UIThemePalette.Parchment, UIThemePalette.BrushedGold, 15, ReturnToMainMenu);

        // Header Kicker
        var kicker = CreateText(topBar.transform, "HeaderKicker",
            new Vector2(0.135f, 0f), new Vector2(0.84f, 1f),
            16, FontStyles.Bold, UIThemePalette.BrushedGold, TextAlignmentOptions.MidlineLeft);
        kicker.text = "CROWN & COMPASS   •   SELECT YOUR EUROPEAN EXPEDITION";
        kicker.characterSpacing = 3f;

        // Top-Right Audio Settings Button
        CreateStyledButton(topBar.transform, "AudioSettingsBtn", "AUDIO",
            new Vector2(0.90f, 0.08f), new Vector2(1f, 0.92f),
            UIThemePalette.PanelCard, UIThemePalette.BrushedGold, UIThemePalette.WarmGoldDark, 14,
            () => AudioSettingsModalController.OpenModal());

        // ==================== LEFT COLUMN: NATION DOSSIER CARD ====================
        var leftCard = CreateAnchoredRect("NationDossierCard", selectionRoot.transform, new Vector2(0.03f, 0.06f), new Vector2(0.515f, 0.885f));
        var leftBg = leftCard.AddComponent<UnityEngine.UI.Image>();
        leftBg.color = new Color32(10, 34, 46, 252);
        leftBg.raycastTarget = false;
        var leftOut = leftCard.AddComponent<Outline>();
        leftOut.effectColor = UIThemePalette.BrushedGold;
        leftOut.effectDistance = new Vector2(1.5f, -1.5f);

        // Nation Color Accent Strip at top of card
        var accentStrip = CreateAnchoredRect("NationAccentStrip", leftCard.transform, new Vector2(0f, 0.99f), new Vector2(1f, 1f));
        accentBarImg = accentStrip.AddComponent<UnityEngine.UI.Image>();
        accentBarImg.color = UIThemePalette.BrushedGold;
        accentBarImg.raycastTarget = false;

        // Nation Display Title (e.g. GREAT BRITAIN)
        nationTitleText = CreateText(leftCard.transform, "NationTitle",
            new Vector2(0.045f, 0.865f), new Vector2(0.955f, 0.97f),
            44, FontStyles.Bold, UIThemePalette.BrushedGold, TextAlignmentOptions.MidlineLeft);
        nationTitleText.enableAutoSizing = true;
        nationTitleText.fontSizeMin = 28;
        nationTitleText.fontSizeMax = 46;

        // Leader Name & Years
        leaderSubtitleText = CreateText(leftCard.transform, "LeaderSubtitle",
            new Vector2(0.045f, 0.795f), new Vector2(0.955f, 0.865f),
            22, FontStyles.Bold, UIThemePalette.Parchment, TextAlignmentOptions.MidlineLeft);

        // Metadata Pills Row: Playstyle + Difficulty
        var metaRow = CreateAnchoredRect("MetaRow", leftCard.transform, new Vector2(0.045f, 0.735f), new Vector2(0.955f, 0.79f));
        var playstyleBox = CreateAnchoredRect("PlaystyleBadge", metaRow.transform, new Vector2(0f, 0.05f), new Vector2(0.62f, 0.95f));
        playstyleBox.AddComponent<UnityEngine.UI.Image>().color = UIThemePalette.PanelCard;
        playstyleBox.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
        var psOut = playstyleBox.AddComponent<Outline>();
        psOut.effectColor = UIThemePalette.WarmGoldDark;
        playstyleBadgeText = CreateText(playstyleBox.transform, "PlaystyleText",
            new Vector2(0.04f, 0f), new Vector2(0.96f, 1f),
            14, FontStyles.Bold, UIThemePalette.BrushedGold, TextAlignmentOptions.MidlineLeft);

        var diffBox = CreateAnchoredRect("DifficultyBadge", metaRow.transform, new Vector2(0.64f, 0.05f), new Vector2(1f, 0.95f));
        diffBox.AddComponent<UnityEngine.UI.Image>().color = UIThemePalette.PanelCard;
        diffBox.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
        var dfOut = diffBox.AddComponent<Outline>();
        dfOut.effectColor = UIThemePalette.WarmGoldDark;
        difficultyText = CreateText(diffBox.transform, "DifficultyText",
            new Vector2(0.05f, 0f), new Vector2(0.95f, 1f),
            14, FontStyles.Bold, UIThemePalette.Parchment, TextAlignmentOptions.Center);

        // Historical Biography
        biographyText = CreateText(leftCard.transform, "BiographyText",
            new Vector2(0.045f, 0.525f), new Vector2(0.955f, 0.72f),
            16, FontStyles.Normal, UIThemePalette.Parchment, TextAlignmentOptions.TopLeft);
        biographyText.lineSpacing = 6f;

        // Hairline Gold Divider
        var divider = CreateAnchoredRect("Divider", leftCard.transform, new Vector2(0.045f, 0.508f), new Vector2(0.955f, 0.511f));
        divider.AddComponent<UnityEngine.UI.Image>().color = UIThemePalette.WarmGoldDark;
        divider.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

        // ==================== 3-TAB SELECTOR BAR (Traits / Economy / Unique Unit) ====================
        var tabBar = CreateAnchoredRect("TabBar", leftCard.transform, new Vector2(0.045f, 0.42f), new Vector2(0.955f, 0.492f));
        string[] tabTitles = { "[1]  LEADER TRAITS", "[2]  ECONOMY", "[3]  UNIQUE UNIT" };
        for (int t = 0; t < 3; t++)
        {
            float x0 = t * 0.34f;
            float x1 = x0 + 0.32f;
            int capturedTab = t;
            var tGo = CreateAnchoredRect($"TabBtn_{t}", tabBar.transform, new Vector2(x0, 0f), new Vector2(x1, 1f));
            var tBg = tGo.AddComponent<UnityEngine.UI.Image>();
            tBg.color = UIThemePalette.PanelCard;
            var tOut = tGo.AddComponent<Outline>();
            tOut.effectColor = UIThemePalette.WarmGoldDark;
            var tBtn = tGo.AddComponent<UnityEngine.UI.Button>();
            tBtn.onClick.AddListener(() => SelectTab((DetailTab)capturedTab, true, true));
            var fb = tGo.AddComponent<UIButtonAudioFeedback>();
            fb.Configure(1.02f, true, false);

            var tLbl = CreateText(tGo.transform, "Label", new Vector2(0.04f, 0.14f), new Vector2(0.96f, 0.96f),
                14, FontStyles.Bold, UIThemePalette.Parchment, TextAlignmentOptions.Center);
            tLbl.text = tabTitles[t];

            var bar = CreateAnchoredRect("ActiveIndicator", tGo.transform, new Vector2(0f, 0f), new Vector2(1f, 0.12f));
            var barImg = bar.AddComponent<UnityEngine.UI.Image>();
            barImg.color = UIThemePalette.BrushedGold;
            barImg.raycastTarget = false;

            tabButtons[t] = tBtn;
            tabButtonBgs[t] = tBg;
            tabButtonLabels[t] = tLbl;
            tabActiveBars[t] = barImg;
        }

        // Tab Content Detail Box
        var detailBox = CreateAnchoredRect("TabContentBox", leftCard.transform, new Vector2(0.045f, 0.04f), new Vector2(0.955f, 0.402f));
        detailBox.AddComponent<UnityEngine.UI.Image>().color = new Color32(16, 42, 54, 235);
        detailBox.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
        var dOut = detailBox.AddComponent<Outline>();
        dOut.effectColor = UIThemePalette.WarmGoldDark;
        tabContentCanvasGroup = detailBox.AddComponent<CanvasGroup>();

        tabDetailHeading = CreateText(detailBox.transform, "TabHeading",
            new Vector2(0.04f, 0.80f), new Vector2(0.96f, 0.96f),
            20, FontStyles.Bold, UIThemePalette.BrushedGold, TextAlignmentOptions.MidlineLeft);

        tabDetailBody = CreateText(detailBox.transform, "TabBody",
            new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.79f),
            16, FontStyles.Normal, UIThemePalette.Parchment, TextAlignmentOptions.TopLeft);
        tabDetailBody.lineSpacing = 8f;
        tabDetailBody.enableAutoSizing = true;
        tabDetailBody.fontSizeMin = 14;
        tabDetailBody.fontSizeMax = 16;

        // ==================== RIGHT COLUMN: LEADER SHOWCASE + FLAG CAROUSEL + START ====================
        var rightStage = CreateAnchoredRect("LeaderShowcaseStage", selectionRoot.transform, new Vector2(0.535f, 0.23f), new Vector2(0.97f, 0.885f));

        // Sleek Deep Teal Framed Showcase Backdrop (replaces muddy tan rectangle)
        var glowGo = CreateAnchoredRect("PortraitBackdropCard", rightStage.transform, new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.99f));
        var stageBg = glowGo.AddComponent<UnityEngine.UI.Image>();
        stageBg.color = new Color32(10, 34, 46, 228);
        stageBg.raycastTarget = false;
        var gOut = glowGo.AddComponent<Outline>();
        gOut.effectColor = new Color32(217, 180, 110, 130);
        gOut.effectDistance = new Vector2(1.5f, -1.5f);

        // Thin Nation-Colored Accent Top Bar on Portrait Showcase
        var stageAccent = CreateAnchoredRect("PortraitTopAccent", glowGo.transform, new Vector2(0f, 0.99f), new Vector2(1f, 1f));
        portraitGlowImg = stageAccent.AddComponent<UnityEngine.UI.Image>();
        portraitGlowImg.color = UIThemePalette.BrushedGold;
        portraitGlowImg.raycastTarget = false;

        // Full-Body Leader Portrait (shifted slightly left so Home Port badge never touches head/hat)
        var portGo = CreateAnchoredRect("LeaderPortrait", rightStage.transform, new Vector2(0.04f, 0.02f), new Vector2(0.84f, 0.96f));
        mainLeaderPortrait = portGo.AddComponent<UnityEngine.UI.Image>();
        mainLeaderPortrait.preserveAspect = true;
        mainLeaderPortrait.raycastTarget = false;
        portraitCanvasGroup = portGo.AddComponent<CanvasGroup>();

        // Home Port Tag floating cleanly in top-right corner clear of the portrait
        var portPill = CreateAnchoredRect("HomePortPill", rightStage.transform, new Vector2(0.65f, 0.905f), new Vector2(0.94f, 0.965f));
        portPill.AddComponent<UnityEngine.UI.Image>().color = new Color32(16, 42, 54, 240);
        portPill.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
        portPill.AddComponent<Outline>().effectColor = UIThemePalette.BrushedGold;
        homePortBadgeText = CreateText(portPill.transform, "HomePortText",
            new Vector2(0.06f, 0f), new Vector2(0.94f, 1f),
            13, FontStyles.Bold, UIThemePalette.BrushedGold, TextAlignmentOptions.Center);

        // ==================== BOTTOM RIGHT: FLAG CAROUSEL & START BUTTON ====================
        var bottomDock = CreateAnchoredRect("BottomControlDock", selectionRoot.transform, new Vector2(0.535f, 0.055f), new Vector2(0.97f, 0.215f));

        // Left side of dock: Flag Carousel (Prev Arrow | Prev Flag | Active Flag | Next Flag | Next Arrow)
        var carouselRoot = CreateAnchoredRect("FlagCarousel", bottomDock.transform, new Vector2(0f, 0.16f), new Vector2(0.69f, 0.98f));

        CreateStyledButton(carouselRoot.transform, "PrevNationBtn", "<",
            new Vector2(0f, 0.24f), new Vector2(0.09f, 0.76f),
            UIThemePalette.PanelCard, UIThemePalette.BrushedGold, UIThemePalette.WarmGoldDark, 22, PrevNation);

        // Flanking Prev Flag (clickable)
        prevFlagImg = CreateFlagSlot(carouselRoot.transform, "PrevFlag", new Vector2(0.105f, 0.16f), new Vector2(0.325f, 0.84f), false, PrevNation);
        // Flanking Next Flag (clickable)
        nextFlagImg = CreateFlagSlot(carouselRoot.transform, "NextFlag", new Vector2(0.675f, 0.16f), new Vector2(0.895f, 0.84f), false, NextNation);
        // Center Active Flag (drawn on top of flanking flags, matching National.pdf!)
        activeFlagImg = CreateFlagSlot(carouselRoot.transform, "ActiveFlag", new Vector2(0.285f, 0.04f), new Vector2(0.715f, 0.96f), true, null);
        activeFlagOutline = activeFlagImg.transform.parent.GetComponent<Outline>();

        CreateStyledButton(carouselRoot.transform, "NextNationBtn", ">",
            new Vector2(0.91f, 0.24f), new Vector2(1f, 0.76f),
            UIThemePalette.PanelCard, UIThemePalette.BrushedGold, UIThemePalette.WarmGoldDark, 22, NextNation);

        // Pagination Dots + Nation Index Counter under carousel
        var dotsRow = CreateAnchoredRect("PaginationRow", bottomDock.transform, new Vector2(0.10f, 0f), new Vector2(0.59f, 0.14f));
        for (int i = 0; i < 5; i++)
        {
            int cap = i;
            float cx = 0.22f + i * 0.14f;
            var dotGo = CreateAnchoredRect($"Dot_{i}", dotsRow.transform, new Vector2(cx - 0.04f, 0.15f), new Vector2(cx + 0.04f, 0.85f));
            var dotImg = dotGo.AddComponent<UnityEngine.UI.Image>();
            dotImg.color = UIThemePalette.WarmGoldDark;
            var dotBtn = dotGo.AddComponent<UnityEngine.UI.Button>();
            dotBtn.onClick.AddListener(() => SelectEuropeNation(cap));
            paginationDots[i] = dotImg;
        }
        carouselNationCounter = CreateText(bottomDock.transform, "CounterText",
            new Vector2(0f, 0f), new Vector2(0.14f, 0.15f),
            13, FontStyles.Bold, UIThemePalette.ParchmentMuted, TextAlignmentOptions.MidlineLeft);

        // Bottom-Right Primary CTA: START EXPEDITION (matches National.pdf Start flag position)
        CreateStyledButton(bottomDock.transform, "StartExpeditionBtn", "START EXPEDITION\n<size=13>[Enter]</size>",
            new Vector2(0.72f, 0.18f), new Vector2(1f, 0.88f),
            UIThemePalette.BrushedGold, UIThemePalette.InkDark, UIThemePalette.Parchment, 18, ShowKingsCommand);

        // ==================== 2. FULLSCREEN 3-STEP INTRO SEQUENCE OVERLAY ====================
        BuildIntroSequenceUI(canvasRoot);
    }

    private UnityEngine.UI.Image CreateFlagSlot(Transform parent, string name, Vector2 aMin, Vector2 aMax, bool isActive, UnityEngine.Events.UnityAction onClick)
    {
        var frame = CreateAnchoredRect(name, parent, aMin, aMax);
        var frameBg = frame.AddComponent<UnityEngine.UI.Image>();
        frameBg.color = isActive ? UIThemePalette.DeepTeal : new Color32(12, 24, 30, 220);
        var outl = frame.AddComponent<Outline>();
        outl.effectColor = isActive ? UIThemePalette.BrushedGold : new Color32(180, 180, 180, 140);
        outl.effectDistance = isActive ? new Vector2(2.5f, -2.5f) : new Vector2(1.5f, -1.5f);

        var imgGo = CreateAnchoredRect("FlagImage", frame.transform, new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.96f));
        var img = imgGo.AddComponent<UnityEngine.UI.Image>();
        img.preserveAspect = true;
        img.color = isActive ? Color.white : new Color(0.45f, 0.45f, 0.45f, 0.85f);
        img.raycastTarget = false;

        if (onClick != null)
        {
            var btn = frame.AddComponent<UnityEngine.UI.Button>();
            btn.onClick.AddListener(onClick);
            var fb = frame.AddComponent<UIButtonAudioFeedback>();
            fb.Configure(1.05f, true, false);
        }

        return img;
    }

    private void BuildIntroSequenceUI(Transform canvasRoot)
    {
        introOverlayRoot = CreateStretchedObject("IntroSequenceOverlay", canvasRoot);
        introOverlayRoot.AddComponent<UnityEngine.UI.Image>().color = new Color32(6, 14, 18, 255);

        // Fullscreen Backdrop with AspectRatioFitter EnvelopeParent (never pillarboxed!)
        var bgGo = CreateStretchedObject("IntroBackdrop", introOverlayRoot.transform);
        introBgImage = bgGo.AddComponent<UnityEngine.UI.Image>();
        introBgImage.color = Color.white;
        introBgImage.raycastTarget = false;
        introBgFitter = bgGo.AddComponent<AspectRatioFitter>();
        introBgFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        introBgFitter.aspectRatio = 16f / 9f;

        // Bottom Story Band (covers baked bottom band cleanly with zero double-edges)
        var band = CreateAnchoredRect("StoryBand", introOverlayRoot.transform, new Vector2(0.028f, 0.065f), new Vector2(0.972f, 0.285f));
        band.AddComponent<UnityEngine.UI.Image>().color = new Color32(11, 31, 40, 250);
        var bOut = band.AddComponent<Outline>();
        bOut.effectColor = UIThemePalette.BrushedGold;
        bOut.effectDistance = new Vector2(1.5f, -1.5f);

        introKickerText = CreateText(band.transform, "IntroKicker",
            new Vector2(0.03f, 0.72f), new Vector2(0.70f, 0.93f),
            14, FontStyles.Bold, UIThemePalette.BrushedGold, TextAlignmentOptions.MidlineLeft);
        introKickerText.characterSpacing = 2.5f;

        introTitleText = CreateText(band.transform, "IntroTitle",
            new Vector2(0.03f, 0.45f), new Vector2(0.70f, 0.74f),
            28, FontStyles.Bold, UIThemePalette.Parchment, TextAlignmentOptions.MidlineLeft);

        introBodyText = CreateText(band.transform, "IntroBody",
            new Vector2(0.03f, 0.08f), new Vector2(0.70f, 0.46f),
            16, FontStyles.Normal, UIThemePalette.ParchmentMuted, TextAlignmentOptions.TopLeft);
        introBodyText.lineSpacing = 4f;

        // Right-side controls inside Story Band: Continue CTA + Skip + Step Indicator
        var continueBtn = CreateStyledButton(band.transform, "ContinueIntroBtn", "Continue  [Space]",
            new Vector2(0.74f, 0.42f), new Vector2(0.965f, 0.84f),
            UIThemePalette.BrushedGold, UIThemePalette.InkDark, UIThemePalette.Parchment, 17, () =>
            {
                if (isTypingIntro) CompleteIntroTypewriterImmediately();
                else AdvanceIntroStep();
            });
        introContinueLabel = continueBtn.GetComponentInChildren<TMP_Text>();

        CreateStyledButton(band.transform, "SkipIntroBtn", "Skip Intro  [Esc]",
            new Vector2(0.74f, 0.10f), new Vector2(0.875f, 0.34f),
            UIThemePalette.PanelCard, UIThemePalette.ParchmentMuted, UIThemePalette.WarmGoldDark, 14, StartGame);

        introStepIndicatorText = CreateText(band.transform, "StepIndicator",
            new Vector2(0.885f, 0.10f), new Vector2(0.965f, 0.34f),
            14, FontStyles.Bold, UIThemePalette.BrushedGold, TextAlignmentOptions.Center);

        // 3 small progress bars along top edge of Story Band
        for (int s = 0; s < 3; s++)
        {
            var dot = CreateAnchoredRect($"IntroBar_{s}", band.transform, new Vector2(s * 0.333f, 0.975f), new Vector2((s + 1) * 0.333f - 0.004f, 1f));
            var dImg = dot.AddComponent<UnityEngine.UI.Image>();
            dImg.color = UIThemePalette.WarmGoldDark;
            dImg.raycastTarget = false;
            introStepDots[s] = dImg;
        }

        introOverlayRoot.SetActive(false);
    }

    // ==================== PUBLIC INTERACTION API ====================

    public void SelectEuropeNation(int i)
    {
        int count = GetNationCount();
        if (count <= 0) return;
        int wrapped = ((i % count) + count) % count;
        ApplyNationSelection(wrapped, playAudio: true, animate: true);
    }

    public void NextNation()
    {
        SelectEuropeNation(index + 1);
    }

    public void PrevNation()
    {
        SelectEuropeNation(index - 1);
    }

    public void SelectTab(int tabIndex)
    {
        SelectTab((DetailTab)Mathf.Clamp(tabIndex, 0, 2), true, true);
    }

    public void SelectTab(DetailTab tab, bool playAudio, bool animate)
    {
        activeTab = tab;
        if (playAudio)
            AudioManager.Play(SfxId.TabSwitch, 0.7f);

        for (int t = 0; t < 3; t++)
        {
            bool selected = (t == (int)activeTab);
            if (tabButtonBgs[t] != null)
                tabButtonBgs[t].color = selected ? new Color32(28, 64, 80, 255) : UIThemePalette.PanelCard;
            if (tabButtonLabels[t] != null)
                tabButtonLabels[t].color = selected ? UIThemePalette.BrushedGold : UIThemePalette.ParchmentMuted;
            if (tabActiveBars[t] != null)
                tabActiveBars[t].gameObject.SetActive(selected);
        }

        RefreshTabContent(animate);
    }

    public void ReturnToMainMenu()
    {
        AudioManager.Play(SfxId.Click, 0.7f);
        SceneTransitionController.LoadScene(string.IsNullOrEmpty(mainMenuScene) ? "MainMenu" : mainMenuScene);
    }

    public void ShowKingsCommand()
    {
        AudioManager.Play(SfxId.StartVoyage, 0.85f);
        Settings.playerNationId = index;
        ShowIntroStep(0);
    }

    public void ShowPrepareToLeave()
    {
        AudioManager.Play(SfxId.ParchmentOpen, 0.75f);
        ShowIntroStep(1);
    }

    public void ShowLeftThePort()
    {
        AudioManager.Play(SfxId.Sail, 0.85f);
        ShowIntroStep(2);
    }

    public void StartGame()
    {
        Settings.playerNationId = index;
        AudioManager.Play(SfxId.Sail, 0.85f);
        SceneTransitionController.LoadScene(string.IsNullOrEmpty(nextScene) ? "Map01" : nextScene);
    }

    private void AdvanceIntroStep()
    {
        if (introStep == 0) ShowPrepareToLeave();
        else if (introStep == 1) ShowLeftThePort();
        else StartGame();
    }

    // ==================== STATE BINDING & RENDERING ====================

    private void ApplyNationSelection(int newIndex, bool playAudio, bool animate)
    {
        index = newIndex;
        Settings.playerNationId = index;

        if (playAudio)
            AudioManager.Play(SfxId.NationSelect, 0.7f);

        var data = GetProfile(index);
        Color accent = data != null ? data.nationAccentColor : UIThemePalette.BrushedGold;
        if (accent.a < 0.1f) accent = UIThemePalette.BrushedGold;

        if (accentBarImg != null) accentBarImg.color = accent;
        if (portraitGlowImg != null) portraitGlowImg.color = accent;
        if (activeFlagOutline != null) activeFlagOutline.effectColor = UIThemePalette.BrushedGold;

        if (nationTitleText != null)
            nationTitleText.text = (data != null && !string.IsNullOrEmpty(data.displayNationTitle) ? data.displayNationTitle : $"Nation {index + 1}").ToUpperInvariant();

        if (leaderSubtitleText != null)
            leaderSubtitleText.text = data != null && !string.IsNullOrEmpty(data.leaderTitleAndYears)
                ? data.leaderTitleAndYears
                : (data != null ? data.leaderName : string.Empty);

        if (playstyleBadgeText != null)
            playstyleBadgeText.text = data != null && !string.IsNullOrEmpty(data.playstyleTag)
                ? $"FOCUS:  {data.playstyleTag}"
                : "FOCUS:  Colonial Expansion";

        if (difficultyText != null)
        {
            int diff = data != null ? Mathf.Clamp(data.difficultyLevel, 1, 3) : 1;
            string diffLabel = diff == 1 ? "Standard" : (diff == 2 ? "Tactical" : "Challenging");
            difficultyText.text = $"DIFFICULTY:  {diffLabel}";
        }

        if (biographyText != null)
            biographyText.text = data != null ? data.leaderBiography : string.Empty;

        if (homePortBadgeText != null)
            homePortBadgeText.text = data != null && !string.IsNullOrEmpty(data.homePortName)
                ? $"HOME PORT:  {data.homePortName.ToUpperInvariant()}"
                : "EUROPEAN CROWN";

        // Update Leader Portrait
        Sprite portSprite = GetLeaderSprite(index);
        if (mainLeaderPortrait != null && portSprite != null)
        {
            mainLeaderPortrait.sprite = portSprite;
            if (animate && gameObject.activeInHierarchy)
            {
                if (portraitFadeRoutine != null) StopCoroutine(portraitFadeRoutine);
                portraitFadeRoutine = StartCoroutine(FadeCanvasGroup(portraitCanvasGroup, 0.22f));
            }
            else if (portraitCanvasGroup != null)
            {
                portraitCanvasGroup.alpha = 1f;
            }
        }
        if (leaderImage != null && portSprite != null)
            leaderImage.sprite = portSprite;

        // Update Flag Carousel (Prev, Active, Next)
        int count = GetNationCount();
        int prevIdx = (index - 1 + count) % count;
        int nextIdx = (index + 1) % count;
        if (prevFlagImg != null) prevFlagImg.sprite = GetFlagSprite(prevIdx);
        if (activeFlagImg != null) activeFlagImg.sprite = GetFlagSprite(index);
        if (nextFlagImg != null) nextFlagImg.sprite = GetFlagSprite(nextIdx);

        if (carouselNationCounter != null)
            carouselNationCounter.text = $"{index + 1} / {count}";

        for (int d = 0; d < paginationDots.Length; d++)
        {
            if (paginationDots[d] != null)
                paginationDots[d].color = d == index ? UIThemePalette.BrushedGold : new Color32(72, 92, 104, 180);
        }

        RefreshTabContent(animate);
    }

    private void RefreshTabContent(bool animate)
    {
        var data = GetProfile(index);
        if (data == null || tabDetailHeading == null || tabDetailBody == null) return;

        var sb = new StringBuilder();
        switch (activeTab)
        {
            case DetailTab.LeaderTraits:
                tabDetailHeading.text = "LEADER TRAITS & ROYAL CHARTER";
                if (data.leaderTraits != null && data.leaderTraits.Length > 0)
                {
                    for (int i = 0; i < data.leaderTraits.Length; i++)
                    {
                        var tr = data.leaderTraits[i];
                        if (i > 0) sb.AppendLine();
                        sb.AppendLine($"<color=#D9B46E><b>• {tr.title}</b></color>");
                        sb.AppendLine(HighlightBonuses(tr.description));
                    }
                }
                break;

            case DetailTab.Economy:
                tabDetailHeading.text = !string.IsNullOrEmpty(data.economyTitle) ? data.economyTitle.ToUpperInvariant() : "NATIONAL ECONOMY";
                if (data.economyBullets != null && data.economyBullets.Length > 0)
                {
                    for (int i = 0; i < data.economyBullets.Length; i++)
                    {
                        if (i > 0) sb.AppendLine();
                        sb.AppendLine($"<color=#D9B46E><b>•</b></color>  {HighlightBonuses(data.economyBullets[i])}");
                    }
                }
                break;

            case DetailTab.UniqueUnit:
                string sub = !string.IsNullOrEmpty(data.uniqueUnitSubtitle) ? $"  <size=14><color=#C4BAA4>({data.uniqueUnitSubtitle})</color></size>" : string.Empty;
                tabDetailHeading.text = $"{(data.uniqueUnitName ?? "Unique Unit").ToUpperInvariant()}{sub}";
                sb.AppendLine($"<color=#D9B46E><b>•</b></color>  {HighlightBonuses(data.uniqueUnitDescription)}");
                break;
        }

        tabDetailBody.text = sb.ToString().TrimEnd();

        if (animate && gameObject.activeInHierarchy && tabContentCanvasGroup != null)
        {
            if (tabFadeRoutine != null) StopCoroutine(tabFadeRoutine);
            tabFadeRoutine = StartCoroutine(FadeCanvasGroup(tabContentCanvasGroup, 0.16f));
        }
        else if (tabContentCanvasGroup != null)
        {
            tabContentCanvasGroup.alpha = 1f;
        }
    }

    private void ShowIntroStep(int step)
    {
        introStep = step;
        if (introOverlayRoot == null) return;

        introOverlayRoot.transform.SetAsLastSibling();
        introOverlayRoot.SetActive(true);

        var data = GetProfile(index);
        string nationName = data != null && !string.IsNullOrEmpty(data.displayNationTitle) ? data.displayNationTitle : "Your Crown";
        string leader = data != null && !string.IsNullOrEmpty(data.leaderName) ? data.leaderName : "Governor";
        string homePort = data != null && !string.IsNullOrEmpty(data.homePortName) ? data.homePortName : "the Royal Port";

        Sprite bg = royalCommissionBg;
        string kicker = string.Empty;
        string title = string.Empty;
        string body = string.Empty;
        string cta = "Continue  [Space]";

        if (step == 0)
        {
            bg = royalCommissionBg;
            kicker = $"CHAPTER I  •  {nationName.ToUpperInvariant()}";
            title = "The Royal Commission";
            body = data != null && !string.IsNullOrEmpty(data.kingCommissionQuote)
                ? data.kingCommissionQuote
                : $"By royal decree, {leader} is granted a charter to cross the Atlantic, establish loyal colonies, and claim the riches of the New World.";
            cta = "Proceed to Port  [Space]";
        }
        else if (step == 1)
        {
            bg = prepareToLeaveBg;
            kicker = $"CHAPTER II  •  PORT OF {homePort.ToUpperInvariant()}";
            title = $"Preparing the Fleet at {homePort}";
            body = data != null && !string.IsNullOrEmpty(data.departureQuote)
                ? data.departureQuote
                : $"Your Caravel lies anchored at {homePort}, loaded with Hardy Pioneers, Veteran Soldiers, and colonial tools. The tide turns at dawn.";
            cta = "Board the Caravel  [Space]";
        }
        else
        {
            bg = leftThePortBg != null ? leftThePortBg : prepareToLeaveBg;
            kicker = "CHAPTER III  •  THE ATLANTIC CROSSING";
            title = "Setting Sail for the New World";
            body = $"Sails catch the western trade winds as {homePort} fades beyond the horizon. Guide {leader}'s expedition across uncharted seas to build a lasting empire.";
            cta = "Begin Expedition  [Enter]";
        }

        if (introBgImage != null && bg != null)
        {
            introBgImage.sprite = bg;
            if (introBgFitter != null && bg.rect.height > 0f)
                introBgFitter.aspectRatio = bg.rect.width / bg.rect.height;
        }
        if (introKickerText != null) introKickerText.text = kicker;
        if (introTitleText != null) introTitleText.text = title;
        if (introContinueLabel != null) introContinueLabel.text = cta;
        if (introStepIndicatorText != null) introStepIndicatorText.text = $"{step + 1} / 3";

        for (int s = 0; s < 3; s++)
        {
            if (introStepDots[s] != null)
                introStepDots[s].color = s <= step ? UIThemePalette.BrushedGold : new Color32(50, 72, 82, 180);
        }

        fullIntroBody = body;
        if (typewriterRoutine != null) StopCoroutine(typewriterRoutine);
        if (gameObject.activeInHierarchy)
            typewriterRoutine = StartCoroutine(TypeIntroBody(body));
        else if (introBodyText != null)
            introBodyText.text = body;
    }

    private IEnumerator TypeIntroBody(string text)
    {
        isTypingIntro = true;
        if (introBodyText == null) { isTypingIntro = false; yield break; }
        introBodyText.text = text;
        float charsPerSec = AudioSettingsModalController.GetTypewriterCharsPerSecond();
        if (charsPerSec <= 0f)
        {
            introBodyText.maxVisibleCharacters = int.MaxValue;
            isTypingIntro = false;
            yield break;
        }
        introBodyText.maxVisibleCharacters = 0;
        int total = text.Length;
        float acc = 0f;
        while (introBodyText.maxVisibleCharacters < total)
        {
            acc += Time.unscaledDeltaTime * charsPerSec;
            introBodyText.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(acc));
            yield return null;
        }
        introBodyText.maxVisibleCharacters = int.MaxValue;
        isTypingIntro = false;
        typewriterRoutine = null;
    }

    private void CompleteIntroTypewriterImmediately()
    {
        if (typewriterRoutine != null)
        {
            StopCoroutine(typewriterRoutine);
            typewriterRoutine = null;
        }
        if (introBodyText != null)
        {
            introBodyText.text = fullIntroBody;
            introBodyText.maxVisibleCharacters = int.MaxValue;
        }
        isTypingIntro = false;
    }

    private static IEnumerator FadeCanvasGroup(CanvasGroup cg, float duration)
    {
        if (cg == null) yield break;
        cg.alpha = 0f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            cg.alpha = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
            yield return null;
        }
        cg.alpha = 1f;
    }

    private static string HighlightBonuses(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return string.Empty;
        return BonusNumberRx.Replace(raw, "<color=#5FD18B><b>$1</b></color>");
    }

    private FactionData GetProfile(int idx)
    {
        if (nationProfiles != null && idx >= 0 && idx < nationProfiles.Length)
            return nationProfiles[idx];
        return null;
    }

    private Sprite GetLeaderSprite(int idx)
    {
        var prof = GetProfile(idx);
        if (prof != null && prof.leaderSprite != null) return prof.leaderSprite;
        if (leaderSprites != null && idx >= 0 && idx < leaderSprites.Length) return leaderSprites[idx];
        return null;
    }

    private Sprite GetFlagSprite(int idx)
    {
        var prof = GetProfile(idx);
        if (prof != null && prof.flagIcon != null) return prof.flagIcon;
        if (flagSprites != null && idx >= 0 && idx < flagSprites.Length) return flagSprites[idx];
        return null;
    }

    // ==================== UI FACTORY HELPERS ====================

    private static GameObject CreateStretchedObject(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return go;
    }

    private static GameObject CreateAnchoredRect(string name, Transform parent, Vector2 aMin, Vector2 aMax)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return go;
    }

    private static TMP_Text CreateText(Transform parent, string name, Vector2 aMin, Vector2 aMax, int fontSize, FontStyles style, Color color, TextAlignmentOptions align)
    {
        var go = CreateAnchoredRect(name, parent, aMin, aMax);
        var txt = go.AddComponent<TextMeshProUGUI>();
        txt.fontSize = fontSize;
        txt.fontStyle = style;
        txt.color = color;
        txt.alignment = align;
        txt.textWrappingMode = TextWrappingModes.Normal;
        txt.raycastTarget = false;
        return txt;
    }

    private static UnityEngine.UI.Button CreateStyledButton(
        Transform parent, string name, string label,
        Vector2 aMin, Vector2 aMax,
        Color bgColor, Color textColor, Color borderColor,
        int fontSize, UnityEngine.Events.UnityAction onClick)
    {
        var go = CreateAnchoredRect(name, parent, aMin, aMax);
        var img = go.AddComponent<UnityEngine.UI.Image>();
        img.color = bgColor;
        var outl = go.AddComponent<Outline>();
        outl.effectColor = borderColor;
        outl.effectDistance = new Vector2(1.5f, -1.5f);

        var btn = go.AddComponent<UnityEngine.UI.Button>();
        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
        colors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
        btn.colors = colors;
        btn.onClick.AddListener(onClick);

        go.AddComponent<UIButtonAudioFeedback>();

        var txt = CreateText(go.transform, "Label", Vector2.zero, Vector2.one, fontSize, FontStyles.Bold, textColor, TextAlignmentOptions.Center);
        txt.text = label;
        return btn;
    }
}
