using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AlertBannerController : MonoBehaviour
{
    public static AlertBannerController Instance { get; private set; }

    private GameObject bannerRoot;
    private Image accentBar;
    private TMP_Text titleText;
    private TMP_Text bodyText;
    private Coroutine hideRoutine;

    public string LastTitle { get; private set; }
    public string LastBody { get; private set; }
    public AlertSeverity LastSeverity { get; private set; }
    public bool IsShowing => bannerRoot != null && bannerRoot.activeSelf;

    public static AlertBannerController EnsureExists()
    {
        if (Instance != null) return Instance;

        var existing = Object.FindAnyObjectByType<AlertBannerController>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        var canvas = UIThemePalette.FindMainOverlayCanvas();
        if (canvas == null) return null;

        var go = new GameObject("AlertBannerController");
        go.transform.SetParent(canvas.transform, false);
        var ctrl = go.AddComponent<AlertBannerController>();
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
        if (bannerRoot == null)
            BuildUI(transform.parent != null ? transform.parent : transform);
    }

    private void BuildUI(Transform parent)
    {
        bannerRoot = new GameObject("AlertBannerPanel");
        bannerRoot.transform.SetParent(parent, false);
        var rt = bannerRoot.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -68f);
        rt.sizeDelta = new Vector2(680f, 84f);

        var bg = bannerRoot.AddComponent<Image>();
        bg.color = UIThemePalette.DeepTeal;

        var outline = bannerRoot.AddComponent<Outline>();
        outline.effectColor = UIThemePalette.BrushedGold;
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        var barObj = new GameObject("AccentBar");
        barObj.transform.SetParent(bannerRoot.transform, false);
        var barRt = barObj.AddComponent<RectTransform>();
        barRt.anchorMin = new Vector2(0f, 0f);
        barRt.anchorMax = new Vector2(0f, 1f);
        barRt.pivot = new Vector2(0f, 0.5f);
        barRt.sizeDelta = new Vector2(8f, 0f);
        accentBar = barObj.AddComponent<Image>();
        accentBar.color = UIThemePalette.StatusAmber;

        var titleObj = new GameObject("TitleText");
        titleObj.transform.SetParent(bannerRoot.transform, false);
        var titleRt = titleObj.AddComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0f, 0.55f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.offsetMin = new Vector2(20f, 0f);
        titleRt.offsetMax = new Vector2(-44f, -6f);
        titleText = titleObj.AddComponent<TextMeshProUGUI>();
        titleText.fontSize = 18;
        titleText.fontStyle = FontStyles.Bold;
        titleText.color = UIThemePalette.BrushedGold;
        titleText.alignment = TextAlignmentOptions.MidlineLeft;

        var bodyObj = new GameObject("BodyText");
        bodyObj.transform.SetParent(bannerRoot.transform, false);
        var bodyRt = bodyObj.AddComponent<RectTransform>();
        bodyRt.anchorMin = new Vector2(0f, 0f);
        bodyRt.anchorMax = new Vector2(1f, 0.58f);
        bodyRt.offsetMin = new Vector2(20f, 6f);
        bodyRt.offsetMax = new Vector2(-44f, 0f);
        bodyText = bodyObj.AddComponent<TextMeshProUGUI>();
        bodyText.fontSize = 14;
        bodyText.color = UIThemePalette.Parchment;
        bodyText.alignment = TextAlignmentOptions.TopLeft;
        bodyText.textWrappingMode = TextWrappingModes.Normal;

        // Close button
        var closeObj = new GameObject("CloseBtn");
        closeObj.transform.SetParent(bannerRoot.transform, false);
        var closeRt = closeObj.AddComponent<RectTransform>();
        closeRt.anchorMin = new Vector2(1f, 1f);
        closeRt.anchorMax = new Vector2(1f, 1f);
        closeRt.pivot = new Vector2(1f, 1f);
        closeRt.anchoredPosition = new Vector2(-8f, -8f);
        closeRt.sizeDelta = new Vector2(28f, 28f);
        var closeImg = closeObj.AddComponent<Image>();
        closeImg.color = new Color32(40, 65, 76, 220);
        var closeBtn = closeObj.AddComponent<Button>();
        closeBtn.onClick.AddListener(Hide);

        var xObj = new GameObject("X");
        xObj.transform.SetParent(closeObj.transform, false);
        var xRt = xObj.AddComponent<RectTransform>();
        xRt.anchorMin = Vector2.zero;
        xRt.anchorMax = Vector2.one;
        xRt.offsetMin = Vector2.zero;
        xRt.offsetMax = Vector2.zero;
        var xTxt = xObj.AddComponent<TextMeshProUGUI>();
        xTxt.text = "X";
        xTxt.fontSize = 14;
        xTxt.fontStyle = FontStyles.Bold;
        xTxt.alignment = TextAlignmentOptions.Center;
        xTxt.color = UIThemePalette.Parchment;

        bannerRoot.SetActive(false);
    }

    public static void Show(ActionValidationResult result, float duration = 4.5f)
    {
        Show(result.Severity, result.Title, result.FormatMessage(), duration);
    }

    public static void Show(AlertSeverity severity, string title, string message, float duration = 4.5f)
    {
        var inst = EnsureExists();
        if (inst == null) return;
        inst.Display(severity, title, message, duration);
    }

    public void Display(AlertSeverity severity, string title, string message, float duration = 4.5f)
    {
        if (bannerRoot == null)
            BuildUI(transform.parent != null ? transform.parent : transform);

        LastSeverity = severity;
        LastTitle = title;
        LastBody = message;

        Color sevColor = UIThemePalette.ForSeverity(severity);
        accentBar.color = sevColor;
        titleText.color = sevColor;
        titleText.text = title;
        bodyText.text = message;

        var ui = UIManager.instance;
        bool fullModalOpen = ui != null && ((ui.TownPanel != null && ui.TownPanel.activeInHierarchy) || ui.InEurope);
        var bRt = bannerRoot.GetComponent<RectTransform>();
        if (bRt != null)
        {
            bRt.anchoredPosition = fullModalOpen ? new Vector2(0f, -10f) : new Vector2(0f, -60f);
            bRt.sizeDelta = fullModalOpen ? new Vector2(680f, 74f) : new Vector2(680f, 84f);
        }

        bannerRoot.transform.SetAsLastSibling();
        bannerRoot.SetActive(true);

        if (severity == AlertSeverity.Warning || severity == AlertSeverity.Error)
            AudioManager.Play(SfxId.Alert, 0.65f);

        if (hideRoutine != null)
            StopCoroutine(hideRoutine);

        if (gameObject.activeInHierarchy && duration > 0f)
            hideRoutine = StartCoroutine(AutoHide(duration));
    }

    public void Hide()
    {
        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
            hideRoutine = null;
        }
        if (bannerRoot != null)
            bannerRoot.SetActive(false);
    }

    private IEnumerator AutoHide(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        if (bannerRoot != null)
            bannerRoot.SetActive(false);
        hideRoutine = null;
    }
}
