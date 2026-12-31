using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages the student's manual class timetable (inspired by UUM Student 2.0):
/// - Displays a "Today's Timetable / Jadual Hari Ini" summary card on Panel_MainMenu.
/// - Opens a full modal ("See All >") where students can add, view, delete, or one-tap
///   navigate to any class location via NavigationUIController.
/// - Persists entries locally in PlayerPrefs JSON (works completely offline).
/// </summary>
public class TimetableController : MonoBehaviour
{
    private const string PrefTimetableKey = "PMJWay_Timetable_v1";

    [Serializable]
    public class TimetableEntry
    {
        public string id;
        public string subjectName;
        public string courseCode;
        public int dayOfWeek; // 0 = Sunday .. 6 = Saturday (matches System.DayOfWeek)
        public string startTime;
        public string endTime;
        public string locationName;
    }

    [Serializable]
    private class TimetableWrapper
    {
        public List<TimetableEntry> entries = new List<TimetableEntry>();
    }

    [Header("Navigation Reference")]
    public NavigationUIController navigationUI;

    [Header("Main Menu Summary Card (Today's Timetable)")]
    public TMP_Text cardTitleText;
    public TMP_Text seeAllButtonText;
    public Button seeAllButton;
    public TMP_Text datePillText;
    public TMP_Text summaryStartTimeText;
    public TMP_Text summaryEndTimeText;
    public TMP_Text summarySubjectText;
    public TMP_Text summaryMetaText;
    public Button summaryNavigateButton;
    public TMP_Text summaryNavigateButtonText;

    [Header("Full Timetable Modal")]
    public GameObject timetableModalPanel;
    public TMP_Text modalTitleText;
    public Button closeModalButton;
    public TMP_Text closeModalButtonText;
    public Transform entriesContent;
    public GameObject entryRowTemplate;
    public TMP_Text emptyListText;

    [Header("Add Class Form")]
    public TMP_Text formHeadingText;
    public TMP_InputField subjectInput;
    public TMP_InputField codeInput;
    public TMP_Dropdown dayDropdown;
    public TMP_InputField startTimeInput;
    public TMP_InputField endTimeInput;
    public TMP_InputField locationInput;
    public Button addClassButton;
    public TMP_Text addClassButtonText;
    public TMP_Text formStatusText;

    private readonly List<TimetableEntry> entries = new List<TimetableEntry>();
    private readonly List<GameObject> spawnedRows = new List<GameObject>();
    private TimetableEntry activeSummaryEntry;

    private static readonly string[] MalayDays =
    {
        "Ahad", "Isnin", "Selasa", "Rabu", "Khamis", "Jumaat", "Sabtu"
    };

    private static readonly string[] EnglishDays =
    {
        "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"
    };

    private static readonly string[] MalayMonths =
    {
        "Jan", "Feb", "Mac", "Apr", "Mei", "Jun", "Jul", "Ogo", "Sep", "Okt", "Nov", "Dis"
    };

    // Theme Palette (matches ThemeManager.cs)
    private static readonly Color DarkBg = new Color32(11, 25, 44, 255);           // #0B192C
    private static readonly Color DarkCard = new Color32(19, 38, 66, 255);         // #132642
    private static readonly Color DarkRow = new Color32(27, 50, 82, 255);          // #1B3252
    private static readonly Color DarkTextPrimary = Color.white;
    private static readonly Color DarkTextMuted = new Color32(148, 163, 184, 255); // #94A3B8
    private static readonly Color DarkAccent = new Color32(0, 229, 255, 255);      // #00E5FF

    private static readonly Color LightBg = new Color32(241, 245, 249, 255);       // #F1F5F9
    private static readonly Color LightCard = Color.white;                         // #FFFFFF
    private static readonly Color LightRow = new Color32(226, 232, 240, 255);      // #E2E8F0
    private static readonly Color LightTextPrimary = new Color32(11, 25, 44, 255); // #0B192C
    private static readonly Color LightTextMuted = new Color32(71, 85, 105, 255);  // #475569
    private static readonly Color LightAccent = new Color32(2, 132, 199, 255);     // #0284C7

    private void Awake()
    {
        if (navigationUI == null)
        {
            navigationUI = FindAnyObjectByType<NavigationUIController>();
        }

        LoadTimetable();
    }

    private void OnEnable()
    {
        SettingsManager.OnLanguageChanged -= HandleLanguageChanged;
        SettingsManager.OnLanguageChanged += HandleLanguageChanged;
        ThemeManager.OnThemeChanged -= HandleThemeChanged;
        ThemeManager.OnThemeChanged += HandleThemeChanged;
        ApplyModalTheme(ThemeManager.UseLightTheme);
    }

    private void OnDisable()
    {
        SettingsManager.OnLanguageChanged -= HandleLanguageChanged;
        ThemeManager.OnThemeChanged -= HandleThemeChanged;
    }

    private void Start()
    {
        if (seeAllButton != null)
        {
            seeAllButton.onClick.RemoveListener(OpenModal);
            seeAllButton.onClick.AddListener(OpenModal);
        }

        if (closeModalButton != null)
        {
            closeModalButton.onClick.RemoveListener(CloseModal);
            closeModalButton.onClick.AddListener(CloseModal);
        }

        if (addClassButton != null)
        {
            addClassButton.onClick.RemoveListener(AddClassFromForm);
            addClassButton.onClick.AddListener(AddClassFromForm);
        }

        if (summaryNavigateButton != null)
        {
            summaryNavigateButton.onClick.RemoveListener(NavigateToSummaryClass);
            summaryNavigateButton.onClick.AddListener(NavigateToSummaryClass);
        }

        if (entryRowTemplate != null)
        {
            entryRowTemplate.SetActive(false);
        }

        if (timetableModalPanel != null)
        {
            timetableModalPanel.SetActive(false);
        }

        PopulateDayDropdown();
        RefreshSummaryCard();
        ApplyModalTheme(ThemeManager.UseLightTheme);
    }

    public void OpenModal()
    {
        if (timetableModalPanel != null)
        {
            timetableModalPanel.SetActive(true);
            timetableModalPanel.transform.SetAsLastSibling();
        }

        BottomNavBarController bottomNav = FindAnyObjectByType<BottomNavBarController>();
        if (bottomNav != null && bottomNav.navBarRoot != null)
        {
            bottomNav.navBarRoot.transform.SetAsLastSibling();
        }

        if (formStatusText != null)
        {
            formStatusText.text = string.Empty;
        }

        if (dayDropdown != null)
        {
            dayDropdown.SetValueWithoutNotify((int)DateTime.Now.DayOfWeek);
            dayDropdown.RefreshShownValue();
        }

        RefreshModalList();
        ApplyModalTheme(ThemeManager.UseLightTheme);
    }

    public void CloseModal()
    {
        if (timetableModalPanel != null)
        {
            timetableModalPanel.SetActive(false);
        }

        BottomNavBarController bottomNav = FindAnyObjectByType<BottomNavBarController>();
        if (bottomNav != null && bottomNav.mainMenuPanel != null &&
            (bottomNav.profilePanel == null || !bottomNav.profilePanel.activeSelf))
        {
            bottomNav.mainMenuPanel.SetActive(true);
        }

        RefreshSummaryCard();
    }

    public void AddClassFromForm()
    {
        string subject = subjectInput != null ? subjectInput.text.Trim() : string.Empty;
        string code = codeInput != null ? codeInput.text.Trim().ToUpperInvariant() : string.Empty;
        string start = startTimeInput != null ? startTimeInput.text.Trim() : string.Empty;
        string end = endTimeInput != null ? endTimeInput.text.Trim() : string.Empty;
        string location = locationInput != null ? locationInput.text.Trim() : string.Empty;
        int day = dayDropdown != null ? Mathf.Clamp(dayDropdown.value, 0, 6) : (int)DateTime.Now.DayOfWeek;

        bool en = SettingsManager.UseEnglish;
        if (string.IsNullOrEmpty(subject) || string.IsNullOrEmpty(location))
        {
            SetFormStatus(
                en ? "Please enter at least Subject and Location." : "Sila isi sekurang-kurangnya Subjek dan Lokasi.",
                new Color32(245, 158, 11, 255));
            return;
        }

        TimetableEntry entry = new TimetableEntry
        {
            id = Guid.NewGuid().ToString("N"),
            subjectName = subject,
            courseCode = code,
            dayOfWeek = day,
            startTime = string.IsNullOrEmpty(start) ? "08:00" : start,
            endTime = string.IsNullOrEmpty(end) ? "10:00" : end,
            locationName = location
        };

        entries.Add(entry);
        SaveTimetable();

        // Clear inputs for easy next entry
        if (subjectInput != null) subjectInput.text = string.Empty;
        if (codeInput != null) codeInput.text = string.Empty;
        if (startTimeInput != null) startTimeInput.text = string.Empty;
        if (endTimeInput != null) endTimeInput.text = string.Empty;
        if (locationInput != null) locationInput.text = string.Empty;

        SetFormStatus(
            en ? $"Added \"{subject}\"!" : $"Berjaya tambah \"{subject}\"!",
            new Color32(34, 197, 94, 255));

        RefreshModalList();
        RefreshSummaryCard();
    }

    public void DeleteEntry(string entryId)
    {
        int removed = entries.RemoveAll(e => e != null && e.id == entryId);
        if (removed > 0)
        {
            SaveTimetable();
            RefreshModalList();
            RefreshSummaryCard();
        }
    }

    public void NavigateToClassLocation(TimetableEntry entry)
    {
        if (entry == null || string.IsNullOrWhiteSpace(entry.locationName))
        {
            return;
        }

        if (navigationUI == null)
        {
            navigationUI = FindAnyObjectByType<NavigationUIController>();
        }

        CloseModal();

        if (navigationUI == null)
        {
            return;
        }

        // Try exact destination selection first; otherwise fill the search bar (supports BK4 etc.)
        bool matchedExact = navigationUI.SelectDestinationByName(entry.locationName);
        if (!matchedExact && navigationUI.searchInputField != null)
        {
            navigationUI.searchInputField.text = entry.locationName;
        }
        else if (matchedExact)
        {
            if (navigationUI.searchInputField != null)
            {
                navigationUI.searchInputField.SetTextWithoutNotify(entry.locationName);
            }
            navigationUI.StartNavigation();
        }
    }

    private void NavigateToSummaryClass()
    {
        if (activeSummaryEntry != null)
        {
            NavigateToClassLocation(activeSummaryEntry);
        }
        else
        {
            OpenModal();
        }
    }

    public void RefreshSummaryCard()
    {
        bool en = SettingsManager.UseEnglish;
        DateTime now = DateTime.Now;
        int today = (int)now.DayOfWeek;

        if (cardTitleText != null)
        {
            cardTitleText.text = en ? "Today's\nTimetable" : "Jadual\nHari Ini";
        }

        if (seeAllButtonText != null)
        {
            seeAllButtonText.text = en ? "See All >" : "Lihat Semua >";
        }

        if (datePillText != null)
        {
            datePillText.text = en
                ? now.ToString("dddd, dd MMM yyyy", CultureInfo.InvariantCulture)
                : $"{MalayDays[today]}, {now.Day:00} {MalayMonths[now.Month - 1]} {now.Year}";
        }

        // Only show a class scheduled for TODAY; if none, display the free-day message.
        activeSummaryEntry = entries.Find(e => e != null && e.dayOfWeek == today);

        if (activeSummaryEntry != null)
        {
            if (summaryStartTimeText != null) summaryStartTimeText.text = activeSummaryEntry.startTime;
            if (summaryEndTimeText != null) summaryEndTimeText.text = activeSummaryEntry.endTime;
            if (summarySubjectText != null) summarySubjectText.text = activeSummaryEntry.subjectName;

            string codePart = string.IsNullOrWhiteSpace(activeSummaryEntry.courseCode)
                ? string.Empty
                : $"{activeSummaryEntry.courseCode} • ";

            if (summaryMetaText != null)
            {
                summaryMetaText.text = $"{codePart}{activeSummaryEntry.locationName}";
            }

            if (summaryNavigateButtonText != null)
            {
                summaryNavigateButtonText.text = en ? "Go ->" : "Pergi ->";
            }
        }
        else
        {
            if (summaryStartTimeText != null) summaryStartTimeText.text = "--:--";
            if (summaryEndTimeText != null) summaryEndTimeText.text = string.Empty;
            if (summarySubjectText != null)
            {
                summarySubjectText.text = en
                    ? "You're free for today, enjoy!"
                    : "Tiada kelas hari ini, nikmati masa anda!";
            }
            if (summaryMetaText != null)
            {
                summaryMetaText.text = en
                    ? "Tap 'See All >' to view or add classes"
                    : "Tekan 'Lihat Semua >' untuk semak atau tambah jadual";
            }
            if (summaryNavigateButtonText != null)
            {
                summaryNavigateButtonText.text = en ? "+ Add" : "+ Isi";
            }
        }
    }

    private void RefreshModalList()
    {
        bool en = SettingsManager.UseEnglish;
        if (modalTitleText != null)
        {
            modalTitleText.text = en ? "My Class Timetable" : "Jadual Kelas Saya";
        }

        if (closeModalButtonText != null)
        {
            closeModalButtonText.text = en ? "Close" : "Tutup";
        }

        if (formHeadingText != null)
        {
            formHeadingText.text = en ? "+ Add New Class" : "+ Tambah Kelas Baharu";
        }

        if (addClassButtonText != null)
        {
            addClassButtonText.text = en ? "+ SAVE TO TIMETABLE" : "+ SIMPAN KE JADUAL";
        }

        SetPlaceholder(subjectInput, en ? "Subject Name (e.g. Integrated Project)" : "Nama Subjek (cth: Integrated Project)");
        SetPlaceholder(codeInput, en ? "Course Code (e.g. DFT50194)" : "Kod Subjek (cth: DFT50194)");
        SetPlaceholder(startTimeInput, en ? "Start (e.g. 10:30)" : "Mula (cth: 10:30)");
        SetPlaceholder(endTimeInput, en ? "End (e.g. 12:30PM)" : "Tamat (cth: 12:30PM)");
        SetPlaceholder(locationInput, en ? "Location (e.g. Bilik Kuliah 4 / BK4)" : "Lokasi (cth: Bilik Kuliah 4 / BK4)");

        for (int i = 0; i < spawnedRows.Count; i++)
        {
            if (spawnedRows[i] != null)
            {
                Destroy(spawnedRows[i]);
            }
        }
        spawnedRows.Clear();

        if (emptyListText != null)
        {
            emptyListText.gameObject.SetActive(entries.Count == 0);
            emptyListText.text = en
                ? "Your timetable is empty. Add your classes above."
                : "Jadual masih kosong. Tambah kelas anda di atas.";
        }

        if (entriesContent == null || entryRowTemplate == null)
        {
            return;
        }

        // Sort by day of week then start time
        entries.Sort((a, b) =>
        {
            int cmp = a.dayOfWeek.CompareTo(b.dayOfWeek);
            return cmp != 0 ? cmp : string.Compare(a.startTime, b.startTime, StringComparison.OrdinalIgnoreCase);
        });

        for (int i = 0; i < entries.Count; i++)
        {
            TimetableEntry item = entries[i];
            if (item == null) continue;

            GameObject row = Instantiate(entryRowTemplate, entriesContent);
            row.name = $"TimetableRow_{i}";
            row.SetActive(true);

            TMP_Text timeTxt = row.transform.Find("Text_Time")?.GetComponent<TMP_Text>();
            TMP_Text titleTxt = row.transform.Find("InfoCol/Text_Subject")?.GetComponent<TMP_Text>();
            TMP_Text metaTxt = row.transform.Find("InfoCol/Text_Meta")?.GetComponent<TMP_Text>();
            Button goBtn = row.transform.Find("Btn_Go")?.GetComponent<Button>();
            TMP_Text goRowTxt = row.transform.Find("Btn_Go/Text_Go")?.GetComponent<TMP_Text>();
            if (goRowTxt != null) goRowTxt.text = en ? "Go" : "Pergi";
            Button delBtn = row.transform.Find("Btn_Delete")?.GetComponent<Button>();

            string dayLabel = en ? EnglishDays[Mathf.Clamp(item.dayOfWeek, 0, 6)] : MalayDays[Mathf.Clamp(item.dayOfWeek, 0, 6)];
            if (timeTxt != null) timeTxt.text = $"{dayLabel}\n{item.startTime}\n{item.endTime}";
            if (titleTxt != null) titleTxt.text = item.subjectName;
            if (metaTxt != null)
            {
                metaTxt.text = string.IsNullOrWhiteSpace(item.courseCode)
                    ? item.locationName
                    : $"{item.courseCode} • {item.locationName}";
            }

            TimetableEntry captured = item;
            if (goBtn != null)
            {
                goBtn.onClick.RemoveAllListeners();
                goBtn.onClick.AddListener(() => NavigateToClassLocation(captured));
            }

            if (delBtn != null)
            {
                delBtn.onClick.RemoveAllListeners();
                delBtn.onClick.AddListener(() => DeleteEntry(captured.id));
            }

            bool light = ThemeManager.UseLightTheme;
            StyleTimetableRow(
                row,
                light ? LightRow : DarkRow,
                light ? LightTextPrimary : DarkTextPrimary,
                light ? LightTextMuted : DarkTextMuted,
                light ? LightAccent : DarkAccent);

            spawnedRows.Add(row);
        }
    }

    private void HandleThemeChanged(bool isLight)
    {
        ApplyModalTheme(isLight);
    }

    public void ApplyModalTheme(bool light)
    {
        if (timetableModalPanel == null) return;

        Color bg = light ? LightBg : DarkBg;
        Color card = light ? LightCard : DarkCard;
        Color rowBg = light ? LightRow : DarkRow;
        Color txtPrimary = light ? LightTextPrimary : DarkTextPrimary;
        Color txtMuted = light ? LightTextMuted : DarkTextMuted;
        Color accent = light ? LightAccent : DarkAccent;

        Image modalImg = timetableModalPanel.GetComponent<Image>();
        if (modalImg != null) modalImg.color = bg;

        if (modalTitleText != null) modalTitleText.color = txtPrimary;

        if (closeModalButton != null)
        {
            Image closeImg = closeModalButton.GetComponent<Image>();
            if (closeImg != null) closeImg.color = rowBg;
        }
        if (closeModalButtonText != null) closeModalButtonText.color = txtPrimary;

        Transform classSyncRow = timetableModalPanel.transform.Find("Row_ClassSync");
        if (classSyncRow != null)
        {
            Image syncBg = classSyncRow.GetComponent<Image>();
            if (syncBg != null) syncBg.color = card;

            Transform syncBorder = classSyncRow.Find("Border");
            if (syncBorder != null)
            {
                Image borderImg = syncBorder.GetComponent<Image>();
                if (borderImg != null)
                {
                    borderImg.color = light
                        ? new Color32(15, 23, 42, 22)
                        : new Color32(255, 255, 255, 24);
                }
            }

            TMP_Dropdown classDd = classSyncRow.Find("Dropdown_ClassCode")?.GetComponent<TMP_Dropdown>();
            if (classDd != null)
            {
                StyleDropdown(classDd, rowBg, card, txtPrimary, txtMuted);
            }

            TMP_Text syncStatus = classSyncRow.Find("Text_SyncStatus")?.GetComponent<TMP_Text>();
            if (syncStatus != null &&
                (syncStatus.text.StartsWith("Tekan Auto-Fill") || syncStatus.text.StartsWith("Tap Auto-Fill") || syncStatus.text.StartsWith("Pilih kelas")))
            {
                syncStatus.color = txtMuted;
            }
        }

        Transform formCard = timetableModalPanel.transform.Find("Card_AddClassForm");
        if (formCard != null)
        {
            Image formImg = formCard.GetComponent<Image>();
            if (formImg != null) formImg.color = card;
        }
        if (formHeadingText != null) formHeadingText.color = accent;

        StyleInputField(subjectInput, rowBg, txtPrimary, txtMuted);
        StyleInputField(codeInput, rowBg, txtPrimary, txtMuted);
        StyleInputField(startTimeInput, rowBg, txtPrimary, txtMuted);
        StyleInputField(endTimeInput, rowBg, txtPrimary, txtMuted);
        StyleInputField(locationInput, rowBg, txtPrimary, txtMuted);

        if (dayDropdown != null)
        {
            StyleDropdown(dayDropdown, rowBg, card, txtPrimary, txtMuted);
        }

        Transform scrollClasses = timetableModalPanel.transform.Find("Scroll_Classes");
        if (scrollClasses != null)
        {
            Image scrollImg = scrollClasses.GetComponent<Image>();
            if (scrollImg != null) scrollImg.color = card;
        }
        if (emptyListText != null) emptyListText.color = txtMuted;

        if (entryRowTemplate != null)
        {
            StyleTimetableRow(entryRowTemplate, rowBg, txtPrimary, txtMuted, accent);
        }
        for (int i = 0; i < spawnedRows.Count; i++)
        {
            if (spawnedRows[i] != null)
            {
                StyleTimetableRow(spawnedRows[i], rowBg, txtPrimary, txtMuted, accent);
            }
        }
    }

    private static void StyleDropdown(TMP_Dropdown dd, Color rowBg, Color card, Color txtPrimary, Color txtMuted)
    {
        if (dd == null) return;
        Image ddImg = dd.GetComponent<Image>();
        if (ddImg != null) ddImg.color = rowBg;
        if (dd.captionText != null) dd.captionText.color = txtPrimary;
        if (dd.template != null)
        {
            Image tplImg = dd.template.GetComponent<Image>();
            if (tplImg != null) tplImg.color = card;
        }
        if (dd.itemText != null) dd.itemText.color = txtPrimary;

        Transform arrow = dd.transform.Find("Arrow");
        if (arrow != null)
        {
            TMP_Text arrowTxt = arrow.GetComponent<TMP_Text>();
            if (arrowTxt != null) arrowTxt.color = txtMuted;
            Image arrowImg = arrow.GetComponent<Image>();
            if (arrowImg != null) arrowImg.color = txtMuted;
        }
    }

    private static void StyleInputField(TMP_InputField input, Color rowBg, Color txtPrimary, Color txtMuted)
    {
        if (input == null) return;
        Image bg = input.GetComponent<Image>();
        if (bg != null) bg.color = rowBg;
        if (input.textComponent != null) input.textComponent.color = txtPrimary;
        if (input.placeholder is TMP_Text ph) ph.color = txtMuted;
    }

    private static void StyleTimetableRow(GameObject row, Color rowBg, Color txtPrimary, Color txtMuted, Color accent)
    {
        if (row == null) return;
        Image bg = row.GetComponent<Image>();
        if (bg != null) bg.color = rowBg;

        TMP_Text timeTxt = row.transform.Find("Text_Time")?.GetComponent<TMP_Text>();
        if (timeTxt != null) timeTxt.color = accent;

        TMP_Text titleTxt = row.transform.Find("InfoCol/Text_Subject")?.GetComponent<TMP_Text>();
        if (titleTxt != null) titleTxt.color = txtPrimary;

        TMP_Text metaTxt = row.transform.Find("InfoCol/Text_Meta")?.GetComponent<TMP_Text>();
        if (metaTxt != null) metaTxt.color = txtMuted;
    }

    private static void SetPlaceholder(TMP_InputField field, string text)
    {
        if (field != null && field.placeholder is TMP_Text ph)
        {
            ph.text = text;
        }
    }

    private void PopulateDayDropdown()
    {
        if (dayDropdown == null) return;
        bool en = SettingsManager.UseEnglish;
        int currentVal = dayDropdown.value;
        dayDropdown.ClearOptions();
        dayDropdown.AddOptions(new List<string>(en ? EnglishDays : MalayDays));
        dayDropdown.SetValueWithoutNotify(Mathf.Clamp(currentVal, 0, 6));
        dayDropdown.RefreshShownValue();
    }

    private void HandleLanguageChanged(bool useEnglish)
    {
        PopulateDayDropdown();
        RefreshSummaryCard();
        if (timetableModalPanel != null && timetableModalPanel.activeSelf)
        {
            RefreshModalList();
        }
    }

    private void SetFormStatus(string message, Color color)
    {
        if (formStatusText == null) return;
        formStatusText.color = color;
        formStatusText.text = message;
    }

    private void LoadTimetable()
    {
        entries.Clear();
        string json = PlayerPrefs.GetString(PrefTimetableKey, string.Empty);

        if (!string.IsNullOrWhiteSpace(json))
        {
            try
            {
                TimetableWrapper wrapper = JsonUtility.FromJson<TimetableWrapper>(json);
                if (wrapper != null && wrapper.entries != null)
                {
                    entries.AddRange(wrapper.entries);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[PMJWay Timetable] Failed to parse saved timetable: {ex.Message}");
            }
        }
        else
        {
            // Seed 1 realistic PMJ sample class on first launch so the card looks alive immediately.
            entries.Add(new TimetableEntry
            {
                id = Guid.NewGuid().ToString("N"),
                subjectName = "Integrated Project",
                courseCode = "DFT50194",
                dayOfWeek = (int)DateTime.Now.DayOfWeek,
                startTime = "10:30",
                endTime = "12:30PM",
                locationName = "Bilik Kuliah 4"
            });
            SaveTimetable();
        }
    }

    /// <summary>
    /// Replaces or appends timetable entries imported from Firebase class timetable sync
    /// (e.g. DIT5C), persists locally, and refreshes both the Home card and modal list.
    /// </summary>
    public void ImportEntriesFromCloud(List<TimetableEntry> cloudEntries, bool replaceExisting = true)
    {
        if (cloudEntries == null || cloudEntries.Count == 0) return;

        if (replaceExisting)
        {
            entries.Clear();
        }

        for (int i = 0; i < cloudEntries.Count; i++)
        {
            TimetableEntry item = cloudEntries[i];
            if (item == null || string.IsNullOrWhiteSpace(item.subjectName)) continue;
            if (string.IsNullOrWhiteSpace(item.id))
            {
                item.id = Guid.NewGuid().ToString("N");
            }
            entries.Add(item);
        }

        SaveTimetable();
        RefreshSummaryCard();
        if (timetableModalPanel != null && timetableModalPanel.activeSelf)
        {
            RefreshModalList();
        }
    }

    private void SaveTimetable()
    {
        TimetableWrapper wrapper = new TimetableWrapper { entries = new List<TimetableEntry>(entries) };
        PlayerPrefs.SetString(PrefTimetableKey, JsonUtility.ToJson(wrapper));
        PlayerPrefs.Save();
    }
}
