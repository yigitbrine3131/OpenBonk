#if UNITY_IOS && !UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

/// <summary>
/// Records lightweight memory telemetry during long iOS sessions and performs an
/// emergency unused-asset cleanup only when iOS reports memory pressure.
/// This is a safety net, not a substitute for profiling a device crash.
/// </summary>
internal sealed class IOSMemoryGuard : MonoBehaviour
{
    private const double TelemetryIntervalSeconds = 60.0;
    private static IOSMemoryGuard instance;
    private double nextTelemetryTime;
    private bool cleanupInProgress;
    private int cleanupCount;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var host = new GameObject("OpenBonkIOSMemoryGuard");
        DontDestroyOnLoad(host);
        instance = host.AddComponent<IOSMemoryGuard>();
    }

    private void OnEnable()
    {
        Application.lowMemory += HandleLowMemory;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        nextTelemetryTime = Time.realtimeSinceStartupAsDouble + TelemetryIntervalSeconds;
        LogMemorySnapshot("startup");
    }

    private void OnDisable()
    {
        Application.lowMemory -= HandleLowMemory;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void Update()
    {
        double now = Time.realtimeSinceStartupAsDouble;
        if (now < nextTelemetryTime) return;
        nextTelemetryTime = now + TelemetryIntervalSeconds;
        LogMemorySnapshot("periodic");
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        LogMemorySnapshot("scene-loaded:" + scene.name);
    }

    private void HandleLowMemory()
    {
        LogMemorySnapshot("ios-low-memory-warning");
        if (cleanupInProgress) return;

        // Preserve an active run before iOS has to reclaim memory aggressively.
        try
        {
            bool saved = IOSRunSaveManager.TrySaveCurrentRun("iOSLowMemoryWarning");
            Debug.Log("OpenBonkIOSMemory low-memory checkpoint saved=" + saved);
        }
        catch (Exception exception)
        {
            Debug.LogWarning("OpenBonkIOSMemory checkpoint failed: " + exception.Message);
        }

        StartCoroutine(ReleaseUnusedAssets());
    }

    private IEnumerator ReleaseUnusedAssets()
    {
        cleanupInProgress = true;
        try
        {
            // Only run this relatively expensive operation after an OS memory warning.
            AsyncOperation unload = Resources.UnloadUnusedAssets();
            if (unload != null) yield return unload;

            // Reclaim managed objects after Unity has released unreferenced native assets.
            GC.Collect();
            cleanupCount++;
            LogMemorySnapshot("low-memory-cleanup-complete");
        }
        finally
        {
            cleanupInProgress = false;
        }
    }

    private static void LogMemorySnapshot(string reason)
    {
        long allocated = Profiler.GetTotalAllocatedMemoryLong();
        long reserved = Profiler.GetTotalReservedMemoryLong();
        long mono = Profiler.GetMonoUsedSizeLong();
        long unusedReserved = Profiler.GetTotalUnusedReservedMemoryLong();
        Debug.Log(
            "OpenBonkIOSMemory " + reason +
            " allocatedMB=" + ToMb(allocated) +
            " reservedMB=" + ToMb(reserved) +
            " unusedReservedMB=" + ToMb(unusedReserved) +
            " monoUsedMB=" + ToMb(mono) +
            " systemMemoryMB=" + SystemInfo.systemMemorySize +
            " graphicsMemoryMB=" + SystemInfo.graphicsMemorySize +
            " gc0=" + GC.CollectionCount(0) +
            " gc1=" + GC.CollectionCount(1) +
            " gc2=" + GC.CollectionCount(2));
    }

    private static string ToMb(long bytes)
    {
        return (bytes / (1024.0 * 1024.0)).ToString("F1");
    }
}
#endif
