using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class MainMenu : MonoBehaviour
{
    [SerializeField]
    private string nextScene = "SelectNation";

    [SerializeField]
    private UnityEngine.UI.Button newGameButton;

    [SerializeField]
    private UnityEngine.UI.Button loadGameButton;

    [SerializeField]
    private UnityEngine.UI.Button optionsButton;

    [SerializeField]
    private UnityEngine.UI.Button exitButton;

    void Start()
    {
        AudioManager.EnsureExists();
        SceneTransitionController.EnsureExists();
        AutoBindButtonsIfMissing();
        WireButtons();
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame)
        {
            if (AudioSettingsModalController.Instance == null || !AudioSettingsModalController.Instance.IsOpen)
                LoadNextScene();
        }
    }

    private void AutoBindButtonsIfMissing()
    {
        var canvas = UIThemePalette.FindMainOverlayCanvas();
        if (canvas == null) return;

        var buttons = canvas.GetComponentsInChildren<UnityEngine.UI.Button>(true);
        foreach (var b in buttons)
        {
            string n = b.gameObject.name.ToLowerInvariant();
            if (newGameButton == null && n.Contains("newgame")) newGameButton = b;
            else if (loadGameButton == null && n.Contains("loadgame")) loadGameButton = b;
            else if (optionsButton == null && n.Contains("option")) optionsButton = b;
            else if (exitButton == null && n.Contains("exit")) exitButton = b;
        }
    }

    private void WireButtons()
    {
        if (newGameButton != null)
        {
            newGameButton.onClick.RemoveAllListeners();
            newGameButton.onClick.AddListener(LoadNextScene);
            EnsureFeedback(newGameButton.gameObject);
        }

        if (loadGameButton != null)
        {
            loadGameButton.onClick.RemoveAllListeners();
            bool hasSave = SaveGameManager.HasSaveFile();
            loadGameButton.interactable = hasSave;
            var lbl = loadGameButton.GetComponentInChildren<TMP_Text>(true);
            if (lbl != null)
            {
                lbl.text = SaveGameManager.GetSaveSummaryLabel();
                lbl.color = hasSave ? UIThemePalette.Parchment : UIThemePalette.ParchmentMuted;
            }
            var img = loadGameButton.GetComponent<UnityEngine.UI.Image>();
            if (img != null)
            {
                var c = img.color;
                c.a = hasSave ? 1f : 0.55f;
                img.color = c;
            }
            if (hasSave)
            {
                loadGameButton.onClick.AddListener(LoadSavedGame);
                EnsureFeedback(loadGameButton.gameObject);
            }
        }

        if (optionsButton != null)
        {
            optionsButton.onClick.RemoveAllListeners();
            optionsButton.onClick.AddListener(OpenOptions);
            var lbl = optionsButton.GetComponentInChildren<TMP_Text>(true);
            if (lbl != null && lbl.text.Trim().Equals("Option", System.StringComparison.OrdinalIgnoreCase))
                lbl.text = "Options";
            EnsureFeedback(optionsButton.gameObject);
        }

        if (exitButton != null)
        {
            exitButton.onClick.RemoveAllListeners();
            exitButton.onClick.AddListener(QuitGame);
            EnsureFeedback(exitButton.gameObject);
        }
    }

    private static void EnsureFeedback(GameObject go)
    {
        if (go.GetComponent<UIButtonAudioFeedback>() == null)
            go.AddComponent<UIButtonAudioFeedback>();
    }

    public void LoadNextScene()
    {
        Settings.loadSavedGameOnStart = false;
        AudioManager.Play(SfxId.StartVoyage, 0.75f);
        SceneTransitionController.LoadScene(string.IsNullOrEmpty(nextScene) ? "SelectNation" : nextScene);
    }

    public void LoadSavedGame()
    {
        var meta = SaveGameManager.PeekMetadata();
        if (meta == null) return;
        Settings.playerNationId = meta.playerNationId;
        Settings.loadSavedGameOnStart = true;
        AudioManager.Play(SfxId.StartVoyage, 0.8f);
        SceneTransitionController.LoadScene("Map01");
    }

    public void OpenOptions()
    {
        AudioManager.Play(SfxId.Click, 0.75f);
        AudioSettingsModalController.OpenModal();
    }

    public void QuitGame()
    {
        AudioManager.Play(SfxId.Click, 0.7f);
#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
