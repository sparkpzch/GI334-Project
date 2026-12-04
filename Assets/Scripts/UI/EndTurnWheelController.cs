using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public class EndTurnWheelController : MonoBehaviour
{
    public static EndTurnWheelController Instance { get; private set; }

    private GameObject wheelRoot;
    private Image bgImage;
    private TMP_Text titleText;
    private TMP_Text subText;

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
            BuildWheel(canvas.transform);

        var gm = GameManager.instance;
        if (gm != null)
        {
            gm.OnGameStateChanged += Refresh;
            gm.OnTurnEnded += _ => Refresh();
        }
        Refresh();
    }

    void OnDestroy()
    {
        var gm = GameManager.instance;
        if (gm != null) gm.OnGameStateChanged -= Refresh;
    }

    private void BuildWheel(Transform parent)
    {
        wheelRoot = new GameObject("EndTurnWheelButton");
        wheelRoot.transform.SetParent(parent, false);
        var rt = wheelRoot.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-16f, 14f);
        rt.sizeDelta = new Vector2(246f, 88f);

        bgImage = wheelRoot.AddComponent<Image>();
        bgImage.color = UIThemePalette.BrushedGold;
        var outl = wheelRoot.AddComponent<Outline>();
        outl.effectColor = UIThemePalette.DeepTeal;
        outl.effectDistance = new Vector2(2f, -2f);

        var btn = wheelRoot.AddComponent<Button>();
        btn.onClick.AddListener(() =>
        {
            AudioManager.Play(SfxId.Click, 0.8f);
            GameManager.instance?.RequestEndTurn();
        });

        var tGo = new GameObject("Title");
        tGo.transform.SetParent(wheelRoot.transform, false);
        var tRt = tGo.AddComponent<RectTransform>();
        tRt.anchorMin = new Vector2(0f, 0.44f);
        tRt.anchorMax = new Vector2(1f, 0.94f);
        tRt.offsetMin = new Vector2(10f, 0f);
        tRt.offsetMax = new Vector2(-10f, 0f);
        titleText = tGo.AddComponent<TextMeshProUGUI>();
        titleText.text = "END TURN";
        titleText.fontSize = 21;
        titleText.fontStyle = FontStyles.Bold;
        titleText.color = UIThemePalette.InkDark;
        titleText.alignment = TextAlignmentOptions.Center;

        var sGo = new GameObject("Subtitle");
        sGo.transform.SetParent(wheelRoot.transform, false);
        var sRt = sGo.AddComponent<RectTransform>();
        sRt.anchorMin = new Vector2(0f, 0.06f);
        sRt.anchorMax = new Vector2(1f, 0.46f);
        sRt.offsetMin = new Vector2(8f, 0f);
        sRt.offsetMax = new Vector2(-8f, 0f);
        subText = sGo.AddComponent<TextMeshProUGUI>();
        subText.text = "[Backspace]";
        subText.fontSize = 12;
        subText.fontStyle = FontStyles.Bold;
        subText.color = UIThemePalette.DeepTeal;
        subText.alignment = TextAlignmentOptions.Center;

        wheelRoot.transform.SetSiblingIndex(3);
    }

    public void Refresh()
    {
        var gm = GameManager.instance;
        if (gm == null || wheelRoot == null) return;

        if (!gm.PlayerTurn)
        {
            bgImage.color = UIThemePalette.PanelCard;
            titleText.text = "AI TURN...";
            titleText.color = UIThemePalette.ParchmentMuted;
            subText.text = $"Year {gm.Year}";
            subText.color = UIThemePalette.ParchmentMuted;
            return;
        }

        int ready = gm.CountUnitsWithRemainingMoves();
        if (ready > 0)
        {
            bgImage.color = UIThemePalette.StatusAmber;
            titleText.text = "END TURN [Bksp]";
            titleText.color = UIThemePalette.InkDark;
            subText.text = $"{ready} Unit(s) Can Still Move";
            subText.color = UIThemePalette.InkDark;
        }
        else
        {
            bgImage.color = UIThemePalette.StatusGreen;
            titleText.text = "NEXT TURN [Bksp]";
            titleText.color = UIThemePalette.InkDark;
            subText.text = "All Units Moved — Ready!";
            subText.color = UIThemePalette.InkDark;
        }
    }
}
