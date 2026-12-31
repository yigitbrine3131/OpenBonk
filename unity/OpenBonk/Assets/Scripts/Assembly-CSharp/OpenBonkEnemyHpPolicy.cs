// Controls the optional world-space enemy health bars on mobile ports.
public static class OpenBonkEnemyHpPolicy
{
    public static bool Enabled { get; private set; }

    public static void SetEnabled(bool enabled)
    {
        Enabled = enabled;
    }
}
