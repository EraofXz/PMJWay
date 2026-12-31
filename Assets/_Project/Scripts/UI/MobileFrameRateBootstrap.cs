using UnityEngine;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// Unlocks true 60-120 FPS rendering on Android/iOS by:
/// 1. Setting QualitySettings.vSyncCount = 0 and Application.targetFrameRate to the display's native refresh rate (60..120 Hz).
/// 2. Disabling ARSession.matchFrameRateRequested so ARCore's 30 Hz camera stream NEVER locks Unity UI scrolling to 30 FPS!
/// </summary>
public static class MobileFrameRateBootstrap
{
    public static int TargetRefreshRate { get; private set; } = 60;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ConfigureBeforeSceneLoad()
    {
        ApplyHighRefreshRate();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void ConfigureAfterSceneLoad()
    {
        ApplyHighRefreshRate();
        UnlockArSessionFrameRate();
    }

    public static void ApplyHighRefreshRate()
    {
#if UNITY_ANDROID || UNITY_IOS
        // Lock Portrait so tablets (e.g. Honor Tab) never squash mobile UI into landscape
        Screen.orientation = ScreenOrientation.Portrait;
        QualitySettings.vSyncCount = 0;

        int nativeHz = 60;
        double ratioHz = Screen.currentResolution.refreshRateRatio.value;
        if (ratioHz >= 59.0)
        {
            nativeHz = Mathf.Clamp(Mathf.RoundToInt((float)ratioHz), 60, 120);
        }

        TargetRefreshRate = nativeHz;
        Application.targetFrameRate = nativeHz;
#endif
    }

    public static void UnlockArSessionFrameRate()
    {
        ARSession[] sessions = Object.FindObjectsByType<ARSession>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < sessions.Length; i++)
        {
            if (sessions[i] != null)
            {
                sessions[i].matchFrameRateRequested = false;
            }
        }
    }
}
