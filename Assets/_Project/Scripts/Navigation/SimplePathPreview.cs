using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Calculates a shortest A* path on Unity's NavMesh between a StartPointAnchor
/// and a destination Transform, draws the path with a LineRenderer,
/// and computes the remaining distance in meters.
/// </summary>
[RequireComponent(typeof(LineRenderer))]
public class SimplePathPreview : MonoBehaviour
{
    [Header("Navigation Points")]
    [Tooltip("Drag a GameObject with a StartPointAnchor script here.")]
    public StartPointAnchor startAnchor;

    [Tooltip("Drag your destination GameObject (e.g., Makmal Komputer 1) here.")]
    public Transform destinationPoint;

    [Tooltip("Optional: assign Main Camera here if you want live distance/path to follow you as you walk.")]
    public Transform liveUserTransform;

    [Header("Path Visual Settings")]
    [Tooltip("Lifts the drawn line slightly above the floor so it does not clip into the ground.")]
    public float pathHeightOffset = 0.25f;

    [Tooltip("If enabled, recalculates the path periodically while walking or testing.")]
    public bool updateContinuously = true;

    [Tooltip("Seconds between automatic NavMesh recalculations while updateContinuously is enabled (~8-10 Hz saves mobile CPU).")]
    public float recalculateIntervalSeconds = 0.12f;

    [Header("Live Output (Read-Only)")]
    [Tooltip("Total calculated path length in meters (1 Unity unit = 1 meter).")]
    [SerializeField] private float remainingDistanceMeters;

    [SerializeField] private string pathStatusMessage = "Not calculated yet";

    private const float NavMeshSampleMaxDistance = 10f;

    private LineRenderer lineRenderer;
    private NavMeshPath navMeshPath;
    private float nextRecalculateTime;

    /// <summary>
    /// Public read-only property so UI scripts can display the distance (e.g., "Baki: 50m").
    /// </summary>
    public float RemainingDistanceMeters => remainingDistanceMeters;

    /// <summary>
    /// Returns the latest NavMesh path corners so UI scripts can generate turn-by-turn text.
    /// </summary>
    public Vector3[] GetPathCorners()
    {
        return navMeshPath != null ? navMeshPath.corners : System.Array.Empty<Vector3>();
    }

    private void Awake()
    {
        // Grab the LineRenderer attached to this same GameObject.
        lineRenderer = GetComponent<LineRenderer>();
        navMeshPath = new NavMeshPath();

        // Basic beginner-friendly LineRenderer defaults
        lineRenderer.useWorldSpace = true;
        lineRenderer.startWidth = 0.2f;
        lineRenderer.endWidth = 0.2f;
    }

    private void Start()
    {
        // Calculate the path once as soon as the scene starts.
        CalculateAndDrawPath();
    }

    private void Update()
    {
        if (updateContinuously && Time.unscaledTime >= nextRecalculateTime)
        {
            nextRecalculateTime = Time.unscaledTime + Mathf.Max(0.05f, recalculateIntervalSeconds);
            CalculateAndDrawPath();
        }
    }

    /// <summary>
    /// Computes the NavMesh A* path, updates the LineRenderer, and calculates distance in meters.
    /// </summary>
    public void CalculateAndDrawPath()
    {
        if (startAnchor == null || destinationPoint == null)
        {
            pathStatusMessage = "Assign both Start Anchor and Destination Point in the Inspector.";
            lineRenderer.positionCount = 0;
            remainingDistanceMeters = 0f;
            return;
        }

        Vector3 rawStartPos = liveUserTransform != null
            ? liveUserTransform.position
            : startAnchor.AnchorTransform.position;
        Vector3 rawTargetPos = destinationPoint.position;

        // Project onto the baked NavMesh from ground level so ARCore camera eye-height does not break pathing.
        Vector3 startPos = SampleNavMeshPosition(rawStartPos);
        Vector3 targetPos = SampleNavMeshPosition(rawTargetPos);

        // Ask Unity's NavMesh to calculate the shortest walkable path (uses A* internally).
        bool pathFound = NavMesh.CalculatePath(startPos, targetPos, NavMesh.AllAreas, navMeshPath);

        if (!pathFound || navMeshPath.corners.Length < 2)
        {
            pathStatusMessage = "No valid path found. Make sure NavMesh is baked and both points sit on it.";
            lineRenderer.positionCount = 0;
            remainingDistanceMeters = 0f;
            return;
        }

        // Update status message (PathComplete = full route, PathPartial = blocked partway)
        pathStatusMessage = $"Status: {navMeshPath.status} ({navMeshPath.corners.Length} corners)";

        // Draw the path using LineRenderer
        Vector3[] corners = navMeshPath.corners;
        lineRenderer.positionCount = corners.Length;

        float totalDistance = 0f;

        for (int i = 0; i < corners.Length; i++)
        {
            // Lift each corner slightly above the floor
            Vector3 liftedCorner = corners[i] + Vector3.up * pathHeightOffset;
            lineRenderer.SetPosition(i, liftedCorner);

            // Sum the distance between each consecutive pair of corners
            if (i > 0)
            {
                totalDistance += Vector3.Distance(corners[i - 1], corners[i]);
            }
        }

        remainingDistanceMeters = Mathf.Round(totalDistance * 10f) / 10f; // Round to 1 decimal place
    }

    private static Vector3 SampleNavMeshPosition(Vector3 worldPos)
    {
        Vector3 groundPoint = new Vector3(worldPos.x, 0f, worldPos.z);
        return NavMesh.SamplePosition(groundPoint, out NavMeshHit hit, NavMeshSampleMaxDistance, NavMesh.AllAreas)
            ? hit.position
            : worldPos;
    }
}
