using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the PMJWay Admin Portal UI (Firebase Email/Password login, location CRUD via
/// FirebaseAdminService, live AR camera coordinate capture, and dropdown selection).
/// All Inspector references are optional and guarded for null safety.
/// </summary>
public class AdminPortalController : MonoBehaviour
{
    private const string StatusOpen = "Dibuka";
    private const string StatusClosed = "Ditutup";

    [Header("Services")]
    [Tooltip("Reference to FirebaseAdminService handling sign-in and database writes.")]
    public FirebaseAdminService adminService;

    [Tooltip("Reference to FirebaseLocationLoader providing LoadedLocations and refresh.")]
    public FirebaseLocationLoader locationLoader;

    [Tooltip("Optional AR Camera Transform for capturing X/Z coordinates (falls back to Camera.main).")]
    public Transform arCameraTransform;

    [Header("Panels")]
    [Tooltip("Panel shown when the admin is signed out.")]
    public GameObject loginGroup;

    [Tooltip("Panel shown after the admin signs in.")]
    public GameObject editorGroup;

    [Header("Login UI")]
    public TMP_InputField emailInput;
    public TMP_InputField passwordInput;
    public TMP_Text statusMessageText;

    [Header("Editor UI")]
    public TMP_Dropdown existingLocationDropdown;
    public TMP_InputField nameInput;
    public TMP_InputField blockInput;
    public TMP_InputField floorInput;
    public TMP_InputField categoryInput;
    public TMP_InputField descriptionInput;
    public TMP_Text statusToggleLabel;
    public TMP_Text coordinatesLabel;

    private readonly List<LocationData> dropdownLocations = new List<LocationData>();

    private string editingLocationId = string.Empty;
    private string pendingSelectLocationId = string.Empty;
    private string currentStatus = StatusOpen;
    private bool isNewLocationMode;
    private bool hasCapturedCoords;
    private float capturedPosX;
    private float capturedPosZ;
    private bool isRequestInFlight;

    private void OnEnable()
    {
        if (locationLoader != null)
        {
            locationLoader.OnLocationsLoaded += HandleLocationsLoaded;
        }

        SettingsManager.OnLanguageChanged += HandleLanguageChanged;

        if (existingLocationDropdown != null)
        {
            existingLocationDropdown.onValueChanged.RemoveListener(HandleLocationDropdownChanged);
            existingLocationDropdown.onValueChanged.AddListener(HandleLocationDropdownChanged);
        }

        if (string.IsNullOrWhiteSpace(currentStatus))
        {
            currentStatus = StatusOpen;
        }

        SyncAuthPanelState();
        UpdateStatusToggleLabel();
        UpdateCoordinatesLabel();
        RefreshLocationDropdown(loadSelectionIntoEditor: !isNewLocationMode);
    }

    private void OnDisable()
    {
        isRequestInFlight = false;

        if (locationLoader != null)
        {
            locationLoader.OnLocationsLoaded -= HandleLocationsLoaded;
        }

        SettingsManager.OnLanguageChanged -= HandleLanguageChanged;

        if (existingLocationDropdown != null)
        {
            existingLocationDropdown.onValueChanged.RemoveListener(HandleLocationDropdownChanged);
        }
    }

    /// <summary>
    /// Unity Button hook for signing in an admin user via FirebaseAdminService.
    /// </summary>
    public void OnLoginButtonClicked()
    {
        if (isRequestInFlight) return;

        bool en = SettingsManager.UseEnglish;
        if (adminService == null)
        {
            SetStatusMessage(en
                ? "Error: FirebaseAdminService is not assigned."
                : "Ralat: FirebaseAdminService tidak ditetapkan.");
            return;
        }

        string email = GetTrimmedText(emailInput);
        string password = passwordInput != null ? passwordInput.text : string.Empty;

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
        {
            SetStatusMessage(en
                ? "Please enter both email and password."
                : "Sila masukkan emel dan kata laluan.");
            return;
        }

        isRequestInFlight = true;
        SetStatusMessage(en ? "Signing in..." : "Sedang log masuk...");

        adminService.SignIn(email, password, (success, message) =>
        {
            if (this == null) return;
            isRequestInFlight = false;

            bool useEn = SettingsManager.UseEnglish;
            if (!success)
            {
                SetStatusMessage(useEn
                    ? $"Sign-in failed: {message}"
                    : $"Log masuk gagal: {message}");
                SyncAuthPanelState();
                return;
            }

            isNewLocationMode = false;
            SyncAuthPanelState();
            RefreshLocationDropdown(loadSelectionIntoEditor: true);

            string signedInUser = !string.IsNullOrEmpty(adminService.SignedInEmail)
                ? adminService.SignedInEmail
                : email;
            SetStatusMessage(useEn
                ? $"Signed in as {signedInUser}."
                : $"Log masuk berjaya: {signedInUser}");
        });
    }

    /// <summary>
    /// Unity Button hook for signing out, clearing the password field, and returning to loginGroup.
    /// </summary>
    public void OnLogoutButtonClicked()
    {
        isRequestInFlight = false;

        if (adminService != null)
        {
            adminService.SignOut();
        }

        SetInputText(passwordInput, string.Empty);
        ClearEditorInputs();
        isNewLocationMode = false;
        pendingSelectLocationId = string.Empty;
        SyncAuthPanelState();

        SetStatusMessage(SettingsManager.UseEnglish
            ? "Signed out."
            : "Anda telah log keluar.");
    }

    /// <summary>
    /// Unity Button hook to clear editor inputs for adding a brand-new location.
    /// </summary>
    public void OnNewLocationClicked()
    {
        isNewLocationMode = true;
        pendingSelectLocationId = string.Empty;
        ClearEditorInputs();

        SetStatusMessage(SettingsManager.UseEnglish
            ? "New location mode ready. Fill in details and save."
            : "Mod lokasi baharu sedia. Isi maklumat dan tekan Simpan.");
    }

    /// <summary>
    /// Unity Button hook to toggle room status between "Dibuka" and "Ditutup".
    /// </summary>
    public void OnToggleRoomStatusClicked()
    {
        bool isOpen = string.Equals(currentStatus, StatusOpen, StringComparison.OrdinalIgnoreCase);
        currentStatus = isOpen ? StatusClosed : StatusOpen;
        UpdateStatusToggleLabel();
    }

    /// <summary>
    /// Unity Button hook to capture current X/Z coordinates from arCameraTransform (or Camera.main).
    /// </summary>
    public void OnCaptureCameraPositionClicked()
    {
        Transform sourceTransform = arCameraTransform;
        if (sourceTransform == null && Camera.main != null)
        {
            sourceTransform = Camera.main.transform;
        }

        if (sourceTransform == null)
        {
            SetStatusMessage(SettingsManager.UseEnglish
                ? "AR Camera / Main Camera not found."
                : "Kamera AR / Main Camera tidak ditemui.");
            return;
        }

        Vector3 pos = sourceTransform.position;
        capturedPosX = pos.x;
        capturedPosZ = pos.z;
        hasCapturedCoords = true;
        UpdateCoordinatesLabel();
    }

    /// <summary>
    /// Unity Button hook to validate and save the current location via FirebaseAdminService.
    /// </summary>
    public void OnSaveLocationClicked()
    {
        if (isRequestInFlight) return;

        bool en = SettingsManager.UseEnglish;
        if (adminService == null)
        {
            SetStatusMessage(en
                ? "Error: FirebaseAdminService is not assigned."
                : "Ralat: FirebaseAdminService tidak ditetapkan.");
            return;
        }

        if (!adminService.IsSignedIn)
        {
            SyncAuthPanelState();
            SetStatusMessage(en
                ? "Please sign in first."
                : "Sila log masuk terlebih dahulu.");
            return;
        }

        string locationName = GetTrimmedText(nameInput);
        if (string.IsNullOrWhiteSpace(locationName))
        {
            SetStatusMessage(en
                ? "Location name cannot be empty."
                : "Nama lokasi tidak boleh kosong.");
            return;
        }

        string targetId = !string.IsNullOrWhiteSpace(editingLocationId)
            ? editingLocationId
            : FirebaseAdminService.SanitizeKey(locationName);

        if (string.IsNullOrWhiteSpace(targetId))
        {
            SetStatusMessage(en
                ? "Location name contains no valid Firebase key characters."
                : "Nama lokasi tidak sah untuk kunci Firebase.");
            return;
        }

        LocationData existingMatch = FindDropdownLocationById(targetId);
        string preservedPhotoUrl = existingMatch != null && existingMatch.photoUrl != null
            ? existingMatch.photoUrl
            : string.Empty;

        LocationData payload = new LocationData
        {
            id = targetId,
            locationName = locationName,
            block = GetTrimmedText(blockInput),
            floor = GetTrimmedText(floorInput),
            category = GetTrimmedText(categoryInput),
            status = string.IsNullOrWhiteSpace(currentStatus) ? StatusOpen : currentStatus,
            description = GetTrimmedText(descriptionInput),
            photoUrl = preservedPhotoUrl,
            hasCoordinates = hasCapturedCoords,
            posX = hasCapturedCoords ? capturedPosX : 0f,
            posZ = hasCapturedCoords ? capturedPosZ : 0f
        };

        isRequestInFlight = true;
        SetStatusMessage(en ? "Saving location..." : "Menyimpan lokasi...");

        adminService.SaveLocation(payload, (success, message) =>
        {
            if (this == null) return;
            isRequestInFlight = false;

            bool useEn = SettingsManager.UseEnglish;
            if (!success)
            {
                SetStatusMessage(useEn
                    ? $"Save failed: {message}"
                    : $"Gagal menyimpan: {message}");
                return;
            }

            isNewLocationMode = false;
            editingLocationId = payload.id;
            pendingSelectLocationId = payload.id;

            SetStatusMessage(useEn
                ? $"Saved '{payload.locationName}'."
                : $"Lokasi '{payload.locationName}' berjaya disimpan.");

            TriggerFallbackLoaderRefresh();
            RefreshLocationDropdown(loadSelectionIntoEditor: true);
        });
    }

    /// <summary>
    /// Unity Button hook to delete the currently selected location via FirebaseAdminService.
    /// </summary>
    public void OnDeleteLocationClicked()
    {
        if (isRequestInFlight) return;

        bool en = SettingsManager.UseEnglish;
        if (adminService == null)
        {
            SetStatusMessage(en
                ? "Error: FirebaseAdminService is not assigned."
                : "Ralat: FirebaseAdminService tidak ditetapkan.");
            return;
        }

        if (!adminService.IsSignedIn)
        {
            SyncAuthPanelState();
            SetStatusMessage(en
                ? "Please sign in first."
                : "Sila log masuk terlebih dahulu.");
            return;
        }

        LocationData selected = GetSelectedDropdownLocation();
        if (selected == null)
        {
            SetStatusMessage(en
                ? "No location selected to delete."
                : "Tiada lokasi dipilih untuk dipadam.");
            return;
        }

        string targetId = !string.IsNullOrWhiteSpace(selected.id)
            ? selected.id
            : FirebaseAdminService.SanitizeKey(selected.locationName);

        if (string.IsNullOrWhiteSpace(targetId))
        {
            SetStatusMessage(en
                ? "Selected location has no valid ID."
                : "Lokasi yang dipilih tidak mempunyai ID yang sah.");
            return;
        }

        string displayName = !string.IsNullOrWhiteSpace(selected.locationName)
            ? selected.locationName
            : targetId;

        isRequestInFlight = true;
        SetStatusMessage(en ? "Deleting location..." : "Memadam lokasi...");

        adminService.DeleteLocation(targetId, (success, message) =>
        {
            if (this == null) return;
            isRequestInFlight = false;

            bool useEn = SettingsManager.UseEnglish;
            if (!success)
            {
                SetStatusMessage(useEn
                    ? $"Delete failed: {message}"
                    : $"Gagal memadam: {message}");
                return;
            }

            isNewLocationMode = false;
            pendingSelectLocationId = string.Empty;
            ClearEditorInputs();

            SetStatusMessage(useEn
                ? $"Deleted '{displayName}'."
                : $"Lokasi '{displayName}' berjaya dipadam.");

            TriggerFallbackLoaderRefresh();
            RefreshLocationDropdown(loadSelectionIntoEditor: true);
        });
    }

    private void HandleLocationsLoaded(List<LocationData> _)
    {
        RefreshLocationDropdown(loadSelectionIntoEditor: !isNewLocationMode);
    }

    private void HandleLanguageChanged(bool _)
    {
        UpdateCoordinatesLabel();
        UpdateStatusToggleLabel();

        if (dropdownLocations.Count == 0 && existingLocationDropdown != null)
        {
            RefreshLocationDropdown(loadSelectionIntoEditor: false);
        }
    }

    private void HandleLocationDropdownChanged(int index)
    {
        if (dropdownLocations.Count == 0)
        {
            return;
        }

        int safeIndex = Mathf.Clamp(index, 0, dropdownLocations.Count - 1);
        LocationData selected = dropdownLocations[safeIndex];
        if (selected == null)
        {
            return;
        }

        isNewLocationMode = false;
        LoadLocationIntoEditor(selected);
    }

    private void RefreshLocationDropdown(bool loadSelectionIntoEditor)
    {
        dropdownLocations.Clear();

        if (locationLoader != null && locationLoader.LoadedLocations != null)
        {
            foreach (LocationData loc in locationLoader.LoadedLocations)
            {
                if (loc != null)
                {
                    dropdownLocations.Add(loc);
                }
            }
        }

        if (dropdownLocations.Count == 0)
        {
            if (existingLocationDropdown != null)
            {
                existingLocationDropdown.ClearOptions();
                existingLocationDropdown.AddOptions(new List<string>
                {
                    SettingsManager.UseEnglish ? "No locations found" : "Tiada lokasi ditemui"
                });
                existingLocationDropdown.SetValueWithoutNotify(0);
                existingLocationDropdown.interactable = false;
                existingLocationDropdown.RefreshShownValue();
            }

            if (loadSelectionIntoEditor)
            {
                ClearEditorInputs();
            }
            return;
        }

        string desiredId = !string.IsNullOrWhiteSpace(pendingSelectLocationId)
            ? pendingSelectLocationId
            : editingLocationId;

        int selectedIndex = 0;
        if (!string.IsNullOrWhiteSpace(desiredId))
        {
            for (int i = 0; i < dropdownLocations.Count; i++)
            {
                if (string.Equals(GetResolvedLocationId(dropdownLocations[i]), desiredId, StringComparison.OrdinalIgnoreCase))
                {
                    selectedIndex = i;
                    pendingSelectLocationId = string.Empty;
                    break;
                }
            }
        }

        if (existingLocationDropdown != null)
        {
            List<string> labels = new List<string>(dropdownLocations.Count);
            foreach (LocationData loc in dropdownLocations)
            {
                string label = !string.IsNullOrWhiteSpace(loc.locationName)
                    ? loc.locationName
                    : (!string.IsNullOrWhiteSpace(loc.id) ? loc.id : "Unnamed Location");
                labels.Add(label);
            }

            existingLocationDropdown.ClearOptions();
            existingLocationDropdown.AddOptions(labels);
            existingLocationDropdown.SetValueWithoutNotify(Mathf.Clamp(selectedIndex, 0, dropdownLocations.Count - 1));
            existingLocationDropdown.interactable = true;
            existingLocationDropdown.RefreshShownValue();
        }

        if (loadSelectionIntoEditor)
        {
            LoadLocationIntoEditor(dropdownLocations[Mathf.Clamp(selectedIndex, 0, dropdownLocations.Count - 1)]);
        }
    }

    private LocationData GetSelectedDropdownLocation()
    {
        if (dropdownLocations.Count == 0)
        {
            return null;
        }

        int index = existingLocationDropdown != null ? existingLocationDropdown.value : 0;
        return dropdownLocations[Mathf.Clamp(index, 0, dropdownLocations.Count - 1)];
    }

    private LocationData FindDropdownLocationById(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        foreach (LocationData loc in dropdownLocations)
        {
            if (loc == null) continue;
            if (string.Equals(GetResolvedLocationId(loc), id, StringComparison.OrdinalIgnoreCase))
            {
                return loc;
            }
        }

        return null;
    }

    private void LoadLocationIntoEditor(LocationData loc)
    {
        if (loc == null)
        {
            ClearEditorInputs();
            return;
        }

        editingLocationId = GetResolvedLocationId(loc);

        SetInputText(nameInput, loc.locationName);
        SetInputText(blockInput, loc.block);
        SetInputText(floorInput, loc.floor);
        SetInputText(categoryInput, loc.category);
        SetInputText(descriptionInput, loc.description);

        currentStatus = string.Equals(loc.status, StatusClosed, StringComparison.OrdinalIgnoreCase)
            ? StatusClosed
            : StatusOpen;
        UpdateStatusToggleLabel();

        hasCapturedCoords = loc.hasCoordinates;
        capturedPosX = loc.hasCoordinates ? loc.posX : 0f;
        capturedPosZ = loc.hasCoordinates ? loc.posZ : 0f;
        UpdateCoordinatesLabel();
    }

    private void ClearEditorInputs()
    {
        editingLocationId = string.Empty;

        SetInputText(nameInput, string.Empty);
        SetInputText(blockInput, string.Empty);
        SetInputText(floorInput, string.Empty);
        SetInputText(categoryInput, string.Empty);
        SetInputText(descriptionInput, string.Empty);

        currentStatus = StatusOpen;
        UpdateStatusToggleLabel();

        hasCapturedCoords = false;
        capturedPosX = 0f;
        capturedPosZ = 0f;
        UpdateCoordinatesLabel();
    }

    private void SyncAuthPanelState()
    {
        bool signedIn = adminService != null && adminService.IsSignedIn;

        if (loginGroup != null)
        {
            loginGroup.SetActive(!signedIn);
        }

        if (editorGroup != null)
        {
            editorGroup.SetActive(signedIn);
        }
    }

    private void TriggerFallbackLoaderRefresh()
    {
        if (locationLoader == null) return;

        // FirebaseAdminService refreshes its own locationLoader; only trigger here if not already wired there.
        if (adminService == null || adminService.locationLoader != locationLoader)
        {
            StartCoroutine(locationLoader.FetchLocationRoutine());
        }
    }

    private void UpdateStatusToggleLabel()
    {
        if (statusToggleLabel != null)
        {
            statusToggleLabel.text = string.IsNullOrWhiteSpace(currentStatus) ? StatusOpen : currentStatus;
        }
    }

    private void UpdateCoordinatesLabel()
    {
        if (coordinatesLabel == null) return;

        bool en = SettingsManager.UseEnglish;
        if (!hasCapturedCoords)
        {
            coordinatesLabel.text = en
                ? "Coordinates: Not captured"
                : "Koordinat: Belum direkod";
            return;
        }

        string xText = capturedPosX.ToString("F1", CultureInfo.InvariantCulture);
        string zText = capturedPosZ.ToString("F1", CultureInfo.InvariantCulture);

        coordinatesLabel.text = en
            ? $"Coordinates: X={xText}, Z={zText}"
            : $"Koordinat: X={xText}, Z={zText}";
    }

    private void SetStatusMessage(string message)
    {
        if (statusMessageText != null)
        {
            statusMessageText.text = message ?? string.Empty;
        }
    }

    private static string GetResolvedLocationId(LocationData loc)
    {
        if (loc == null) return string.Empty;
        if (!string.IsNullOrWhiteSpace(loc.id)) return loc.id.Trim();
        return FirebaseAdminService.SanitizeKey(loc.locationName);
    }

    private static string GetTrimmedText(TMP_InputField field)
    {
        return field != null && field.text != null ? field.text.Trim() : string.Empty;
    }

    private static void SetInputText(TMP_InputField field, string value)
    {
        if (field != null)
        {
            field.SetTextWithoutNotify(value ?? string.Empty);
        }
    }
}
