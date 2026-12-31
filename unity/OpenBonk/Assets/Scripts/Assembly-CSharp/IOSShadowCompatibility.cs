#if UNITY_IOS && !UNITY_EDITOR
using UnityEngine;
using UnityEngine.SceneManagement;

// Built-in-render-pipeline iOS compatibility for scenes whose primary
// directional light is present but has shadow casting disabled.
internal static class IOSShadowCompatibility
{
    private static bool installed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (installed) return;
        installed = true;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Apply();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Apply();
    }

    internal static void Apply()
    {
        if (!SystemInfo.supportsShadows || QualitySettings.shadows == UnityEngine.ShadowQuality.Disable)
            return;

        Light primary = RenderSettings.sun;
        if (primary == null || !primary.enabled || !primary.gameObject.activeInHierarchy ||
            primary.type != LightType.Directional)
        {
            primary = null;
            Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            float brightest = -1f;
            for (int i = 0; i < lights.Length; i++)
            {
                Light candidate = lights[i];
                if (candidate == null || !candidate.enabled || !candidate.gameObject.activeInHierarchy ||
                    candidate.type != LightType.Directional)
                    continue;
                float score = candidate.intensity;
                if (score > brightest)
                {
                    brightest = score;
                    primary = candidate;
                }
            }
        }

        if (primary == null || primary.shadows != LightShadows.None)
            return;

        int requestedQuality = QualitySettings.shadows == UnityEngine.ShadowQuality.All ? 2 : 1;
        primary.shadows = requestedQuality == 2 ? LightShadows.Soft : LightShadows.Hard;
        Debug.Log("OpenBonk iOS shadow compatibility enabled shadows on primary directional light: " +
            primary.name + ", mode=" + primary.shadows + ", distance=" + QualitySettings.shadowDistance);
    }
}
#endif
