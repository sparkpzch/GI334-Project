using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public class UnitActionBarController : MonoBehaviour
{
    public static UnitActionBarController Instance { get; private set; }

    private GameObject barRoot;
    private Button buildBtn;
    private Button clearBtn;
    private Button fortifyBtn;
    private Button enterTownBtn;
    private Button nextUnitBtn;
    private Button disbandBtn;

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
            BuildBar(canvas.transform);

        var gm = GameManager.instance;
        if (gm != null)
        {
            gm.OnGameStateChanged += RefreshButtons;
            gm.OnUnitSelected += _ => RefreshButtons();
        }
        RefreshButtons();
    }

    void OnDestroy()
    {
        var gm = GameManager.instance;
        if (gm != null) gm.OnGameStateChanged -= RefreshButtons;
    }

    private void BuildBar(Transform parent)
    {
        barRoot = new GameObject("UnitActionBar");
        barRoot.transform.SetParent(parent, false);
        var rt = barRoot.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = new Vector2(16f, 14f);
        rt.sizeDelta = new Vector2(650f, 54f);

        barRoot.AddComponent<Image>().color = UIThemePalette.DeepTeal;
        var outl = barRoot.AddComponent<Outline>();
        outl.effectColor = UIThemePalette.BrushedGold;
        outl.effectDistance = new Vector2(1.5f, -1.5f);

        var hlg = barRoot.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(8, 8, 6, 6);
        hlg.spacing = 6f;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;

        buildBtn = AddActionButton("Build Colony\n[B]", UIThemePalette.PanelCard, () =>
        {
            AudioManager.Play(SfxId.Click, 0.7f);
            var u = GameManager.instance?.CurUnit;
            if (u is LandUnit lu) lu.BuildSettlement();
            else AlertBannerController.Show(AlertSeverity.Warning, "Land Unit Needed", "Select your Hardy Pioneer (Tab) to found a colony.");
        });

        clearBtn = AddActionButton("Clear Forest\n[P]", UIThemePalette.PanelCard, () =>
        {
            AudioManager.Play(SfxId.Click, 0.7f);
            var u = GameManager.instance?.CurUnit;
            if (u is LandUnit lu) lu.ClearingLand();
            else AlertBannerController.Show(AlertSeverity.Warning, "Land Unit Needed", "Select your Hardy Pioneer (Tab) to clear forest.");
        });

        fortifyBtn = AddActionButton("Fortify\n[F]", UIThemePalette.PanelCard, () =>
        {
            AudioManager.Play(SfxId.Click, 0.7f);
            GameManager.instance?.FortifySelectedUnit();
        });

        enterTownBtn = AddActionButton("Enter Town\n[Enter]", UIThemePalette.PanelCard, () =>
        {
            AudioManager.Play(SfxId.Click, 0.7f);
            var gm = GameManager.instance;
            if (gm?.CurUnit?.CurHex != null && gm.CurUnit.CurHex.HasTown && gm.CurUnit.CurHex.Town != null)
                gm.SetupCurrentTown(gm.CurUnit.CurHex.Town);
            else
                AlertBannerController.Show(AlertSeverity.Info, "No Colony Here", "Move onto one of your colonies or click a colony on the map to open Town Panel.");
        });

        nextUnitBtn = AddActionButton("Next Unit\n[Tab]", UIThemePalette.WarmGoldDark, () =>
        {
            AudioManager.Play(SfxId.Click, 0.7f);
            GameManager.instance?.SelectNextPlayerUnit();
        });

        disbandBtn = AddActionButton("Disband\nUnit", new Color32(95, 42, 42, 235), () =>
        {
            AudioManager.Play(SfxId.Click, 0.7f);
            GameManager.instance?.RequestDisbandSelectedUnit();
        });

        barRoot.transform.SetSiblingIndex(2);
    }

    private Button AddActionButton(string label, Color bgColor, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject("ActionBtn");
        go.transform.SetParent(barRoot.transform, false);
        go.AddComponent<Image>().color = bgColor;
        var outl = go.AddComponent<Outline>();
        outl.effectColor = UIThemePalette.WarmGoldDark;
        var btn = go.AddComponent<Button>();
        btn.onClick.AddListener(onClick);

        var tGo = new GameObject("Lbl");
        tGo.transform.SetParent(go.transform, false);
        var rt = tGo.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(4f, 2f);
        rt.offsetMax = new Vector2(-4f, -2f);
        var txt = tGo.AddComponent<TextMeshProUGUI>();
        txt.text = label;
        txt.fontSize = 12;
        txt.fontStyle = FontStyles.Bold;
        txt.color = UIThemePalette.Parchment;
        txt.alignment = TextAlignmentOptions.Center;
        return btn;
    }

    public void RefreshButtons()
    {
        var gm = GameManager.instance;
        if (gm == null || barRoot == null) return;
        var u = gm.CurUnit;
        bool isLand = u is LandUnit;
        bool onTown = u != null && u.CurHex != null && u.CurHex.HasTown;

        SetDim(buildBtn, isLand && ((LandUnit)u).LandUnitType == LandUnitType.HardyPioneers);
        SetDim(clearBtn, isLand && ((LandUnit)u).LandUnitType == LandUnitType.HardyPioneers && u.CurHex != null && u.CurHex.HasForest);
        SetDim(fortifyBtn, isLand && u.UnitStatus != UnitStatus.Fortified);
        SetDim(enterTownBtn, onTown);
        SetDim(nextUnitBtn, gm.PlayerFaction != null && gm.PlayerFaction.Units.Count > 1);
        SetDim(disbandBtn, u != null && gm.PlayerFaction != null && gm.PlayerFaction.Units.Count > 1);
    }

    private static void SetDim(Button btn, bool highlighted)
    {
        if (btn == null) return;
        var img = btn.GetComponent<Image>();
        if (img != null)
        {
            var c = img.color;
            c.a = highlighted ? 1f : 0.55f;
            img.color = c;
        }
    }
}
