using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// Unlocks true 60-120 FPS rendering on Android/iOS, disables ARSession's 30 Hz frame-rate cap,
/// and installs ResponsiveTabletCanvasAdapter so PMJWay works smoothly in BOTH Portrait and
/// Landscape across phones (e.g. Galaxy S25 FE) and tablets (e.g. Honor Pad).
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
        InstallResponsiveCanvasScalers();
    }

    public static void ApplyHighRefreshRate()
    {
#if UNITY_ANDROID || UNITY_IOS
        Screen.orientation = ScreenOrientation.AutoRotation;
        Screen.autorotateToPortrait = true;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = true;
        Screen.autorotateToLandscapeRight = true;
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

    private static void InstallResponsiveCanvasScalers()
    {
        CanvasScaler[] scalers = Object.FindObjectsByType<CanvasScaler>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < scalers.Length; i++)
        {
            CanvasScaler sc = scalers[i];
            if (sc == null || sc.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize) continue;
            if (sc.GetComponent<ResponsiveTabletCanvasAdapter>() == null)
            {
                sc.gameObject.AddComponent<ResponsiveTabletCanvasAdapter>();
            }
        }
    }
}

/// <summary>
/// Makes PMJWay's Canvas cleanly responsive across:
/// - Standard phones (Portrait, aspect <= 0.58): Match Width (0.0), full edge-to-edge mobile layout.
/// - Tablets in Portrait (0.58 < aspect <= 1.0): Match Height (1.0) so vertical UI never crops.
/// - Tablets / Phones in Landscape (aspect > 1.0): Match Height (1.0) + centered max-width column
///   so buttons & cards never stretch awkwardly wide and every screen keeps full vertical breathing room.
/// </summary>
public class ResponsiveTabletCanvasAdapter : MonoBehaviour
{
    private const float MaxLandscapeColumnWidth = 1360f;

    private CanvasScaler scaler;
    private RectTransform canvasRt;
    private int lastW;
    private int lastH;

    private readonly Dictionary<RectTransform, Vector2> baseOffsetsX = new Dictionary<RectTransform, Vector2>();

    private static readonly string[] CenteredPanelPaths =
    {
        "Panel_MainMenu/Scroll_MainMenu",
        "Panel_Profile/Scroll_Profile",
        "Panel_TimetableModal",
        "Panel_Onboarding/TopBar_Steps",
        "Panel_Onboarding/Step1_Welcome",
        "Panel_Onboarding/Step2_ClassPicker",
        "Panel_Onboarding/Step3_Permissions",
        "BottomNavBar"
    };

    private void Awake()
    {
        scaler = GetComponent<CanvasScaler>();
        canvasRt = GetComponent<RectTransform>();
        CacheBaseOffsets();
        Apply();
    }

    private void Start()
    {
        CacheBaseOffsets();
        Apply();
    }

    private void Update()
    {
        if (Screen.width != lastW || Screen.height != lastH)
        {
            Apply();
        }
    }

    private void CacheBaseOffsets()
    {
        for (int i = 0; i < CenteredPanelPaths.Length; i++)
        {
            Transform tr = transform.Find(CenteredPanelPaths[i]);
            if (tr == null) continue;
            RectTransform rt = tr as RectTransform;
            if (rt == null || baseOffsetsX.ContainsKey(rt)) continue;

            // Only manage full-width stretched panels (anchorMin.x ~ 0, anchorMax.x ~ 1)
            if (rt.anchorMin.x <= 0.05f && rt.anchorMax.x >= 0.95f)
            {
                baseOffsetsX[rt] = new Vector2(rt.offsetMin.x, rt.offsetMax.x);
            }
        }
    }

    private void Apply()
    {
        if (scaler == null || Screen.height <= 0) return;
        lastW = Screen.width;
        lastH = Screen.height;

        float aspect = (float)Screen.width / Screen.height;
        scaler.matchWidthOrHeight = aspect > 0.58f ? 1f : 0f;

        // Compute effective canvas width at current matchWidthOrHeight
        float refH = scaler.referenceResolution.y > 0f ? scaler.referenceResolution.y : 2400f;
        float canvasWidth = aspect > 0.58f ? refH * aspect : scaler.referenceResolution.x;
        float sideInset = (aspect > 1.0f && canvasWidth > MaxLandscapeColumnWidth)
            ? (canvasWidth - MaxLandscapeColumnWidth) * 0.5f
            : 0f;

        foreach (KeyValuePair<RectTransform, Vector2> kv in baseOffsetsX)
        {
            RectTransform rt = kv.Key;
            if (rt == null) continue;
            Vector2 orig = kv.Value;

            // Keep Panel_TimetableModal background full-bleed by adjusting its VerticalLayoutGroup padding instead
            if (rt.name == "Panel_TimetableModal")
            {
                VerticalLayoutGroup vlg = rt.GetComponent<VerticalLayoutGroup>();
                if (vlg != null)
                {
                    int hPad = 48 + Mathf.RoundToInt(sideInset);
                    vlg.padding = new RectOffset(hPad, hPad, vlg.padding.top, vlg.padding.bottom);
                }
                continue;
            }

            rt.offsetMin = new Vector2(orig.x + sideInset, rt.offsetMin.y);
            rt.offsetMax = new Vector2(orig.y - sideInset, rt.offsetMax.y);
        }
    }
}
