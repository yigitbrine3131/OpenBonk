#if UNITY_IOS && !UNITY_EDITOR
using UnityEngine;
using UnityEngine.Profiling;

/// <summary>
/// Small opt-in diagnostics overlay. Disabled by default and controlled from
/// the launcher's Graphics & FPS tab. It reports managed Unity allocation and
/// the device's reported GPU memory capacity (not live GPU usage).
/// </summary>
internal sealed class IOSPerformanceOverlay : MonoBehaviour
{
    private const string PreferenceKey = "OpenBonk.PerformanceOverlay";
    private float fps;
    private float elapsed;
    private int frames;
    private string cachedText = "";
    private GUIStyle boxStyle;
    private GUIStyle labelStyle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        var root = new GameObject("OpenBonk iOS performance overlay");
        DontDestroyOnLoad(root);
        root.AddComponent<IOSPerformanceOverlay>();
    }

    private void Update()
    {
        if (PlayerPrefs.GetInt(PreferenceKey, 0) != 1)
        {
            elapsed = 0f;
            frames = 0;
            return;
        }

        frames++;
        elapsed += Time.unscaledDeltaTime;
        if (elapsed < .5f) return;

        fps = elapsed > 0f ? frames / elapsed : 0f;
        long allocatedMb = Profiler.GetTotalAllocatedMemoryLong() / (1024L * 1024L);
        long reservedMb = Profiler.GetTotalReservedMemoryLong() / (1024L * 1024L);
        int gpuCapacityMb = SystemInfo.graphicsMemorySize;
        cachedText = $"FPS  {fps:0}\nRAM  {allocatedMb} MB allocated / {reservedMb} MB reserved\nGPU  {gpuCapacityMb} MB reported capacity";
        elapsed = 0f;
        frames = 0;
    }

    private void OnGUI()
    {
        if (PlayerPrefs.GetInt(PreferenceKey, 0) != 1 || string.IsNullOrEmpty(cachedText)) return;
        if (boxStyle == null)
        {
            boxStyle = new GUIStyle(GUI.skin.box);
            boxStyle.alignment = TextAnchor.UpperLeft;
            boxStyle.normal.textColor = new Color(1f, .84f, .62f, 1f);
            boxStyle.fontSize = Mathf.Clamp(Screen.height / 58, 11, 18);
            boxStyle.padding = new RectOffset(10, 10, 8, 8);
            labelStyle = new GUIStyle(boxStyle);
        }
        float width = Mathf.Min(Screen.width * .48f, 360f);
        float height = Mathf.Clamp(Screen.height * .16f, 64f, 92f);
        float x = Screen.safeArea.xMax - width - 10f;
        float y = Screen.safeArea.yMax - height - 10f;
        GUI.Box(new Rect(x, y, width, height), cachedText, boxStyle);
    }
}
#endif
