using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public class ConfirmDialogController : MonoBehaviour
{
    public static ConfirmDialogController Instance { get; private set; }

    private GameObject modalRoot;
    private TMP_Text titleText;
    private TMP_Text bodyText;
    private Button primaryBtn;
    private TMP_Text primaryLabel;
    private Button secondaryBtn;
    private TMP_Text secondaryLabel;
    private Button tertiaryBtn;
    private TMP_Text tertiaryLabel;
    private Image headerBar;

    private Action onPrimary;
    private Action onSecondary;
    private Action onTertiary;

    public bool IsOpen => modalRoot != null && modalRoot.activeSelf;

    public static ConfirmDialogController EnsureExists()
    {
        if (Instance != null) return Instance;

        var existing = Object.FindAnyObjectByType<ConfirmDialogController>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        var canvas = UIThemePalette.FindMainOverlayCanvas();
        if (canvas == null) return null;

        var go = new GameObject("ConfirmDialogController");
        go.transform.SetParent(canvas.transform, false);
        var ctrl = go.AddComponent<ConfirmDialogController>();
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
        modalRoot = new GameObject("ConfirmModalOverlay");
        modalRoot.transform.SetParent(parent, false);
        var overlayRt = modalRoot.AddComponent<RectTransform>();
        overlayRt.anchorMin = Vector2.zero;
        overlayRt.anchorMax = Vector2.one;
        overlayRt.offsetMin = Vector2.zero;
        overlayRt.offsetMax = Vector2.zero;
        var overlayImg = modalRoot.AddComponent<Image>();
        overlayImg.color = UIThemePalette.OverlayDim;

        var card = new GameObject("ConfirmCard");
        card.transform.SetParent(modalRoot.transform, false);
        var cardRt = card.AddComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(560f, 290f);
        var cardBg = card.AddComponent<Image>();
        cardBg.color = UIThemePalette.DeepTeal;
        var outline = card.AddComponent<Outline>();
        outline.effectColor = UIThemePalette.BrushedGold;
        outline.effectDistance = new Vector2(2f, -2f);

        var header = new GameObject("Header");
        header.transform.SetParent(card.transform, false);
        var hRt = header.AddComponent<RectTransform>();
        hRt.anchorMin = new Vector2(0f, 1f);
        hRt.anchorMax = new Vector2(1f, 1f);
        hRt.pivot = new Vector2(0.5f, 1f);
        hRt.sizeDelta = new Vector2(0f, 52f);
        headerBar = header.AddComponent<Image>();
        headerBar.color = UIThemePalette.PanelCard;

        var tObj = new GameObject("Title");
        tObj.transform.SetParent(header.transform, false);
        var tRt = tObj.AddComponent<RectTransform>();
        tRt.anchorMin = Vector2.zero;
        tRt.anchorMax = Vector2.one;
        tRt.offsetMin = new Vector2(20f, 0f);
        tRt.offsetMax = new Vector2(-20f, 0f);
        titleText = tObj.AddComponent<TextMeshProUGUI>();
        titleText.fontSize = 21;
        titleText.fontStyle = FontStyles.Bold;
        titleText.color = UIThemePalette.BrushedGold;
        titleText.alignment = TextAlignmentOptions.MidlineLeft;

        var bObj = new GameObject("Body");
        bObj.transform.SetParent(card.transform, false);
        var bRt = bObj.AddComponent<RectTransform>();
        bRt.anchorMin = new Vector2(0f, 0.28f);
        bRt.anchorMax = new Vector2(1f, 1f);
        bRt.offsetMin = new Vector2(24f, 8f);
        bRt.offsetMax = new Vector2(-24f, -64f);
        bodyText = bObj.AddComponent<TextMeshProUGUI>();
        bodyText.fontSize = 16;
        bodyText.color = UIThemePalette.Parchment;
        bodyText.alignment = TextAlignmentOptions.TopLeft;
        bodyText.textWrappingMode = TextWrappingModes.Normal;

        var btnRow = new GameObject("ButtonRow");
        btnRow.transform.SetParent(card.transform, false);
        var rowRt = btnRow.AddComponent<RectTransform>();
        rowRt.anchorMin = new Vector2(0f, 0f);
        rowRt.anchorMax = new Vector2(1f, 0f);
        rowRt.pivot = new Vector2(0.5f, 0f);
        rowRt.anchoredPosition = new Vector2(0f, 18f);
        rowRt.sizeDelta = new Vector2(-36f, 48f);

        var hlg = btnRow.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 12f;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;

        (primaryBtn, primaryLabel) = CreateButton(btnRow.transform, "PrimaryBtn", UIThemePalette.BrushedGold, UIThemePalette.InkDark);
        (secondaryBtn, secondaryLabel) = CreateButton(btnRow.transform, "SecondaryBtn", UIThemePalette.PanelCard, UIThemePalette.Parchment);
        (tertiaryBtn, tertiaryLabel) = CreateButton(btnRow.transform, "TertiaryBtn", new Color32(42, 48, 54, 240), UIThemePalette.Parchment);

        primaryBtn.onClick.AddListener(() => { var cb = onPrimary; Close(); cb?.Invoke(); });
        secondaryBtn.onClick.AddListener(() => { var cb = onSecondary; Close(); cb?.Invoke(); });
        tertiaryBtn.onClick.AddListener(() => { var cb = onTertiary; Close(); cb?.Invoke(); });

        modalRoot.SetActive(false);
    }

    private static (Button, TMP_Text) CreateButton(Transform parent, string name, Color bgColor, Color textColor)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = bgColor;
        var outline = go.AddComponent<Outline>();
        outline.effectColor = UIThemePalette.WarmGoldDark;
        outline.effectDistance = new Vector2(1f, -1f);
        var btn = go.AddComponent<Button>();

        var txtGo = new GameObject("Label");
        txtGo.transform.SetParent(go.transform, false);
        var rt = txtGo.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(8f, 4f);
        rt.offsetMax = new Vector2(-8f, -4f);
        var txt = txtGo.AddComponent<TextMeshProUGUI>();
        txt.fontSize = 15;
        txt.fontStyle = FontStyles.Bold;
        txt.color = textColor;
        txt.alignment = TextAlignmentOptions.Center;
        return (btn, txt);
    }

    public static void ShowConfirm(
        string title,
        string body,
        string confirmText,
        Action onConfirm,
        string cancelText = "Cancel",
        Action onCancel = null,
        AlertSeverity severity = AlertSeverity.Warning)
    {
        var inst = EnsureExists();
        if (inst == null)
        {
            onConfirm?.Invoke();
            return;
        }
        inst.Open(title, body, confirmText, onConfirm, cancelText, onCancel, null, null, severity);
    }

    public static void ShowThreeChoice(
        string title,
        string body,
        string opt1Text, Action onOpt1,
        string opt2Text, Action onOpt2,
        string opt3Text, Action onOpt3,
        AlertSeverity severity = AlertSeverity.Warning)
    {
        var inst = EnsureExists();
        if (inst == null)
        {
            onOpt1?.Invoke();
            return;
        }
        inst.Open(title, body, opt1Text, onOpt1, opt2Text, onOpt2, opt3Text, onOpt3, severity);
    }

    public void Open(
        string title,
        string body,
        string opt1Text, Action cb1,
        string opt2Text, Action cb2,
        string opt3Text, Action cb3,
        AlertSeverity severity)
    {
        if (modalRoot == null)
            BuildUI(transform.parent != null ? transform.parent : transform);

        titleText.text = title;
        titleText.color = UIThemePalette.ForSeverity(severity);
        bodyText.text = body;

        onPrimary = cb1;
        onSecondary = cb2;
        onTertiary = cb3;

        primaryLabel.text = opt1Text;
        primaryBtn.gameObject.SetActive(!string.IsNullOrEmpty(opt1Text));

        secondaryLabel.text = opt2Text;
        secondaryBtn.gameObject.SetActive(!string.IsNullOrEmpty(opt2Text));

        tertiaryLabel.text = opt3Text;
        tertiaryBtn.gameObject.SetActive(!string.IsNullOrEmpty(opt3Text));

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        modalRoot.transform.SetAsLastSibling();
        modalRoot.SetActive(true);
    }

    public void Close()
    {
        onPrimary = null;
        onSecondary = null;
        onTertiary = null;
        if (modalRoot != null)
            modalRoot.SetActive(false);
    }
}
