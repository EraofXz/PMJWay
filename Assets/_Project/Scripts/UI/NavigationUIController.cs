using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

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
    public Map2DNavigationController map2DController;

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

    [Header("Outdoor GPS Calibration (Optional)")]
    [Tooltip("Optional GpsOutdoorAnchor for outdoor GPS start and re-sync. Auto-found in scene if left empty.")]
    public GpsOutdoorAnchor gpsOutdoorAnchor;

    [Tooltip("Optional TextMeshPro label on Main Menu or HUD showing GPS status and accuracy.")]
    public TMP_Text gpsStatusText;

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
    private bool startedFromOutdoorGps;
    private Transform runtimeDestinationsParent;
    private Transform runtimeStartAnchorsParent;
    private bool hasBuiltRuntimeStartAnchors;
    private ARSession cachedArSession;
    private ARCameraManager cachedArCameraManager;

    private void OnEnable()
    {
        if (firebaseLocationLoader == null)
        {
            firebaseLocationLoader = FindFirstObjectByType<FirebaseLocationLoader>();
        }

        if (firebaseLocationLoader != null)
        {
            firebaseLocationLoader.OnLocationsLoaded -= HandleLocationsLoaded;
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

        if (gpsOutdoorAnchor == null)
        {
            gpsOutdoorAnchor = FindFirstObjectByType<GpsOutdoorAnchor>();
        }

        if (firebaseLocationLoader == null)
        {
            firebaseLocationLoader = FindFirstObjectByType<FirebaseLocationLoader>();
            if (firebaseLocationLoader != null)
            {
                firebaseLocationLoader.OnLocationsLoaded -= HandleLocationsLoaded;
                firebaseLocationLoader.OnLocationsLoaded += HandleLocationsLoaded;
            }
        }

        if (firebaseLocationLoader != null && firebaseLocationLoader.LoadedLocations != null && firebaseLocationLoader.LoadedLocations.Count > 0)
        {
            SyncFirebaseLocationsIntoDestinations(firebaseLocationLoader.LoadedLocations);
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

        RefreshGpsStatusLabel();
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
        RefreshGpsStatusLabel();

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
                    string startLabel = startedFromOutdoorGps
                        ? "Outdoor_GPS"
                        : ((startPointDropdown != null && startPointDropdown.options.Count > 0)
                            ? startPointDropdown.options[startPointDropdown.value].text
                            : "Anchor_Start");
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

        string previousLabel = (startPointDropdown.options.Count > 0 && startPointDropdown.value >= 0 && startPointDropdown.value < startPointDropdown.options.Count)
            ? startPointDropdown.options[startPointDropdown.value].text
            : string.Empty;

        startPointDropdown.onValueChanged.RemoveListener(HandleStartPointDropdownChanged);
        startPointDropdown.ClearOptions();
        List<string> labels = new List<string>(startAnchors.Count);

        int restoredIndex = 0;
        for (int i = 0; i < startAnchors.Count; i++)
        {
            StartPointAnchor anchor = startAnchors[i];
            string label = anchor != null ? anchor.GetDisplayLabel() : "Unknown Anchor";
            labels.Add(label);
            if (!string.IsNullOrEmpty(previousLabel) && string.Equals(label, previousLabel, StringComparison.OrdinalIgnoreCase))
            {
                restoredIndex = i;
            }
        }

        startPointDropdown.AddOptions(labels);
        startPointDropdown.SetValueWithoutNotify(Mathf.Clamp(restoredIndex, 0, Mathf.Max(0, labels.Count - 1)));
        startPointDropdown.RefreshShownValue();

        // Give the start-point popover comfortable scroll height for 100+ campus rooms
        if (startPointDropdown.template != null)
        {
            Vector2 sz = startPointDropdown.template.sizeDelta;
            if (sz.y < 460f)
            {
                startPointDropdown.template.sizeDelta = new Vector2(sz.x, 460f);
            }
        }

        startPointDropdown.onValueChanged.AddListener(HandleStartPointDropdownChanged);
    }

    private void HandleStartPointDropdownChanged(int _)
    {
        if (isNavigating)
        {
            ApplySelection();
        }
    }

    /// <summary>
    /// Selects a Start Point by room/landmark name (e.g. "TEC 3" or "Pintu Masuk Utama").
    /// </summary>
    public bool SetStartPointByName(string locationName)
    {
        if (string.IsNullOrWhiteSpace(locationName) || startPointDropdown == null) return false;
        string target = locationName.Trim();

        for (int i = 0; i < startAnchors.Count; i++)
        {
            StartPointAnchor anchor = startAnchors[i];
            if (anchor == null) continue;
            if (string.Equals(anchor.anchorName, target, StringComparison.OrdinalIgnoreCase)
                || string.Equals(anchor.GetDisplayLabel(), target, StringComparison.OrdinalIgnoreCase)
                || anchor.anchorName.IndexOf(target, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                startPointDropdown.SetValueWithoutNotify(i);
                startPointDropdown.RefreshShownValue();
                if (isNavigating) ApplySelection();
                return true;
            }
        }
        return false;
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

    private void HandleLocationsLoaded(List<LocationData> loadedLocations)
    {
        SyncFirebaseLocationsIntoDestinations(loadedLocations);
        SyncFirebaseLocationsIntoStartAnchors(loadedLocations);
        SetupStartDropdown();
        RefreshFilteredDestinations(applyRouteIfNavigating: isNavigating);
    }

    /// <summary>
    /// Allows users to start navigation from ANY campus room or facility (e.g. TEC 3 -> Bilik Kuliah 10),
    /// keeping manually placed main entrance landmarks at the top of the Start Point dropdown.
    /// </summary>
    private void SyncFirebaseLocationsIntoStartAnchors(List<LocationData> loadedLocations)
    {
        if (loadedLocations == null || loadedLocations.Count == 0) return;

        if (runtimeStartAnchorsParent == null)
        {
            GameObject container = new GameObject("Runtime_FirebaseStartAnchors");
            runtimeStartAnchorsParent = container.transform;
        }

        Vector3 fallbackPos = (startAnchors.Count > 0 && startAnchors[0] != null)
            ? startAnchors[0].AnchorTransform.position
            : Vector3.zero;

        // Sort room start points alphabetically so students can find e.g. "Bilik Kuliah 10" or "TEC 3" fast
        List<LocationData> sorted = new List<LocationData>(loadedLocations);
        sorted.Sort((a, b) => string.Compare(
            a != null ? a.locationName : string.Empty,
            b != null ? b.locationName : string.Empty,
            StringComparison.OrdinalIgnoreCase));

        foreach (LocationData item in sorted)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.locationName)) continue;

            string locName = item.locationName.Trim();
            StartPointAnchor existing = FindStartAnchorByName(locName);

            if (existing != null)
            {
                if (item.hasCoordinates && existing.transform.parent == runtimeStartAnchorsParent)
                {
                    existing.transform.position = new Vector3(item.posX, existing.transform.position.y, item.posZ);
                }
                continue;
            }

            // Reuse matched destination Transform position if already present in scene
            Transform matchedDest = FindDestinationByName(locName);
            Vector3 spawnPos = item.hasCoordinates
                ? new Vector3(item.posX, 0f, item.posZ)
                : (matchedDest != null ? matchedDest.position : fallbackPos);

            GameObject anchorObj = new GameObject($"Start_{locName}");
            anchorObj.transform.SetParent(runtimeStartAnchorsParent, false);
            anchorObj.transform.position = spawnPos;

            StartPointAnchor runtimeAnchor = anchorObj.AddComponent<StartPointAnchor>();
            runtimeAnchor.anchorName = locName;
            runtimeAnchor.blockName = item.block ?? string.Empty;
            runtimeAnchor.floorLevel = !string.IsNullOrWhiteSpace(item.floor)
                ? item.floor.Trim()
                : (!string.IsNullOrWhiteSpace(item.block) ? item.block.Trim() : string.Empty);

            startAnchors.Add(runtimeAnchor);
        }

        hasBuiltRuntimeStartAnchors = true;
    }

    private StartPointAnchor FindStartAnchorByName(string locName)
    {
        for (int i = 0; i < startAnchors.Count; i++)
        {
            StartPointAnchor a = startAnchors[i];
            if (a != null && string.Equals(a.anchorName != null ? a.anchorName.Trim() : string.Empty, locName, StringComparison.OrdinalIgnoreCase))
            {
                return a;
            }
        }
        return null;
    }

    /// <summary>
    /// Ensures every location loaded from Firebase appears in the Destination dropdown automatically,
    /// reusing any manual 3D scene marker if one already exists with the same name.
    /// </summary>
    private void SyncFirebaseLocationsIntoDestinations(List<LocationData> loadedLocations)
    {
        if (loadedLocations == null || loadedLocations.Count == 0) return;

        if (runtimeDestinationsParent == null)
        {
            GameObject container = new GameObject("Runtime_FirebaseDestinations");
            runtimeDestinationsParent = container.transform;
        }

        Vector3 fallbackPos = (destinations.Count > 0 && destinations[0] != null)
            ? destinations[0].position
            : Vector3.zero;

        foreach (LocationData item in loadedLocations)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.locationName)) continue;

            string locName = item.locationName.Trim();
            Transform existing = FindDestinationByName(locName);

            if (existing != null)
            {
                if (item.hasCoordinates)
                {
                    existing.position = new Vector3(item.posX, existing.position.y, item.posZ);
                }
                continue;
            }

            GameObject runtimeMarker = new GameObject(locName);
            runtimeMarker.transform.SetParent(runtimeDestinationsParent, false);
            runtimeMarker.transform.position = item.hasCoordinates
                ? new Vector3(item.posX, 0f, item.posZ)
                : fallbackPos;

            destinations.Add(runtimeMarker.transform);
        }
    }

    private Transform FindDestinationByName(string locName)
    {
        for (int i = 0; i < destinations.Count; i++)
        {
            Transform t = destinations[i];
            if (t != null && string.Equals(t.name.Trim(), locName, StringComparison.OrdinalIgnoreCase))
            {
                return t;
            }
        }
        return null;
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

        filteredDestinations.Sort(CompareDestinationsNatural);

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
                labels.Add(SettingsManager.UseEnglish ? "No locations found" : NoMatchesLabel);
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

    /// <summary>
    /// Returns the currently filtered destinations (sorted naturally A-Z).
    /// </summary>
    public IReadOnlyList<Transform> GetFilteredDestinations()
    {
        return filteredDestinations;
    }

    /// <summary>
    /// Looks up Firebase metadata for a destination name (used by Search suggestions UI).
    /// </summary>
    public LocationData GetLocationDetailsByName(string destinationName)
    {
        if (firebaseLocationLoader == null || string.IsNullOrWhiteSpace(destinationName))
        {
            return null;
        }

        return firebaseLocationLoader.FindByName(destinationName);
    }

    /// <summary>
    /// Selects a destination by name (clears filters if needed so the target is selectable)
    /// and updates the Destination dropdown + location details card.
    /// </summary>
    public bool SelectDestinationByName(string destinationName)
    {
        if (string.IsNullOrWhiteSpace(destinationName))
        {
            return false;
        }

        int idx = FindFilteredDestinationIndex(destinationName);
        if (idx < 0)
        {
            // Restore full list if current filter excluded it.
            currentSearchKeyword = string.Empty;
            currentCategoryFilter = AllCategory;
            RefreshFilteredDestinations(applyRouteIfNavigating: false);
            idx = FindFilteredDestinationIndex(destinationName);
        }

        if (idx < 0)
        {
            return false;
        }

        if (destinationDropdown != null)
        {
            destinationDropdown.SetValueWithoutNotify(idx);
            destinationDropdown.RefreshShownValue();
        }

        Transform chosen = filteredDestinations[idx];
        UpdateSelectedLocationDetails(chosen);

        if (isNavigating)
        {
            ApplySelection();
        }

        return true;
    }

    private int FindFilteredDestinationIndex(string destinationName)
    {
        for (int i = 0; i < filteredDestinations.Count; i++)
        {
            Transform dest = filteredDestinations[i];
            if (dest != null && string.Equals(dest.name, destinationName, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return -1;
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
        string expandedKeyword = ExpandCampusAbbreviation(normalizedKeyword);

        if (MatchesTextOrAbbreviation(dest.name, normalizedKeyword, expandedKeyword))
        {
            return true;
        }

        if (data == null)
        {
            return false;
        }

        return MatchesTextOrAbbreviation(data.locationName, normalizedKeyword, expandedKeyword) ||
               MatchesTextOrAbbreviation(data.id, normalizedKeyword, expandedKeyword) ||
               MatchesTextOrAbbreviation(data.block, normalizedKeyword, expandedKeyword) ||
               MatchesTextOrAbbreviation(data.floor, normalizedKeyword, expandedKeyword) ||
               MatchesTextOrAbbreviation(data.category, normalizedKeyword, expandedKeyword) ||
               MatchesTextOrAbbreviation(data.description, normalizedKeyword, expandedKeyword);
    }

    private static bool MatchesTextOrAbbreviation(string source, string rawKeyword, string expandedKeyword)
    {
        if (string.IsNullOrEmpty(source))
        {
            return false;
        }

        if (ContainsIgnoreCase(source, rawKeyword))
        {
            return true;
        }

        if (!string.IsNullOrEmpty(expandedKeyword) &&
            !string.Equals(expandedKeyword, rawKeyword, StringComparison.OrdinalIgnoreCase) &&
            ContainsIgnoreCase(source, expandedKeyword))
        {
            return true;
        }

        // Generic initialism + trailing number match (e.g. "BK4" -> "Bilik Kuliah 4", "DM" -> "Dewan Mutiara")
        string compactQuery = StripSpacesAndSeparators(rawKeyword);
        if (compactQuery.Length >= 2)
        {
            string sourceInitials = BuildInitialsWithNumbers(source);
            if (ContainsIgnoreCase(sourceInitials, compactQuery))
            {
                return true;
            }

            string compactSource = StripSpacesAndSeparators(source);
            if (ContainsIgnoreCase(compactSource, compactQuery))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Expands common Politeknik Mersing campus abbreviations (e.g. BK4 -> Bilik Kuliah 4,
    /// DK1 -> Dewan Kuliah 1, DM -> Dewan Mutiara, MK -> Makmal, PP -> Perpustakaan).
    /// </summary>
    private static string ExpandCampusAbbreviation(string rawKeyword)
    {
        if (string.IsNullOrWhiteSpace(rawKeyword))
        {
            return string.Empty;
        }

        string trimmed = rawKeyword.Trim();
        int split = 0;
        while (split < trimmed.Length && char.IsLetter(trimmed[split]))
        {
            split++;
        }

        if (split == 0)
        {
            return trimmed;
        }

        string prefix = trimmed.Substring(0, split).ToUpperInvariant();
        string suffix = trimmed.Substring(split).Trim();

        string expandedPrefix = prefix switch
        {
            "BK" => "Bilik Kuliah",
            "BKP" => "Bilik Kuliah",
            "DK" => "Dewan Kuliah",
            "DM" => "Dewan Mutiara",
            "MK" => "Makmal",
            "ML" => "Makmal",
            "BT" => "Bilik Tutorial",
            "BS" => "Bilik Seminar",
            "BP" => "Bilik Pensyarah",
            "PP" => "Perpustakaan",
            "LIB" => "Perpustakaan",
            "SR" => "Surau",
            "KF" => "Kafe",
            "HEP" => "Hal Ehwal Pelajar",
            _ => null
        };

        if (expandedPrefix == null)
        {
            return trimmed;
        }

        return string.IsNullOrEmpty(suffix) ? expandedPrefix : $"{expandedPrefix} {suffix}";
    }

    private static string BuildInitialsWithNumbers(string source)
    {
        if (string.IsNullOrEmpty(source))
        {
            return string.Empty;
        }

        System.Text.StringBuilder sb = new System.Text.StringBuilder(16);
        int i = 0;
        while (i < source.Length)
        {
            char c = source[i];
            if (char.IsLetter(c))
            {
                sb.Append(char.ToUpperInvariant(c));
                while (i < source.Length && char.IsLetter(source[i]))
                {
                    i++;
                }
            }
            else if (char.IsDigit(c))
            {
                while (i < source.Length && char.IsDigit(source[i]))
                {
                    sb.Append(source[i]);
                    i++;
                }
            }
            else
            {
                i++;
            }
        }

        return sb.ToString();
    }

    private static string StripSpacesAndSeparators(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return string.Empty;
        }

        System.Text.StringBuilder sb = new System.Text.StringBuilder(input.Length);
        for (int i = 0; i < input.Length; i++)
        {
            char c = input[i];
            if (char.IsLetterOrDigit(c))
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }

    private static bool ContainsIgnoreCase(string source, string value)
    {
        return !string.IsNullOrEmpty(source) &&
               source.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    /// <summary>
    /// Natural A-Z sort that compares embedded numbers numerically so
    /// 'Bilik Kuliah 2' comes before 'Bilik Kuliah 10'.
    /// </summary>
    private static int CompareDestinationsNatural(Transform a, Transform b)
    {
        if (ReferenceEquals(a, b)) return 0;
        if (a == null) return 1;
        if (b == null) return -1;

        string sa = a.name ?? string.Empty;
        string sb = b.name ?? string.Empty;

        int ia = 0;
        int ib = 0;

        while (ia < sa.Length && ib < sb.Length)
        {
            char ca = sa[ia];
            char cb = sb[ib];

            if (char.IsDigit(ca) && char.IsDigit(cb))
            {
                int startA = ia;
                while (ia < sa.Length && char.IsDigit(sa[ia])) ia++;
                int startB = ib;
                while (ib < sb.Length && char.IsDigit(sb[ib])) ib++;

                if (long.TryParse(sa.Substring(startA, ia - startA), out long numA) &&
                    long.TryParse(sb.Substring(startB, ib - startB), out long numB))
                {
                    if (numA != numB) return numA.CompareTo(numB);
                }
            }
            else
            {
                char uA = char.ToUpperInvariant(ca);
                char uB = char.ToUpperInvariant(cb);
                if (uA != uB) return uA.CompareTo(uB);
                ia++;
                ib++;
            }
        }

        return sa.Length.CompareTo(sb.Length);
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
        BeginActiveNavigation();
    }

    /// <summary>
    /// Unity Button hook to align the user/AR origin using outdoor GPS + compass heading,
    /// apply the selected destination, switch to Panel_Navigation, and begin navigation with Voice TTS.
    /// If GPS is still locking or unavailable, starts GPS service and displays a localized status message.
    /// </summary>
    public void UseOutdoorGpsAndStart()
    {
        if (!EnsureGpsOutdoorAnchor())
        {
            SetGpsStatusText(GetGpsUnavailableMessage());
            return;
        }

        if (!gpsOutdoorAnchor.TryGetUnityWorldPosition(out Vector3 gpsPos, out float heading))
        {
            gpsOutdoorAnchor.StartGpsService();
            SetGpsStatusText(GetActiveGpsStatusMessage());
            return;
        }

        Transform selectedDest = GetCurrentlySelectedDestination();
        UpdateDestinationHeaderAndDetails(selectedDest);
        SetGpsStatusText(GetActiveGpsStatusMessage());

        if (selectedDest == null)
        {
            return;
        }

        AlignOriginToWorldPose(gpsPos, Quaternion.Euler(0f, heading, 0f));
        startedFromOutdoorGps = true;

        ApplyRouteTargets(GetFallbackStartAnchor(), selectedDest, GetRouteUserTransform());
        BeginActiveNavigation();
    }

    /// <summary>
    /// Unity Button hook to re-align the user/AR origin to the latest outdoor GPS position
    /// and refresh NavMesh path, 3D arrows, and gpsStatusText.
    /// </summary>
    public void SyncPositionFromOutdoorGps()
    {
        if (!EnsureGpsOutdoorAnchor())
        {
            SetGpsStatusText(GetGpsUnavailableMessage());
            return;
        }

        if (!gpsOutdoorAnchor.TryGetUnityWorldPosition(out Vector3 gpsPos, out float heading))
        {
            gpsOutdoorAnchor.StartGpsService();
            SetGpsStatusText(GetActiveGpsStatusMessage());
            return;
        }

        AlignOriginToWorldPose(gpsPos, Quaternion.Euler(0f, heading, 0f));

        Transform selectedDest = GetCurrentlySelectedDestination();
        if (selectedDest == null && pathPreview != null)
        {
            selectedDest = pathPreview.destinationPoint;
        }

        ApplyRouteTargets(GetFallbackStartAnchor(), selectedDest, GetRouteUserTransform());
        SetGpsStatusText(GetActiveGpsStatusMessage());
    }

    private void BeginActiveNavigation()
    {
        if (map2DController == null)
        {
            map2DController = FindAnyObjectByType<Map2DNavigationController>(FindObjectsInactive.Include);
        }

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

        // Delegate AR vs 2D Map activation to Map2DNavigationController so non-ARCore devices
        // smoothly open 2D Campus Map Mode without triggering a black screen or ARCore error.
        if (map2DController != null)
        {
            map2DController.OnNavigationStarted();
        }
        else
        {
            SetArCameraActive(true);
        }

        if (voiceGuidance != null && pathPreview != null)
        {
            string openingInstruction = BuildNextStepInstruction(pathPreview.RemainingDistanceMeters);
            voiceGuidance.Speak(openingInstruction, force: true);
        }
    }

    /// <summary>
    /// Button hook to stop navigation: disables live HUD updates and returns to the Main Menu panel.
    /// Also pauses ARSession/ARCameraManager so UI scrolling runs at full native 60-120 FPS with lower battery drain.
    /// </summary>
    public void StopNavigation()
    {
        isNavigating = false;
        hasAnnouncedArrival = false;
        lastVoiceTurnBucket = string.Empty;
        startedFromOutdoorGps = false;

        if (map2DController != null)
        {
            map2DController.OnNavigationStopped();
        }
        SetArCameraActive(false);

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

    private void SetArCameraActive(bool active)
    {
        if (cachedArSession == null) cachedArSession = FindAnyObjectByType<ARSession>(FindObjectsInactive.Include);
        if (cachedArCameraManager == null) cachedArCameraManager = FindAnyObjectByType<ARCameraManager>(FindObjectsInactive.Include);

        if (cachedArSession != null)
        {
            cachedArSession.matchFrameRateRequested = false;
            cachedArSession.enabled = active;
        }

        if (cachedArCameraManager != null)
        {
            cachedArCameraManager.enabled = active;
        }

        MobileFrameRateBootstrap.ApplyHighRefreshRate();
    }

    /// <summary>
    /// Updates both SimplePathPreview and PathArrowSpawner with the selected start and destination,
    /// and aligns the user/AR origin to the selected Start Anchor.
    /// </summary>
    public void ApplySelection()
    {
        Transform selectedDest = GetCurrentlySelectedDestination();
        UpdateDestinationHeaderAndDetails(selectedDest);

        if (startAnchors.Count == 0 || selectedDest == null) return;

        StartPointAnchor selectedStart = GetSelectedStartAnchor();
        startedFromOutdoorGps = false;

        // Sync the user/AR coordinate system to the chosen start anchor (manual node synchronization)
        if (selectedStart != null)
        {
            Quaternion startRot = selectedStart.AnchorTransform.rotation;

            // For dynamic room-based start points (e.g. TEC 3 -> BK10), face initial heading toward destination
            if (runtimeStartAnchorsParent != null && selectedStart.transform.parent == runtimeStartAnchorsParent && selectedDest != null)
            {
                Vector3 toDest = selectedDest.position - selectedStart.AnchorTransform.position;
                toDest.y = 0f;
                if (toDest.sqrMagnitude > 0.25f)
                {
                    startRot = Quaternion.LookRotation(toDest.normalized, Vector3.up);
                    selectedStart.AnchorTransform.rotation = startRot;
                }
            }

            AlignOriginToWorldPose(selectedStart.AnchorTransform.position, startRot);
        }

        ApplyRouteTargets(selectedStart, selectedDest, liveUserTransform);

        if (map2DController != null)
        {
            map2DController.OnRouteUpdated();
        }
    }

    private void UpdateDestinationHeaderAndDetails(Transform selectedDest)
    {
        selectedDestinationName = selectedDest != null ? selectedDest.name : string.Empty;

        if (destinationTitleText != null)
        {
            destinationTitleText.text = selectedDestinationName;
        }

        UpdateSelectedLocationDetails(selectedDest);
    }

    private StartPointAnchor GetSelectedStartAnchor()
    {
        if (startAnchors.Count == 0)
        {
            return null;
        }

        int startIdx = startPointDropdown != null ? startPointDropdown.value : 0;
        return startAnchors[Mathf.Clamp(startIdx, 0, startAnchors.Count - 1)];
    }

    private StartPointAnchor GetFallbackStartAnchor()
    {
        if (pathPreview != null && pathPreview.startAnchor != null)
        {
            return pathPreview.startAnchor;
        }

        if (arrowSpawner != null && arrowSpawner.startAnchor != null)
        {
            return arrowSpawner.startAnchor;
        }

        return GetSelectedStartAnchor();
    }

    private Transform GetRouteUserTransform()
    {
        return liveUserTransform != null ? liveUserTransform : xrOriginTransform;
    }

    private void AlignOriginToWorldPose(Vector3 worldPos, Quaternion worldRotation)
    {
        if (xrOriginTransform != null)
        {
            // Rotate XR Origin first, then compensate for any horizontal offset between XR Origin
            // and Main Camera so liveUserTransform lands at worldPos without breaking ARCore tracking.
            xrOriginTransform.rotation = worldRotation;

            Vector3 horizontalOffset = Vector3.zero;
            if (liveUserTransform != null)
            {
                horizontalOffset = liveUserTransform.position - xrOriginTransform.position;
                horizontalOffset.y = 0f;
            }

            xrOriginTransform.position = new Vector3(
                worldPos.x - horizontalOffset.x,
                0f,
                worldPos.z - horizontalOffset.z
            );
        }
        else if (liveUserTransform != null)
        {
            // In PC walking mode, move the walking camera directly
            liveUserTransform.position = new Vector3(worldPos.x, liveUserTransform.position.y, worldPos.z);
            liveUserTransform.rotation = worldRotation;
        }
    }

    private void ApplyRouteTargets(StartPointAnchor startAnchor, Transform selectedDest, Transform routeUserTransform)
    {
        if (pathPreview != null)
        {
            pathPreview.startAnchor = startAnchor;
            pathPreview.destinationPoint = selectedDest;
            pathPreview.liveUserTransform = routeUserTransform;
            pathPreview.CalculateAndDrawPath();
        }

        if (arrowSpawner != null)
        {
            arrowSpawner.startAnchor = startAnchor;
            arrowSpawner.destinationPoint = selectedDest;
            arrowSpawner.liveUserTransform = routeUserTransform;
            arrowSpawner.UpdateArrows();
        }
    }

    private bool EnsureGpsOutdoorAnchor()
    {
        if (gpsOutdoorAnchor == null)
        {
            gpsOutdoorAnchor = FindFirstObjectByType<GpsOutdoorAnchor>();
        }

        return gpsOutdoorAnchor != null;
    }

    private void RefreshGpsStatusLabel()
    {
        if (gpsStatusText == null || gpsOutdoorAnchor == null) return;

        string message = gpsOutdoorAnchor.StatusMessage;
        if (!string.IsNullOrEmpty(message) && gpsStatusText.text != message)
        {
            gpsStatusText.text = message;
        }
    }

    private void SetGpsStatusText(string message)
    {
        if (gpsStatusText != null)
        {
            gpsStatusText.text = message;
        }
    }

    private string GetActiveGpsStatusMessage()
    {
        if (gpsOutdoorAnchor != null && !string.IsNullOrWhiteSpace(gpsOutdoorAnchor.StatusMessage))
        {
            return gpsOutdoorAnchor.StatusMessage;
        }

        return SettingsManager.UseEnglish
            ? "Searching for GPS signal..."
            : "Mencari isyarat GPS...";
    }

    private static string GetGpsUnavailableMessage()
    {
        return SettingsManager.UseEnglish
            ? "Outdoor GPS is unavailable in this scene."
            : "GPS luar tidak tersedia dalam paparan ini.";
    }
}
