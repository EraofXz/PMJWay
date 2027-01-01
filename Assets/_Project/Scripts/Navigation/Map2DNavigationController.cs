using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
#endif

/// <summary>
/// Google-Maps-style 2D Top-Down Campus Map Navigation & Automatic Non-ARCore Fallback.
///
/// - Renders PMJ's satellite CampusMapPlane + NavMesh route line + Start/Destination markers
///   through a dedicated orthographic top-down camera (Camera_Map2D).
/// - Automatically checks ARCore availability when navigation begins: devices without ARCore
///   (e.g. Honor / entry-level Vivo) seamlessly enter 2D Map Mode instead of showing a black screen.
/// - ARCore-capable devices start in AR 3D Mode and can toggle freely between AR | 2D anytime.
/// - Supports 1-finger drag pan, 2-finger pinch zoom (New Input System), mouse scroll zoom,
///   and a 1-tap Recenter button.
/// </summary>
public class Map2DNavigationController : MonoBehaviour
{
    [Header("Core References")]
    public NavigationUIController navigationUI;
    public SimplePathPreview pathPreview;
    public Camera map2DCamera;
    public Camera arMainCamera;
    public MeshRenderer campusMapRenderer;
    public GameObject campusBuildingsRoot;
    public Material blueprintBuildingMaterial;
    public Material blueprintGroundMaterial;
    public ARSession arSession;
    public ARCameraManager arCameraManager;

    [Header("Optional AR-Only HUD Elements to Hide in 2D")]
    public GameObject arTrackingBanner;
    public GameObject onTrackPill;

    [Header("2D Map HUD Controls")]
    public GameObject modeToggleRoot;
    public Button arModeButton;
    public Image arModeBg;
    public TMP_Text arModeLabel;
    public Button map2DModeButton;
    public Image map2DModeBg;
    public TMP_Text map2DModeLabel;
    public Button recenterButton;
    public Button mapStyleToggleButton;
    public TMP_Text mapStyleToggleLabel;
    public bool useBlueprintStyle = false;
    public GameObject touchLayerObject;
    public GameObject modeHintBanner;
    public TMP_Text modeHintText;

    [Header("2D Camera Settings")]
    public float cameraHeight = 120f;
    public float minOrthoSize = 14f;
    public float maxOrthoSize = 155f;
    public float defaultOrthoSize = 55f;
    public float routeLineWidth2D = 1.85f;
    public float routeHeightOffset2D = 5.0f;

    public bool Is2DModeActive { get; private set; }
    public bool IsDeviceArSupported { get; private set; } = true;

    private bool hasCheckedArSupport;
    private bool isCheckingArSupport;
    private bool isNavigationOpen;

    // Saved original AR state so switching back to AR is 100% lossless
    private struct BuildingRendererState
    {
        public MeshRenderer renderer;
        public bool wasEnabled;
        public Material origMaterial;
    }

    private bool cachedMapRendererWasEnabled;
    private Material origCampusMapMaterial;
    private bool hasCachedMapState;
    private readonly List<BuildingRendererState> cachedBuildingStates = new List<BuildingRendererState>();
    private bool hasCachedBuildingStates;
    private float origLineWidth = 0.2f;
    private float origPathHeightOffset = 0.25f;
    private bool hasCachedLineState;

    // Map markers spawned at runtime
    private GameObject startMarkerObj;
    private GameObject destMarkerObj;
    private GameObject destPulseObj;

    // Smooth camera framing target
    private Vector3 targetCamPos;
    private float targetOrthoSize;
    private bool isSmoothFraming;

    // Pinch state
    private float previousPinchDist;
    private bool isPinching;

    // Palette
    private static readonly Color AccentCyan = new Color32(8, 225, 255, 255);
    private static readonly Color AccentAmber = new Color32(245, 158, 11, 255);
    private static readonly Color SurfaceDark = new Color32(19, 38, 66, 235);
    private static readonly Color TextDark = new Color32(11, 25, 44, 255);
    private static readonly Color TextMuted = new Color32(148, 163, 184, 255);

    private void Awake()
    {
        if (navigationUI == null) navigationUI = FindAnyObjectByType<NavigationUIController>(FindObjectsInactive.Include);
        if (pathPreview == null) pathPreview = FindAnyObjectByType<SimplePathPreview>(FindObjectsInactive.Include);
        if (arSession == null) arSession = FindAnyObjectByType<ARSession>(FindObjectsInactive.Include);
        if (arCameraManager == null) arCameraManager = FindAnyObjectByType<ARCameraManager>(FindObjectsInactive.Include);
        if (arMainCamera == null && arCameraManager != null) arMainCamera = arCameraManager.GetComponent<Camera>();
        if (arMainCamera == null) arMainCamera = Camera.main;

        if (campusMapRenderer == null)
        {
            GameObject mapObj = GameObject.Find("CampusMapPlane");
            if (mapObj != null) campusMapRenderer = mapObj.GetComponent<MeshRenderer>();
        }

        if (map2DCamera != null)
        {
            map2DCamera.enabled = false;
            map2DCamera.orthographic = true;
            map2DCamera.clearFlags = CameraClearFlags.SolidColor;
            map2DCamera.backgroundColor = new Color32(11, 25, 44, 255);
        }

        targetOrthoSize = defaultOrthoSize;
    }

    private void OnEnable()
    {
#if ENABLE_INPUT_SYSTEM
        EnhancedTouchSupport.Enable();
#endif
        ARSession.stateChanged += HandleArSessionStateChanged;
        SettingsManager.OnLanguageChanged += HandleLanguageChanged;
    }

    private void OnDisable()
    {
        ARSession.stateChanged -= HandleArSessionStateChanged;
        SettingsManager.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void Start()
    {
        if (arModeButton != null)
        {
            arModeButton.onClick.RemoveListener(SwitchToArMode);
            arModeButton.onClick.AddListener(SwitchToArMode);
        }
        if (map2DModeButton != null)
        {
            map2DModeButton.onClick.RemoveListener(SwitchTo2DMode);
            map2DModeButton.onClick.AddListener(SwitchTo2DMode);
        }
        if (recenterButton != null)
        {
            recenterButton.onClick.RemoveListener(FrameCurrentRoute);
            recenterButton.onClick.AddListener(FrameCurrentRoute);
        }
        if (mapStyleToggleButton != null)
        {
            mapStyleToggleButton.onClick.RemoveListener(Toggle2DMapStyle);
            mapStyleToggleButton.onClick.AddListener(Toggle2DMapStyle);
        }

        Set2DVisualsActive(false);
        RefreshModeButtonsUI();
        RefreshMapStyleButtonUI();
    }

    private void Update()
    {
        if (!Is2DModeActive || !isNavigationOpen || map2DCamera == null) return;

        UpdateMarkersPositionAndPulse();
        HandlePinchZoom();

        if (isSmoothFraming)
        {
            map2DCamera.transform.position = Vector3.Lerp(map2DCamera.transform.position, targetCamPos, Time.unscaledDeltaTime * 7f);
            map2DCamera.orthographicSize = Mathf.Lerp(map2DCamera.orthographicSize, targetOrthoSize, Time.unscaledDeltaTime * 7f);

            if (Vector3.Distance(map2DCamera.transform.position, targetCamPos) < 0.15f &&
                Mathf.Abs(map2DCamera.orthographicSize - targetOrthoSize) < 0.15f)
            {
                map2DCamera.transform.position = targetCamPos;
                map2DCamera.orthographicSize = targetOrthoSize;
                isSmoothFraming = false;
            }
        }
    }

    /// <summary>
    /// Called by NavigationUIController when the user taps START NAVIGATION.
    /// Automatically checks ARCore support and switches non-ARCore devices cleanly to 2D Map Mode.
    /// </summary>
    public void OnNavigationStarted()
    {
        isNavigationOpen = true;
        RefreshModeButtonsUI();

#if UNITY_EDITOR
        // In Unity Editor, keep current mode or default cleanly to AR/2D toggleable
        IsDeviceArSupported = true;
        hasCheckedArSupport = true;
        if (Is2DModeActive)
        {
            Enter2DMode(showUnsupportedBanner: false);
        }
        else
        {
            EnterArMode();
        }
#else
        if (!hasCheckedArSupport)
        {
            if (!isCheckingArSupport)
            {
                StartCoroutine(CheckArAvailabilityAndStart());
            }
            return;
        }

        if (!IsDeviceArSupported)
        {
            Enter2DMode(showUnsupportedBanner: true);
        }
        else if (Is2DModeActive)
        {
            Enter2DMode(showUnsupportedBanner: false);
        }
        else
        {
            EnterArMode();
        }
#endif
    }

    /// <summary>
    /// Called by NavigationUIController when the user stops navigation and returns to Main Menu.
    /// Restores CampusMapPlane & LineRenderer cleanly.
    /// </summary>
    public void OnNavigationStopped()
    {
        isNavigationOpen = false;
        Set2DVisualsActive(false);
        if (arMainCamera != null) arMainCamera.enabled = true;
        RestoreRouteLineDefaults();
        RestoreCampusMapState();
    }

    /// <summary>
    /// Called when Start or Destination changes while navigating so the 2D map re-frames the new route.
    /// </summary>
    public void OnRouteUpdated()
    {
        if (!Is2DModeActive || !isNavigationOpen) return;
        UpdateMarkersPositionAndPulse();
        FrameCurrentRoute();
    }

    public void SwitchToArMode()
    {
        if (!IsDeviceArSupported)
        {
            ShowModeHint(SettingsManager.UseEnglish
                ? "ARCore is not supported on this device - using 2D Map Mode."
                : "Peranti ini tidak menyokong ARCore - menggunakan Mod Peta 2D.", AccentAmber);
            return;
        }

        Is2DModeActive = false;
        if (isNavigationOpen)
        {
            EnterArMode();
        }
        RefreshModeButtonsUI();
    }

    public void SwitchTo2DMode()
    {
        Is2DModeActive = true;
        if (isNavigationOpen)
        {
            Enter2DMode(showUnsupportedBanner: !IsDeviceArSupported);
        }
        RefreshModeButtonsUI();
    }

    private IEnumerator CheckArAvailabilityAndStart()
    {
        isCheckingArSupport = true;

        // Check without forcing an install prompt first
        if (ARSession.state == ARSessionState.None || ARSession.state == ARSessionState.CheckingAvailability)
        {
            yield return ARSession.CheckAvailability();
        }

        hasCheckedArSupport = true;
        isCheckingArSupport = false;

        ARSessionState state = ARSession.state;
        // Only treat Ready / SessionInitializing / SessionTracking as AR-capable right away;
        // Unsupported or NeedsInstall falls back smoothly to 2D Map Mode so no black screen occurs!
        IsDeviceArSupported = state == ARSessionState.Ready
                              || state == ARSessionState.SessionInitializing
                              || state == ARSessionState.SessionTracking;

        if (!isNavigationOpen) yield break;

        if (!IsDeviceArSupported)
        {
            Is2DModeActive = true;
            Enter2DMode(showUnsupportedBanner: true);
        }
        else
        {
            Is2DModeActive = false;
            EnterArMode();
        }
        RefreshModeButtonsUI();
    }

    private void HandleArSessionStateChanged(ARSessionStateChangedEventArgs args)
    {
        if (!isNavigationOpen) return;

        if (args.state == ARSessionState.Unsupported || args.state == ARSessionState.NeedsInstall)
        {
            IsDeviceArSupported = false;
            hasCheckedArSupport = true;
            if (!Is2DModeActive)
            {
                Is2DModeActive = true;
                Enter2DMode(showUnsupportedBanner: true);
                RefreshModeButtonsUI();
            }
        }
    }

    private void EnterArMode()
    {
        Set2DVisualsActive(false);
        RestoreRouteLineDefaults();
        RestoreCampusMapState();

        if (arMainCamera != null) arMainCamera.enabled = true;
        if (arSession != null)
        {
            arSession.matchFrameRateRequested = false;
            arSession.enabled = true;
        }
        if (arCameraManager != null) arCameraManager.enabled = true;

        if (arTrackingBanner != null) arTrackingBanner.SetActive(true);
        if (onTrackPill != null) onTrackPill.SetActive(true);

        if (modeHintBanner != null) modeHintBanner.SetActive(false);
        RefreshModeButtonsUI();
    }

    private void Enter2DMode(bool showUnsupportedBanner)
    {
        // 1. Pause AR hardware & disable AR Main Camera so Camera_Map2D cleanly owns the URP viewport
        if (arSession != null) arSession.enabled = false;
        if (arCameraManager != null) arCameraManager.enabled = false;
        if (arMainCamera == null && arCameraManager != null) arMainCamera = arCameraManager.GetComponent<Camera>();
        if (arMainCamera != null && arMainCamera != map2DCamera) arMainCamera.enabled = false;
        MobileFrameRateBootstrap.ApplyHighRefreshRate();

        if (arTrackingBanner != null) arTrackingBanner.SetActive(false);
        if (onTrackPill != null) onTrackPill.SetActive(false);

        // 2. Activate 2D camera, touch layer, Recenter button, and toggle pill FIRST so UI never gets stuck
        EnsureCampusMapVisibleFor2D();
        Apply2DMapStyle();
        BoostRouteLineFor2D();
        Set2DVisualsActive(true);
        RefreshModeButtonsUI();
        RefreshMapStyleButtonUI();

        // 3. Create/update map markers safely (Android URP shader-stripping proof)
        try
        {
            EnsureMapMarkersExist();
            if (startMarkerObj != null) startMarkerObj.SetActive(true);
            if (destMarkerObj != null) destMarkerObj.SetActive(true);
            if (destPulseObj != null) destPulseObj.SetActive(true);
            UpdateMarkersPositionAndPulse();
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[PMJWay Map2D] Marker creation warning: {ex.Message}");
        }

        FrameCurrentRoute();

        bool en = SettingsManager.UseEnglish;
        if (showUnsupportedBanner)
        {
            ShowModeHint(
                en ? "2D Map Mode active (ARCore not supported on this device)"
                   : "Mod Peta 2D aktif (ARCore tidak disokong pada peranti ini)",
                AccentAmber);
        }
        else
        {
            ShowModeHint(
                en ? "2D Campus Map - Drag & Pinch Zoom"
                   : "Peta Kampus 2D - Seret & Zoom",
                AccentCyan);
        }
    }

    private void Set2DVisualsActive(bool active)
    {
        if (map2DCamera != null) map2DCamera.enabled = active;
        if (touchLayerObject != null) touchLayerObject.SetActive(active);
        if (recenterButton != null) recenterButton.gameObject.SetActive(active);
        if (mapStyleToggleButton != null) mapStyleToggleButton.gameObject.SetActive(active);
        if (startMarkerObj != null) startMarkerObj.SetActive(active);
        if (destMarkerObj != null) destMarkerObj.SetActive(active);
        if (destPulseObj != null) destPulseObj.SetActive(active);
        if (!active && modeHintBanner != null) modeHintBanner.SetActive(false);
    }

    public void Toggle2DMapStyle()
    {
        useBlueprintStyle = !useBlueprintStyle;
        if (Is2DModeActive && isNavigationOpen)
        {
            Apply2DMapStyle();
            bool en = SettingsManager.UseEnglish;
            if (!IsDeviceArSupported)
            {
                ShowModeHint(
                    en ? "2D Map Mode active (ARCore not supported on this device)"
                       : "Mod Peta 2D aktif (ARCore tidak disokong pada peranti ini)",
                    AccentAmber);
            }
            else if (useBlueprintStyle)
            {
                ShowModeHint(
                    en ? "Blueprint View - Drag & Pinch Zoom"
                       : "Peta Blueprint - Seret & Zoom",
                    AccentCyan);
            }
            else
            {
                ShowModeHint(
                    en ? "2D Campus Map - Drag & Pinch Zoom"
                       : "Peta Kampus 2D - Seret & Zoom",
                    AccentCyan);
            }
        }
        RefreshMapStyleButtonUI();
    }

    private void CacheBuildingStatesIfNeeded()
    {
        if (hasCachedBuildingStates) return;
        if (campusBuildingsRoot == null) campusBuildingsRoot = GameObject.Find("Campus_Buildings");
        if (campusBuildingsRoot == null) return;

        cachedBuildingStates.Clear();
        MeshRenderer[] renderers = campusBuildingsRoot.GetComponentsInChildren<MeshRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            MeshRenderer mr = renderers[i];
            if (mr == null) continue;
            cachedBuildingStates.Add(new BuildingRendererState
            {
                renderer = mr,
                wasEnabled = mr.enabled,
                origMaterial = mr.sharedMaterial
            });
        }
        hasCachedBuildingStates = true;
    }

    private void Apply2DMapStyle()
    {
        EnsureCampusMapVisibleFor2D();
        CacheBuildingStatesIfNeeded();

        if (useBlueprintStyle)
        {
            if (campusMapRenderer != null && blueprintGroundMaterial != null)
            {
                campusMapRenderer.sharedMaterial = blueprintGroundMaterial;
            }
            for (int i = 0; i < cachedBuildingStates.Count; i++)
            {
                BuildingRendererState st = cachedBuildingStates[i];
                if (st.renderer == null) continue;
                if (blueprintBuildingMaterial != null) st.renderer.sharedMaterial = blueprintBuildingMaterial;
                st.renderer.enabled = true;
            }
        }
        else
        {
            if (campusMapRenderer != null && origCampusMapMaterial != null)
            {
                campusMapRenderer.sharedMaterial = origCampusMapMaterial;
            }
            for (int i = 0; i < cachedBuildingStates.Count; i++)
            {
                BuildingRendererState st = cachedBuildingStates[i];
                if (st.renderer == null) continue;
                st.renderer.sharedMaterial = st.origMaterial;
                st.renderer.enabled = st.wasEnabled;
            }
        }

        RefreshMapStyleButtonUI();
    }

    private void RefreshMapStyleButtonUI()
    {
        if (mapStyleToggleLabel == null) return;
        bool en = SettingsManager.UseEnglish;
        mapStyleToggleLabel.text = useBlueprintStyle
            ? (en ? "Satellite" : "Satelit")
            : "Blueprint";
    }

    private void EnsureCampusMapVisibleFor2D()
    {
        if (campusMapRenderer == null)
        {
            GameObject mapObj = GameObject.Find("CampusMapPlane");
            if (mapObj != null) campusMapRenderer = mapObj.GetComponent<MeshRenderer>();
        }
        if (campusBuildingsRoot == null)
        {
            campusBuildingsRoot = GameObject.Find("Campus_Buildings");
        }
        if (campusMapRenderer == null) return;

        if (!hasCachedMapState)
        {
            cachedMapRendererWasEnabled = campusMapRenderer.enabled;
            origCampusMapMaterial = campusMapRenderer.sharedMaterial;
            hasCachedMapState = true;
        }
        campusMapRenderer.enabled = true;
    }

    private void RestoreCampusMapState()
    {
        if (campusMapRenderer != null && hasCachedMapState)
        {
            campusMapRenderer.enabled = cachedMapRendererWasEnabled;
            if (origCampusMapMaterial != null) campusMapRenderer.sharedMaterial = origCampusMapMaterial;
            hasCachedMapState = false;
        }

        if (hasCachedBuildingStates)
        {
            for (int i = 0; i < cachedBuildingStates.Count; i++)
            {
                BuildingRendererState st = cachedBuildingStates[i];
                if (st.renderer == null) continue;
                st.renderer.sharedMaterial = st.origMaterial;
                st.renderer.enabled = st.wasEnabled;
            }
            hasCachedBuildingStates = false;
            cachedBuildingStates.Clear();
        }
    }

    private void BoostRouteLineFor2D()
    {
        if (pathPreview == null) return;
        LineRenderer lr = pathPreview.GetComponent<LineRenderer>();
        if (lr == null) return;

        if (!hasCachedLineState)
        {
            origLineWidth = lr.startWidth;
            origPathHeightOffset = pathPreview.pathHeightOffset;
            hasCachedLineState = true;
        }

        lr.startWidth = routeLineWidth2D;
        lr.endWidth = routeLineWidth2D;
        pathPreview.pathHeightOffset = routeHeightOffset2D;
        pathPreview.CalculateAndDrawPath();
    }

    private void RestoreRouteLineDefaults()
    {
        if (pathPreview == null || !hasCachedLineState) return;
        LineRenderer lr = pathPreview.GetComponent<LineRenderer>();
        if (lr != null)
        {
            lr.startWidth = origLineWidth;
            lr.endWidth = origLineWidth;
        }
        pathPreview.pathHeightOffset = origPathHeightOffset;
        hasCachedLineState = false;
        pathPreview.CalculateAndDrawPath();
    }

    private void EnsureMapMarkersExist()
    {
        Material templateMat = null;
        if (pathPreview != null)
        {
            LineRenderer lr = pathPreview.GetComponent<LineRenderer>();
            if (lr != null && lr.sharedMaterial != null) templateMat = lr.sharedMaterial;
        }

        if (startMarkerObj == null)
        {
            startMarkerObj = CreateMarkerDisc("Map2D_StartMarker", AccentCyan, 3.2f, 5.5f, templateMat);
        }
        if (destMarkerObj == null)
        {
            destMarkerObj = CreateMarkerDisc("Map2D_DestMarker", new Color32(239, 68, 68, 255), 3.6f, 5.7f, templateMat);
        }
        if (destPulseObj == null)
        {
            destPulseObj = CreateMarkerDisc("Map2D_DestPulse", new Color32(245, 158, 11, 140), 5.0f, 5.3f, templateMat);
        }
    }

    private static GameObject CreateMarkerDisc(string name, Color color, float diameter, float yPos, Material templateMat)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        obj.name = name;
        Collider col = obj.GetComponent<Collider>();
        if (col != null) Destroy(col);

        obj.transform.position = new Vector3(0f, yPos, 0f);
        obj.transform.localScale = new Vector3(diameter, 0.25f, diameter);

        Renderer r = obj.GetComponent<Renderer>();
        if (r != null)
        {
            Material mat = null;
            if (templateMat != null)
            {
                mat = new Material(templateMat);
            }
            else
            {
                Shader fallbackShader = Shader.Find("Universal Render Pipeline/Unlit")
                                        ?? Shader.Find("Sprites/Default")
                                        ?? Shader.Find("Unlit/Color");
                if (fallbackShader != null)
                {
                    mat = new Material(fallbackShader);
                }
            }

            if (mat != null)
            {
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
                mat.color = color;
                r.sharedMaterial = mat;
            }
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
        return obj;
    }

    private void UpdateMarkersPositionAndPulse()
    {
        if (pathPreview == null) return;

        Vector3 startPos = pathPreview.startAnchor != null
            ? pathPreview.startAnchor.AnchorTransform.position
            : Vector3.zero;
        Vector3 destPos = pathPreview.destinationPoint != null
            ? pathPreview.destinationPoint.position
            : startPos;

        if (startMarkerObj != null)
        {
            startMarkerObj.transform.position = new Vector3(startPos.x, 5.5f, startPos.z);
        }
        if (destMarkerObj != null)
        {
            destMarkerObj.transform.position = new Vector3(destPos.x, 5.7f, destPos.z);
        }
        if (destPulseObj != null)
        {
            destPulseObj.transform.position = new Vector3(destPos.x, 5.3f, destPos.z);
            float pulse = 4.2f + Mathf.PingPong(Time.unscaledTime * 3.8f, 3.4f);
            destPulseObj.transform.localScale = new Vector3(pulse, 0.15f, pulse);
        }
    }

    /// <summary>
    /// Smoothly frames the 2D top-down camera to cover the full route from Start to Destination.
    /// </summary>
    public void FrameCurrentRoute()
    {
        if (map2DCamera == null) return;

        Vector3 startPos = Vector3.zero;
        Vector3 destPos = Vector3.zero;
        bool hasPoints = false;

        if (pathPreview != null && pathPreview.startAnchor != null && pathPreview.destinationPoint != null)
        {
            startPos = pathPreview.startAnchor.AnchorTransform.position;
            destPos = pathPreview.destinationPoint.position;
            hasPoints = true;
        }
        else if (campusMapRenderer != null)
        {
            startPos = destPos = campusMapRenderer.bounds.center;
            hasPoints = true;
        }

        if (!hasPoints) return;

        Vector3 mid = (startPos + destPos) * 0.5f;
        float dx = Mathf.Abs(startPos.x - destPos.x);
        float dz = Mathf.Abs(startPos.z - destPos.z);
        float aspect = Mathf.Max(0.4f, map2DCamera.aspect);

        // Compute orthographic size with generous padding for top/bottom HUD cards
        float neededHalfHeight = Mathf.Max(dz * 0.78f, (dx * 0.72f) / aspect) + 14f;
        targetOrthoSize = Mathf.Clamp(neededHalfHeight, minOrthoSize, maxOrthoSize);
        targetCamPos = ClampCameraToMap(new Vector3(mid.x, cameraHeight, mid.z));
        isSmoothFraming = true;
    }

    /// <summary>
    /// Called by Map2DTouchSurface on 1-finger drag / mouse drag.
    /// </summary>
    public void PanByScreenDelta(Vector2 screenDelta)
    {
        if (!Is2DModeActive || map2DCamera == null || Screen.height <= 0) return;

        isSmoothFraming = false;
        float worldPerPixel = (map2DCamera.orthographicSize * 2f) / Screen.height;
        Vector3 move = new Vector3(-screenDelta.x * worldPerPixel, 0f, -screenDelta.y * worldPerPixel);
        map2DCamera.transform.position = ClampCameraToMap(map2DCamera.transform.position + move);
    }

    /// <summary>
    /// Called by Map2DTouchSurface on mouse wheel scroll or pinch gesture.
    /// </summary>
    public void ZoomByFactor(float delta)
    {
        if (!Is2DModeActive || map2DCamera == null) return;

        isSmoothFraming = false;
        float next = map2DCamera.orthographicSize * (1f - delta);
        map2DCamera.orthographicSize = Mathf.Clamp(next, minOrthoSize, maxOrthoSize);
    }

    private void HandlePinchZoom()
    {
#if ENABLE_INPUT_SYSTEM
        var touches = Touch.activeTouches;
        if (touches.Count == 2)
        {
            float dist = Vector2.Distance(touches[0].screenPosition, touches[1].screenPosition);
            if (!isPinching)
            {
                isPinching = true;
                previousPinchDist = dist;
            }
            else if (previousPinchDist > 1f)
            {
                float ratio = (dist - previousPinchDist) / Mathf.Max(Screen.height, 1f);
                ZoomByFactor(ratio * 2.4f);
                previousPinchDist = dist;
            }
        }
        else
        {
            isPinching = false;
        }
#endif
    }

    private Vector3 ClampCameraToMap(Vector3 pos)
    {
        if (campusMapRenderer == null) return new Vector3(pos.x, cameraHeight, pos.z);
        Bounds b = campusMapRenderer.bounds;
        float topInsetZ = b.size.z * 0.15f;
        float cx = Mathf.Clamp(pos.x, b.min.x, b.max.x);
        float cz = Mathf.Clamp(pos.z, b.min.z, b.max.z - topInsetZ);
        return new Vector3(cx, cameraHeight, cz);
    }

    private void ShowModeHint(string message, Color color)
    {
        if (modeHintBanner != null) modeHintBanner.SetActive(true);
        if (modeHintText != null)
        {
            modeHintText.text = message;
            modeHintText.color = color;
        }
    }

    private void HandleLanguageChanged(bool _)
    {
        RefreshMapStyleButtonUI();
        if (Is2DModeActive && isNavigationOpen)
        {
            bool en = SettingsManager.UseEnglish;
            if (!IsDeviceArSupported)
            {
                ShowModeHint(
                    en ? "2D Map Mode active (ARCore not supported on this device)"
                       : "Mod Peta 2D aktif (ARCore tidak disokong pada peranti ini)",
                    AccentAmber);
            }
            else if (useBlueprintStyle)
            {
                ShowModeHint(
                    en ? "Blueprint View - Drag & Pinch Zoom"
                       : "Peta Blueprint - Seret & Zoom",
                    AccentCyan);
            }
            else
            {
                ShowModeHint(
                    en ? "2D Campus Map - Drag & Pinch Zoom"
                       : "Peta Kampus 2D - Seret & Zoom",
                    AccentCyan);
            }
        }
    }

    private void RefreshModeButtonsUI()
    {
        bool map2D = Is2DModeActive;

        if (arModeBg != null) arModeBg.color = map2D ? SurfaceDark : AccentCyan;
        if (arModeLabel != null) arModeLabel.color = map2D ? TextMuted : TextDark;

        if (map2DModeBg != null) map2DModeBg.color = map2D ? AccentCyan : SurfaceDark;
        if (map2DModeLabel != null) map2DModeLabel.color = map2D ? TextDark : TextMuted;
    }
}

/// <summary>
/// Transparent uGUI input surface placed behind HUD cards in 2D Map Mode.
/// Works seamlessly with Unity's New Input System (activeInputHandler = 1) on both
/// Android touchscreens and Unity Device Simulator!
/// </summary>
public class Map2DTouchSurface : MonoBehaviour, IDragHandler, IScrollHandler
{
    public Map2DNavigationController controller;

    public void OnDrag(PointerEventData eventData)
    {
#if ENABLE_INPUT_SYSTEM
        // Pause 1-finger pan while 2-finger pinch zoom is active
        if (Touch.activeTouches.Count >= 2) return;
#endif
        if (controller != null)
        {
            controller.PanByScreenDelta(eventData.delta);
        }
    }

    public void OnScroll(PointerEventData eventData)
    {
        if (controller != null)
        {
            controller.ZoomByFactor(eventData.scrollDelta.y * 0.12f);
        }
    }
}
