using System;
using System.Collections;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

/// <summary>
/// Provides 1:1 outdoor GPS (Latitude/Longitude) to Unity (X, Z) world-space calibration
/// and compass heading for PMJWay, with Android runtime FineLocation permission handling
/// and localized BM/EN status messages via <see cref="SettingsManager"/>.
/// </summary>
public class GpsOutdoorAnchor : MonoBehaviour
{
    private const float LocationDesiredAccuracyMeters = 5f;
    private const float LocationUpdateDistanceMeters = 1f;
    private const float InitializationTimeoutSeconds = 20f;
    private const float PermissionWaitTimeoutSeconds = 20f;
    private const double MetersPerDegreeLatitude = 111320.0;

    private enum GpsState
    {
        Stopped,
        RequestingPermission,
        PermissionDenied,
        LocationDisabledByUser,
        Initializing,
        TimedOut,
        Failed,
        SearchingSignal,
        WeakSignal,
        Ready
    }

    [Header("GPS Reference Calibration (1:1 Scale)")]
    [Tooltip("Real-world latitude corresponding to Reference Unity Point.")]
    public double referenceLatitude = 2.41589513;

    [Tooltip("Real-world longitude corresponding to Reference Unity Point.")]
    public double referenceLongitude = 103.82773806;

    [Tooltip("Optional Unity Transform matching the reference Lat/Lon. Defaults to Vector3.zero if null.")]
    public Transform referenceUnityPoint;

    [Header("GPS Quality & Startup")]
    [Tooltip("Maximum acceptable horizontal accuracy (meters) before GPS is considered ready.")]
    public float maxAcceptableAccuracyMeters = 20f;

    [Tooltip("If enabled, requests permission and starts GPS automatically on Start.")]
    public bool autoStartGpsOnLaunch = false;

    /// <summary>
    /// True when the device location service is running and horizontal accuracy is within <see cref="maxAcceptableAccuracyMeters"/>.
    /// </summary>
    public bool IsGpsReady { get; private set; }

    /// <summary>
    /// Latest reported horizontal GPS accuracy in meters (0 if unavailable).
    /// </summary>
    public float HorizontalAccuracyMeters { get; private set; }

    /// <summary>
    /// Localized (BM/EN) human-readable GPS status message for UI display.
    /// </summary>
    public string StatusMessage { get; private set; } = string.Empty;

    private Coroutine startRoutine;
    private GpsState currentState = GpsState.Stopped;
    private int lastDisplayedAccuracy = -1;
    private bool lastLanguageEnglish;

    private void OnEnable()
    {
        SettingsManager.OnLanguageChanged += HandleLanguageChanged;
    }

    private void OnDisable()
    {
        SettingsManager.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void Start()
    {
        lastLanguageEnglish = SettingsManager.UseEnglish;

        if (startRoutine == null && Input.location.status == LocationServiceStatus.Stopped)
        {
            SetState(false, 0f, GpsState.Stopped);
        }

        if (autoStartGpsOnLaunch)
        {
            StartGpsService();
        }
    }

    private void Update()
    {
        if (Input.location.status == LocationServiceStatus.Running)
        {
            RefreshRunningStatus();
        }
        else if (IsGpsReady && Input.location.status != LocationServiceStatus.Initializing)
        {
            GpsState fallbackState = Input.location.status == LocationServiceStatus.Failed
                ? GpsState.Failed
                : GpsState.Stopped;
            SetState(false, 0f, fallbackState);
        }
    }

    private void OnDestroy()
    {
        StopGpsService();
    }

    /// <summary>
    /// Requests Android FineLocation permission if needed, then starts Unity's location
    /// and compass services with an initialization timeout guard.
    /// </summary>
    public void StartGpsService()
    {
        if (startRoutine != null)
        {
            return;
        }

        if (Input.location.status == LocationServiceStatus.Running)
        {
            Input.compass.enabled = true;
            RefreshRunningStatus();
            return;
        }

        startRoutine = StartCoroutine(StartGpsRoutine());
    }

    /// <summary>
    /// Stops any active GPS startup coroutine, location service, and compass updates.
    /// </summary>
    public void StopGpsService()
    {
        if (startRoutine != null)
        {
            StopCoroutine(startRoutine);
            startRoutine = null;
        }

        if (Input.location.status == LocationServiceStatus.Running ||
            Input.location.status == LocationServiceStatus.Initializing)
        {
            Input.location.Stop();
        }

        Input.compass.enabled = false;
        SetState(false, 0f, GpsState.Stopped);
    }

    /// <summary>
    /// Converts the latest GPS reading to Unity world coordinates (Y = 0) and compass heading.
    /// Returns false if GPS is not running or horizontal accuracy exceeds <see cref="maxAcceptableAccuracyMeters"/>.
    /// </summary>
    public bool TryGetUnityWorldPosition(out Vector3 worldPos, out float headingDegrees)
    {
        worldPos = Vector3.zero;
        headingDegrees = 0f;

        if (Input.location.status != LocationServiceStatus.Running)
        {
            return false;
        }

        RefreshRunningStatus();
        if (!IsGpsReady)
        {
            return false;
        }

        LocationInfo data = Input.location.lastData;
        Vector3 offset = LatLonToUnityOffset(
            data.latitude,
            data.longitude,
            referenceLatitude,
            referenceLongitude);

        Vector3 refOrigin = referenceUnityPoint != null ? referenceUnityPoint.position : Vector3.zero;
        worldPos = new Vector3(refOrigin.x + offset.x, 0f, refOrigin.z + offset.z);

        float rawHeading = Input.compass.enabled ? Input.compass.trueHeading : 0f;
        if (float.IsNaN(rawHeading) || float.IsInfinity(rawHeading) || rawHeading < 0f)
        {
            headingDegrees = 0f;
        }
        else
        {
            headingDegrees = rawHeading;
        }

        return true;
    }

    /// <summary>
    /// Converts a WGS84 latitude/longitude pair into a 1:1 metric Unity (X, 0, Z) offset
    /// relative to <paramref name="refLat"/> and <paramref name="refLon"/>.
    /// </summary>
    public static Vector3 LatLonToUnityOffset(double lat, double lon, double refLat, double refLon)
    {
        double deltaZ = (lat - refLat) * MetersPerDegreeLatitude;
        double deltaX = (lon - refLon) * MetersPerDegreeLatitude * Math.Cos(refLat * Math.PI / 180.0);
        return new Vector3((float)deltaX, 0f, (float)deltaZ);
    }

    private IEnumerator StartGpsRoutine()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!Permission.HasUserAuthorizedPermission(Permission.FineLocation))
        {
            SetState(false, 0f, GpsState.RequestingPermission);
            Permission.RequestUserPermission(Permission.FineLocation);

            float permElapsed = 0f;
            bool sawFocusLoss = false;

            while (!Permission.HasUserAuthorizedPermission(Permission.FineLocation) &&
                   permElapsed < PermissionWaitTimeoutSeconds)
            {
                if (!Application.isFocused)
                {
                    sawFocusLoss = true;
                }
                else if (sawFocusLoss)
                {
                    yield return new WaitForSecondsRealtime(0.2f);
                    break;
                }

                permElapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            if (!Permission.HasUserAuthorizedPermission(Permission.FineLocation))
            {
                SetState(false, 0f, GpsState.PermissionDenied);
                startRoutine = null;
                yield break;
            }
        }
#endif

        if (!Input.location.isEnabledByUser)
        {
            SetState(false, 0f, GpsState.LocationDisabledByUser);
            startRoutine = null;
            yield break;
        }

        SetState(false, 0f, GpsState.Initializing);
        Input.location.Start(LocationDesiredAccuracyMeters, LocationUpdateDistanceMeters);
        Input.compass.enabled = true;

        float elapsed = 0f;
        while (Input.location.status == LocationServiceStatus.Initializing &&
               elapsed < InitializationTimeoutSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        if (Input.location.status == LocationServiceStatus.Initializing)
        {
            Input.location.Stop();
            Input.compass.enabled = false;
            SetState(false, 0f, GpsState.TimedOut);
            startRoutine = null;
            yield break;
        }

        if (Input.location.status != LocationServiceStatus.Running)
        {
            Input.location.Stop();
            Input.compass.enabled = false;
            SetState(false, 0f, GpsState.Failed);
            startRoutine = null;
            yield break;
        }

        RefreshRunningStatus();
        startRoutine = null;
    }

    private void RefreshRunningStatus()
    {
        LocationInfo data = Input.location.lastData;
        float accuracy = data.horizontalAccuracy;

        if (float.IsNaN(accuracy) || float.IsInfinity(accuracy) || accuracy <= 0f)
        {
            SetState(false, 0f, GpsState.SearchingSignal);
            return;
        }

        if (accuracy > maxAcceptableAccuracyMeters)
        {
            SetState(false, accuracy, GpsState.WeakSignal);
            return;
        }

        SetState(true, accuracy, GpsState.Ready);
    }

    private void HandleLanguageChanged(bool useEnglish)
    {
        lastLanguageEnglish = useEnglish;
        UpdateStatusMessage();
    }

    private void SetState(bool ready, float accuracyMeters, GpsState newState)
    {
        int roundedAccuracy = Mathf.Max(0, Mathf.RoundToInt(accuracyMeters));
        bool languageChanged = lastLanguageEnglish != SettingsManager.UseEnglish;
        bool stateChanged = IsGpsReady != ready ||
                            currentState != newState ||
                            lastDisplayedAccuracy != roundedAccuracy ||
                            languageChanged;

        IsGpsReady = ready;
        HorizontalAccuracyMeters = accuracyMeters;
        currentState = newState;
        lastDisplayedAccuracy = roundedAccuracy;
        lastLanguageEnglish = SettingsManager.UseEnglish;

        if (stateChanged || string.IsNullOrEmpty(StatusMessage))
        {
            UpdateStatusMessage();
        }
    }

    private void UpdateStatusMessage()
    {
        bool en = SettingsManager.UseEnglish;
        int roundedAccuracy = Mathf.Max(0, Mathf.RoundToInt(HorizontalAccuracyMeters));

        switch (currentState)
        {
            case GpsState.Stopped:
                StatusMessage = en ? "GPS: Inactive" : "GPS: Tidak Aktif";
                break;
            case GpsState.RequestingPermission:
                StatusMessage = en ? "Requesting GPS permission..." : "Meminta kebenaran GPS...";
                break;
            case GpsState.PermissionDenied:
                StatusMessage = en ? "GPS permission denied." : "Kebenaran GPS ditolak.";
                break;
            case GpsState.LocationDisabledByUser:
                StatusMessage = en ? "Device GPS is turned off." : "GPS peranti dimatikan.";
                break;
            case GpsState.Initializing:
            case GpsState.SearchingSignal:
                StatusMessage = en ? "Searching for GPS signal..." : "Mencari isyarat GPS...";
                break;
            case GpsState.TimedOut:
                StatusMessage = en ? "GPS timed out. Please try again." : "Masa GPS tamat. Sila cuba lagi.";
                break;
            case GpsState.Failed:
                StatusMessage = en ? "Unable to start GPS service." : "Gagal memulakan perkhidmatan GPS.";
                break;
            case GpsState.WeakSignal:
                StatusMessage = en
                    ? $"Weak GPS signal (±{roundedAccuracy}m)..."
                    : $"Isyarat GPS lemah (±{roundedAccuracy}m)...";
                break;
            case GpsState.Ready:
                StatusMessage = en
                    ? $"GPS: ±{roundedAccuracy}m (Ready)"
                    : $"GPS: ±{roundedAccuracy}m (Sedia)";
                break;
        }
    }

    private void OnDrawGizmos()
    {
        Vector3 origin = referenceUnityPoint != null ? referenceUnityPoint.position : Vector3.zero;
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(origin, 0.5f);
    }
}
