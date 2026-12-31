using TMPro;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.UI;

// Opt-in iOS diagnostics. Samples are throttled and the overlay never receives input.
internal sealed class IOSPerformanceHud : MonoBehaviour
{
    private static bool enabledBySetting;
    private GameObject canvasObject;
    private RectTransform safeAreaRect;
    private TextMeshProUGUI label;
    private Rect lastSafeArea;
    private int lastWidth;
    private int lastHeight;
    private float nextRefresh;
    private float smoothedFps;

    internal static bool Enabled => enabledBySetting;

    internal static void SetEnabled(bool enabled)
    {
        enabledBySetting = enabled;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
#if UNITY_IOS && !UNITY_EDITOR
        var root = new GameObject("OpenBonk iOS performance overlay");
        DontDestroyOnLoad(root);
        root.AddComponent<IOSPerformanceHud>();
#endif
    }

    private void Update()
    {
#if !UNITY_IOS || UNITY_EDITOR
        return;
#else
        bool visible = enabledBySetting && GameManager.Instance != null &&
            GameManager.Instance.IsPlaying() && MyPlayer.Instance != null &&
            MyPlayer.Instance.inventory != null && !MyPlayer.Instance.IsDead();

        if (visible && canvasObject == null) Build();
        if (canvasObject == null) return;
        if (canvasObject.activeSelf != visible) canvasObject.SetActive(visible);
        if (!visible) return;

        float dt = Time.unscaledDeltaTime;
        if (dt > 0.0001f)
        {
            float instantFps = 1f / dt;
            smoothedFps = smoothedFps <= 0f ? instantFps : Mathf.Lerp(smoothedFps, instantFps, 1f - Mathf.Exp(-dt * 2.5f));
        }

        if (Screen.safeArea != lastSafeArea || Screen.width != lastWidth || Screen.height != lastHeight)
            ApplySafeArea();

        if (Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + .5f;

        // Unity allocator totals only; these are not the complete iOS process resident-memory figures.
        long allocated = Profiler.GetTotalAllocatedMemoryLong();
        long reserved = Profiler.GetTotalReservedMemoryLong();
        long mono = Profiler.GetMonoUsedSizeLong();
        string locale = UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale?.Identifier.Code ?? "en";
        bool turkish = locale.StartsWith("tr", System.StringComparison.OrdinalIgnoreCase);
        bool spanish = locale.StartsWith("es", System.StringComparison.OrdinalIgnoreCase);
        string ram = turkish ? "Bellek" : spanish ? "Memoria" : "Unity RAM";
        string managed = turkish ? "Yönetilen" : spanish ? "Administrada" : "Managed";
        label.text = "FPS  " + smoothedFps.ToString("F0") + "\n" +
            ram + "  " + ToMb(allocated) + " / " + ToMb(reserved) + " MB\n" +
            managed + "  " + ToMb(mono) + " MB";
#endif
    }

#if UNITY_IOS && !UNITY_EDITOR
    private static string ToMb(long bytes)
    {
        return (bytes / (1024.0 * 1024.0)).ToString("F0");
    }

    private void ApplySafeArea()
    {
        if (Screen.width <= 0 || Screen.height <= 0) return;
        lastSafeArea = Screen.safeArea;
        lastWidth = Screen.width;
        lastHeight = Screen.height;
        safeAreaRect.anchorMin = new Vector2(lastSafeArea.xMin / Screen.width, lastSafeArea.yMin / Screen.height);
        safeAreaRect.anchorMax = new Vector2(lastSafeArea.xMax / Screen.width, lastSafeArea.yMax / Screen.height);
        safeAreaRect.offsetMin = safeAreaRect.offsetMax = Vector2.zero;
    }

    private void Build()
    {
        canvasObject = new GameObject("Performance overlay canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30;

        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 1f;

        safeAreaRect = new GameObject("Safe area", typeof(RectTransform)).GetComponent<RectTransform>();
        safeAreaRect.SetParent(canvasObject.transform, false);
        ApplySafeArea();

        var panel = new GameObject("Performance panel", typeof(RectTransform), typeof(Image), typeof(Outline));
        panel.transform.SetParent(safeAreaRect, false);
        var rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-22f, -112f);
        rect.sizeDelta = new Vector2(340f, 116f);

        var image = panel.GetComponent<Image>();
        image.color = new Color(.16f, .095f, .052f, .88f);
        image.raycastTarget = false;
        var outline = panel.GetComponent<Outline>();
        outline.effectColor = new Color(.72f, .48f, .22f, .95f);
        outline.effectDistance = new Vector2(2f, -2f);
        outline.useGraphicAlpha = true;

        var textObject = new GameObject("Metrics", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(panel.transform, false);
        var textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(14f, 7f);
        textRect.offsetMax = new Vector2(-8f, -7f);

        label = textObject.GetComponent<TextMeshProUGUI>();
        label.font = TMP_Settings.defaultFontAsset;
        label.fontSize = 22f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.color = new Color(.96f, .88f, .70f, 1f);
        label.raycastTarget = false;
    }
#endif
}
