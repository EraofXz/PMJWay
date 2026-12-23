using UnityEngine;

/// <summary>
/// Unlocks smooth 60 FPS rendering on Android/iOS (Unity defaults to 30 FPS on mobile
/// when Application.targetFrameRate is left at -1).
/// </summary>
public static class MobileFrameRateBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ConfigureMobileFrameRate()
    {
#if UNITY_ANDROID || UNITY_IOS
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
#endif
    }
}
