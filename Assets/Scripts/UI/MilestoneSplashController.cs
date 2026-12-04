using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public class MilestoneSplashController : MonoBehaviour
{
    public static MilestoneSplashController Instance { get; private set; }

    [SerializeField] private Sprite firstColonyBg;
    [SerializeField] private Sprite firstSaleBg;

    private GameObject splashRoot;
    private Image bgImage;
    private TMP_Text kickerText;
    private TMP_Text titleText;
    private TMP_Text bodyText;
    private TMP_Text btnLabel;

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
        var gm = GameManager.instance;
        if (gm != null)
        {
            gm.OnColonyFounded += OnFirstColony;
            gm.OnFirstSaleCompleted += OnFirstSale;
        }
    }

    void OnDestroy()
    {
        var gm = GameManager.instance;
        if (gm != null)
        {
            gm.OnColonyFounded -= OnFirstColony;
            gm.OnFirstSaleCompleted -= OnFirstSale;
        }
    }

    private bool shownColony;
    private bool shownSale;

    private void OnFirstColony(Town town)
    {
        if (shownColony || town == null) return;
        shownColony = true;
        ShowSplash(
            firstColonyBg,
            "THE FIRST COLONY",
            $"{town.TownName} Takes Root",
            "The first buildings stand beside the frontier. Assign colonists to tiles and workshops to produce goods for Europe.",
            "Continue");
    }

    private void OnFirstSale(int productId, int qty, int earned)
    {
        if (shownSale) return;
        shownSale = true;
        ShowSplash(
            firstSaleBg,
            "EUROPEAN PORT",
            "The First Atlantic Sale",
            $"A dockside merchant bought {qty} units of colonial cargo for +{earned} gold, establishing your transatlantic trade route.",
            "Close the Ledger");
    }

    public void Hide()
    {
        if (splashRoot != null)
            splashRoot.SetActive(false);
    }

    public void ShowSplash(Sprite bg, string kicker, string title, string body, string buttonText)
    {
        if (splashRoot == null)
        {
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas == null) return;
            BuildUI(canvas.transform);
        }

        if (bg != null) bgImage.sprite = bg;
        kickerText.text = kicker;
        titleText.text = title;
        bodyText.text = body;
        btnLabel.text = buttonText;

        splashRoot.transform.SetAsLastSibling();
        splashRoot.SetActive(true);
        AudioManager.Play(SfxId.ColonyBell, 0.7f);
    }

    private void BuildUI(Transform parent)
    {
        splashRoot = new GameObject("MilestoneSplashModal");
        splashRoot.transform.SetParent(parent, false);
        var rt = splashRoot.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        bgImage = splashRoot.AddComponent<Image>();
        bgImage.color = Color.white;

        var band = new GameObject("StoryBand");
        band.transform.SetParent(splashRoot.transform, false);
        var bRt = band.AddComponent<RectTransform>();
        bRt.anchorMin = new Vector2(0.04f, 0.05f);
        bRt.anchorMax = new Vector2(0.96f, 0.27f);
        bRt.offsetMin = Vector2.zero;
        bRt.offsetMax = Vector2.zero;
        band.AddComponent<Image>().color = UIThemePalette.DeepTeal;
        var outl = band.AddComponent<Outline>();
        outl.effectColor = UIThemePalette.BrushedGold;
        outl.effectDistance = new Vector2(1.5f, -1.5f);

        kickerText = MakeTxt(band.transform, "Kicker", new Vector2(0.03f, 0.68f), new Vector2(0.70f, 0.92f), 13, FontStyles.Bold, UIThemePalette.BrushedGold);
        titleText = MakeTxt(band.transform, "Title", new Vector2(0.03f, 0.34f), new Vector2(0.70f, 0.70f), 28, FontStyles.Bold, UIThemePalette.Parchment);
        bodyText = MakeTxt(band.transform, "Body", new Vector2(0.03f, 0.08f), new Vector2(0.70f, 0.36f), 15, FontStyles.Normal, UIThemePalette.ParchmentMuted);

        var btnGo = new GameObject("ContinueBtn");
        btnGo.transform.SetParent(band.transform, false);
        var btnRt = btnGo.AddComponent<RectTransform>();
        btnRt.anchorMin = new Vector2(0.74f, 0.28f);
        btnRt.anchorMax = new Vector2(0.96f, 0.72f);
        btnRt.offsetMin = Vector2.zero;
        btnRt.offsetMax = Vector2.zero;
        btnGo.AddComponent<Image>().color = UIThemePalette.BrushedGold;
        var btn = btnGo.AddComponent<Button>();
        btn.onClick.AddListener(() =>
        {
            AudioManager.Play(SfxId.Click, 0.7f);
            splashRoot.SetActive(false);
        });
        btnLabel = MakeTxt(btnGo.transform, "Lbl", Vector2.zero, Vector2.one, 17, FontStyles.Bold, UIThemePalette.InkDark, TextAlignmentOptions.Center);

        splashRoot.SetActive(false);
    }

    private static TMP_Text MakeTxt(Transform p, string n, Vector2 aMin, Vector2 aMax, int size, FontStyles style, Color col, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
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
        return t;
    }
}
