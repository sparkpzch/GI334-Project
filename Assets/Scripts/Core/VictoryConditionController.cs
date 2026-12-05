using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public enum MatchOutcome
{
    Ongoing = 0,
    MercantileVictory = 1,
    DominionVictory = 2,
    IndependenceVictory = 3,
    Defeat = 4
}

public class VictoryConditionController : MonoBehaviour
{
    public static VictoryConditionController Instance { get; private set; }

    public const int TARGET_GOLD = 5000;
    public const int TARGET_COLONIES = 3;
    public const int TARGET_POPULATION = 12;
    public const int TARGET_LIBERTY_BELLS = 100;

    private GameObject overlayRoot;
    private Image bannerFlagImg;
    private TMP_Text badgeText;
    private TMP_Text titleText;
    private TMP_Text subtitleText;
    private TMP_Text narrativeText;
    private TMP_Text statsText;
    private GameObject continueBtnGo;

    private bool sandboxContinued;
    private bool endScreenShown;

    public MatchOutcome LastOutcome { get; private set; } = MatchOutcome.Ongoing;
    public bool IsOpen => overlayRoot != null && overlayRoot.activeSelf;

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
        if (canvas == null) canvas = UIThemePalette.FindMainOverlayCanvas();
        if (canvas != null)
            BuildUI(canvas.transform);

        var gm = GameManager.instance;
        if (gm != null)
        {
            gm.OnGameStateChanged += EvaluateOutcome;
            gm.OnTurnEnded += HandleTurnEnded;
        }
    }

    void OnDestroy()
    {
        var gm = GameManager.instance;
        if (gm != null)
        {
            gm.OnGameStateChanged -= EvaluateOutcome;
            gm.OnTurnEnded -= HandleTurnEnded;
        }
    }

    private void HandleTurnEnded(int _) => EvaluateOutcome();

    public static (int colonies, int pop, int gold, int bells) GatherEmpireStats(Faction pf)
    {
        if (pf == null) return (0, 0, 0, 0);
        int colonies = pf.Towns != null ? pf.Towns.Count : 0;
        int pop = 0;
        int bells = 0;
        if (pf.Towns != null)
        {
            foreach (var t in pf.Towns)
            {
                if (t == null) continue;
                pop += t.GetPopulationCount();
                bells += t.BellNum;
            }
        }
        return (colonies, pop, pf.Money, bells);
    }

    public static string BuildVictoryProgressSummary(Faction pf)
    {
        var (colonies, pop, gold, bells) = GatherEmpireStats(pf);
        var sb = new StringBuilder();
        sb.AppendLine("<color=#D9B46E><b>VICTORY GOALS (Achieve any 1):</b></color>");
        sb.AppendLine($"• Mercantile: <b>{gold:N0}</b> / {TARGET_GOLD:N0} Gold");
        sb.AppendLine($"• Dominion: <b>{colonies}</b>/{TARGET_COLONIES} Colonies & <b>{pop}</b>/{TARGET_POPULATION} Pop");
        sb.Append($"• Independence: <b>{bells}</b> / {TARGET_LIBERTY_BELLS} Liberty Bells");
        return sb.ToString();
    }

    public MatchOutcome CheckOutcomeNow()
    {
        var gm = GameManager.instance;
        if (gm == null || gm.PlayerFaction == null) return MatchOutcome.Ongoing;

        var pf = gm.PlayerFaction;
        var (colonies, pop, gold, bells) = GatherEmpireStats(pf);

        // Defeat: no colonies and no surviving units anywhere (only after initial setup turn >= 1)
        int activeUnits = 0;
        if (pf.Units != null)
        {
            foreach (var u in pf.Units)
                if (u != null) activeUnits++;
        }
        if (colonies == 0 && activeUnits == 0 && gm.GameTurn >= 1)
            return MatchOutcome.Defeat;

        if (!sandboxContinued)
        {
            if (bells >= TARGET_LIBERTY_BELLS)
                return MatchOutcome.IndependenceVictory;
            if (colonies >= TARGET_COLONIES && pop >= TARGET_POPULATION)
                return MatchOutcome.DominionVictory;
            if (gold >= TARGET_GOLD)
                return MatchOutcome.MercantileVictory;
        }

        return MatchOutcome.Ongoing;
    }

    public void EvaluateOutcome()
    {
        if (endScreenShown) return;
        MatchOutcome outcome = CheckOutcomeNow();
        if (outcome == MatchOutcome.Ongoing) return;

        LastOutcome = outcome;
        ShowOutcome(outcome);
    }

    public void ShowOutcome(MatchOutcome outcome)
    {
        if (overlayRoot == null)
        {
            var c = UIThemePalette.FindMainOverlayCanvas();
            if (c != null) BuildUI(c.transform);
            if (overlayRoot == null) return;
        }

        endScreenShown = true;
        LastOutcome = outcome;

        var gm = GameManager.instance;
        var pf = gm != null ? gm.PlayerFaction : null;
        var (colonies, pop, gold, bells) = GatherEmpireStats(pf);

        bool isVictory = outcome != MatchOutcome.Defeat;
        if (bannerFlagImg != null && pf != null && pf.FlagIcon != null)
        {
            bannerFlagImg.sprite = pf.FlagIcon;
            bannerFlagImg.gameObject.SetActive(true);
        }

        string nationName = pf != null ? pf.DisplayNationName : "Your Expedition";
        string viceroy = pf != null && !string.IsNullOrEmpty(pf.LeaderName) ? pf.LeaderName : "Governor";

        badgeText.text = isVictory ? "ROYAL CHRONICLE  •  VICTORY" : "ROYAL CHRONICLE  •  EXPEDITION LOST";
        badgeText.color = isVictory ? UIThemePalette.BrushedGold : UIThemePalette.StatusRed;

        switch (outcome)
        {
            case MatchOutcome.MercantileVictory:
                titleText.text = "MERCANTILE SUPREMACY";
                subtitleText.text = $"{viceroy} has filled the treasury of {nationName} with New World riches.";
                narrativeText.text =
                    $"Caravels and galleons return heavy with colonial cargo, establishing {nationName} as the undisputed commercial titan of the Atlantic. " +
                    $"The Royal Court honors your stewardship with perpetual charter privileges.";
                break;
            case MatchOutcome.DominionVictory:
                titleText.text = "COLONIAL DOMINION";
                subtitleText.text = $"{nationName} stands firmly rooted across the New World frontier.";
                narrativeText.text =
                    $"With {colonies} thriving settlements and {pop} industrious colonists working the land and workshops, " +
                    $"{viceroy}'s charter has blossomed into a self-sustaining overseas empire.";
                break;
            case MatchOutcome.IndependenceVictory:
                titleText.text = "DAWN OF INDEPENDENCE";
                subtitleText.text = $"The Liberty Bells ring across the colonies of {nationName}!";
                narrativeText.text =
                    $"Statesmen in your Town Halls have awakened a new political consciousness across the frontier. " +
                    $"Under {viceroy}'s leadership, a sovereign nation is born in the New World.";
                break;
            default:
                titleText.text = "EXPEDITION DEFEATED";
                subtitleText.text = $"All ships and settlements under {viceroy} have been lost.";
                narrativeText.text =
                    $"The harsh frontier and rival powers have claimed the last remnants of the expedition. " +
                    $"Return to the Main Menu to commission a new voyage across the Atlantic.";
                break;
        }

        int turn = gm != null ? gm.GameTurn : 1;
        int year = gm != null ? gm.Year : 1600;
        statsText.text =
            $"<b>YEAR / TURN:</b>  {year} (Turn {turn})          <b>COLONIES:</b>  {colonies} ({pop} Colonists)\n" +
            $"<b>TREASURY:</b>  {gold:N0} Gold               <b>LIBERTY BELLS:</b>  {bells}";

        if (continueBtnGo != null)
            continueBtnGo.SetActive(isVictory);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        overlayRoot.transform.SetAsLastSibling();
        overlayRoot.SetActive(true);
        AudioManager.Play(isVictory ? SfxId.Victory : SfxId.Alert, 0.9f);
    }

    public void ContinueSandbox()
    {
        sandboxContinued = true;
        endScreenShown = false;
        if (overlayRoot != null) overlayRoot.SetActive(false);
        AudioManager.Play(SfxId.Click, 0.75f);
        AlertBannerController.Show(AlertSeverity.Success, "Sandbox Mode", "Continuing your expedition beyond victory.");
    }

    public void ReturnToMainMenu()
    {
        AudioManager.Play(SfxId.Click, 0.75f);
        if (overlayRoot != null) overlayRoot.SetActive(false);
        SceneTransitionController.LoadScene("MainMenu");
    }

    private void BuildUI(Transform parent)
    {
        overlayRoot = new GameObject("VictoryDefeatOverlay");
        overlayRoot.transform.SetParent(parent, false);
        var oRt = overlayRoot.AddComponent<RectTransform>();
        oRt.anchorMin = Vector2.zero;
        oRt.anchorMax = Vector2.one;
        oRt.offsetMin = Vector2.zero;
        oRt.offsetMax = Vector2.zero;

        var dim = overlayRoot.AddComponent<Image>();
        dim.color = new Color32(4, 12, 18, 220);
        dim.raycastTarget = true;

        var card = new GameObject("OutcomeCard");
        card.transform.SetParent(overlayRoot.transform, false);
        var cRt = card.AddComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0.5f, 0.5f);
        cRt.anchorMax = new Vector2(0.5f, 0.5f);
        cRt.sizeDelta = new Vector2(820f, 520f);
        card.AddComponent<Image>().color = UIThemePalette.DeepTeal;
        var outl = card.AddComponent<Outline>();
        outl.effectColor = UIThemePalette.BrushedGold;
        outl.effectDistance = new Vector2(2.5f, -2.5f);

        // Flag Crest
        var flagGo = new GameObject("NationFlag");
        flagGo.transform.SetParent(card.transform, false);
        var fRt = flagGo.AddComponent<RectTransform>();
        fRt.anchorMin = new Vector2(0.5f, 1f);
        fRt.anchorMax = new Vector2(0.5f, 1f);
        fRt.pivot = new Vector2(0.5f, 1f);
        fRt.anchoredPosition = new Vector2(0f, -24f);
        fRt.sizeDelta = new Vector2(96f, 64f);
        bannerFlagImg = flagGo.AddComponent<Image>();
        bannerFlagImg.preserveAspect = true;

        badgeText = MakeText(card.transform, "Badge", new Vector2(0.06f, 0.75f), new Vector2(0.94f, 0.82f), 14, FontStyles.Bold, UIThemePalette.BrushedGold, TextAlignmentOptions.Center);
        badgeText.characterSpacing = 3f;

        titleText = MakeText(card.transform, "Title", new Vector2(0.06f, 0.63f), new Vector2(0.94f, 0.75f), 34, FontStyles.Bold, UIThemePalette.Parchment, TextAlignmentOptions.Center);
        subtitleText = MakeText(card.transform, "Subtitle", new Vector2(0.08f, 0.54f), new Vector2(0.92f, 0.63f), 17, FontStyles.Italic, UIThemePalette.BrushedGold, TextAlignmentOptions.Center);
        narrativeText = MakeText(card.transform, "Narrative", new Vector2(0.08f, 0.34f), new Vector2(0.92f, 0.53f), 16, FontStyles.Normal, UIThemePalette.Parchment, TextAlignmentOptions.Center);

        var statsBg = new GameObject("StatsBox");
        statsBg.transform.SetParent(card.transform, false);
        var sRt = statsBg.AddComponent<RectTransform>();
        sRt.anchorMin = new Vector2(0.08f, 0.19f);
        sRt.anchorMax = new Vector2(0.92f, 0.32f);
        sRt.offsetMin = Vector2.zero;
        sRt.offsetMax = Vector2.zero;
        statsBg.AddComponent<Image>().color = UIThemePalette.PanelCard;
        var sOutl = statsBg.AddComponent<Outline>();
        sOutl.effectColor = UIThemePalette.WarmGoldDark;

        statsText = MakeText(statsBg.transform, "StatsText", new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), 15, FontStyles.Normal, UIThemePalette.Parchment, TextAlignmentOptions.Center);

        continueBtnGo = MakeBtn(card.transform, "ContinueBtn", "Continue Playing", new Vector2(0.12f, 0.05f), new Vector2(0.46f, 0.145f), UIThemePalette.PanelCard, UIThemePalette.Parchment, ContinueSandbox);
        MakeBtn(card.transform, "MainMenuBtn", "Return to Main Menu", new Vector2(0.54f, 0.05f), new Vector2(0.88f, 0.145f), UIThemePalette.BrushedGold, UIThemePalette.InkDark, ReturnToMainMenu);

        overlayRoot.SetActive(false);
    }

    private static TMP_Text MakeText(Transform p, string n, Vector2 aMin, Vector2 aMax, int size, FontStyles style, Color col, TextAlignmentOptions align)
    {
        var go = new GameObject(n);
        go.transform.SetParent(p, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        var t = go.AddComponent<TextMeshProUGUI>();
        t.fontSize = size;
        t.fontStyle = style;
        t.color = col;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        return t;
    }

    private static GameObject MakeBtn(Transform p, string n, string label, Vector2 aMin, Vector2 aMax, Color bg, Color fg, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(n);
        go.transform.SetParent(p, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        go.AddComponent<Image>().color = bg;
        var outl = go.AddComponent<Outline>();
        outl.effectColor = UIThemePalette.BrushedGold;
        var btn = go.AddComponent<Button>();
        btn.onClick.AddListener(onClick);
        go.AddComponent<UIButtonAudioFeedback>();
        var txt = MakeText(go.transform, "Lbl", Vector2.zero, Vector2.one, 16, FontStyles.Bold, fg, TextAlignmentOptions.Center);
        txt.text = label;
        return go;
    }
}
