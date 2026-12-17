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

    [Header("Visual Polish (Runway Wave & Destination Beacon)")]
    [Tooltip("Animates arrows with a sequential forward runway pulse (like Google Maps Live View).")]
    public bool enableWavePulse = true;

    [Tooltip("Speed of the travelling wave pulse along the arrows.")]
    public float waveSpeed = 4.2f;

    [Tooltip("Phase offset between consecutive arrows along the path.")]
    public float wavePhaseStep = 0.75f;

    [Tooltip("Subtle vertical bobbing amplitude in meters.")]
    public float waveHoverHeight = 0.06f;

    [Tooltip("Extra scale multiplier at the peak of each pulse.")]
    public float waveScaleBoost = 0.16f;

    [Tooltip("Spawns a floating rotating 3D beacon marker at the destination.")]
    public bool enableDestinationBeacon = true;

    private const float NavMeshSampleMaxDistance = 10f;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private NavMeshPath navMeshPath;
    private readonly List<GameObject> arrowPool = new List<GameObject>();
    private readonly List<Vector3> arrowBasePositions = new List<Vector3>();
    private readonly List<Vector3> arrowBaseScales = new List<Vector3>();
    private readonly List<Renderer[]> arrowRenderers = new List<Renderer[]>();
    private readonly List<Color> arrowBaseColors = new List<Color>();
    private MaterialPropertyBlock propBlock;
    private int activeArrowCount;

    private GameObject destinationBeacon;
    private Vector3 beaconBasePos;

    private Vector3 lastSampledStartPos;
    private Vector3 lastSampledTargetPos;
    private bool hasBuiltOnce;

    private void Awake()
    {
        navMeshPath = new NavMeshPath();
        propBlock = new MaterialPropertyBlock();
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

        if (enableWavePulse)
        {
            AnimateRunwayWave();
        }

        if (enableDestinationBeacon)
        {
            AnimateDestinationBeacon();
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
            float halfSpacing = arrowSpacing * 0.5f;
            if (segmentLength <= halfSpacing)
            {
                continue;
            }

            float segStartDist = Mathf.Floor((segmentLength - halfSpacing) / arrowSpacing) * arrowSpacing + halfSpacing;

            // Spawn from nearest-to-user toward segmentEnd so activeArrowIndex increases forward along the path
            for (float d = segStartDist; d >= halfSpacing - 0.01f; d -= arrowSpacing)
            {
                Vector3 spawnPos = segmentEnd - direction * d;
                spawnPos.y += arrowHeightOffset;

                GameObject arrow = GetOrCreateArrow(activeArrowIndex);
                arrow.transform.SetPositionAndRotation(spawnPos, arrowRotation);
                arrow.transform.localScale = arrowBaseScales[activeArrowIndex];
                arrow.SetActive(true);

                arrowBasePositions[activeArrowIndex] = spawnPos;
                activeArrowIndex++;
            }
        }

        activeArrowCount = activeArrowIndex;

        // Hide any extra arrows left over in the pool from a longer previous path
        for (int i = activeArrowIndex; i < arrowPool.Count; i++)
        {
            arrowPool[i].SetActive(false);
        }

        UpdateDestinationBeaconPosition(targetPos);
    }

    private GameObject GetOrCreateArrow(int index)
    {
        if (index < arrowPool.Count)
        {
            return arrowPool[index];
        }

        GameObject newArrow = Instantiate(arrowPrefab, transform);
        arrowPool.Add(newArrow);
        arrowBasePositions.Add(newArrow.transform.position);
        arrowBaseScales.Add(newArrow.transform.localScale);

        Renderer[] rends = newArrow.GetComponentsInChildren<Renderer>(true);
        arrowRenderers.Add(rends);

        Color baseCol = new Color(0f, 0.9f, 1f, 1f);
        if (rends.Length > 0 && rends[0].sharedMaterial != null)
        {
            Material mat = rends[0].sharedMaterial;
            if (mat.HasProperty(BaseColorId)) baseCol = mat.GetColor(BaseColorId);
            else if (mat.HasProperty(ColorId)) baseCol = mat.GetColor(ColorId);
        }
        arrowBaseColors.Add(baseCol);

        return newArrow;
    }

    private void HideAllArrows()
    {
        activeArrowCount = 0;
        for (int i = 0; i < arrowPool.Count; i++)
        {
            arrowPool[i].SetActive(false);
        }

        if (destinationBeacon != null)
        {
            destinationBeacon.SetActive(false);
        }
    }

    private void AnimateRunwayWave()
    {
        if (activeArrowCount <= 0) return;

        float t = Time.time * waveSpeed;
        for (int i = 0; i < activeArrowCount; i++)
        {
            GameObject arrow = arrowPool[i];
            if (arrow == null || !arrow.activeSelf) continue;

            // Smooth forward-travelling pulse peak
            float wave = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t - i * wavePhaseStep)), 2f);

            Vector3 basePos = arrowBasePositions[i];
            arrow.transform.position = new Vector3(basePos.x, basePos.y + wave * waveHoverHeight, basePos.z);
            arrow.transform.localScale = arrowBaseScales[i] * (1f + wave * waveScaleBoost);

            Renderer[] rends = arrowRenderers[i];
            if (rends != null && rends.Length > 0)
            {
                Color baseCol = arrowBaseColors[i];
                Color pulsedCol = Color.Lerp(baseCol * 0.78f, Color.Lerp(baseCol, Color.white, 0.35f), wave);
                pulsedCol.a = baseCol.a;

                propBlock.Clear();
                propBlock.SetColor(BaseColorId, pulsedCol);
                propBlock.SetColor(ColorId, pulsedCol);
                propBlock.SetColor(EmissionColorId, pulsedCol * (0.4f + wave * 1.1f));

                for (int r = 0; r < rends.Length; r++)
                {
                    if (rends[r] != null)
                    {
                        rends[r].SetPropertyBlock(propBlock);
                    }
                }
            }
        }
    }

    private void UpdateDestinationBeaconPosition(Vector3 targetGroundPos)
    {
        if (!enableDestinationBeacon)
        {
            if (destinationBeacon != null) destinationBeacon.SetActive(false);
            return;
        }

        if (destinationBeacon == null)
        {
            destinationBeacon = CreateDestinationBeacon();
        }

        beaconBasePos = new Vector3(targetGroundPos.x, arrowHeightOffset + 0.75f, targetGroundPos.z);
        destinationBeacon.transform.position = beaconBasePos;
        destinationBeacon.SetActive(true);
    }

    private void AnimateDestinationBeacon()
    {
        if (destinationBeacon == null || !destinationBeacon.activeSelf) return;

        float bob = Mathf.Sin(Time.time * 2.6f) * 0.12f;
        destinationBeacon.transform.position = new Vector3(beaconBasePos.x, beaconBasePos.y + bob, beaconBasePos.z);
        destinationBeacon.transform.Rotate(0f, 75f * Time.deltaTime, 0f, Space.World);
    }

    private GameObject CreateDestinationBeacon()
    {
        GameObject root = new GameObject("AR_DestinationBeacon");
        root.transform.SetParent(transform, false);

        Shader urpShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (urpShader == null) urpShader = Shader.Find("Unlit/Color");

        // Rotating Amber/Cyan Diamond Core
        GameObject diamond = GameObject.CreatePrimitive(PrimitiveType.Cube);
        diamond.name = "BeaconDiamond";
        diamond.transform.SetParent(root.transform, false);
        diamond.transform.localScale = new Vector3(0.36f, 0.36f, 0.36f);
        diamond.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
        Destroy(diamond.GetComponent<Collider>());

        if (urpShader != null)
        {
            Material mat = new Material(urpShader);
            mat.color = new Color(0.96f, 0.62f, 0.04f, 1f); // PMJWay Amber
            diamond.GetComponent<Renderer>().sharedMaterial = mat;
        }

        // Outer Cyan Halo Ring
        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "BeaconHalo";
        ring.transform.SetParent(root.transform, false);
        ring.transform.localPosition = new Vector3(0f, -0.45f, 0f);
        ring.transform.localScale = new Vector3(0.75f, 0.02f, 0.75f);
        Destroy(ring.GetComponent<Collider>());

        if (urpShader != null)
        {
            Material ringMat = new Material(urpShader);
            ringMat.color = new Color(0f, 0.9f, 1f, 0.85f); // PMJWay Cyan
            ring.GetComponent<Renderer>().sharedMaterial = ringMat;
        }

        return root;
    }

    private static Vector3 SampleNavMeshPosition(Vector3 worldPos)
    {
        Vector3 groundPoint = new Vector3(worldPos.x, 0f, worldPos.z);
        return NavMesh.SamplePosition(groundPoint, out NavMeshHit hit, NavMeshSampleMaxDistance, NavMesh.AllAreas)
            ? hit.position
            : worldPos;
    }
}
