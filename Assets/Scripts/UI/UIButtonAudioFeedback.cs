using UnityEngine;
using UnityEngine.EventSystems;

public class UIButtonAudioFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private float hoverScale = 1.03f;
    [SerializeField] private bool playHoverSfx = true;
    [SerializeField] private bool playClickSfx = false;
    [SerializeField] private SfxId clickSfx = SfxId.Click;

    private Vector3 baseScale = Vector3.one;
    private Vector3 targetScale = Vector3.one;
    private bool initialized;

    void Awake()
    {
        baseScale = transform.localScale;
        targetScale = baseScale;
        initialized = true;
    }

    void OnEnable()
    {
        if (initialized)
        {
            targetScale = baseScale;
            transform.localScale = baseScale;
        }
    }

    void Update()
    {
        if ((transform.localScale - targetScale).sqrMagnitude > 0.00001f)
            transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * 16f);
    }

    public void Configure(float scale, bool hoverSound = true, bool clickSound = false, SfxId click = SfxId.Click)
    {
        hoverScale = scale;
        playHoverSfx = hoverSound;
        playClickSfx = clickSound;
        clickSfx = click;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        var btn = GetComponent<UnityEngine.UI.Selectable>();
        if (btn != null && !btn.interactable) return;
        targetScale = baseScale * hoverScale;
        if (playHoverSfx)
            AudioManager.Play(SfxId.UiHover, 0.35f);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        targetScale = baseScale;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        var btn = GetComponent<UnityEngine.UI.Selectable>();
        if (btn != null && !btn.interactable) return;
        targetScale = baseScale * 0.97f;
        if (playClickSfx)
            AudioManager.Play(clickSfx, 0.75f);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        targetScale = baseScale;
    }
}
