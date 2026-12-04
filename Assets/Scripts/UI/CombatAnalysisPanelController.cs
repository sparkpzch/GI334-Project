using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public class CombatAnalysisPanelController : MonoBehaviour
{
    public static CombatAnalysisPanelController Instance { get; private set; }

    private GameObject modalRoot;
    private Image atkPortrait;
    private Image defPortrait;
    private Image atkCrest;
    private Image defCrest;
    private TMP_Text atkHeaderText;
    private TMP_Text defHeaderText;
    private TMP_Text atkBreakdownText;
    private TMP_Text defBreakdownText;
    private TMP_Text oddsHeadlineText;
    private Image oddsFillBar;
    private Button attackBtn;
    private Button cancelBtn;

    private Action onConfirmCallback;
    private Action onCancelCallback;

    public bool IsOpen => modalRoot != null && modalRoot.activeSelf;

    public static CombatAnalysisPanelController EnsureExists()
    {
        if (Instance != null) return Instance;
        var existing = Object.FindAnyObjectByType<CombatAnalysisPanelController>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }
        var canvas = UIThemePalette.FindMainOverlayCanvas();
        if (canvas == null) return null;

        var go = new GameObject("CombatAnalysisPanelController");
        go.transform.SetParent(canvas.transform, false);
        var ctrl = go.AddComponent<CombatAnalysisPanelController>();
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
        if (modalRoot == null)
            BuildUI(transform.parent != null ? transform.parent : transform);
    }

    private void BuildUI(Transform parent)
    {
        modalRoot = new GameObject("CombatAnalysisOverlay");
        modalRoot.transform.SetParent(parent, false);
        var oRt = modalRoot.AddComponent<RectTransform>();
        oRt.anchorMin = Vector2.zero;
        oRt.anchorMax = Vector2.one;
        oRt.offsetMin = Vector2.zero;
        oRt.offsetMax = Vector2.zero;
        modalRoot.AddComponent<Image>().color = UIThemePalette.OverlayDim;

        var card = new GameObject("CombatAnalysisCard");
        card.transform.SetParent(modalRoot.transform, false);
        var cRt = card.AddComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0.5f, 0.5f);
        cRt.anchorMax = new Vector2(0.5f, 0.5f);
        cRt.sizeDelta = new Vector2(760f, 440f);
        card.AddComponent<Image>().color = UIThemePalette.DeepTeal;
        var outline = card.AddComponent<Outline>();
        outline.effectColor = UIThemePalette.BrushedGold;
        outline.effectDistance = new Vector2(2f, -2f);

        // Header
        var header = new GameObject("Header");
        header.transform.SetParent(card.transform, false);
        var hRt = header.AddComponent<RectTransform>();
        hRt.anchorMin = new Vector2(0f, 1f);
        hRt.anchorMax = new Vector2(1f, 1f);
        hRt.pivot = new Vector2(0.5f, 1f);
        hRt.sizeDelta = new Vector2(0f, 52f);
        header.AddComponent<Image>().color = UIThemePalette.PanelCard;

        var title = CreateText(header.transform, "Title", Vector2.zero, Vector2.one, 22, FontStyles.Bold, UIThemePalette.BrushedGold, TextAlignmentOptions.Center);
        title.text = "COMBAT ANALYSIS";

        // Left (Attacker) & Right (Defender) columns
        (atkPortrait, atkCrest, atkHeaderText, atkBreakdownText) = BuildSideColumn(card.transform, "AttackerSide", new Vector2(0.03f, 0.30f), new Vector2(0.48f, 0.85f), "ATTACKER");
        (defPortrait, defCrest, defHeaderText, defBreakdownText) = BuildSideColumn(card.transform, "DefenderSide", new Vector2(0.52f, 0.30f), new Vector2(0.97f, 0.85f), "DEFENDER");

        // Win Probability Bar
        oddsHeadlineText = CreateText(card.transform, "OddsHeadline", new Vector2(0.05f, 0.21f), new Vector2(0.95f, 0.29f), 17, FontStyles.Bold, UIThemePalette.Parchment, TextAlignmentOptions.Center);

        var barTrack = new GameObject("OddsTrack");
        barTrack.transform.SetParent(card.transform, false);
        var tRt = barTrack.AddComponent<RectTransform>();
        tRt.anchorMin = new Vector2(0.08f, 0.16f);
        tRt.anchorMax = new Vector2(0.92f, 0.20f);
        tRt.offsetMin = Vector2.zero;
        tRt.offsetMax = Vector2.zero;
        barTrack.AddComponent<Image>().color = UIThemePalette.StatusRed;

        var fillGo = new GameObject("OddsFill");
        fillGo.transform.SetParent(barTrack.transform, false);
        var fRt = fillGo.AddComponent<RectTransform>();
        fRt.anchorMin = Vector2.zero;
        fRt.anchorMax = Vector2.one;
        fRt.offsetMin = Vector2.zero;
        fRt.offsetMax = Vector2.zero;
        oddsFillBar = fillGo.AddComponent<Image>();
        oddsFillBar.color = UIThemePalette.StatusGreen;
        oddsFillBar.type = Image.Type.Filled;
        oddsFillBar.fillMethod = Image.FillMethod.Horizontal;

        // Confirm / Cancel Buttons
        attackBtn = CreateActionBtn(card.transform, "LaunchAttackBtn", "Launch Attack", new Vector2(0.18f, 0.03f), new Vector2(0.48f, 0.13f), UIThemePalette.BrushedGold, UIThemePalette.InkDark);
        cancelBtn = CreateActionBtn(card.transform, "CancelAttackBtn", "Call Off Attack", new Vector2(0.52f, 0.03f), new Vector2(0.82f, 0.13f), UIThemePalette.PanelCard, UIThemePalette.Parchment);

        attackBtn.onClick.AddListener(() => { var cb = onConfirmCallback; Close(); cb?.Invoke(); });
        cancelBtn.onClick.AddListener(() => { var cb = onCancelCallback; Close(); cb?.Invoke(); });

        modalRoot.SetActive(false);
    }

    private static (Image portrait, Image crest, TMP_Text header, TMP_Text breakdown) BuildSideColumn(
        Transform parent, string name, Vector2 aMin, Vector2 aMax, string roleLabel)
    {
        var box = new GameObject(name);
        box.transform.SetParent(parent, false);
        var rt = box.AddComponent<RectTransform>();
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        box.AddComponent<Image>().color = UIThemePalette.PanelSurface;
        var o = box.AddComponent<Outline>();
        o.effectColor = UIThemePalette.WarmGoldDark;

        var pGo = new GameObject("Portrait");
        pGo.transform.SetParent(box.transform, false);
        var pRt = pGo.AddComponent<RectTransform>();
        pRt.anchorMin = new Vector2(0f, 1f);
        pRt.anchorMax = new Vector2(0f, 1f);
        pRt.pivot = new Vector2(0f, 1f);
        pRt.anchoredPosition = new Vector2(12f, -12f);
        pRt.sizeDelta = new Vector2(76f, 76f);
        var portrait = pGo.AddComponent<Image>();
        portrait.preserveAspect = true;

        var crGo = new GameObject("Crest");
        crGo.transform.SetParent(box.transform, false);
        var crRt = crGo.AddComponent<RectTransform>();
        crRt.anchorMin = new Vector2(1f, 1f);
        crRt.anchorMax = new Vector2(1f, 1f);
        crRt.pivot = new Vector2(1f, 1f);
        crRt.anchoredPosition = new Vector2(-10f, -10f);
        crRt.sizeDelta = new Vector2(40f, 40f);
        var crest = crGo.AddComponent<Image>();
        crest.preserveAspect = true;

        var header = CreateText(box.transform, "Header", new Vector2(0.30f, 0.65f), new Vector2(0.84f, 0.96f), 15, FontStyles.Bold, UIThemePalette.BrushedGold, TextAlignmentOptions.TopLeft);
        header.text = roleLabel;

        var breakdown = CreateText(box.transform, "Breakdown", new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.62f), 13, FontStyles.Normal, UIThemePalette.Parchment, TextAlignmentOptions.TopLeft);
        breakdown.textWrappingMode = TextWrappingModes.Normal;

        return (portrait, crest, header, breakdown);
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
        return txt;
    }

    private static Button CreateActionBtn(Transform parent, string name, string label, Vector2 aMin, Vector2 aMax, Color bg, Color fg)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        go.AddComponent<Image>().color = bg;
        var btn = go.AddComponent<Button>();
        var txt = CreateText(go.transform, "Label", Vector2.zero, Vector2.one, 16, FontStyles.Bold, fg, TextAlignmentOptions.Center);
        txt.text = label;
        return btn;
    }

    public static void Show(Unit attacker, Unit defender, CombatPreviewData preview, Action onConfirm, Action onCancel = null)
    {
        var inst = EnsureExists();
        if (inst == null)
        {
            onConfirm?.Invoke();
            return;
        }
        inst.Open(attacker, defender, preview, onConfirm, onCancel);
    }

    public void Open(Unit attacker, Unit defender, CombatPreviewData preview, Action onConfirm, Action onCancel)
    {
        if (modalRoot == null)
            BuildUI(transform.parent != null ? transform.parent : transform);

        onConfirmCallback = onConfirm;
        onCancelCallback = onCancel;

        if (attacker.UnitSprite != null) atkPortrait.sprite = attacker.UnitSprite.sprite;
        if (defender.UnitSprite != null) defPortrait.sprite = defender.UnitSprite.sprite;
        if (attacker.Faction != null) atkCrest.sprite = attacker.Faction.ShieldIcon;
        if (defender.Faction != null) defCrest.sprite = defender.Faction.ShieldIcon;

        atkHeaderText.text = $"ATTACKER\n{attacker.UnitName}\n<color=#F2EAD7>Effective STR: {preview.EffectiveAttackerStrength:F1}</color>";
        defHeaderText.text = $"DEFENDER\n{defender.UnitName}\n<color=#F2EAD7>Effective STR: {preview.EffectiveDefenderStrength:F1}</color>";

        atkBreakdownText.text = FormatBreakdown(preview.AttackerBaseStrength, preview.AttackerModifiers);
        defBreakdownText.text = FormatBreakdown(preview.DefenderBaseStrength, preview.DefenderModifiers);

        int pct = preview.AttackerWinChancePercent;
        Color oddsCol = pct >= 60 ? UIThemePalette.StatusGreen : (pct >= 40 ? UIThemePalette.StatusAmber : UIThemePalette.StatusRed);
        string verdict = pct >= 65 ? "DECISIVE ADVANTAGE" : (pct >= 50 ? "FAVORABLE" : (pct >= 35 ? "RISKY" : "MAJOR DISADVANTAGE"));
        oddsHeadlineText.text = $"Victory Chance: <color=#{ColorUtility.ToHtmlStringRGB(oddsCol)}>{pct}%  ({verdict})</color>";
        oddsFillBar.fillAmount = pct / 100f;
        oddsFillBar.color = oddsCol;

        modalRoot.transform.SetAsLastSibling();
        modalRoot.SetActive(true);
    }

    private static string FormatBreakdown(int baseStr, System.Collections.Generic.List<CombatModifier> mods)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Base Strength: {baseStr}");
        if (mods == null || mods.Count == 0)
        {
            sb.AppendLine("<color=#C4BAA4>No terrain or status modifiers</color>");
        }
        else
        {
            foreach (var m in mods)
                sb.AppendLine(m.FormatLine());
        }
        return sb.ToString();
    }

    public void Close()
    {
        onConfirmCallback = null;
        onCancelCallback = null;
        if (modalRoot != null)
            modalRoot.SetActive(false);
    }
}
