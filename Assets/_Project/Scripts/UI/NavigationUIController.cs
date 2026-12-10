using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Connects the PMJWay UI (Start Point dropdown, Destination dropdown, live Distance text,
/// and Next-Step / Arrival instruction text) to SimplePathPreview and PathArrowSpawner.
/// </summary>
public class NavigationUIController : MonoBehaviour
{
    [Header("Navigation Managers")]
    public SimplePathPreview pathPreview;
    public PathArrowSpawner arrowSpawner;

    [Header("Optional Walking Test / AR Origin")]
    [Tooltip("Assign Main Camera here so distance & arrows follow your live position.")]
    public Transform liveUserTransform;

    [Tooltip("For ARCore (PMJ_ARNavigation): assign 'XR Origin (Mobile AR)' here so the AR world aligns to the chosen Start Anchor.")]
    public Transform xrOriginTransform;

    [Header("UI Elements (TextMeshPro)")]
    public TMP_Dropdown startPointDropdown;
    public TMP_Dropdown destinationDropdown;
    public TMP_Text distanceText;

    [Tooltip("Optional TextMeshPro text for turn-by-turn guidance and arrival message.")]
    public TMP_Text nextStepText;

    [Header("Waze-Style Panels & HUD")]
    [Tooltip("Panel shown before navigation starts so the user can pick Start & Destination.")]
    public GameObject mainMenuPanel;

    [Tooltip("Panel shown during active AR navigation.")]
    public GameObject navigationHudPanel;

    [Tooltip("Optional TextMeshPro text showing estimated walking time (e.g. '~1 min' or 'Tiba!').")]
    public TMP_Text etaText;

    [Tooltip("Optional TextMeshPro text showing the selected destination name on the HUD card.")]
    public TMP_Text destinationTitleText;

    [Tooltip("Average walking speed in meters per second used to estimate ETA.")]
    public float walkingSpeedMetersPerSecond = 1.2f;

    [Header("Arrival Settings")]
    [Tooltip("Distance in meters to trigger 'Anda Telah Tiba!'.")]
    public float arrivalThresholdMeters = 2.5f;

    [Header("Campus Locations")]
    [Tooltip("Drag all your StartPointAnchor objects from the Hierarchy here.")]
    public List<StartPointAnchor> startAnchors = new List<StartPointAnchor>();

    [Tooltip("Drag all your destination Transform objects from the Hierarchy here.")]
    public List<Transform> destinations = new List<Transform>();

    private bool isNavigating;
    private string selectedDestinationName = string.Empty;

    private void Start()
    {
        SetupStartDropdown();
        SetupDestinationDropdown();

        if (mainMenuPanel != null && navigationHudPanel != null)
        {
            // Waze-style 2-panel flow: start on the Main Menu so the user picks Start & Destination first.
            StopNavigation();
        }
        else
        {
            // Backwards compatibility when panels are not assigned.
            isNavigating = true;
            ApplySelection();
        }
    }

    private void Update()
    {
        if (!isNavigating || pathPreview == null) return;

        float remaining = pathPreview.RemainingDistanceMeters;

        if (distanceText != null)
        {
            distanceText.text = $"Baki: {remaining:0.0} m";
        }

        if (nextStepText != null)
        {
            nextStepText.text = BuildNextStepInstruction(remaining);
        }

        if (etaText != null)
        {
            etaText.text = FormatEta(remaining);
        }

        if (destinationTitleText != null)
        {
            destinationTitleText.text = selectedDestinationName;
        }
    }

    /// <summary>
    /// Formats estimated walking time or arrival status for the Waze-style HUD.
    /// </summary>
    private string FormatEta(float remainingMeters)
    {
        if (remainingMeters <= arrivalThresholdMeters)
        {
            return "Tiba!";
        }

        float speed = Mathf.Max(0.1f, walkingSpeedMetersPerSecond);
        int minutes = Mathf.Max(1, Mathf.CeilToInt(remainingMeters / speed / 60f));
        return $"~{minutes} min";
    }

    private string BuildNextStepInstruction(float remaining)
    {
        Vector3[] corners = pathPreview.GetPathCorners();
        if (corners == null || corners.Length < 2)
        {
            return "Mencari laluan...";
        }

        if (remaining <= arrivalThresholdMeters)
        {
            return "<b>Anda Telah Tiba!</b>";
        }

        float firstSegmentDist = Vector3.Distance(corners[0], corners[1]);
        string distLabel = $"{Mathf.RoundToInt(firstSegmentDist)}m";

        if (corners.Length == 2)
        {
            return $"Langkah Seterusnya: Terus {distLabel} ke destinasi.";
        }

        // Determine turn direction between segment 0->1 and segment 1->2
        Vector3 dirA = (corners[1] - corners[0]);
        Vector3 dirB = (corners[2] - corners[1]);
        dirA.y = 0f;
        dirB.y = 0f;

        float turnAngle = Vector3.SignedAngle(dirA, dirB, Vector3.up);
        string turnText;
        if (turnAngle > 25f)
        {
            turnText = "belok kanan";
        }
        else if (turnAngle < -25f)
        {
            turnText = "belok kiri";
        }
        else
        {
            turnText = "teruskan berjalan";
        }

        return $"Langkah Seterusnya: Terus {distLabel}, kemudian {turnText}.";
    }

    private void SetupStartDropdown()
    {
        if (startPointDropdown == null) return;

        startPointDropdown.ClearOptions();
        List<string> labels = new List<string>();

        foreach (StartPointAnchor anchor in startAnchors)
        {
            labels.Add(anchor != null ? anchor.GetDisplayLabel() : "Unknown Anchor");
        }

        startPointDropdown.AddOptions(labels);
        startPointDropdown.onValueChanged.AddListener(_ => ApplySelection());
    }

    private void SetupDestinationDropdown()
    {
        if (destinationDropdown == null) return;

        destinationDropdown.ClearOptions();
        List<string> labels = new List<string>();

        foreach (Transform dest in destinations)
        {
            labels.Add(dest != null ? dest.name : "Unknown Destination");
        }

        destinationDropdown.AddOptions(labels);
        destinationDropdown.onValueChanged.AddListener(_ => ApplySelection());
    }

    /// <summary>
    /// Button hook to start navigation: applies the selected route, switches to the HUD panel,
    /// and enables live HUD updates.
    /// </summary>
    public void StartNavigation()
    {
        ApplySelection();

        if (mainMenuPanel != null)
        {
            mainMenuPanel.SetActive(false);
        }

        if (navigationHudPanel != null)
        {
            navigationHudPanel.SetActive(true);
        }

        isNavigating = true;
    }

    /// <summary>
    /// Button hook to stop navigation: disables live HUD updates and returns to the Main Menu panel.
    /// </summary>
    public void StopNavigation()
    {
        isNavigating = false;

        if (navigationHudPanel != null)
        {
            navigationHudPanel.SetActive(false);
        }

        if (mainMenuPanel != null)
        {
            mainMenuPanel.SetActive(true);
        }
    }

    /// <summary>
    /// Updates both SimplePathPreview and PathArrowSpawner with the selected start and destination,
    /// and aligns the user/AR origin to the selected Start Anchor.
    /// </summary>
    public void ApplySelection()
    {
        if (startAnchors.Count == 0 || destinations.Count == 0) return;

        int startIdx = startPointDropdown != null ? startPointDropdown.value : 0;
        int destIdx = destinationDropdown != null ? destinationDropdown.value : 0;

        StartPointAnchor selectedStart = startAnchors[Mathf.Clamp(startIdx, 0, startAnchors.Count - 1)];
        Transform selectedDest = destinations[Mathf.Clamp(destIdx, 0, destinations.Count - 1)];

        selectedDestinationName = selectedDest != null ? selectedDest.name : string.Empty;
        if (destinationTitleText != null)
        {
            destinationTitleText.text = selectedDestinationName;
        }

        // Sync the user/AR coordinate system to the chosen start anchor (manual node synchronization)
        if (selectedStart != null)
        {
            Vector3 anchorPos = selectedStart.AnchorTransform.position;

            if (xrOriginTransform != null)
            {
                // Rotate XR Origin first, then compensate for any horizontal offset between XR Origin
                // and Main Camera so liveUserTransform lands at anchorPos without breaking ARCore tracking.
                xrOriginTransform.rotation = selectedStart.AnchorTransform.rotation;

                Vector3 horizontalOffset = Vector3.zero;
                if (liveUserTransform != null)
                {
                    horizontalOffset = liveUserTransform.position - xrOriginTransform.position;
                    horizontalOffset.y = 0f;
                }

                xrOriginTransform.position = new Vector3(
                    anchorPos.x - horizontalOffset.x,
                    0f,
                    anchorPos.z - horizontalOffset.z
                );
            }
            else if (liveUserTransform != null)
            {
                // In PC walking mode, move the walking camera directly
                liveUserTransform.position = new Vector3(anchorPos.x, liveUserTransform.position.y, anchorPos.z);
                liveUserTransform.rotation = selectedStart.AnchorTransform.rotation;
            }
        }

        if (pathPreview != null)
        {
            pathPreview.startAnchor = selectedStart;
            pathPreview.destinationPoint = selectedDest;
            pathPreview.liveUserTransform = liveUserTransform;
            pathPreview.CalculateAndDrawPath();
        }

        if (arrowSpawner != null)
        {
            arrowSpawner.startAnchor = selectedStart;
            arrowSpawner.destinationPoint = selectedDest;
            arrowSpawner.liveUserTransform = liveUserTransform;
            arrowSpawner.UpdateArrows();
        }
    }
}
