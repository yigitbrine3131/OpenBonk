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
    private Canvas canvas;
    private Text status;
    private bool busy;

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
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
        Time.timeScale = 0f;
        BuildUI();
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
        scaler.referenceResolution = new Vector2(390, 844);
        scaler.matchWidthOrHeight = 0.5f;

        var bg = MakePanel(root.transform, "Background", new Color(0.035f, 0.055f, 0.075f, 1f));
        Stretch(bg.rectTransform);
        var title = MakeText(bg.transform, "MEGABONK", 34, FontStyle.Bold, new Color(0.25f, 0.88f, 0.82f, 1f));
        Place(title.rectTransform, new Vector2(0.08f, 0.72f), new Vector2(0.92f, 0.88f));
        var subtitle = MakeText(bg.transform, "iOS LAUNCHER", 14, FontStyle.Bold, Color.white);
        Place(subtitle.rectTransform, new Vector2(0.08f, 0.67f), new Vector2(0.92f, 0.73f));

        status = MakeText(bg.transform, "Oyun verisi kontrol ediliyor…", 15, FontStyle.Normal, Color.white);
        status.alignment = TextAnchor.MiddleCenter;
        Place(status.rectTransform, new Vector2(0.08f, 0.48f), new Vector2(0.92f, 0.64f));

        AddButton(bg.transform, "OYUN DOSYASI EKLE", new Vector2(0.1f, 0.36f), new Vector2(0.9f, 0.45f), PickArchive);
        AddButton(bg.transform, "DOSYAYI KONTROL ET", new Vector2(0.1f, 0.25f), new Vector2(0.9f, 0.34f), ValidateArchive);
        AddButton(bg.transform, "OYUNA DEVAM ET", new Vector2(0.1f, 0.1f), new Vector2(0.9f, 0.21f), ContinueToGame);
        var foot = MakeText(bg.transform, "Steam hesabı bağlantısı iOS sürümünde henüz etkin değil.", 11, FontStyle.Normal, new Color(0.72f, 0.76f, 0.8f, 1f));
        foot.alignment = TextAnchor.MiddleCenter;
        Place(foot.rectTransform, new Vector2(0.06f, 0.025f), new Vector2(0.94f, 0.085f));
        ValidateArchive();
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
            status.text = "Oyun arşivi eklenmedi. ZIP dosyanı Files üzerinden seç.";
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
            status.text = "ZIP arşivi alındı. Ancak Windows/Steam oyun verisi iOS Unity uygulamasına doğrudan takılamaz. Uyumluluk ve veri dönüştürme katmanı tamamlanmadan bu arşiv başlatılamaz.";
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

    private static Text MakeText(Transform parent, string value, int size, FontStyle style, Color color)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var text = go.GetComponent<Text>();
        text.text = value;
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    private static void AddButton(Transform parent, string label, Vector2 min, Vector2 max, Action action)
    {
        var image = MakePanel(parent, label, new Color(0.9f, 0.36f, 0.12f, 1f));
        Place(image.rectTransform, min, max);
        var button = image.gameObject.AddComponent<Button>();
        button.onClick.AddListener(() => action());
        var text = MakeText(image.transform, label, 15, FontStyle.Bold, Color.white);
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
