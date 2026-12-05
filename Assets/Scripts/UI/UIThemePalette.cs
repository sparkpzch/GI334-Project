using UnityEngine;

public static class UIThemePalette
{
    // Crown & Compass Art Bible Palette
    public static readonly Color DeepTeal = new Color32(11, 31, 40, 245);
    public static readonly Color PanelSurface = new Color32(16, 42, 54, 242);
    public static readonly Color PanelCard = new Color32(23, 56, 70, 238);
    public static readonly Color BrushedGold = new Color32(217, 180, 110, 255);
    public static readonly Color WarmGoldDark = new Color32(148, 115, 58, 255);
    public static readonly Color Parchment = new Color32(242, 234, 215, 255);
    public static readonly Color ParchmentMuted = new Color32(196, 186, 164, 255);
    public static readonly Color InkDark = new Color32(26, 22, 16, 255);
    public static readonly Color OverlayDim = new Color32(6, 14, 18, 195);

    // Semantic Status Colors (Feedback #2)
    public static readonly Color StatusGreen = new Color32(76, 175, 80, 255);
    public static readonly Color StatusAmber = new Color32(240, 180, 41, 255);
    public static readonly Color StatusRed = new Color32(224, 82, 82, 255);
    public static readonly Color StatusInfo = new Color32(100, 181, 246, 255);

    public static Color ForSeverity(AlertSeverity severity)
    {
        switch (severity)
        {
            case AlertSeverity.Success: return StatusGreen;
            case AlertSeverity.Warning: return StatusAmber;
            case AlertSeverity.Error:   return StatusRed;
            default:                    return StatusInfo;
        }
    }

    public static string HexForSeverity(AlertSeverity severity)
    {
        switch (severity)
        {
            case AlertSeverity.Success: return "#5FD18B";
            case AlertSeverity.Warning: return "#F0B429";
            case AlertSeverity.Error:   return "#E05252";
            default:                    return "#64B5F6";
        }
    }

    public static Canvas FindMainOverlayCanvas()
    {
        if (UIManager.instance != null && UIManager.instance.TownPanel != null)
        {
            var c = UIManager.instance.TownPanel.GetComponentInParent<Canvas>(true);
            if (c != null) return c.rootCanvas;
        }

        var all = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        // Prefer an active ScreenSpaceOverlay root canvas WITH a GraphicRaycaster (never the SceneTransitionController curtain)
        foreach (var c in all)
        {
            if (c != null && c.isRootCanvas && c.isActiveAndEnabled &&
                c.renderMode == RenderMode.ScreenSpaceOverlay &&
                c.GetComponent<SceneTransitionController>() == null &&
                c.GetComponent<UnityEngine.UI.GraphicRaycaster>() != null)
                return c;
        }
        foreach (var c in all)
        {
            if (c != null && c.isRootCanvas &&
                c.GetComponent<SceneTransitionController>() == null &&
                c.renderMode != RenderMode.WorldSpace &&
                c.GetComponent<UnityEngine.UI.GraphicRaycaster>() != null)
                return c;
        }
        foreach (var c in all)
        {
            if (c != null && c.isRootCanvas && c.GetComponent<SceneTransitionController>() == null)
                return c;
        }
        return all.Length > 0 ? all[0] : null;
    }
}
