#if UNITY_IOS && !UNITY_EDITOR
using UnityEngine;

// Prevents requesting an MSAA level that the active Metal render target cannot support.
internal static class IOSAntiAliasingCompatibility
{
    internal static int ResolveSamples(int requestedSamples, int supportedSamples)
    {
        if (requestedSamples < 2 || supportedSamples < 2) return 0;
        if (supportedSamples >= requestedSamples) return requestedSamples;
        if (requestedSamples >= 8 && supportedSamples >= 4) return 4;
        if (requestedSamples >= 4 && supportedSamples >= 2) return 2;
        return 0;
    }

    internal static void Apply(int settingIndex)
    {
        int requestedSamples = settingIndex <= 0 ? 0 : settingIndex == 1 ? 2 : settingIndex == 2 ? 4 : 8;
        if (requestedSamples == 0)
        {
            QualitySettings.antiAliasing = 0;
            return;
        }

        var descriptor = new RenderTextureDescriptor(
            Mathf.Max(Screen.width, 1),
            Mathf.Max(Screen.height, 1),
            RenderTextureFormat.Default,
            24);
        descriptor.msaaSamples = requestedSamples;
        int supportedSamples = SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor);
        int appliedSamples = ResolveSamples(requestedSamples, supportedSamples);
        QualitySettings.antiAliasing = appliedSamples;

        if (appliedSamples != requestedSamples)
        {
            Debug.LogWarning("OpenBonk iOS MSAA fallback: requested " + requestedSamples +
                "x, supported " + supportedSamples + "x, applied " +
                (appliedSamples == 0 ? "Off" : appliedSamples + "x") + ".");
        }
        else
        {
            Debug.Log("OpenBonk iOS MSAA: " + appliedSamples + "x supported by the active render target.");
        }
    }
}
#endif
