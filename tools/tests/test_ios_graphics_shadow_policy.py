from pathlib import Path
import unittest


ROOT = Path("unity/OpenBonk/Assets/Scripts/Assembly-CSharp")


class IOSGraphicsShadowPolicyTests(unittest.TestCase):
    def test_ios_shadow_resolution_defaults_to_balanced_medium(self):
        source = (ROOT / "Assets/Scripts/Settings___Saves/SaveFiles/CFVideoSettings.cs").read_text(encoding="utf-8")
        ios_block = source.split("#if UNITY_IOS && !UNITY_EDITOR", 1)[1].split("#else", 1)[0]
        self.assertIn("public int shadow_quality = 1;", ios_block)
        self.assertIn("public int shadow_resolution = 1;", ios_block)

    def test_shadow_quality_changes_apply_ios_directional_light_compatibility(self):
        source = (ROOT / "CurrentSettings.cs").read_text(encoding="utf-8")
        method = source.split("private void UpdateShadowQuality(int i)", 1)[1].split("private void UpdateShadowResolution", 1)[0]
        self.assertIn("#if UNITY_IOS && !UNITY_EDITOR", method)
        self.assertIn("IOSShadowCompatibility.Apply();", method)

    def test_runtime_policy_respects_user_shadow_disable_and_gpu_support(self):
        source = (ROOT / "IOSShadowCompatibility.cs").read_text(encoding="utf-8")
        self.assertIn("!SystemInfo.supportsShadows", source)
        self.assertIn("QualitySettings.shadows == UnityEngine.ShadowQuality.Disable", source)
        self.assertIn("primary.shadows = requestedQuality == 2 ? LightShadows.Soft : LightShadows.Hard;", source)

    def test_runtime_policy_only_promotes_primary_directional_light(self):
        source = (ROOT / "IOSShadowCompatibility.cs").read_text(encoding="utf-8")
        self.assertIn("Light primary = RenderSettings.sun;", source)
        self.assertIn("candidate.type != LightType.Directional", source)
        self.assertIn("primary.shadows != LightShadows.None", source)
        self.assertIn("SceneManager.sceneLoaded += OnSceneLoaded;", source)

    def test_ios_anti_aliasing_uses_render_target_supported_sample_count(self):
        settings = (ROOT / "CurrentSettings.cs").read_text(encoding="utf-8")
        method = settings.split("private void UpdateAntiAliasing(int i)", 1)[1].split("private void UpdateSoftParticles", 1)[0]
        self.assertIn("#if UNITY_IOS && !UNITY_EDITOR", method)
        self.assertIn("IOSAntiAliasingCompatibility.Apply(i);", method)
        self.assertIn("QualitySettings.antiAliasing = i == 0 ? 0 : (int)Mathf.Pow(2f, i);", method)

        policy = (ROOT / "IOSAntiAliasingCompatibility.cs").read_text(encoding="utf-8")
        self.assertIn("SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor)", policy)
        self.assertIn("descriptor.msaaSamples = requestedSamples;", policy)
        self.assertIn("QualitySettings.antiAliasing = appliedSamples;", policy)

    def test_msaa_falls_back_to_supported_standard_levels(self):
        policy = (ROOT / "IOSAntiAliasingCompatibility.cs").read_text(encoding="utf-8")
        self.assertIn("if (requestedSamples < 2 || supportedSamples < 2) return 0;", policy)
        self.assertIn("if (supportedSamples >= requestedSamples) return requestedSamples;", policy)
        self.assertIn("if (requestedSamples >= 8 && supportedSamples >= 4) return 4;", policy)
        self.assertIn("if (requestedSamples >= 4 && supportedSamples >= 2) return 2;", policy)


if __name__ == "__main__":
    unittest.main()
