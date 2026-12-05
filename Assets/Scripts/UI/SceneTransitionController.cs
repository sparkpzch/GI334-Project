using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneTransitionController : MonoBehaviour
{
    public static SceneTransitionController Instance { get; private set; }

    private CanvasGroup fadeGroup;
    private bool isTransitioning;
    public static bool IsTransitioning => Instance != null && Instance.isTransitioning;

    public static SceneTransitionController EnsureExists()
    {
        if (Instance != null) return Instance;
        var existing = Object.FindAnyObjectByType<SceneTransitionController>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        var go = new GameObject("SceneTransitionController");
        DontDestroyOnLoad(go);
        return go.AddComponent<SceneTransitionController>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        BuildOverlay();
    }

    private void BuildOverlay()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var imgGo = new GameObject("FadeCurtain");
        imgGo.transform.SetParent(transform, false);
        var rt = imgGo.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var img = imgGo.AddComponent<UnityEngine.UI.Image>();
        img.color = new Color32(6, 14, 18, 255);
        img.raycastTarget = false;

        fadeGroup = imgGo.AddComponent<CanvasGroup>();
        fadeGroup.alpha = 0f;
        fadeGroup.blocksRaycasts = false;
        fadeGroup.interactable = false;
    }

    public static void LoadScene(string sceneName, float fadeSeconds = 0.30f)
    {
        if (string.IsNullOrEmpty(sceneName)) return;
        var inst = EnsureExists();
        if (inst.isTransitioning) return;
        inst.StartCoroutine(inst.TransitionRoutine(sceneName, fadeSeconds));
    }

    private IEnumerator TransitionRoutine(string sceneName, float fadeSeconds)
    {
        isTransitioning = true;
        fadeGroup.blocksRaycasts = true;

        float elapsed = 0f;
        while (elapsed < fadeSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            fadeGroup.alpha = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, fadeSeconds));
            yield return null;
        }
        fadeGroup.alpha = 1f;

        var op = SceneManager.LoadSceneAsync(sceneName);
        if (op != null)
        {
            while (!op.isDone)
                yield return null;
        }

        yield return null;

        elapsed = 0f;
        while (elapsed < fadeSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            fadeGroup.alpha = 1f - Mathf.Clamp01(elapsed / Mathf.Max(0.05f, fadeSeconds));
            yield return null;
        }
        fadeGroup.alpha = 0f;
        fadeGroup.blocksRaycasts = false;
        isTransitioning = false;
    }
}
