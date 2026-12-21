using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Live AR Navigation "On-Track" & off-screen direction indicator.
/// Solves the common first-sight issue where users open AR Navigation facing away
/// from the 3D floor arrows by showing a compact status pill + smoothly rotating
/// compass chevron pointing directly toward the next NavMesh waypoint.
/// </summary>
public class PathGuidanceIndicator : MonoBehaviour
{
    public enum GuidanceState
    {
        Searching,
        OnTrack,
        TurnToPath,
        OffRoute
    }

    [Header("Navigation References")]
    [Tooltip("Auto-found in scene if left empty.")]
    public SimplePathPreview pathPreview;

    [Tooltip("Optional user camera/transform. Falls back to pathPreview.liveUserTransform or Camera.main.")]
    public Transform userTransform;

    [Header("UI References")]
    [Tooltip("Background pill Image of the On-Track badge.")]
    public Image pillBackground;

    [Tooltip("Thin border Image around the pill (shadcn/Material 3 crisp outline).")]
    public Image pillBorder;

    [Tooltip("Circular badge Image behind the directional arrow.")]
    public Image arrowCircleBackground;

    [Tooltip("RectTransform of the upward-pointing arrow icon (rotated in Z).")]
    public RectTransform directionalArrow;

    [Tooltip("Image component of the directional arrow icon.")]
    public Image directionalArrowImage;

    [Tooltip("Main status headline (e.g. ON TRACK / BELOK KANAN / TERKELUAR LALUAN).")]
    public TMP_Text statusLabel;

    [Tooltip("Short helper subtitle (e.g. 'Ikut anak panah AR' or 'Pusing 65° ke kanan').")]
    public TMP_Text detailLabel;

    [Header("Thresholds")]
    [Tooltip("Maximum angle (degrees) between camera forward and next waypoint to count as On Track.")]
    public float onTrackAngleThreshold = 35f;

    [Tooltip("Angle (degrees) beyond which the user should be told to Turn Around.")]
    public float turnAroundAngleThreshold = 120f;

    [Tooltip("Maximum distance (meters) from the path segment before showing Off Route.")]
    public float offRouteDistanceMeters = 4.5f;

    [Tooltip("Look-ahead distance along the path when picking the direction target.")]
    public float lookAheadMeters = 3.0f;

    [Header("Smoothing & Feedback")]
    public float arrowLerpSpeed = 10f;
    public bool enableHapticOnOffRoute = true;
    public float hapticCooldownSeconds = 8f;

    [Header("Colors (shadcn / Material 3)")]
    public Color onTrackBg = new Color32(11, 35, 36, 224);
    public Color onTrackAccent = new Color32(16, 185, 129, 255);      // Emerald #10B981

    public Color turnBg = new Color32(41, 30, 11, 230);
    public Color turnAccent = new Color32(245, 158, 11, 255);         // Amber #F59E0B

    public Color offRouteBg = new Color32(44, 16, 22, 235);
    public Color offRouteAccent = new Color32(239, 68, 68, 255);      // Red #EF4444

    public Color searchingBg = new Color32(11, 25, 44, 220);
    public Color searchingAccent = new Color32(148, 163, 184, 255);   // Slate #94A3B8

    private GuidanceState lastState = GuidanceState.Searching;
    private float currentArrowAngleZ;
    private float lastHapticTime = -999f;

    private void Awake()
    {
        AutoFindReferences();
    }

    private void OnEnable()
    {
        AutoFindReferences();
        lastState = GuidanceState.Searching;
        currentArrowAngleZ = 0f;
        UpdateVisuals(GuidanceState.Searching, 0f, 0f, force: true);
    }

    private void Update()
    {
        AutoFindReferences();

        if (pathPreview == null || userTransform == null)
        {
            UpdateVisuals(GuidanceState.Searching, 0f, 0f);
            return;
        }

        Vector3[] corners = pathPreview.GetPathCorners();
        if (corners == null || corners.Length < 2)
        {
            UpdateVisuals(GuidanceState.Searching, 0f, 0f);
            return;
        }

        Vector3 userPos = userTransform.position;
        Vector2 userPos2D = new Vector2(userPos.x, userPos.z);

        // Compute horizontal forward direction (ignore camera pitch looking down at floor)
        Vector3 flatForward = userTransform.forward;
        flatForward.y = 0f;
        if (flatForward.sqrMagnitude < 0.001f)
        {
            flatForward = Vector3.forward;
        }
        flatForward.Normalize();

        // 1. Find closest distance to any segment of the NavMesh path
        float minDistToPath = FindDistanceToPath(userPos2D, corners);

        // 2. Pick a stable look-ahead target on the path ahead of the user
        Vector3 targetPoint = GetLookAheadPoint(userPos2D, corners, lookAheadMeters);
        Vector3 toTarget = targetPoint - userPos;
        toTarget.y = 0f;

        if (toTarget.sqrMagnitude < 0.01f)
        {
            UpdateVisuals(GuidanceState.OnTrack, 0f, minDistToPath);
            return;
        }
        toTarget.Normalize();

        // Signed angle: positive = target is to the RIGHT of camera forward, negative = LEFT
        float signedAngleRight = Vector3.SignedAngle(flatForward, toTarget, Vector3.up);
        float absAngle = Mathf.Abs(signedAngleRight);

        // UI Z rotation: Unity UI rotates counter-clockwise for positive Z,
        // so negate signedAngleRight so +RIGHT rotates clockwise.
        float targetArrowZ = -signedAngleRight;
        currentArrowAngleZ = Mathf.LerpAngle(currentArrowAngleZ, targetArrowZ, Time.unscaledDeltaTime * arrowLerpSpeed);

        if (directionalArrow != null)
        {
            directionalArrow.localEulerAngles = new Vector3(0f, 0f, currentArrowAngleZ);
        }

        GuidanceState state;
        if (minDistToPath > offRouteDistanceMeters)
        {
            state = GuidanceState.OffRoute;
        }
        else if (absAngle > onTrackAngleThreshold)
        {
            state = GuidanceState.TurnToPath;
        }
        else
        {
            state = GuidanceState.OnTrack;
        }

        if (state == GuidanceState.OffRoute && lastState != GuidanceState.OffRoute)
        {
            TryHapticFeedback();
        }

        UpdateVisuals(state, signedAngleRight, minDistToPath);
    }

    private void AutoFindReferences()
    {
        if (pathPreview == null)
        {
            pathPreview = FindFirstObjectByType<SimplePathPreview>();
        }

        if (userTransform == null)
        {
            if (pathPreview != null && pathPreview.liveUserTransform != null)
            {
                userTransform = pathPreview.liveUserTransform;
            }
            else if (Camera.main != null)
            {
                userTransform = Camera.main.transform;
            }
        }
    }

    private void UpdateVisuals(GuidanceState state, float signedAngleRight, float distToPath, bool force = false)
    {
        bool useEnglish = SettingsManager.UseEnglish;
        bool stateChanged = force || state != lastState;
        lastState = state;

        Color bg = searchingBg;
        Color accent = searchingAccent;
        string headline;
        string detail;

        float absAngle = Mathf.Round(Mathf.Abs(signedAngleRight));
        int distRounded = Mathf.Max(1, Mathf.RoundToInt(distToPath));

        switch (state)
        {
            case GuidanceState.OnTrack:
                bg = onTrackBg;
                accent = onTrackAccent;
                headline = useEnglish ? "ON TRACK" : "DI LALUAN";
                detail = useEnglish ? "Follow the AR arrows ahead" : "Ikut anak panah AR di depan";
                break;

            case GuidanceState.TurnToPath:
                bg = turnBg;
                accent = turnAccent;
                if (absAngle >= turnAroundAngleThreshold)
                {
                    headline = useEnglish ? "TURN AROUND" : "PUSING BELAKANG";
                    detail = useEnglish ? "Path is behind you" : "Laluan AR berada di belakang anda";
                }
                else if (signedAngleRight > 0f)
                {
                    headline = useEnglish ? $"TURN RIGHT {absAngle:0}°" : $"PUSING KANAN {absAngle:0}°";
                    detail = useEnglish ? "Rotate phone to see AR path" : "Pusing telefon untuk lihat laluan AR";
                }
                else
                {
                    headline = useEnglish ? $"TURN LEFT {absAngle:0}°" : $"PUSING KIRI {absAngle:0}°";
                    detail = useEnglish ? "Rotate phone to see AR path" : "Pusing telefon untuk lihat laluan AR";
                }
                break;

            case GuidanceState.OffRoute:
                bg = offRouteBg;
                accent = offRouteAccent;
                headline = useEnglish ? "OFF ROUTE" : "TERKELUAR LALUAN";
                detail = useEnglish
                    ? $"Move ~{distRounded}m toward the arrow"
                    : $"Bergerak ~{distRounded}m ikut arah panah";
                break;

            default:
                bg = searchingBg;
                accent = searchingAccent;
                headline = useEnglish ? "LOCATING PATH..." : "MENCARI LALUAN...";
                detail = useEnglish ? "Point camera toward the floor" : "Halakan kamera ke arah lantai";
                break;
        }

        if (stateChanged)
        {
            if (pillBackground != null) pillBackground.color = bg;
            if (pillBorder != null) pillBorder.color = new Color(accent.r, accent.g, accent.b, 0.55f);
            if (arrowCircleBackground != null) arrowCircleBackground.color = new Color(accent.r, accent.g, accent.b, 0.22f);
            if (directionalArrowImage != null) directionalArrowImage.color = accent;
            if (statusLabel != null) statusLabel.color = accent;
        }

        if (statusLabel != null) statusLabel.text = headline;
        if (detailLabel != null) detailLabel.text = detail;
    }

    private static float FindDistanceToPath(Vector2 point, Vector3[] corners)
    {
        float minDist = float.MaxValue;
        for (int i = 0; i < corners.Length - 1; i++)
        {
            Vector2 a = new Vector2(corners[i].x, corners[i].z);
            Vector2 b = new Vector2(corners[i + 1].x, corners[i + 1].z);
            float d = DistancePointToSegment(point, a, b);
            if (d < minDist)
            {
                minDist = d;
            }
        }
        return minDist;
    }

    private static Vector3 GetLookAheadPoint(Vector2 userPos2D, Vector3[] corners, float lookAhead)
    {
        // Find closest segment first
        int closestSeg = 0;
        float minDist = float.MaxValue;
        Vector2 closestPoint = new Vector2(corners[0].x, corners[0].z);

        for (int i = 0; i < corners.Length - 1; i++)
        {
            Vector2 a = new Vector2(corners[i].x, corners[i].z);
            Vector2 b = new Vector2(corners[i + 1].x, corners[i + 1].z);
            Vector2 proj = ProjectPointOntoSegment(userPos2D, a, b);
            float d = Vector2.Distance(userPos2D, proj);
            if (d < minDist)
            {
                minDist = d;
                closestSeg = i;
                closestPoint = proj;
            }
        }

        // Walk forward along the remaining path segments by lookAhead distance
        float remaining = lookAhead;
        Vector2 curr = closestPoint;

        for (int i = closestSeg; i < corners.Length - 1; i++)
        {
            Vector2 next = new Vector2(corners[i + 1].x, corners[i + 1].z);
            float segLen = Vector2.Distance(curr, next);
            if (segLen >= remaining && segLen > 0.001f)
            {
                Vector2 target2D = Vector2.Lerp(curr, next, remaining / segLen);
                float y = Mathf.Lerp(corners[i].y, corners[i + 1].y, remaining / segLen);
                return new Vector3(target2D.x, y, target2D.y);
            }
            remaining -= segLen;
            curr = next;
        }

        return corners[corners.Length - 1];
    }

    private static float DistancePointToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        return Vector2.Distance(p, ProjectPointOntoSegment(p, a, b));
    }

    private static Vector2 ProjectPointOntoSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float sqrLen = ab.sqrMagnitude;
        if (sqrLen < 0.0001f) return a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / sqrLen);
        return a + ab * t;
    }

    private void TryHapticFeedback()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!enableHapticOnOffRoute) return;
        if (Time.unscaledTime - lastHapticTime < hapticCooldownSeconds) return;
        lastHapticTime = Time.unscaledTime;
        Handheld.Vibrate();
#endif
    }
}
