using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public enum DialogueSpeedMode
{
    Normal = 0,
    Fast = 1,
    Instant = 2
}

public class AudioSettingsModalController : MonoBehaviour
{
    public static AudioSettingsModalController Instance { get; private set; }

    private const string PREF_DIALOG_SPEED = "CrownCompass_DialogSpeed";

    private GameObject modalRoot;
    private Slider musicSlider;
    private Slider sfxSlider;
    private Slider ambientSlider;
    private TMP_Text musicValText;
    private TMP_Text sfxValText;
    private TMP_Text ambientValText;
    private TMP_Text muteBtnLabel;
    private UnityEngine.UI.Image muteBtnBg;
    private TMP_Text displayModeLabel;
    private TMP_Text dialogSpeedLabel;
    private GameObject sessionRowRoot;
    private RectTransform cardRect;

    public bool IsOpen => modalRoot != null && modalRoot.activeSelf;

    public static DialogueSpeedMode CurrentDialogueSpeed =>
        (DialogueSpeedMode)Mathf.Clamp(PlayerPrefs.GetInt(PREF_DIALOG_SPEED, (int)DialogueSpeedMode.Normal), 0, 2);

    public static float GetTypewriterCharsPerSecond()
    {
        switch (CurrentDialogueSpeed)
        {
            case DialogueSpeedMode.Fast: return 130f;
            case DialogueSpeedMode.Instant: return 0f; // 0 = show immediately
            default: return 68f;
        }
    }

    public static AudioSettingsModalController EnsureExists()
    {
        if (Instance != null && Instance.modalRoot != null)
        {
            var parentCanvas = Instance.modalRoot.GetComponentInParent<Canvas>();
            if (parentCanvas != null && parentCanvas.GetComponent<GraphicRaycaster>() != null &&
                parentCanvas.GetComponent<SceneTransitionController>() == null)
                return Instance;

            // Recreate on proper interactive canvas if previously mounted on a non-raycast canvas
            Destroy(Instance.modalRoot);
            Instance.modalRoot = null;
        }

        var existing = Object.FindAnyObjectByType<AudioSettingsModalController>();
        if (existing != null)
        {
            Instance = existing;
            if (Instance.modalRoot == null)
            {
                var c = UIThemePalette.FindMainOverlayCanvas();
                if (c != null) Instance.BuildUI(c.transform);
            }
            return existing;
        }

        var canvas = UIThemePalette.FindMainOverlayCanvas();
        if (canvas == null) return null;

        if (canvas.GetComponent<GraphicRaycaster>() == null)
            canvas.gameObject.AddComponent<GraphicRaycaster>();

        var go = new GameObject("AudioSettingsModalController");
        go.transform.SetParent(canvas.transform, false);
        var ctrl = go.AddComponent<AudioSettingsModalController>();
        ctrl.BuildUI(canvas.transform);
        return ctrl;
    }

    public static void Toggle()
    {
        var inst = EnsureExists();
        if (inst == null) return;
        if (inst.IsOpen) inst.Close();
        else inst.Open();
    }

    public static void OpenModal()
    {
        var inst = EnsureExists();
        inst?.Open();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Update()
    {
        if (IsOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Close();
    }

    public void Open()
    {
        if (modalRoot == null)
        {
            var c = UIThemePalette.FindMainOverlayCanvas();
            if (c != null)
            {
                if (c.GetComponent<GraphicRaycaster>() == null)
                    c.gameObject.AddComponent<GraphicRaycaster>();
                BuildUI(c.transform);
            }
            if (modalRoot == null) return;
        }
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        bool inGameplay = GameManager.instance != null;
        if (sessionRowRoot != null) sessionRowRoot.SetActive(inGameplay);
        if (cardRect != null) cardRect.sizeDelta = new Vector2(620f, inGameplay ? 600f : 540f);
        SyncFromSettings();
        modalRoot.transform.SetAsLastSibling();
        modalRoot.SetActive(true);
        AudioManager.Play(SfxId.ParchmentOpen, 0.7f);
    }

    public void Close()
    {
        if (modalRoot != null)
            modalRoot.SetActive(false);
        AudioManager.Play(SfxId.Click, 0.6f);
    }

    private void SyncFromSettings()
    {
        var am = AudioManager.EnsureExists();
        if (am != null)
        {
            musicSlider.SetValueWithoutNotify(am.MusicVolume);
            sfxSlider.SetValueWithoutNotify(am.SfxVolume);
            ambientSlider.SetValueWithoutNotify(am.AmbientVolume);
            RefreshAudioLabels(am);
        }
        RefreshGameplayLabels();
    }

    private void RefreshAudioLabels(AudioManager am)
    {
        musicValText.text = $"{Mathf.RoundToInt(am.MusicVolume * 100f)}%";
        sfxValText.text = $"{Mathf.RoundToInt(am.SfxVolume * 100f)}%";
        ambientValText.text = $"{Mathf.RoundToInt(am.AmbientVolume * 100f)}%";
        muteBtnLabel.text = am.IsMuted ? "Audio Muted (Unmute)" : "Mute All Audio";
        muteBtnBg.color = am.IsMuted ? UIThemePalette.StatusRed : UIThemePalette.PanelCard;
    }

    private void RefreshGameplayLabels()
    {
        if (displayModeLabel != null)
            displayModeLabel.text = Screen.fullScreen ? "Display: Fullscreen" : "Display: Windowed";

        if (dialogSpeedLabel != null)
            dialogSpeedLabel.text = $"Dialogue Text: {CurrentDialogueSpeed}";
    }

    public void ToggleDisplayMode()
    {
        bool nextFull = !Screen.fullScreen;
        Screen.fullScreenMode = nextFull ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        Screen.fullScreen = nextFull;
        RefreshGameplayLabels();
        AudioManager.Play(SfxId.Click, 0.75f);
    }

    public void CycleDialogueSpeed()
    {
        int next = ((int)CurrentDialogueSpeed + 1) % 3;
        PlayerPrefs.SetInt(PREF_DIALOG_SPEED, next);
        PlayerPrefs.Save();
        RefreshGameplayLabels();
        AudioManager.Play(SfxId.TabSwitch, 0.7f);
    }

    public void ResetDefaults()
    {
        var am = AudioManager.EnsureExists();
        if (am != null)
        {
            am.SetMuted(false);
            am.SetMusicVolume(0.65f);
            am.SetSfxVolume(0.80f);
            am.SetAmbientVolume(0.55f);
        }
        PlayerPrefs.SetInt(PREF_DIALOG_SPEED, (int)DialogueSpeedMode.Normal);
        PlayerPrefs.Save();
        SyncFromSettings();
        AudioManager.Play(SfxId.ColonyBell, 0.7f);
    }

    private void BuildUI(Transform parent)
    {
        modalRoot = new GameObject("AudioSettingsOverlay");
        modalRoot.transform.SetParent(parent, false);
        var oRt = modalRoot.AddComponent<RectTransform>();
        oRt.anchorMin = Vector2.zero;
        oRt.anchorMax = Vector2.one;
        oRt.offsetMin = Vector2.zero;
        oRt.offsetMax = Vector2.zero;

        // Sibling backdrop BEHIND card (never a parent of card!) so clicks/slider drags inside card never bubble to Close()
        var backdropGo = new GameObject("BackdropDismiss");
        backdropGo.transform.SetParent(modalRoot.transform, false);
        var bdRt = backdropGo.AddComponent<RectTransform>();
        bdRt.anchorMin = Vector2.zero;
        bdRt.anchorMax = Vector2.one;
        bdRt.offsetMin = Vector2.zero;
        bdRt.offsetMax = Vector2.zero;
        var dim = backdropGo.AddComponent<UnityEngine.UI.Image>();
        dim.color = UIThemePalette.OverlayDim;
        dim.raycastTarget = true;

        var dimBtn = backdropGo.AddComponent<UnityEngine.UI.Button>();
        dimBtn.transition = Selectable.Transition.None;
        dimBtn.onClick.AddListener(Close);

        var card = new GameObject("AudioSettingsCard");
        card.transform.SetParent(modalRoot.transform, false);
        var cRt = card.AddComponent<RectTransform>();
        cardRect = cRt;
        cRt.anchorMin = new Vector2(0.5f, 0.5f);
        cRt.anchorMax = new Vector2(0.5f, 0.5f);
        cRt.sizeDelta = new Vector2(620f, 540f);

        var cardImg = card.AddComponent<UnityEngine.UI.Image>();
        cardImg.color = new Color32(10, 34, 46, 252);
        cardImg.raycastTarget = true; // Absorbs clicks inside the card so dimBtn doesn't close it
        var outl = card.AddComponent<Outline>();
        outl.effectColor = UIThemePalette.BrushedGold;
        outl.effectDistance = new Vector2(2f, -2f);

        // Header
        var header = new GameObject("Header");
        header.transform.SetParent(card.transform, false);
        var hRt = header.AddComponent<RectTransform>();
        hRt.anchorMin = new Vector2(0f, 1f);
        hRt.anchorMax = new Vector2(1f, 1f);
        hRt.pivot = new Vector2(0.5f, 1f);
        hRt.sizeDelta = new Vector2(0f, 56f);
        var hImg = header.AddComponent<UnityEngine.UI.Image>();
        hImg.color = UIThemePalette.PanelCard;
        hImg.raycastTarget = false;

        var title = CreateText(header.transform, "Title", new Vector2(0.05f, 0f), new Vector2(0.85f, 1f), 22, FontStyles.Bold, UIThemePalette.BrushedGold, TextAlignmentOptions.MidlineLeft);
        title.text = "OPTIONS & SETTINGS";

        // Top-right X close button
        CreateStyledButton(header.transform, "HeaderCloseBtn", "X", new Vector2(0.90f, 0.16f), new Vector2(0.975f, 0.84f), UIThemePalette.DeepTeal, UIThemePalette.Parchment, Close);

        // Section 1: Audio
        var sec1 = CreateText(card.transform, "AudioSectionLbl", new Vector2(0.06f, 0.82f), new Vector2(0.94f, 0.88f), 13, FontStyles.Bold, UIThemePalette.BrushedGold, TextAlignmentOptions.MidlineLeft);
        sec1.text = "AUDIO VOLUME";
        sec1.characterSpacing = 2f;

        (musicSlider, musicValText) = CreateSliderRow(card.transform, "MusicRow", "Music (BGM)", -98f, val =>
        {
            var am = AudioManager.EnsureExists();
            am.SetMusicVolume(val);
            RefreshAudioLabels(am);
        });
        (sfxSlider, sfxValText) = CreateSliderRow(card.transform, "SfxRow", "Sound Effects", -160f, val =>
        {
            var am = AudioManager.EnsureExists();
            am.SetSfxVolume(val);
            RefreshAudioLabels(am);
        });
        (ambientSlider, ambientValText) = CreateSliderRow(card.transform, "AmbientRow", "Ocean Ambient", -222f, val =>
        {
            var am = AudioManager.EnsureExists();
            am.SetAmbientVolume(val);
            RefreshAudioLabels(am);
        });

        // Mute & Test Sound Row
        var muteGo = CreateStyledButton(card.transform, "MuteBtn", "Mute All Audio", new Vector2(0.06f, 0.39f), new Vector2(0.61f, 0.475f), UIThemePalette.PanelCard, UIThemePalette.Parchment, () =>
        {
            var am = AudioManager.EnsureExists();
            am.SetMuted(!am.IsMuted);
            RefreshAudioLabels(am);
            if (!am.IsMuted) am.PlaySfx(SfxId.Click, 0.8f);
        });
        muteBtnBg = muteGo.GetComponent<UnityEngine.UI.Image>();
        muteBtnLabel = muteGo.GetComponentInChildren<TMP_Text>();

        CreateStyledButton(card.transform, "TestSfxBtn", "Test Sound", new Vector2(0.64f, 0.39f), new Vector2(0.94f, 0.475f), UIThemePalette.WarmGoldDark, UIThemePalette.Parchment, () =>
        {
            AudioManager.Play(SfxId.ColonyBell, 0.8f);
        });

        // Divider
        var div = new GameObject("Divider");
        div.transform.SetParent(card.transform, false);
        var divRt = div.AddComponent<RectTransform>();
        divRt.anchorMin = new Vector2(0.06f, 0.355f);
        divRt.anchorMax = new Vector2(0.94f, 0.358f);
        divRt.offsetMin = Vector2.zero;
        divRt.offsetMax = Vector2.zero;
        var divImg = div.AddComponent<UnityEngine.UI.Image>();
        divImg.color = UIThemePalette.WarmGoldDark;
        divImg.raycastTarget = false;

        // Section 2: Display & Gameplay
        var sec2 = CreateText(card.transform, "DisplaySectionLbl", new Vector2(0.06f, 0.29f), new Vector2(0.94f, 0.345f), 13, FontStyles.Bold, UIThemePalette.BrushedGold, TextAlignmentOptions.MidlineLeft);
        sec2.text = "DISPLAY & GAMEPLAY";
        sec2.characterSpacing = 2f;

        var dispBtn = CreateStyledButton(card.transform, "DisplayModeBtn", "Display: Fullscreen", new Vector2(0.06f, 0.195f), new Vector2(0.485f, 0.285f), UIThemePalette.PanelCard, UIThemePalette.Parchment, ToggleDisplayMode);
        displayModeLabel = dispBtn.GetComponentInChildren<TMP_Text>();

        var speedBtn = CreateStyledButton(card.transform, "TextSpeedBtn", "Dialogue Text: Normal", new Vector2(0.515f, 0.195f), new Vector2(0.94f, 0.285f), UIThemePalette.PanelCard, UIThemePalette.Parchment, CycleDialogueSpeed);
        dialogSpeedLabel = speedBtn.GetComponentInChildren<TMP_Text>();

        // In-Game Session Row (Save Game & Return to Main Menu — shown only inside Map01)
        sessionRowRoot = new GameObject("SessionActionsRow");
        sessionRowRoot.transform.SetParent(card.transform, false);
        var srRt = sessionRowRoot.AddComponent<RectTransform>();
        srRt.anchorMin = new Vector2(0.06f, 0.115f);
        srRt.anchorMax = new Vector2(0.94f, 0.185f);
        srRt.offsetMin = Vector2.zero;
        srRt.offsetMax = Vector2.zero;

        CreateStyledButton(sessionRowRoot.transform, "SaveGameBtn", "Save Voyage", new Vector2(0f, 0f), new Vector2(0.48f, 1f), UIThemePalette.WarmGoldDark, UIThemePalette.Parchment, () =>
        {
            if (SaveGameManager.SaveCurrentGame())
            {
                AudioManager.Play(SfxId.ColonyBell, 0.85f);
                Close();
                AlertBannerController.Show(AlertSeverity.Success, "Voyage Saved", "Your colonies, fleet, and treasury have been saved.");
            }
            else
            {
                AlertBannerController.Show(AlertSeverity.Error, "Save Failed", "Could not write the save file.");
            }
        });

        CreateStyledButton(sessionRowRoot.transform, "ReturnMainMenuBtn", "Return to Main Menu", new Vector2(0.52f, 0f), new Vector2(1f, 1f), new Color32(118, 42, 42, 240), UIThemePalette.Parchment, () =>
        {
            AudioManager.Play(SfxId.Click, 0.75f);
            Close();
            SceneTransitionController.LoadScene("MainMenu");
        });
        sessionRowRoot.SetActive(GameManager.instance != null);

        // Bottom Actions: Reset Defaults & Done [Esc]
        CreateStyledButton(card.transform, "ResetDefaultsBtn", "Reset Defaults", new Vector2(0.06f, 0.025f), new Vector2(0.38f, 0.095f), UIThemePalette.PanelCard, UIThemePalette.ParchmentMuted, ResetDefaults);
        CreateStyledButton(card.transform, "CloseBtn", "Done  [Esc]", new Vector2(0.56f, 0.025f), new Vector2(0.94f, 0.095f), UIThemePalette.BrushedGold, UIThemePalette.InkDark, Close);

        modalRoot.SetActive(false);
    }

    private (Slider, TMP_Text) CreateSliderRow(Transform parent, string name, string label, float yOffset, UnityEngine.Events.UnityAction<float> onChanged)
    {
        var row = new GameObject(name);
        row.transform.SetParent(parent, false);
        var rRt = row.AddComponent<RectTransform>();
        rRt.anchorMin = new Vector2(0.06f, 1f);
        rRt.anchorMax = new Vector2(0.94f, 1f);
        rRt.pivot = new Vector2(0.5f, 1f);
        rRt.anchoredPosition = new Vector2(0f, yOffset);
        rRt.sizeDelta = new Vector2(0f, 52f);

        var lbl = CreateText(row.transform, "Label", new Vector2(0f, 0.52f), new Vector2(0.75f, 1f), 16, FontStyles.Bold, UIThemePalette.Parchment, TextAlignmentOptions.MidlineLeft);
        lbl.text = label;

        var valTxt = CreateText(row.transform, "Value", new Vector2(0.75f, 0.52f), new Vector2(1f, 1f), 16, FontStyles.Bold, UIThemePalette.BrushedGold, TextAlignmentOptions.MidlineRight);
        valTxt.text = "70%";

        var sliderGo = new GameObject("Slider");
        sliderGo.transform.SetParent(row.transform, false);
        var sRt = sliderGo.AddComponent<RectTransform>();
        sRt.anchorMin = new Vector2(0f, 0.02f);
        sRt.anchorMax = new Vector2(1f, 0.48f);
        sRt.offsetMin = Vector2.zero;
        sRt.offsetMax = Vector2.zero;

        // Invisible full-height raycast hit area so clicking anywhere along the slider bar responds immediately
        var hitArea = sliderGo.AddComponent<UnityEngine.UI.Image>();
        hitArea.color = new Color(0f, 0f, 0f, 0.01f);
        hitArea.raycastTarget = true;

        var bgGo = new GameObject("Background");
        bgGo.transform.SetParent(sliderGo.transform, false);
        var bgRt = bgGo.AddComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0f, 0.28f);
        bgRt.anchorMax = new Vector2(1f, 0.72f);
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        var bgImg = bgGo.AddComponent<UnityEngine.UI.Image>();
        bgImg.color = new Color32(6, 18, 24, 255);
        bgImg.raycastTarget = false;

        var fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderGo.transform, false);
        var faRt = fillArea.AddComponent<RectTransform>();
        faRt.anchorMin = new Vector2(0f, 0.28f);
        faRt.anchorMax = new Vector2(1f, 0.72f);
        faRt.offsetMin = Vector2.zero;
        faRt.offsetMax = Vector2.zero;

        var fillGo = new GameObject("Fill");
        fillGo.transform.SetParent(fillArea.transform, false);
        var fRt = fillGo.AddComponent<RectTransform>();
        fRt.anchorMin = Vector2.zero;
        fRt.anchorMax = Vector2.one;
        fRt.offsetMin = Vector2.zero;
        fRt.offsetMax = Vector2.zero;
        var fillImg = fillGo.AddComponent<UnityEngine.UI.Image>();
        fillImg.color = UIThemePalette.BrushedGold;
        fillImg.raycastTarget = false;

        var handleArea = new GameObject("Handle Slide Area");
        handleArea.transform.SetParent(sliderGo.transform, false);
        var haRt = handleArea.AddComponent<RectTransform>();
        haRt.anchorMin = Vector2.zero;
        haRt.anchorMax = Vector2.one;
        haRt.offsetMin = new Vector2(10f, 0f);
        haRt.offsetMax = new Vector2(-10f, 0f);

        var handleGo = new GameObject("Handle");
        handleGo.transform.SetParent(handleArea.transform, false);
        var hdlRt = handleGo.AddComponent<RectTransform>();
        hdlRt.sizeDelta = new Vector2(20f, 24f);
        var handleImg = handleGo.AddComponent<UnityEngine.UI.Image>();
        handleImg.color = UIThemePalette.Parchment;
        handleImg.raycastTarget = true;

        var slider = sliderGo.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.fillRect = fRt;
        slider.handleRect = hdlRt;
        slider.targetGraphic = handleImg;
        slider.onValueChanged.AddListener(onChanged);

        return (slider, valTxt);
    }

    private static TMP_Text CreateText(Transform p, string n, Vector2 aMin, Vector2 aMax, int size, FontStyles style, Color col, TextAlignmentOptions align)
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
        t.raycastTarget = false;
        return t;
    }

    private static GameObject CreateStyledButton(Transform p, string n, string label, Vector2 aMin, Vector2 aMax, Color bg, Color fg, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(n);
        go.transform.SetParent(p, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        var img = go.AddComponent<UnityEngine.UI.Image>();
        img.color = bg;
        img.raycastTarget = true;
        var outl = go.AddComponent<Outline>();
        outl.effectColor = UIThemePalette.WarmGoldDark;
        var btn = go.AddComponent<UnityEngine.UI.Button>();
        btn.onClick.AddListener(onClick);
        go.AddComponent<UIButtonAudioFeedback>();
        var txt = CreateText(go.transform, "Lbl", Vector2.zero, Vector2.one, 15, FontStyles.Bold, fg, TextAlignmentOptions.Center);
        txt.text = label;
        return go;
    }
}
