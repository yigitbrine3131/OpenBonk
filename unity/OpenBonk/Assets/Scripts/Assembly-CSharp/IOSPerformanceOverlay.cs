#if UNITY_IOS && !UNITY_EDITOR
using System;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

/// <summary>
/// Lightweight, opt-in performance HUD. Sampling is throttled and all display
/// text is prepared off the IMGUI render callback to avoid per-frame churn.
/// </summary>
internal sealed class IOSPerformanceOverlay : MonoBehaviour
{
    private static IOSPerformanceOverlay instance;
    private static readonly Color panelColor = new Color(0.035f, 0.055f, 0.075f, 0.78f);
    private static readonly Color textColor = new Color(0.88f, 0.95f, 1f, 1f);
    private GUIStyle panelStyle;
    private GUIStyle labelStyle;
    private float sampleTime;
    private int sampleFrames;
    private float fps;
    private string displayText = "OPENBONK  |  PERF";
    private bool enabledBySetting;
    private float nextSettingCheck;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        if (instance != null) return;
        var root = new GameObject("OpenBonk iOS performance overlay");
        DontDestroyOnLoad(root);
        instance = root.AddComponent<IOSPerformanceOverlay>();
    }

    internal static void Refresh()
    {
        if (instance != null) instance.ReadSetting(true);
    }

    private void OnEnable()
    {
        Application.lowMemory += OnLowMemory;
        ReadSetting(true);
        sampleTime = Time.realtimeSinceStartup;
    }

    private void OnDisable()
    {
        Application.lowMemory -= OnLowMemory;
    }

    private void ReadSetting(bool force)
    {
        if (!force && Time.realtimeSinceStartup < nextSettingCheck) return;
        nextSettingCheck = Time.realtimeSinceStartup + 1f;
        try
        {
            var config = SaveManager.Instance != null ? SaveManager.Instance.config : null;
            enabledBySetting = config != null && config.cfVisualsSettings != null &&
                               config.cfVisualsSettings.performance_overlay != 0;
        }
        catch { enabledBySetting = false; }
    }

    private void Update()
    {
        ReadSetting(false);
        if (!enabledBySetting) return;

        sampleFrames++;
        float now = Time.realtimeSinceStartup;
        float elapsed = now - sampleTime;
        if (elapsed < 0.5f) return;

        fps = sampleFrames / Mathf.Max(0.001f, elapsed);
        sampleFrames = 0;
        sampleTime = now;

        long allocated = Profiler.GetTotalAllocatedMemoryLong();
        long reserved = Profiler.GetTotalReservedMemoryLong();
        long mono = Profiler.GetMonoUsedSizeLong();
        displayText = "OPENBONK  /  PERFORMANCE\n" +
            "FPS     " + fps.ToString("F0") + "\n" +
            "RAM     " + (allocated / 1048576f).ToString("F0") + " MB\n" +
            "RESERVED " + (reserved / 1048576f).ToString("F0") + " MB\n" +
            "MONO    " + (mono / 1048576f).ToString("F0") + " MB";
    }

    private void OnLowMemory()
    {
        Debug.LogWarning("OpenBonk iOS low-memory warning. Allocated=" +
            (Profiler.GetTotalAllocatedMemoryLong() / 1048576f).ToString("F0") + " MB; reserved=" +
            (Profiler.GetTotalReservedMemoryLong() / 1048576f).ToString("F0") + " MB");
        // Run cleanup only after iOS explicitly signals memory pressure.
        Resources.UnloadUnusedAssets();
        GC.Collect();
    }

    private void OnGUI()
    {
        if (!enabledBySetting || !IsGameplayScene()) return;
        if (panelStyle == null)
        {
            panelStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.UpperLeft,
                padding = new RectOffset(12, 12, 9, 9),
                fontSize = Mathf.Clamp(Screen.height / 62, 12, 19)
            };
            panelStyle.normal.textColor = textColor;
            panelStyle.normal.background = MakePanelTexture();
            labelStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.UpperLeft,
                fontSize = panelStyle.fontSize,
                richText = false,
                wordWrap = false
            };
            labelStyle.normal.textColor = textColor;
        }
        float width = Mathf.Clamp(Screen.width * 0.24f, 185f, 270f);
        float height = Mathf.Clamp(Screen.height * 0.21f, 118f, 158f);
        Rect rect = new Rect(Screen.width - width - 14f, 14f, width, height);
        GUI.color = panelColor;
        GUI.Box(rect, GUIContent.none, panelStyle);
        GUI.color = Color.white;
        rect.x += 11f;
        rect.y += 8f;
        rect.width -= 22f;
        rect.height -= 16f;
        GUI.Label(rect, displayText, labelStyle);
    }

    private static bool IsGameplayScene()
    {
        string scene = SceneManager.GetActiveScene().name;
        return scene == "GeneratedMap" || scene == "FinalBossMap";
    }

    private static Texture2D MakePanelTexture()
    {
        var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
        {
            name = "OpenBonk performance panel",
            hideFlags = HideFlags.HideAndDontSave
        };
        texture.SetPixel(0, 0, panelColor);
        texture.Apply(false, true);
        return texture;
    }
}
#else
internal static class IOSPerformanceOverlay
{
    internal static void Refresh() { }
}
#endif
