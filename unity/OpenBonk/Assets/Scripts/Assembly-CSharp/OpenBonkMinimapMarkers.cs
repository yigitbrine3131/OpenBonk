using System.Collections.Generic;
using Assets.Scripts.Camera;
using UnityEngine;

// Adds optional off-screen direction arrows for points of interest.
// In-range minimap icons remain the game's original scene objects.
public static class OpenBonkMinimapMarkers
{
    private static readonly Dictionary<Transform, Color> targets = new Dictionary<Transform, Color>();
    private static MinimapCamera minimap;
    public static bool Enabled { get; private set; }
    public static int RegisteredTargetCount => targets.Count;

    public static void SetEnabled(bool enabled)
    {
        if (Enabled == enabled) return;
        Enabled = enabled;
        if (minimap == null) return;

        if (enabled)
        {
            foreach (var pair in targets)
                AddArrow(pair.Key, pair.Value);
        }
        else
        {
            foreach (var pair in targets)
                if (pair.Key != null) minimap.RemoveArrow(pair.Key);
        }
    }

    public static void Attach(MinimapCamera camera)
    {
        if (minimap == camera) return;
        Detach(minimap);
        minimap = camera;
        if (!Enabled || minimap == null) return;
        foreach (var pair in targets)
            AddArrow(pair.Key, pair.Value);
    }

    public static void Detach(MinimapCamera camera)
    {
        if (camera == null || minimap != camera) return;
        foreach (var pair in targets)
            if (pair.Key != null) camera.RemoveArrow(pair.Key);
        minimap = null;
    }

    public static void Register(Transform target, Color color)
    {
        if (target == null) return;
        targets[target] = color;
        if (Enabled) AddArrow(target, color);
    }

    public static void Unregister(Transform target)
    {
        if (target == null) return;
        targets.Remove(target);
        if (minimap != null) minimap.RemoveArrow(target);
    }

    private static void AddArrow(Transform target, Color color)
    {
        if (target == null || minimap == null || minimap.arrowPrefab == null) return;
        var prefabArrow = minimap.arrowPrefab.GetComponent<MinimapArrow>();
        if (prefabArrow == null || prefabArrow.arrowRenderer == null) return;
        minimap.AddArrow(target, color);
    }
}
