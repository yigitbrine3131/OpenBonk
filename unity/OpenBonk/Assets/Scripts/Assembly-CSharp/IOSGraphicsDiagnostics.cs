#if UNITY_IOS && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Captures the actual iOS runtime shadow configuration without changing it.
/// This is intentionally diagnostic-only: it must not mask a rendering bug
/// by forcing quality or light settings before the cause is known.
/// </summary>
internal sealed class IOSGraphicsDiagnostics : MonoBehaviour
{
    private static IOSGraphicsDiagnostics instance;
    private const string LogFileName = "openbonk-ios-graphics-diagnostics.txt";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        if (instance != null) return;
        var root = new GameObject("OpenBonk iOS graphics diagnostics");
        DontDestroyOnLoad(root);
        instance = root.AddComponent<IOSGraphicsDiagnostics>();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StopAllCoroutines();
        StartCoroutine(CaptureAfterSceneLoad(scene.name));
    }

    private IEnumerator CaptureAfterSceneLoad(string sceneName)
    {
        yield return null;
        yield return new WaitForSecondsRealtime(1.5f);
        Capture(sceneName);
    }

    private static void Add(StringBuilder output, string key, object value)
    {
        output.Append(key).Append('=').Append(value ?? "null").Append('\n');
    }

    private static void Capture(string sceneName)
    {
        var output = new StringBuilder(8192);
        output.AppendLine("=== OpenBonk iOS graphics diagnostic ===");
        Add(output, "utc", DateTime.UtcNow.ToString("O"));
        Add(output, "scene", sceneName);
        Add(output, "unity", Application.unityVersion);
        Add(output, "ios", SystemInfo.operatingSystem);
        Add(output, "device", SystemInfo.deviceModel);
        Add(output, "gpu", SystemInfo.graphicsDeviceName);
        Add(output, "graphicsApi", SystemInfo.graphicsDeviceType);
        Add(output, "graphicsVersion", SystemInfo.graphicsDeviceVersion);
        Add(output, "supportsShadows", SystemInfo.supportsShadows);
        Add(output, "graphicsMemoryMB", SystemInfo.graphicsMemorySize);
        Add(output, "systemMemoryMB", SystemInfo.systemMemorySize);

        int qualityIndex = QualitySettings.GetQualityLevel();
        string[] qualityNames = QualitySettings.names;
        Add(output, "qualityIndex", qualityIndex);
        Add(output, "qualityName", qualityIndex >= 0 && qualityIndex < qualityNames.Length
            ? qualityNames[qualityIndex] : "unknown");
        Add(output, "qualityShadows", QualitySettings.shadows);
        Add(output, "shadowDistance", QualitySettings.shadowDistance);
        Add(output, "shadowResolution", QualitySettings.shadowResolution);
        Add(output, "shadowCascades", QualitySettings.shadowCascades);
        Add(output, "antiAliasing", QualitySettings.antiAliasing);
        Add(output, "vSyncCount", QualitySettings.vSyncCount);
        Add(output, "pixelLightCount", QualitySettings.pixelLightCount);
        Add(output, "lodBias", QualitySettings.lodBias);
        Add(output, "maximumLODLevel", QualitySettings.maximumLODLevel);
        Add(output, "renderPipeline", GraphicsSettings.currentRenderPipeline == null
            ? "Built-in" : GraphicsSettings.currentRenderPipeline.GetType().FullName);

        Light[] lights = FindObjectsOfType<Light>(true);
        int directionalLights = 0;
        for (int i = 0; i < lights.Length; i++)
        {
            Light light = lights[i];
            if (light == null) continue;
            if (light.type == LightType.Directional) directionalLights++;
            output.Append("light[").Append(i).Append("] ")
                .Append("name=").Append(light.name)
                .Append(" type=").Append(light.type)
                .Append(" enabled=").Append(light.enabled)
                .Append(" active=").Append(light.gameObject.activeInHierarchy)
                .Append(" shadows=").Append(light.shadows)
                .Append(" strength=").Append(light.shadowStrength.ToString("F2"))
                .Append(" cullingMask=").Append(light.cullingMask)
                .Append('\n');
        }
        Add(output, "lightCount", lights.Length);
        Add(output, "directionalLightCount", directionalLights);

        Camera[] cameras = FindObjectsOfType<Camera>(true);
        for (int i = 0; i < cameras.Length; i++)
        {
            Camera camera = cameras[i];
            if (camera == null) continue;
            output.Append("camera[").Append(i).Append("] ")
                .Append("name=").Append(camera.name)
                .Append(" enabled=").Append(camera.enabled)
                .Append(" active=").Append(camera.gameObject.activeInHierarchy)
                .Append(" renderingPath=").Append(camera.actualRenderingPath)
                .Append(" farClip=").Append(camera.farClipPlane.ToString("F1"))
                .Append(" allowHDR=").Append(camera.allowHDR)
                .Append(" allowMSAA=").Append(camera.allowMSAA)
                .Append('\n');
        }
        Add(output, "cameraCount", cameras.Length);

        Renderer[] renderers = FindObjectsOfType<Renderer>(true);
        int casts = 0, disabledCasting = 0, receives = 0, disabledReceiving = 0;
        int sampleCount = 0;
        foreach (Renderer renderer in renderers)
        {
            if (renderer == null) continue;
            if (renderer.shadowCastingMode == ShadowCastingMode.Off) disabledCasting++;
            else casts++;
            if (renderer.receiveShadows) receives++;
            else disabledReceiving++;
            if (sampleCount++ < 12)
            {
                output.Append("renderer[").Append(sampleCount - 1).Append("] ")
                    .Append("name=").Append(renderer.name)
                    .Append(" enabled=").Append(renderer.enabled)
                    .Append(" casts=").Append(renderer.shadowCastingMode)
                    .Append(" receives=").Append(renderer.receiveShadows)
                    .Append(" shader=").Append(renderer.sharedMaterial != null &&
                        renderer.sharedMaterial.shader != null
                            ? renderer.sharedMaterial.shader.name : "none")
                    .Append('\n');
            }
        }
        Add(output, "rendererCount", renderers.Length);
        Add(output, "rendererCastingEnabled", casts);
        Add(output, "rendererCastingDisabled", disabledCasting);
        Add(output, "rendererReceivingEnabled", receives);
        Add(output, "rendererReceivingDisabled", disabledReceiving);

        string report = output.ToString();
        Debug.Log(report);
        try
        {
            string path = Path.Combine(Application.persistentDataPath, LogFileName);
            File.AppendAllText(path, report + Environment.NewLine, Encoding.UTF8);
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Could not persist iOS graphics diagnostics: " + exception.Message);
        }
    }
}
#endif
