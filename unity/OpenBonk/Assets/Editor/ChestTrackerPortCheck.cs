using System;
using System.Reflection;
using Assets.Scripts.Inventory__Items__Pickups.Chests;
using Assets.Scripts.Settings___Saves.SaveFiles;
using Assets.Scripts.Saves___Serialization.SaveFiles.Configs.ConfigSettingsTypes;
using UnityEngine;

public static class ChestTrackerPortCheck
{
    static void Check(bool value, string message) { if (!value) throw new Exception("ChestTrackerPortCheck: " + message); }
    public static void Run()
    {
        var root = new GameObject("tracker test"); root.SetActive(false);
        var a = new GameObject("chest a"); a.transform.SetParent(root.transform); var first = a.AddComponent<InteractableChest>();
        var b = new GameObject("chest b"); b.transform.SetParent(root.transform); var second = b.AddComponent<InteractableChest>();
        var type = typeof(InteractableChest);
        var onEnable = type.GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic);
        var onDisable = type.GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic);
        try
        {
            OpenBonkItemGrantPolicy.SetEnabled(false); OpenBonkChestTracker.SetEnabled(false);

            var chestSetting = typeof(CFVisualsSettings).GetField("openbonk_chest_tracker");
            Check(chestSetting != null && (int)chestSetting.GetValue(new CFVisualsSettings()) == 0, "chest tracker defaults off");
            Check(ConfigSettingsUtility.GetSettingType(chestSetting) == SettingType.Enum, "chest tracker uses native on/off setting control");
            Check(ConfigSettingsUtility.SettingNameToReadable("openbonk_chest_tracker", new CFVisualsSettings()) == "Chest tracker", "chest tracker has readable settings label");
            var settingsObject = new GameObject("chest tracker settings fixture");
            settingsObject.SetActive(false);
            var currentSettings = settingsObject.AddComponent<CurrentSettings>();
            var applySetting = typeof(CurrentSettings).GetMethod("OnSettingUpdated", BindingFlags.Instance | BindingFlags.NonPublic);
            applySetting.Invoke(currentSettings, new object[] { "openbonk_chest_tracker", 0, 1 });
            Check(OpenBonkChestTracker.Enabled, "settings on enables tracker");
            applySetting.Invoke(currentSettings, new object[] { "openbonk_chest_tracker", 1, 0 });
            Check(!OpenBonkChestTracker.Enabled, "settings off disables tracker");
            UnityEngine.Object.DestroyImmediate(settingsObject);

            var performanceSetting = typeof(CFVisualsSettings).GetField("openbonk_performance_overlay");
            Check(performanceSetting != null && (int)performanceSetting.GetValue(new CFVisualsSettings()) == 0, "performance overlay defaults off");
            Check(ConfigSettingsUtility.GetSettingType(performanceSetting) == SettingType.Enum, "performance overlay uses native on/off setting control");
            Check(ConfigSettingsUtility.SettingNameToReadable("openbonk_performance_overlay", new CFVisualsSettings()) == "Performance overlay", "performance overlay has readable settings label");
            settingsObject = new GameObject("performance overlay settings fixture");
            settingsObject.SetActive(false);
            currentSettings = settingsObject.AddComponent<CurrentSettings>();
            applySetting = typeof(CurrentSettings).GetMethod("OnSettingUpdated", BindingFlags.Instance | BindingFlags.NonPublic);
            applySetting.Invoke(currentSettings, new object[] { "openbonk_performance_overlay", 0, 1 });
            var performanceHudType = typeof(CurrentSettings).Assembly.GetType("IOSPerformanceHud");
            var performanceEnabled = performanceHudType?.GetProperty("Enabled", BindingFlags.Static | BindingFlags.NonPublic);
            Check(performanceEnabled != null && (bool)performanceEnabled.GetValue(null), "settings on enables performance overlay");
            applySetting.Invoke(currentSettings, new object[] { "openbonk_performance_overlay", 1, 0 });
            Check(!(bool)performanceEnabled.GetValue(null), "settings off disables performance overlay");
            UnityEngine.Object.DestroyImmediate(settingsObject);

            var enemyHpSetting = typeof(CFVisualsSettings).GetField("openbonk_enemy_hp_bars");
            Check(enemyHpSetting != null && (int)enemyHpSetting.GetValue(new CFVisualsSettings()) == 0, "enemy HP bars default off");
            Check(ConfigSettingsUtility.GetSettingType(enemyHpSetting) == SettingType.Enum, "enemy HP bars use native on/off setting control");
            Check(ConfigSettingsUtility.SettingNameToReadable("openbonk_enemy_hp_bars", new CFVisualsSettings()) == "Enemy health bars", "enemy HP bars have readable settings label");
            settingsObject = new GameObject("enemy HP bars settings fixture");
            settingsObject.SetActive(false);
            currentSettings = settingsObject.AddComponent<CurrentSettings>();
            applySetting = typeof(CurrentSettings).GetMethod("OnSettingUpdated", BindingFlags.Instance | BindingFlags.NonPublic);
            applySetting.Invoke(currentSettings, new object[] { "openbonk_enemy_hp_bars", 0, 1 });
            Check(OpenBonkEnemyHpPolicy.Enabled, "settings on enables enemy HP bars");
            applySetting.Invoke(currentSettings, new object[] { "openbonk_enemy_hp_bars", 1, 0 });
            Check(!OpenBonkEnemyHpPolicy.Enabled, "settings off disables enemy HP bars");
            UnityEngine.Object.DestroyImmediate(settingsObject);

            var minimapSetting = typeof(CFVisualsSettings).GetField("openbonk_minimap_markers");
            Check(minimapSetting != null && (int)minimapSetting.GetValue(new CFVisualsSettings()) == 0, "minimap markers default off");
            Check(ConfigSettingsUtility.GetSettingType(minimapSetting) == SettingType.Enum, "minimap markers use native on/off setting control");
            Check(ConfigSettingsUtility.SettingNameToReadable("openbonk_minimap_markers", new CFVisualsSettings()) == "Minimap markers", "minimap markers have readable settings label");
            var markerTarget = new GameObject("minimap marker test target");
            OpenBonkMinimapMarkers.SetEnabled(false);
            OpenBonkMinimapMarkers.Register(markerTarget.transform, Color.yellow);
            Check(OpenBonkMinimapMarkers.RegisteredTargetCount > 0, "minimap marker target registration");
            settingsObject = new GameObject("minimap markers settings fixture");
            settingsObject.SetActive(false);
            currentSettings = settingsObject.AddComponent<CurrentSettings>();
            applySetting = typeof(CurrentSettings).GetMethod("OnSettingUpdated", BindingFlags.Instance | BindingFlags.NonPublic);
            applySetting.Invoke(currentSettings, new object[] { "openbonk_minimap_markers", 0, 1 });
            Check(OpenBonkMinimapMarkers.Enabled, "settings on enables minimap markers");
            applySetting.Invoke(currentSettings, new object[] { "openbonk_minimap_markers", 1, 0 });
            Check(!OpenBonkMinimapMarkers.Enabled, "settings off disables minimap markers");
            OpenBonkMinimapMarkers.Unregister(markerTarget.transform);
            UnityEngine.Object.DestroyImmediate(markerTarget);
            UnityEngine.Object.DestroyImmediate(settingsObject);

            OpenBonkOptionalUiPolicy.Apply("chest_tracker", false);
            Check(!OpenBonkChestTracker.Enabled && !OpenBonkItemGrantPolicy.Enabled, "false result enables nothing");
            OpenBonkOptionalUiPolicy.Apply("chest_tracker", true);
            Check(OpenBonkChestTracker.Enabled && !OpenBonkItemGrantPolicy.Enabled, "tracker must not enable item lab");
            OpenBonkChestTracker.SetEnabled(false);
            OpenBonkOptionalUiPolicy.Apply("item_lab", true);
            Check(!OpenBonkChestTracker.Enabled && OpenBonkItemGrantPolicy.Enabled, "item lab must not enable tracker");
            OpenBonkItemGrantPolicy.SetEnabled(false);
            OpenBonkChestTracker.Register(first.GetInstanceID());
            Check(OpenBonkChestTracker.Total == 0, "disabled ignores spawns");
            OpenBonkChestTracker.SetEnabled(true);
            onEnable.Invoke(first, null); onEnable.Invoke(first, null); onEnable.Invoke(second, null);
            Check(OpenBonkChestTracker.Total == 2 && OpenBonkChestTracker.Unopened == 2, "unique registration");
            OpenBonkChestTracker.Opened(first.GetInstanceID()); OpenBonkChestTracker.Opened(first.GetInstanceID());
            Check(OpenBonkChestTracker.Total == 2 && OpenBonkChestTracker.Unopened == 1, "repeated opens count once");
            onDisable.Invoke(first, null); onEnable.Invoke(first, null);
            Check(OpenBonkChestTracker.Total == 2 && OpenBonkChestTracker.Unopened == 1, "opened disable and reuse");
            onDisable.Invoke(second, null); onDisable.Invoke(second, null);
            Check(OpenBonkChestTracker.Total == 1 && OpenBonkChestTracker.Unopened == 0, "unopened removal once");
            onEnable.Invoke(second, null); Check(OpenBonkChestTracker.Total == 2 && OpenBonkChestTracker.Unopened == 1, "unopened re-enable");
            MapGenerationController.A_PreGeneration?.Invoke();
            Check(OpenBonkChestTracker.Total == 0 && OpenBonkChestTracker.Unopened == 0, "map reset");
            var timer = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 10000; ++i) OpenBonkChestTracker.Register(i);
            for (int i = 0; i < 10000; ++i) OpenBonkChestTracker.Opened(i);
            timer.Stop();
            Check(OpenBonkChestTracker.Total == 10000 && OpenBonkChestTracker.Unopened == 0, "large lifecycle count");
            Debug.Log("Chest tracker: 10000 registrations + 10000 opens in " + timer.Elapsed.TotalMilliseconds.ToString("F2") + " ms (Editor; not a device benchmark)");
            OpenBonkChestTracker.SetEnabled(false);
            Check(OpenBonkChestTracker.Total == 0, "disable clears");
            Debug.Log("ChestTrackerPortCheck passed");
        }
        finally { OpenBonkChestTracker.SetEnabled(false); UnityEngine.Object.DestroyImmediate(root); }
    }
}
