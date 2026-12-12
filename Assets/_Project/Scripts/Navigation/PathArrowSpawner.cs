using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Spawns and aligns 3D directional arrow prefabs along the calculated NavMesh path.
/// Attach this to PathPreviewManager (or any manager GameObject).
/// </summary>
public class PathArrowSpawner : MonoBehaviour
{
    [Header("Navigation Points")]
    [Tooltip("Drag your StartPointAnchor here (can be the same one used in SimplePathPreview).")]
    public StartPointAnchor startAnchor;

    [Tooltip("Drag your destination Transform here.")]
    public Transform destinationPoint;

    [Tooltip("Optional: assign Main Camera here so arrows update from your live walking position.")]
    public Transform liveUserTransform;

    [Header("3D Arrow Settings")]
    [Tooltip("Drag your 3D Arrow Prefab from Assets/_Project/Prefabs/ here.")]
    public GameObject arrowPrefab;

    [Tooltip("Distance in meters between each 3D arrow along the path.")]
    public float arrowSpacing = 3.0f;

    [Tooltip("Height in meters above the floor where the arrows float.")]
    public float arrowHeightOffset = 0.6f;

    [Tooltip("If enabled, updates arrow positions automatically when points move.")]
    public bool updateContinuously = true;

    [Tooltip("Minimum movement in meters before refreshing arrows (reduces ARCore micro-jitter when standing still).")]
    public float minMoveDistanceToRefresh = 0.25f;

    private const float NavMeshSampleMaxDistance = 10f;

    private NavMeshPath navMeshPath;
    private readonly List<GameObject> arrowPool = new List<GameObject>();
    private Vector3 lastSampledStartPos;
    private Vector3 lastSampledTargetPos;
    private bool hasBuiltOnce;

    private void Awake()
    {
        navMeshPath = new NavMeshPath();
    }

    private void Start()
    {
        UpdateArrows(force: true);
    }

    private void Update()
    {
        if (updateContinuously)
        {
            UpdateArrows(force: false);
        }
    }

    /// <summary>
    /// Forces an immediate arrow refresh (used by UI when switching start/destination).
    /// </summary>
    public void UpdateArrows()
    {
        UpdateArrows(force: true);
    }

    /// <summary>
    /// Calculates the NavMesh path and places pooled 3D arrows pointing along each segment.
    /// </summary>
    public void UpdateArrows(bool force)
    {
        if (startAnchor == null || destinationPoint == null || arrowPrefab == null)
        {
            HideAllArrows();
            hasBuiltOnce = false;
            return;
        }

        Vector3 rawStartPos = liveUserTransform != null
            ? liveUserTransform.position
            : startAnchor.AnchorTransform.position;
        Vector3 rawTargetPos = destinationPoint.position;

        // Skip rebuilding if user/target barely moved (prevents ARCore micro-jitter flicker)
        if (!force && hasBuiltOnce)
        {
            float startMove = Vector3.Distance(rawStartPos, lastSampledStartPos);
            float targetMove = Vector3.Distance(rawTargetPos, lastSampledTargetPos);
            if (startMove < minMoveDistanceToRefresh && targetMove < minMoveDistanceToRefresh)
            {
                return;
            }
        }

        lastSampledStartPos = rawStartPos;
        lastSampledTargetPos = rawTargetPos;
        hasBuiltOnce = true;

        // Project onto the baked NavMesh from ground level so ARCore camera eye-height does not break pathing.
        Vector3 startPos = SampleNavMeshPosition(rawStartPos);
        Vector3 targetPos = SampleNavMeshPosition(rawTargetPos);

        if (!NavMesh.CalculatePath(startPos, targetPos, NavMesh.AllAreas, navMeshPath) ||
            navMeshPath.corners.Length < 2)
        {
            HideAllArrows();
            return;
        }

        Vector3[] corners = navMeshPath.corners;
        int activeArrowIndex = 0;

        // Walk along each straight segment between consecutive NavMesh corners
        for (int i = 0; i < corners.Length - 1; i++)
        {
            Vector3 segmentStart = corners[i];
            Vector3 segmentEnd = corners[i + 1];
            Vector3 segmentVector = segmentEnd - segmentStart;
            float segmentLength = segmentVector.magnitude;

            if (segmentLength < 0.1f)
            {
                continue;
            }

            Vector3 direction = segmentVector.normalized;
            Quaternion arrowRotation = Quaternion.LookRotation(direction, Vector3.up);

            // Place arrows backwards from the fixed segmentEnd so they stay anchored
            // in world space on the floor and pass behind you as you walk forward.
            float distFromEnd = arrowSpacing * 0.5f;
            while (distFromEnd < segmentLength)
            {
                Vector3 spawnPos = segmentEnd - direction * distFromEnd;
                spawnPos.y += arrowHeightOffset;

                GameObject arrow = GetOrCreateArrow(activeArrowIndex);
                arrow.transform.SetPositionAndRotation(spawnPos, arrowRotation);
                arrow.SetActive(true);

                activeArrowIndex++;
                distFromEnd += arrowSpacing;
            }
        }

        // Hide any extra arrows left over in the pool from a longer previous path
        for (int i = activeArrowIndex; i < arrowPool.Count; i++)
        {
            arrowPool[i].SetActive(false);
        }
    }

    private GameObject GetOrCreateArrow(int index)
    {
        if (index < arrowPool.Count)
        {
            return arrowPool[index];
        }

        GameObject newArrow = Instantiate(arrowPrefab, transform);
        arrowPool.Add(newArrow);
        return newArrow;
    }

    private void HideAllArrows()
    {
        for (int i = 0; i < arrowPool.Count; i++)
        {
            arrowPool[i].SetActive(false);
        }
    }

    private static Vector3 SampleNavMeshPosition(Vector3 worldPos)
    {
        Vector3 groundPoint = new Vector3(worldPos.x, 0f, worldPos.z);
        return NavMesh.SamplePosition(groundPoint, out NavMeshHit hit, NavMeshSampleMaxDistance, NavMesh.AllAreas)
            ? hit.position
            : worldPos;
    }
}
