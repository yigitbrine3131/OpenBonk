using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.UI;

public sealed class OpenBonkLauncher : MonoBehaviour
{
#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern void OpenBonkPresentZipPicker(string destination, string unityObject, string callback);
#endif

    private const string ImportedArchiveName = "user-game-archive.zip";
    private const string PrefTargetFps = "OpenBonk.TargetFps";
    private const string PrefQualityTier = "OpenBonk.QualityTier";
    private const string PrefTouchPreset = "OpenBonk.TouchPreset";
    private const string PrefTouchScale = "OpenBonk.TouchScale";
    private const string PrefPerformanceOverlay = "OpenBonk.PerformanceOverlay";

    private Canvas canvas;
    private Font uiFont;
    private Text status;
    private Text fpsLabel;
    private Text qualityLabel;
    private Text touchPresetLabel;
    private Text touchScaleLabel;
    private Text overlayLabel;
    private bool performanceOverlay;
    private bool busy;

    private GameObject tabHome;
    private GameObject tabGraphics;
    private GameObject tabControls;
    private GameObject tabSteam;

    private int targetFps = 60;
    private int qualityTier = 1; // 0=Performans, 1=Dengeli, 2=Yuksek
    private int touchPreset = 0; // 0=Varsayilan, 1=Genis, 2=Kompakt
    private float touchScale = 1.0f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (FindObjectOfType<OpenBonkLauncher>() != null) return;
        var root = new GameObject("OpenBonkLauncher");
        DontDestroyOnLoad(root);
        root.AddComponent<OpenBonkLauncher>();
    }

    private void Awake()
    {
        LoadPreferences();
        ApplyPerformanceSettings();
        Time.timeScale = 0f;
        uiFont = ResolveBuiltinFont();
        BuildUI();
        ShowTab(tabHome);
    }

    private static Font ResolveBuiltinFont()
    {
        Font f = null;
        try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
        if (f == null)
        {
            try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }
        }
        return f;
    }

    private void LoadPreferences()
    {
        targetFps = PlayerPrefs.GetInt(PrefTargetFps, 60);
        if (targetFps != 30 && targetFps != 60) targetFps = 60;
        qualityTier = Mathf.Clamp(PlayerPrefs.GetInt(PrefQualityTier, 1), 0, 2);
        touchPreset = Mathf.Clamp(PlayerPrefs.GetInt(PrefTouchPreset, 0), 0, 2);
        touchScale = Mathf.Clamp(PlayerPrefs.GetFloat(PrefTouchScale, 1.0f), 0.75f, 1.35f);
        performanceOverlay = PlayerPrefs.GetInt(PrefPerformanceOverlay, 0) == 1;
    }

    private void SavePreferences()
    {
        PlayerPrefs.SetInt(PrefTargetFps, targetFps);
        PlayerPrefs.SetInt(PrefQualityTier, qualityTier);
        PlayerPrefs.SetInt(PrefTouchPreset, touchPreset);
        PlayerPrefs.SetFloat(PrefTouchScale, touchScale);
        PlayerPrefs.Save();
    }

    private void ApplyPerformanceSettings()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = targetFps;
#if UNITY_IOS && !UNITY_EDITOR
        IOSControllerBridge.SetDesiredTargetFps(targetFps);
#endif
        int maxLevel = Math.Max(0, QualitySettings.names.Length - 1);
        int level = qualityTier == 0 ? 0 : (qualityTier == 1 ? Math.Min(1, maxLevel) : maxLevel);
        if (QualitySettings.names.Length > 0)
            QualitySettings.SetQualityLevel(level, true);
    }

    private void BuildUI()
    {
        var root = new GameObject("OpenBonkLauncherCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(844, 390);
        scaler.matchWidthOrHeight = 0.5f;

        var bg = MakePanel(root.transform, "Background", new Color(0.055f, 0.035f, 0.022f, 1f));
        Stretch(bg.rectTransform);

        // Header bar
        var header = MakePanel(bg.transform, "Header", new Color(0.12f, 0.072f, 0.038f, 1f));
        Place(header.rectTransform, new Vector2(0f, 0.84f), new Vector2(1f, 1f));
        var title = MakeText(header.transform, "MEGABONK  •  iOS LAUNCHER", 20, FontStyle.Bold, new Color(0.90f, 0.62f, 0.30f, 1f));
        title.alignment = TextAnchor.MiddleLeft;
        Place(title.rectTransform, new Vector2(0.03f, 0f), new Vector2(0.65f, 1f));

        var version = MakeText(header.transform, "v" + Application.version + "  |  " + SystemInfo.systemMemorySize + " MB RAM", 11, FontStyle.Normal, new Color(0.78f, 0.69f, 0.55f, 1f));
        version.alignment = TextAnchor.MiddleRight;
        Place(version.rectTransform, new Vector2(0.65f, 0f), new Vector2(0.97f, 1f));

        // Left navigation sidebar
        var nav = MakePanel(bg.transform, "Nav", new Color(0.075f, 0.045f, 0.026f, 1f));
        Place(nav.rectTransform, new Vector2(0f, 0f), new Vector2(0.22f, 0.84f));

        AddButton(nav.transform, "ANA MENÜ", new Vector2(0.08f, 0.77f), new Vector2(0.92f, 0.91f), new Color(0.25f, 0.15f, 0.085f, 1f), () => ShowTab(tabHome));
        AddButton(nav.transform, "GRAFİK & FPS", new Vector2(0.08f, 0.59f), new Vector2(0.92f, 0.73f), new Color(0.25f, 0.15f, 0.085f, 1f), () => ShowTab(tabGraphics));
        AddButton(nav.transform, "KONTROLLER", new Vector2(0.08f, 0.41f), new Vector2(0.92f, 0.55f), new Color(0.25f, 0.15f, 0.085f, 1f), () => ShowTab(tabControls));
        AddButton(nav.transform, "STEAM", new Vector2(0.08f, 0.23f), new Vector2(0.92f, 0.37f), new Color(0.25f, 0.15f, 0.085f, 1f), () => ShowTab(tabSteam));
        AddButton(nav.transform, "OYUNA BAŞLA", new Vector2(0.08f, 0.04f), new Vector2(0.92f, 0.19f), new Color(0.90f, 0.36f, 0.12f, 1f), ContinueToGame);

        // Content area
        var content = MakePanel(bg.transform, "Content", new Color(0.055f, 0.035f, 0.022f, 1f));
        Place(content.rectTransform, new Vector2(0.22f, 0f), new Vector2(1f, 0.84f));

        tabHome = BuildHomeTab(content.transform);
        tabGraphics = BuildGraphicsTab(content.transform);
        tabControls = BuildControlsTab(content.transform);
        tabSteam = BuildSteamTab(content.transform);

        ValidateArchive();
    }

    private GameObject BuildHomeTab(Transform parent)
    {
        var panel = MakePanel(parent, "TabHome", Color.clear);
        Stretch(panel.rectTransform);

        var infoCard = MakePanel(panel.transform, "StatusCard", new Color(0.105f, 0.065f, 0.036f, 1f));
        Place(infoCard.rectTransform, new Vector2(0.04f, 0.42f), new Vector2(0.96f, 0.90f));
        status = MakeText(infoCard.transform, "Oyun verisi kontrol ediliyor…", 14, FontStyle.Normal, Color.white);
        status.alignment = TextAnchor.MiddleCenter;
        Place(status.rectTransform, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f));

        AddButton(panel.transform, "OYUN DOSYASI EKLE (ZIP)", new Vector2(0.04f, 0.20f), new Vector2(0.48f, 0.36f), new Color(0.18f, 0.44f, 0.56f, 1f), PickArchive);
        AddButton(panel.transform, "DOSYAYI KONTROL ET", new Vector2(0.52f, 0.20f), new Vector2(0.96f, 0.36f), new Color(0.18f, 0.44f, 0.56f, 1f), ValidateArchive);

        var tip = MakeText(panel.transform, "Metal GPU • ARM64 • Hedef: Kararlı 60 FPS (iPhone 12 / A14 Bionic)", 11, FontStyle.Normal, new Color(0.68f, 0.76f, 0.82f, 1f));
        Place(tip.rectTransform, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.15f));
        return panel.gameObject;
    }

    private GameObject BuildGraphicsTab(Transform parent)
    {
        var panel = MakePanel(parent, "TabGraphics", Color.clear);
        Stretch(panel.rectTransform);

        var card = MakePanel(panel.transform, "GraphicsCard", new Color(0.105f, 0.065f, 0.036f, 1f));
        Place(card.rectTransform, new Vector2(0.04f, 0.12f), new Vector2(0.96f, 0.90f));

        fpsLabel = MakeText(card.transform, "Hedef FPS: " + targetFps + " FPS", 15, FontStyle.Bold, new Color(0.90f, 0.62f, 0.30f, 1f));
        Place(fpsLabel.rectTransform, new Vector2(0.05f, 0.72f), new Vector2(0.95f, 0.88f));

        AddButton(card.transform, "30 FPS (Pil Tasarrufu)", new Vector2(0.05f, 0.52f), new Vector2(0.34f, 0.68f), new Color(0.27f, 0.17f, 0.095f, 1f), () => SetTargetFps(30));
        AddButton(card.transform, "60 FPS (Önerilen)", new Vector2(0.36f, 0.52f), new Vector2(0.64f, 0.68f), new Color(0.90f, 0.36f, 0.12f, 1f), () => SetTargetFps(60));
        AddButton(card.transform, "60 FPS (iPhone 12)", new Vector2(0.66f, 0.52f), new Vector2(0.95f, 0.68f), new Color(0.27f, 0.17f, 0.095f, 1f), () => SetTargetFps(60));

        qualityLabel = MakeText(card.transform, "Grafik Kalitesi: " + QualityTierName(qualityTier), 15, FontStyle.Bold, new Color(0.90f, 0.62f, 0.30f, 1f));
        Place(qualityLabel.rectTransform, new Vector2(0.05f, 0.31f), new Vector2(0.95f, 0.47f));

        AddButton(card.transform, "PERFORMANS", new Vector2(0.05f, 0.11f), new Vector2(0.34f, 0.27f), new Color(0.27f, 0.17f, 0.095f, 1f), () => SetQualityTier(0));
        AddButton(card.transform, "DENGELİ", new Vector2(0.36f, 0.11f), new Vector2(0.64f, 0.27f), new Color(0.27f, 0.17f, 0.095f, 1f), () => SetQualityTier(1));
        AddButton(card.transform, "YÜKSEK", new Vector2(0.66f, 0.11f), new Vector2(0.95f, 0.27f), new Color(0.27f, 0.17f, 0.095f, 1f), () => SetQualityTier(2));

        overlayLabel = MakeText(card.transform, PerformanceOverlayText(), 12, FontStyle.Bold, new Color(1f, .82f, .55f, 1f));
        Place(overlayLabel.rectTransform, new Vector2(0.05f, 0.01f), new Vector2(0.66f, 0.10f));
        AddButton(card.transform, "PERFORMANS GÖSTERGESİ", new Vector2(0.68f, 0.01f), new Vector2(0.95f, 0.10f), new Color(.30f, .19f, .11f, 1f), TogglePerformanceOverlay);

        return panel.gameObject;
    }

    private GameObject BuildControlsTab(Transform parent)
    {
        var panel = MakePanel(parent, "TabControls", Color.clear);
        Stretch(panel.rectTransform);

        var card = MakePanel(panel.transform, "ControlsCard", new Color(0.105f, 0.065f, 0.036f, 1f));
        Place(card.rectTransform, new Vector2(0.04f, 0.12f), new Vector2(0.96f, 0.90f));

        touchPresetLabel = MakeText(card.transform, "Düzen Tercihi: " + TouchPresetName(touchPreset), 15, FontStyle.Bold, new Color(0.90f, 0.62f, 0.30f, 1f));
        Place(touchPresetLabel.rectTransform, new Vector2(0.05f, 0.72f), new Vector2(0.95f, 0.88f));

        AddButton(card.transform, "VARSAYILAN", new Vector2(0.05f, 0.52f), new Vector2(0.34f, 0.68f), new Color(0.27f, 0.17f, 0.095f, 1f), () => SetTouchPreset(0));
        AddButton(card.transform, "GENİŞ", new Vector2(0.36f, 0.52f), new Vector2(0.64f, 0.68f), new Color(0.27f, 0.17f, 0.095f, 1f), () => SetTouchPreset(1));
        AddButton(card.transform, "KOMPAKT", new Vector2(0.66f, 0.52f), new Vector2(0.95f, 0.68f), new Color(0.27f, 0.17f, 0.095f, 1f), () => SetTouchPreset(2));

        touchScaleLabel = MakeText(card.transform, "Ölçek Tercihi: " + Mathf.RoundToInt(touchScale * 100f) + "%", 15, FontStyle.Bold, Color.white);
        Place(touchScaleLabel.rectTransform, new Vector2(0.05f, 0.31f), new Vector2(0.95f, 0.47f));

        AddButton(card.transform, "KÜÇÜLT (-10%)", new Vector2(0.10f, 0.11f), new Vector2(0.46f, 0.27f), new Color(0.27f, 0.17f, 0.095f, 1f), () => AdjustTouchScale(-0.10f));
        AddButton(card.transform, "BÜYÜT (+10%)", new Vector2(0.54f, 0.11f), new Vector2(0.90f, 0.27f), new Color(0.27f, 0.17f, 0.095f, 1f), () => AdjustTouchScale(0.10f));

        return panel.gameObject;
    }

    private GameObject BuildSteamTab(Transform parent)
    {
        var panel = MakePanel(parent, "TabSteam", Color.clear);
        Stretch(panel.rectTransform);

        var card = MakePanel(panel.transform, "SteamCard", new Color(0.105f, 0.065f, 0.036f, 1f));
        Place(card.rectTransform, new Vector2(0.04f, 0.12f), new Vector2(0.96f, 0.90f));

        var heading = MakeText(card.transform, "STEAM HESABI VE LİDERLİK TABLOSU", 16, FontStyle.Bold, new Color(0.90f, 0.62f, 0.30f, 1f));
        Place(heading.rectTransform, new Vector2(0.05f, 0.72f), new Vector2(0.95f, 0.88f));

        var body = MakeText(
            card.transform,
            "Durum: Steam istemcisi iOS ortamında bulunmadığı için doğrudan Steamworks SDK bağlantısı kullanılamaz.\n\n" +
            "• Güvenlik gereği IPA içerisine Steam Web API anahtarı veya gizli token gömülmemiştir.\n" +
            "• Gerçek Megabonk liderlik tablosuna erişim doğrulanana kadar sahte sıralama gösterilmez.\n" +
            "• Yerel kayıtlar ve başarımlar yalnızca cihaz üzerinde saklanır.",
            12,
            FontStyle.Normal,
            new Color(0.84f, 0.88f, 0.92f, 1f));
        body.alignment = TextAnchor.MiddleLeft;
        Place(body.rectTransform, new Vector2(0.06f, 0.10f), new Vector2(0.94f, 0.70f));

        return panel.gameObject;
    }

    private void ShowTab(GameObject target)
    {
        if (tabHome != null) tabHome.SetActive(target == tabHome);
        if (tabGraphics != null) tabGraphics.SetActive(target == tabGraphics);
        if (tabControls != null) tabControls.SetActive(target == tabControls);
        if (tabSteam != null) tabSteam.SetActive(target == tabSteam);
    }

    private string PerformanceOverlayText() => "FPS / RAM / GPU: " + (performanceOverlay ? "AÇIK" : "KAPALI");

    private void TogglePerformanceOverlay()
    {
        performanceOverlay = !performanceOverlay;
        PlayerPrefs.SetInt(PrefPerformanceOverlay, performanceOverlay ? 1 : 0);
        PlayerPrefs.Save();
        if (overlayLabel != null) overlayLabel.text = PerformanceOverlayText();
    }

    private void SetTargetFps(int fps)
    {
        targetFps = fps;
        SavePreferences();
        ApplyPerformanceSettings();
        if (fpsLabel != null) fpsLabel.text = "Hedef FPS: " + targetFps + " FPS";
    }

    private void SetQualityTier(int tier)
    {
        qualityTier = Mathf.Clamp(tier, 0, 2);
        SavePreferences();
        ApplyPerformanceSettings();
        if (qualityLabel != null) qualityLabel.text = "Grafik Kalitesi: " + QualityTierName(qualityTier);
    }

    private void SetTouchPreset(int preset)
    {
        touchPreset = Mathf.Clamp(preset, 0, 2);
        SavePreferences();
        if (touchPresetLabel != null) touchPresetLabel.text = "Düzen Tercihi: " + TouchPresetName(touchPreset);
    }

    private void AdjustTouchScale(float delta)
    {
        touchScale = Mathf.Clamp(touchScale + delta, 0.75f, 1.35f);
        SavePreferences();
        if (touchScaleLabel != null) touchScaleLabel.text = "Ölçek Tercihi: " + Mathf.RoundToInt(touchScale * 100f) + "%";
    }

    private static string QualityTierName(int tier)
    {
        if (tier == 0) return "Performans";
        if (tier == 2) return "Yüksek";
        return "Dengeli";
    }

    private static string TouchPresetName(int preset)
    {
        if (preset == 1) return "Geniş";
        if (preset == 2) return "Kompakt";
        return "Varsayılan";
    }

    private void PickArchive()
    {
        if (busy) return;
#if UNITY_IOS && !UNITY_EDITOR
        string destination = Path.Combine(Application.persistentDataPath, ImportedArchiveName);
        status.text = "Dosya seçicisi açılıyor…";
        OpenBonkPresentZipPicker(destination, gameObject.name, nameof(OnZipPicked));
#else
        status.text = "Dosya seçimi yalnızca iOS cihazında kullanılabilir.";
#endif
    }

    public void OnZipPicked(string path)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            status.text = "Dosya seçimi iptal edildi.";
            return;
        }
        ValidateArchive();
    }

    private void ValidateArchive()
    {
        string path = Path.Combine(Application.persistentDataPath, ImportedArchiveName);
        if (!File.Exists(path))
        {
            status.text = "Oyun arşivi eklenmedi.\nOyunu mevcut gömülü verilerle başlatmak için OYUNA BAŞLA'ya dokun.";
            return;
        }
        try
        {
            using (var stream = File.OpenRead(path))
            {
                if (stream.Length < 4) throw new InvalidDataException("Arşiv çok küçük.");
                byte[] signature = new byte[4];
                stream.Read(signature, 0, signature.Length);
                if (signature[0] != 0x50 || signature[1] != 0x4B)
                    throw new InvalidDataException("Seçilen dosya geçerli bir ZIP arşivi değil.");
            }
            status.text = "ZIP arşivi alındı ve doğrulandı.\nAncak Windows/Steam oyun verisi iOS Unity uygulamasına doğrudan bağlanamaz; gömülü oyun verisiyle devam edebilirsin.";
        }
        catch (Exception ex)
        {
            status.text = "Arşiv kontrol hatası: " + ex.Message;
        }
    }

    private void ContinueToGame()
    {
        Time.timeScale = 1f;
        if (canvas != null) Destroy(canvas.gameObject);
        Destroy(this);
    }

    private static Image MakePanel(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.color = color;
        return image;
    }

    private Text MakeText(Transform parent, string value, int size, FontStyle style, Color color)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var text = go.GetComponent<Text>();
        text.text = value;
        if (uiFont != null) text.font = uiFont;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    private void AddButton(Transform parent, string label, Vector2 min, Vector2 max, Color color, Action action)
    {
        var image = MakePanel(parent, label, color);
        Place(image.rectTransform, min, max);
        var button = image.gameObject.AddComponent<Button>();
        button.onClick.AddListener(() => action());
        var text = MakeText(image.transform, label, 12, FontStyle.Bold, Color.white);
        Stretch(text.rectTransform);
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void Place(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
