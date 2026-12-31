using UnityEngine;

/// <summary>
/// The iOS port intentionally starts directly in the game.
/// Keep this type as a compatibility placeholder for existing Unity metadata;
/// do not create a launcher canvas, pause time, or intercept startup.
/// Settings and archive management belong in the in-game UI.
/// </summary>
public sealed class OpenBonkLauncher : MonoBehaviour
{
}
