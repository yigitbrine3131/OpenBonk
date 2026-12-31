#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
using Assets.Scripts.Actors.Player;
using Assets.Scripts.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Localization.Settings;

// Passive, opt-in HUD. It never captures touch, focus, or controller navigation.
internal sealed class AndroidChestTrackerHud : MonoBehaviour
{
    private GameObject canvasObject;
    private RectTransform safeAreaRect;
    private TextMeshProUGUI label;
    private Rect lastSafeArea;
    private int lastScreenWidth;
    private int lastScreenHeight;
    private int revision = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        var root = new GameObject("OpenBonk chest tracker");
        DontDestroyOnLoad(root);
        root.AddComponent<AndroidChestTrackerHud>();
    }

    private void Update()
    {
        bool visible = OpenBonkChestTracker.Enabled && !MyTime.paused && OpenBonkChestTracker.Total > 0 &&
            GameManager.Instance != null && GameManager.Instance.IsPlaying() &&
            MyPlayer.Instance != null && MyPlayer.Instance.inventory != null &&
            MyPlayer.Instance.inventory.playerHealth != null && !MyPlayer.Instance.IsDead();

        if (visible && canvasObject == null) Build();
        if (canvasObject == null) return;

        if (canvasObject.activeSelf != visible) canvasObject.SetActive(visible);
        if (!visible) return;

        if (safeAreaRect != null &&
            (Screen.safeArea != lastSafeArea || Screen.width != lastScreenWidth || Screen.height != lastScreenHeight))
            ApplySafeArea();

        if (revision == OpenBonkChestTracker.Revision) return;
        revision = OpenBonkChestTracker.Revision;
        string locale = LocalizationSettings.SelectedLocale?.Identifier.Code ?? "en";
        string prefix = locale.StartsWith("tr", System.StringComparison.OrdinalIgnoreCase) ? "Sandık" :
            locale.StartsWith("es", System.StringComparison.OrdinalIgnoreCase) ? "Cofres" : "Chests";
        label.text = prefix + "  " + OpenBonkChestTracker.Unopened + " / " + OpenBonkChestTracker.Total;
    }

    private void ApplySafeArea()
    {
        if (Screen.width <= 0 || Screen.height <= 0) return;
        lastSafeArea = Screen.safeArea;
        lastScreenWidth = Screen.width;
        lastScreenHeight = Screen.height;
        safeAreaRect.anchorMin = new Vector2(lastSafeArea.xMin / Screen.width, lastSafeArea.yMin / Screen.height);
        safeAreaRect.anchorMax = new Vector2(lastSafeArea.xMax / Screen.width, lastSafeArea.yMax / Screen.height);
        safeAreaRect.offsetMin = safeAreaRect.offsetMax = Vector2.zero;
    }

    private void Build()
    {
        canvasObject = new GameObject("Chest tracker overlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;

        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 1f;

        safeAreaRect = new GameObject("Safe area", typeof(RectTransform)).GetComponent<RectTransform>();
        safeAreaRect.SetParent(canvasObject.transform, false);
        ApplySafeArea();

        var holder = new GameObject("Chest count", typeof(RectTransform), typeof(Image), typeof(Outline));
        holder.transform.SetParent(safeAreaRect, false);
        var rect = holder.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(22f, -108f);
        rect.sizeDelta = new Vector2(300f, 58f);

        var background = holder.GetComponent<Image>();
        background.color = new Color(.16f, .095f, .052f, .88f);
        background.raycastTarget = false;

        var outline = holder.GetComponent<Outline>();
        outline.effectColor = new Color(.72f, .48f, .22f, .95f);
        outline.effectDistance = new Vector2(2f, -2f);
        outline.useGraphicAlpha = true;

        var text = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        text.transform.SetParent(holder.transform, false);
        var textRect = text.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(16f, 2f);
        textRect.offsetMax = new Vector2(-8f, -2f);

        label = text.GetComponent<TextMeshProUGUI>();
        label.font = TMP_Settings.defaultFontAsset;
        label.fontSize = 26f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.color = new Color(.96f, .88f, .70f, 1f);
        label.raycastTarget = false;
    }
}
#endif
