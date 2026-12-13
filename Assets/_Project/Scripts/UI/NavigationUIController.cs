using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Connects the PMJWay UI (Start Point dropdown, Destination dropdown, search/category directory
/// filters, live Distance text, and Next-Step / Arrival instruction text) to SimplePathPreview
/// and PathArrowSpawner.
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

    [Header("Campus Directory Search & Details (Optional)")]
    [Tooltip("Optional FirebaseLocationLoader for category/metadata search and location details.")]
    public FirebaseLocationLoader firebaseLocationLoader;

    [Tooltip("Optional search input field in Main Menu to filter destinations by name, block, floor, or description.")]
    public TMP_InputField searchInputField;

    [Tooltip("Optional TextMeshPro text in Main Menu showing the selected destination's block, floor, status, and description.")]
    public TMP_Text locationDetailsText;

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

    [Header("Voice Guidance & Arrival (Optional)")]
    [Tooltip("Optional VoiceGuidanceManager. Auto-found in scene if left empty.")]
    public VoiceGuidanceManager voiceGuidance;

    [Tooltip("Optional ArrivalFeedbackController to show the 5-star rating screen upon arrival.")]
    public ArrivalFeedbackController arrivalFeedback;

    [Header("Campus Locations")]
    [Tooltip("Drag all your StartPointAnchor objects from the Hierarchy here.")]
    public List<StartPointAnchor> startAnchors = new List<StartPointAnchor>();

    [Tooltip("Drag all your destination Transform objects from the Hierarchy here.")]
    public List<Transform> destinations = new List<Transform>();

    private const string AllCategory = "Semua";
    private const string NoMatchesLabel = "Tiada lokasi ditemui";

    private readonly List<Transform> filteredDestinations = new List<Transform>();
    private string currentSearchKeyword = string.Empty;
    private string currentCategoryFilter = AllCategory;

    private bool isNavigating;
    private string selectedDestinationName = string.Empty;
    private bool hasAnnouncedArrival;
    private string lastVoiceTurnBucket = string.Empty;

    private void OnEnable()
    {
        if (firebaseLocationLoader != null)
        {
            firebaseLocationLoader.OnLocationsLoaded += HandleLocationsLoaded;
        }
    }

    private void OnDisable()
    {
        if (firebaseLocationLoader != null)
        {
            firebaseLocationLoader.OnLocationsLoaded -= HandleLocationsLoaded;
        }
    }

    private void Start()
    {
        if (voiceGuidance == null)
        {
            voiceGuidance = FindFirstObjectByType<VoiceGuidanceManager>();
        }

        if (arrivalFeedback == null)
        {
            arrivalFeedback = FindFirstObjectByType<ArrivalFeedbackController>();
        }

        SetupStartDropdown();
        SetupSearchInput();
        SetupDestinationDropdown();

        if (mainMenuPanel != null && navigationHudPanel != null)
        {
            // Waze-style 2-panel flow: start on the Main Menu so the user picks Start & Destination first.
            StopNavigation();
            UpdateSelectedLocationDetails(GetCurrentlySelectedDestination());
        }
        else
        {
            // Backwards compatibility when panels are not assigned.
            isNavigating = true;
            ApplySelection();
        }
    }

    private void OnDestroy()
    {
        if (searchInputField != null)
        {
            searchInputField.onValueChanged.RemoveListener(HandleSearchInputChanged);
        }

        if (destinationDropdown != null)
        {
            destinationDropdown.onValueChanged.RemoveListener(HandleDestinationDropdownChanged);
        }
    }

    private void Update()
    {
        if (!isNavigating || pathPreview == null) return;

        float remaining = pathPreview.RemainingDistanceMeters;

        if (distanceText != null)
        {
            distanceText.text = SettingsManager.UseEnglish
                ? $"Remaining: {remaining:0.0} m"
                : $"Baki: {remaining:0.0} m";
        }

        string instruction = BuildNextStepInstruction(remaining);

        if (nextStepText != null)
        {
            nextStepText.text = instruction;
        }

        HandleVoiceAnnouncements(remaining, instruction);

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
    /// Re-centers AR floor height and forces an immediate NavMesh + 3D arrow refresh
    /// at the user's CURRENT walking position (preserves remaining distance instead of jumping back to Start Anchor).
    /// Hooked to Btn_ResetAR in Panel_Navigation.
    /// </summary>
    public void ResyncCurrentAnchor()
    {
        if (xrOriginTransform != null && liveUserTransform != null)
        {
            // Keep current horizontal (X, Z) progress intact, and re-level Y to remove vertical AR drift
            Vector3 currentOriginPos = xrOriginTransform.position;
            float camLocalY = liveUserTransform.position.y - currentOriginPos.y;
            xrOriginTransform.position = new Vector3(currentOriginPos.x, -camLocalY, currentOriginPos.z);
        }

        if (pathPreview != null)
        {
            pathPreview.CalculateAndDrawPath();
        }

        if (arrowSpawner != null)
        {
            arrowSpawner.UpdateArrows();
        }

        if (voiceGuidance != null && pathPreview != null)
        {
            string refreshedInstruction = BuildNextStepInstruction(pathPreview.RemainingDistanceMeters);
            voiceGuidance.Speak(refreshedInstruction, force: true);
        }
    }

    /// <summary>
    /// Optional helper: teleports XR Origin all the way back to the original StartPointAnchor.
    /// </summary>
    public void ResetToStartAnchor()
    {
        ApplySelection();
    }

    /// <summary>
    /// Formats estimated walking time or arrival status for the Waze-style HUD.
    /// </summary>
    private string FormatEta(float remainingMeters)
    {
        if (remainingMeters <= arrivalThresholdMeters)
        {
            return SettingsManager.UseEnglish ? "Arrived!" : "Tiba!";
        }

        float speed = Mathf.Max(0.1f, walkingSpeedMetersPerSecond);
        int minutes = Mathf.Max(1, Mathf.CeilToInt(remainingMeters / speed / 60f));
        return $"~{minutes} min";
    }

    private string BuildNextStepInstruction(float remaining)
    {
        bool en = SettingsManager.UseEnglish;
        Vector3[] corners = pathPreview.GetPathCorners();
        if (corners == null || corners.Length < 2)
        {
            return en ? "Calculating route..." : "Mencari laluan...";
        }

        if (remaining <= arrivalThresholdMeters)
        {
            return en ? "<b>You Have Arrived!</b>" : "<b>Anda Telah Tiba!</b>";
        }

        float firstSegmentDist = Vector3.Distance(corners[0], corners[1]);
        string distLabel = $"{Mathf.RoundToInt(firstSegmentDist)}m";

        if (corners.Length == 2)
        {
            return en
                ? $"Next Step: Go straight {distLabel} to destination."
                : $"Langkah Seterusnya: Terus {distLabel} ke destinasi.";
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
            turnText = en ? "turn right" : "belok kanan";
        }
        else if (turnAngle < -25f)
        {
            turnText = en ? "turn left" : "belok kiri";
        }
        else
        {
            turnText = en ? "keep walking straight" : "teruskan berjalan";
        }

        return en
            ? $"Next Step: Go straight {distLabel}, then {turnText}."
            : $"Langkah Seterusnya: Terus {distLabel}, kemudian {turnText}.";
    }

    private void HandleVoiceAnnouncements(float remaining, string instruction)
    {
        if (voiceGuidance == null && arrivalFeedback == null) return;

        if (remaining <= arrivalThresholdMeters)
        {
            if (!hasAnnouncedArrival)
            {
                hasAnnouncedArrival = true;
                string arrivedSpeech = SettingsManager.UseEnglish
                    ? "You have arrived at your destination."
                    : "Anda telah tiba di destinasi.";
                if (voiceGuidance != null)
                {
                    voiceGuidance.Speak(arrivedSpeech, force: true);
                }

                if (arrivalFeedback != null)
                {
                    string startLabel = (startPointDropdown != null && startPointDropdown.options.Count > 0)
                        ? startPointDropdown.options[startPointDropdown.value].text
                        : "Anchor_Start";
                    arrivalFeedback.ShowArrival(selectedDestinationName, startLabel);
                }
            }
            return;
        }

        hasAnnouncedArrival = false;

        // Classify current instruction into a turn bucket so TTS only speaks on meaningful turn changes
        string turnBucket = "straight";
        if (instruction.Contains("kiri") || instruction.Contains("left"))
        {
            turnBucket = "left";
        }
        else if (instruction.Contains("kanan") || instruction.Contains("right"))
        {
            turnBucket = "right";
        }

        if (turnBucket != lastVoiceTurnBucket)
        {
            lastVoiceTurnBucket = turnBucket;
            if (voiceGuidance != null)
            {
                voiceGuidance.Speak(instruction, force: false);
            }
        }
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
        if (destinationDropdown != null)
        {
            destinationDropdown.onValueChanged.RemoveListener(HandleDestinationDropdownChanged);
            destinationDropdown.onValueChanged.AddListener(HandleDestinationDropdownChanged);
        }

        RefreshFilteredDestinations(applyRouteIfNavigating: false);
    }

    private void SetupSearchInput()
    {
        if (searchInputField == null) return;

        currentSearchKeyword = searchInputField.text ?? string.Empty;
        searchInputField.onValueChanged.RemoveListener(HandleSearchInputChanged);
        searchInputField.onValueChanged.AddListener(HandleSearchInputChanged);
    }

    private void HandleSearchInputChanged(string keyword)
    {
        currentSearchKeyword = keyword ?? string.Empty;
        RefreshFilteredDestinations(applyRouteIfNavigating: isNavigating);
    }

    private void HandleDestinationDropdownChanged(int _)
    {
        if (isNavigating)
        {
            ApplySelection();
        }
        else
        {
            Transform selectedDest = GetCurrentlySelectedDestination();
            selectedDestinationName = selectedDest != null ? selectedDest.name : string.Empty;
            if (destinationTitleText != null)
            {
                destinationTitleText.text = selectedDestinationName;
            }
            UpdateSelectedLocationDetails(selectedDest);
        }
    }

    private void HandleLocationsLoaded(List<LocationData> _)
    {
        RefreshFilteredDestinations(applyRouteIfNavigating: isNavigating);
    }

    /// <summary>
    /// Unity Button hook to filter destinations by category (e.g. "Semua", "Makmal", "Kelas", "Surau", "Kafe", "Dewan").
    /// </summary>
    public void SetCategoryFilter(string category)
    {
        currentCategoryFilter = string.IsNullOrWhiteSpace(category) ? AllCategory : category.Trim();
        RefreshFilteredDestinations(applyRouteIfNavigating: isNavigating);
    }

    /// <summary>
    /// Unity Button hook to reset the search box and category filter back to "Semua".
    /// </summary>
    public void ClearFilters()
    {
        currentSearchKeyword = string.Empty;
        currentCategoryFilter = AllCategory;

        if (searchInputField != null)
        {
            searchInputField.SetTextWithoutNotify(string.Empty);
        }

        RefreshFilteredDestinations(applyRouteIfNavigating: isNavigating);
    }

    private void RefreshFilteredDestinations(bool applyRouteIfNavigating)
    {
        Transform previouslySelected = GetCurrentlySelectedDestination();

        filteredDestinations.Clear();

        string normalizedKeyword = string.IsNullOrWhiteSpace(currentSearchKeyword)
            ? string.Empty
            : currentSearchKeyword.Trim();

        bool filterByCategory = !string.IsNullOrWhiteSpace(currentCategoryFilter) &&
                                !string.Equals(currentCategoryFilter.Trim(), AllCategory, StringComparison.OrdinalIgnoreCase);
        string normalizedCategory = filterByCategory ? currentCategoryFilter.Trim() : string.Empty;

        foreach (Transform dest in destinations)
        {
            if (dest == null) continue;

            LocationData data = firebaseLocationLoader != null
                ? firebaseLocationLoader.FindByName(dest.name)
                : null;

            if (filterByCategory && !MatchesCategory(dest, data, normalizedCategory))
            {
                continue;
            }

            if (normalizedKeyword.Length > 0 && !MatchesKeyword(dest, data, normalizedKeyword))
            {
                continue;
            }

            filteredDestinations.Add(dest);
        }

        int preservedIndex = previouslySelected != null
            ? filteredDestinations.IndexOf(previouslySelected)
            : -1;
        int nextIndex = preservedIndex >= 0 ? preservedIndex : 0;

        if (destinationDropdown != null)
        {
            destinationDropdown.ClearOptions();
            List<string> labels = new List<string>();

            if (filteredDestinations.Count == 0)
            {
                labels.Add(NoMatchesLabel);
                destinationDropdown.AddOptions(labels);
                destinationDropdown.SetValueWithoutNotify(0);
                destinationDropdown.interactable = false;
            }
            else
            {
                foreach (Transform dest in filteredDestinations)
                {
                    labels.Add(dest != null ? dest.name : "Unknown Destination");
                }

                destinationDropdown.AddOptions(labels);
                destinationDropdown.SetValueWithoutNotify(Mathf.Clamp(nextIndex, 0, filteredDestinations.Count - 1));
                destinationDropdown.interactable = true;
            }

            destinationDropdown.RefreshShownValue();
        }

        if (applyRouteIfNavigating)
        {
            ApplySelection();
        }
        else
        {
            Transform selectedDest = GetCurrentlySelectedDestination();
            selectedDestinationName = selectedDest != null ? selectedDest.name : string.Empty;
            if (destinationTitleText != null)
            {
                destinationTitleText.text = selectedDestinationName;
            }
            UpdateSelectedLocationDetails(selectedDest);
        }
    }

    private static bool MatchesCategory(Transform dest, LocationData data, string normalizedCategory)
    {
        if (data != null && !string.IsNullOrWhiteSpace(data.category))
        {
            return string.Equals(data.category.Trim(), normalizedCategory, StringComparison.OrdinalIgnoreCase);
        }

        return ContainsIgnoreCase(dest.name, normalizedCategory);
    }

    private static bool MatchesKeyword(Transform dest, LocationData data, string normalizedKeyword)
    {
        if (ContainsIgnoreCase(dest.name, normalizedKeyword))
        {
            return true;
        }

        if (data == null)
        {
            return false;
        }

        return ContainsIgnoreCase(data.locationName, normalizedKeyword) ||
               ContainsIgnoreCase(data.block, normalizedKeyword) ||
               ContainsIgnoreCase(data.floor, normalizedKeyword) ||
               ContainsIgnoreCase(data.category, normalizedKeyword) ||
               ContainsIgnoreCase(data.description, normalizedKeyword);
    }

    private static bool ContainsIgnoreCase(string source, string value)
    {
        return !string.IsNullOrEmpty(source) &&
               source.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private Transform GetCurrentlySelectedDestination()
    {
        if (filteredDestinations.Count == 0)
        {
            return null;
        }

        int destIdx = destinationDropdown != null ? destinationDropdown.value : 0;
        return filteredDestinations[Mathf.Clamp(destIdx, 0, filteredDestinations.Count - 1)];
    }

    private void UpdateSelectedLocationDetails(Transform selectedDest)
    {
        TMP_Text targetText = locationDetailsText != null
            ? locationDetailsText
            : (firebaseLocationLoader != null ? firebaseLocationLoader.locationInfoText : null);

        if (targetText == null) return;

        if (selectedDest == null)
        {
            targetText.text = NoMatchesLabel;
            return;
        }

        LocationData data = firebaseLocationLoader != null
            ? firebaseLocationLoader.FindByName(selectedDest.name)
            : null;

        if (data == null)
        {
            targetText.text = selectedDest.name;
            return;
        }

        string displayName = !string.IsNullOrWhiteSpace(data.locationName) ? data.locationName : selectedDest.name;
        string blockFloor = BuildBlockFloorLabel(data.block, data.floor);
        string firstLine = string.IsNullOrEmpty(blockFloor)
            ? displayName
            : $"{displayName} ({blockFloor})";

        string statusPart = !string.IsNullOrWhiteSpace(data.status) ? $"Status: {data.status}" : string.Empty;
        string descPart = !string.IsNullOrWhiteSpace(data.description) ? data.description.Trim() : string.Empty;

        if (!string.IsNullOrEmpty(statusPart) && !string.IsNullOrEmpty(descPart))
        {
            targetText.text = $"{firstLine}\n{statusPart} | {descPart}";
        }
        else if (!string.IsNullOrEmpty(statusPart))
        {
            targetText.text = $"{firstLine}\n{statusPart}";
        }
        else if (!string.IsNullOrEmpty(descPart))
        {
            targetText.text = $"{firstLine}\n{descPart}";
        }
        else
        {
            targetText.text = firstLine;
        }
    }

    private static string BuildBlockFloorLabel(string block, string floor)
    {
        bool hasBlock = !string.IsNullOrWhiteSpace(block);
        bool hasFloor = !string.IsNullOrWhiteSpace(floor);

        if (hasBlock && hasFloor)
        {
            return $"{block.Trim()}, {floor.Trim()}";
        }

        if (hasBlock)
        {
            return block.Trim();
        }

        if (hasFloor)
        {
            return floor.Trim();
        }

        return string.Empty;
    }

    /// <summary>
    /// Button hook to start navigation: applies the selected route, switches to the HUD panel,
    /// and enables live HUD updates.
    /// </summary>
    public void StartNavigation()
    {
        if (filteredDestinations.Count == 0)
        {
            ApplySelection();
            return;
        }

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
        hasAnnouncedArrival = false;
        lastVoiceTurnBucket = string.Empty;

        if (voiceGuidance != null && pathPreview != null)
        {
            string openingInstruction = BuildNextStepInstruction(pathPreview.RemainingDistanceMeters);
            voiceGuidance.Speak(openingInstruction, force: true);
        }
    }

    /// <summary>
    /// Button hook to stop navigation: disables live HUD updates and returns to the Main Menu panel.
    /// </summary>
    public void StopNavigation()
    {
        isNavigating = false;
        hasAnnouncedArrival = false;
        lastVoiceTurnBucket = string.Empty;

        if (voiceGuidance != null)
        {
            voiceGuidance.StopSpeaking();
        }

        if (arrivalFeedback != null)
        {
            arrivalFeedback.HideArrival();
        }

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
        Transform selectedDest = GetCurrentlySelectedDestination();
        selectedDestinationName = selectedDest != null ? selectedDest.name : string.Empty;

        if (destinationTitleText != null)
        {
            destinationTitleText.text = selectedDestinationName;
        }

        UpdateSelectedLocationDetails(selectedDest);

        if (startAnchors.Count == 0 || selectedDest == null) return;

        int startIdx = startPointDropdown != null ? startPointDropdown.value : 0;
        StartPointAnchor selectedStart = startAnchors[Mathf.Clamp(startIdx, 0, startAnchors.Count - 1)];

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
