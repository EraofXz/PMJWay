using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

/// <summary>
/// Fetches official class timetables from Firebase Realtime Database under /timetables/{classCode}.json
/// (e.g. DIT5C, DIT4C, DIT3C, DIT2C, DIT1C) and auto-fills TimetableController.
/// Falls back cleanly to a built-in DIT5C preview schedule if the class node is not yet populated.
/// </summary>
public class FirebaseTimetableService : MonoBehaviour
{
    public const string PrefSelectedClassKey = "PMJWay_SelectedClass_v1";

    public static event Action<string> OnClassChanged;

    [Header("Firebase Configuration")]
    public string databaseUrl = "https://pmjway-5cdb1-default-rtdb.asia-southeast1.firebasedatabase.app";

    [Header("UI References (Optional)")]
    public TMP_Dropdown classDropdown;
    public Button syncButton;
    public TMP_Text statusText;
    public TimetableController timetableController;

    [Header("Supported Class Codes")]
    public List<string> classCodes = new List<string>
    {
        "DIT1A", "DIT1B", "DIT1C",
        "DIT2A", "DIT2B", "DIT2C", "DIT2D", "DIT2E", "DIT2F", "DIT2G", "DIT2H",
        "DIT3A", "DIT3B", "DIT3C",
        "DIT4A", "DIT4B", "DIT4C", "DIT4D", "DIT4E",
        "DIT5A", "DIT5B", "DIT5C"
    };

    [Serializable]
    private class TimetableArrayWrapper
    {
        public List<TimetableController.TimetableEntry> entries = new List<TimetableController.TimetableEntry>();
    }

    private bool isSyncing;

    private void Awake()
    {
        if (timetableController == null)
        {
            timetableController = FindAnyObjectByType<TimetableController>();
        }
    }

    private void OnEnable()
    {
        SettingsManager.OnLanguageChanged -= HandleLanguageChanged;
        SettingsManager.OnLanguageChanged += HandleLanguageChanged;
        OnClassChanged -= OnClassChangedExternally;
        OnClassChanged += OnClassChangedExternally;
    }

    private void OnDisable()
    {
        SettingsManager.OnLanguageChanged -= HandleLanguageChanged;
        OnClassChanged -= OnClassChangedExternally;
    }

    private void Start()
    {
        if (classDropdown != null)
        {
            if (classDropdown.options.Count == 0 && classCodes.Count > 0)
            {
                classDropdown.AddOptions(classCodes);
            }

            RestoreSavedClassSelection();
            classDropdown.onValueChanged.RemoveListener(HandleClassSelectionChanged);
            classDropdown.onValueChanged.AddListener(HandleClassSelectionChanged);
        }

        if (syncButton != null)
        {
            syncButton.onClick.RemoveListener(SyncSelectedClass);
            syncButton.onClick.AddListener(SyncSelectedClass);
        }

        RefreshIdleStatus();
    }

    public static string GetSavedClassCode()
    {
        return PlayerPrefs.GetString(PrefSelectedClassKey, "DIT5C").Trim().ToUpperInvariant();
    }

    public static void SaveSelectedClassCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return;
        string normalized = code.Replace(" ", string.Empty).Trim().ToUpperInvariant();
        PlayerPrefs.SetString(PrefSelectedClassKey, normalized);
        PlayerPrefs.Save();
        OnClassChanged?.Invoke(normalized);
    }

    private void OnClassChangedExternally(string code)
    {
        if (classDropdown != null && classDropdown.options.Count > 0)
        {
            for (int i = 0; i < classDropdown.options.Count; i++)
            {
                string opt = classDropdown.options[i].text.Replace(" ", string.Empty).Trim().ToUpperInvariant();
                if (opt == code)
                {
                    classDropdown.SetValueWithoutNotify(i);
                    classDropdown.RefreshShownValue();
                    break;
                }
            }
        }
        if (!isSyncing) RefreshIdleStatus();
    }

    private void RestoreSavedClassSelection()
    {
        if (classDropdown == null || classDropdown.options.Count == 0) return;
        string saved = GetSavedClassCode();
        for (int i = 0; i < classDropdown.options.Count; i++)
        {
            string opt = classDropdown.options[i].text.Replace(" ", string.Empty).Trim().ToUpperInvariant();
            if (opt == saved)
            {
                classDropdown.SetValueWithoutNotify(i);
                classDropdown.RefreshShownValue();
                return;
            }
        }
    }

    private void HandleClassSelectionChanged(int index)
    {
        if (classDropdown == null || index < 0 || index >= classDropdown.options.Count) return;
        string code = classDropdown.options[index].text.Replace(" ", string.Empty).Trim().ToUpperInvariant();
        SaveSelectedClassCode(code);
        RefreshIdleStatus();
    }

    private void HandleLanguageChanged(bool useEnglish)
    {
        if (!isSyncing) RefreshIdleStatus();
    }

    private void RefreshIdleStatus()
    {
        if (statusText == null) return;
        bool en = SettingsManager.UseEnglish;
        string code = GetSelectedClassCode();
        Color muted = ThemeManager.UseLightTheme
            ? new Color32(71, 85, 105, 255)
            : new Color32(148, 163, 184, 255);
        SetStatus(en ? $"Tap Auto-Fill for {code}" : $"Tekan Auto-Fill utk {code}", muted);
    }

    private string GetSelectedClassCode()
    {
        if (classDropdown != null && classDropdown.options.Count > 0)
        {
            int idx = Mathf.Clamp(classDropdown.value, 0, classDropdown.options.Count - 1);
            return classDropdown.options[idx].text.Replace(" ", string.Empty).Trim().ToUpperInvariant();
        }
        return GetSavedClassCode();
    }

    public void SyncSelectedClass()
    {
        if (isSyncing) return;

        string selectedCode = GetSelectedClassCode();
        SaveSelectedClassCode(selectedCode);

        StartCoroutine(FetchClassRoutine(selectedCode, null));
    }

    /// <summary>
    /// Saves the chosen class code and syncs its official timetable from Firebase.
    /// Used by the first-launch Onboarding flow and Profile class picker shortcut.
    /// </summary>
    public void SyncClassByCode(string classCode, Action<bool, int> onComplete = null)
    {
        if (string.IsNullOrWhiteSpace(classCode))
        {
            onComplete?.Invoke(false, 0);
            return;
        }

        string normalized = classCode.Replace(" ", string.Empty).Trim().ToUpperInvariant();
        SaveSelectedClassCode(normalized);

        if (isSyncing)
        {
            onComplete?.Invoke(false, 0);
            return;
        }

        StartCoroutine(FetchClassRoutine(normalized, onComplete));
    }

    private IEnumerator FetchClassRoutine(string classCode, Action<bool, int> onComplete)
    {
        isSyncing = true;
        bool en = SettingsManager.UseEnglish;
        SetStatus(en ? $"Syncing {classCode} timetable..." : $"Menyegerak jadual {classCode}...", new Color32(0, 229, 255, 255));

        string url = $"{databaseUrl.TrimEnd('/')}/timetables/{classCode}.json";
        using (UnityWebRequest req = UnityWebRequest.Get(url))
        {
            req.timeout = 8;
            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                string raw = req.downloadHandler.text;
                if (!string.IsNullOrWhiteSpace(raw) && raw.Trim() != "null")
                {
                    List<TimetableController.TimetableEntry> parsed = ParseEntriesJson(raw);
                    if (parsed.Count > 0)
                    {
                        ApplyToTimetable(parsed);
                        SetStatus(
                            en ? $"Synced {parsed.Count} classes for {classCode}!" : $"Berjaya muat {parsed.Count} kelas untuk {classCode}!",
                            new Color32(16, 185, 129, 255));
                        isSyncing = false;
                        onComplete?.Invoke(true, parsed.Count);
                        yield break;
                    }
                }
            }
        }

        // Fallback preset so DIT5C demo works cleanly even before admin uploads JSON to Firebase
        List<TimetableController.TimetableEntry> fallback = BuildDefaultPreset(classCode);
        if (fallback.Count > 0)
        {
            ApplyToTimetable(fallback);
            SetStatus(
                en ? $"Loaded {classCode} preview ({fallback.Count} classes)" : $"Pratonton {classCode} dimuat ({fallback.Count} kelas)",
                new Color32(245, 158, 11, 255));
            isSyncing = false;
            onComplete?.Invoke(true, fallback.Count);
            yield break;
        }

        SetStatus(
            en ? $"No Firebase timetable found for {classCode}" : $"Tiada jadual Firebase untuk {classCode}",
            new Color32(245, 158, 11, 255));
        isSyncing = false;
        onComplete?.Invoke(false, 0);
    }

    private void ApplyToTimetable(List<TimetableController.TimetableEntry> list)
    {
        if (timetableController == null)
        {
            timetableController = FindAnyObjectByType<TimetableController>();
        }
        if (timetableController != null)
        {
            timetableController.ImportEntriesFromCloud(list, replaceExisting: true);
        }
    }

    private void SetStatus(string msg, Color color)
    {
        if (statusText == null) return;
        statusText.color = color;
        statusText.text = msg;
    }

    private static List<TimetableController.TimetableEntry> ParseEntriesJson(string json)
    {
        List<TimetableController.TimetableEntry> result = new List<TimetableController.TimetableEntry>();
        string trimmed = json.Trim();
        try
        {
            if (trimmed.StartsWith("["))
            {
                string wrapped = "{\"entries\":" + trimmed + "}";
                TimetableArrayWrapper w = JsonUtility.FromJson<TimetableArrayWrapper>(wrapped);
                if (w != null && w.entries != null)
                {
                    foreach (var e in w.entries)
                    {
                        if (e != null && !string.IsNullOrWhiteSpace(e.subjectName)) result.Add(e);
                    }
                }
            }
            else if (trimmed.StartsWith("{"))
            {
                TimetableArrayWrapper w = JsonUtility.FromJson<TimetableArrayWrapper>(trimmed);
                if (w != null && w.entries != null)
                {
                    foreach (var e in w.entries)
                    {
                        if (e != null && !string.IsNullOrWhiteSpace(e.subjectName)) result.Add(e);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[PMJWay TimetableSync] Parse error: {ex.Message}");
        }
        return result;
    }

    private static List<TimetableController.TimetableEntry> BuildDefaultPreset(string classCode)
    {
        if (classCode == "DIT5C")
        {
            return new List<TimetableController.TimetableEntry>
            {
                new TimetableController.TimetableEntry
                {
                    id = Guid.NewGuid().ToString("N"),
                    subjectName = "Integrated Project",
                    courseCode = "DFT50194",
                    dayOfWeek = 1,
                    startTime = "08:00",
                    endTime = "12:00PM",
                    locationName = "Makmal FIS"
                },
                new TimetableController.TimetableEntry
                {
                    id = Guid.NewGuid().ToString("N"),
                    subjectName = "Information Security",
                    courseCode = "DFC50233",
                    dayOfWeek = 2,
                    startTime = "10:00",
                    endTime = "12:00PM",
                    locationName = "Bilik Kuliah 4"
                },
                new TimetableController.TimetableEntry
                {
                    id = Guid.NewGuid().ToString("N"),
                    subjectName = "Integrated Project",
                    courseCode = "DFT50194",
                    dayOfWeek = 3,
                    startTime = "10:30",
                    endTime = "12:30PM",
                    locationName = "Makmal FIT 1"
                },
                new TimetableController.TimetableEntry
                {
                    id = Guid.NewGuid().ToString("N"),
                    subjectName = "System Administration",
                    courseCode = "DFN50213",
                    dayOfWeek = 4,
                    startTime = "08:30",
                    endTime = "10:30AM",
                    locationName = "FCCN 1"
                }
            };
        }
        return new List<TimetableController.TimetableEntry>();
    }
}
