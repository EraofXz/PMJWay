using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Live data controller for the 2-column Bento Summary Tiles on Panel_MainMenu:
/// - Left tile: Saved Favorites count + Cloud/Local badge (tap -> Profile tab)
/// - Right tile: Next Class today from PlayerPrefs timetable (tap -> Timetable tab)
/// Zero coupling required; auto-finds FirebaseUserService and BottomNavBarController.
/// </summary>
public class BentoSummaryController : MonoBehaviour
{
    private const string PrefTimetableKey = "PMJWay_Timetable_v1";

    [Serializable]
    private class TimetableEntryLite
    {
        public string subjectName;
        public string courseCode;
        public int dayOfWeek;
        public string startTime;
        public string endTime;
        public string locationName;
    }

    [Serializable]
    private class TimetableWrapperLite
    {
        public List<TimetableEntryLite> entries = new List<TimetableEntryLite>();
    }

    [Header("References (Auto-Found if Empty)")]
    public FirebaseUserService userService;
    public BottomNavBarController bottomNav;

    [Header("Favorites Tile")]
    public Button favoritesButton;
    public TMP_Text favoritesLabelText;
    public TMP_Text favoritesValueText;
    public TMP_Text favoritesSubText;
    public TMP_Text favoritesBadgeText;

    [Header("Next Class Tile")]
    public Button nextClassButton;
    public TMP_Text nextClassLabelText;
    public TMP_Text nextClassValueText;
    public TMP_Text nextClassSubText;

    private void Awake()
    {
        AutoFindReferences();
    }

    private void OnEnable()
    {
        AutoFindReferences();

        if (userService != null)
        {
            userService.OnUserDataChanged -= RefreshAll;
            userService.OnUserDataChanged += RefreshAll;
        }

        SettingsManager.OnLanguageChanged -= HandleLanguageChanged;
        SettingsManager.OnLanguageChanged += HandleLanguageChanged;

        WireButtons();
        RefreshAll();
    }

    private void OnDisable()
    {
        if (userService != null)
        {
            userService.OnUserDataChanged -= RefreshAll;
        }

        SettingsManager.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void AutoFindReferences()
    {
        if (userService == null)
        {
            userService = FindAnyObjectByType<FirebaseUserService>();
        }
        if (bottomNav == null)
        {
            bottomNav = FindAnyObjectByType<BottomNavBarController>();
        }
    }

    private void WireButtons()
    {
        if (favoritesButton != null)
        {
            favoritesButton.onClick.RemoveListener(OpenFavorites);
            favoritesButton.onClick.AddListener(OpenFavorites);
        }
        if (nextClassButton != null)
        {
            nextClassButton.onClick.RemoveListener(OpenTimetable);
            nextClassButton.onClick.AddListener(OpenTimetable);
        }
    }

    private void HandleLanguageChanged(bool useEnglish)
    {
        RefreshAll();
    }

    public void RefreshAll()
    {
        bool en = SettingsManager.UseEnglish;
        RefreshFavoritesTile(en);
        RefreshNextClassTile(en);
    }

    private void RefreshFavoritesTile(bool en)
    {
        int count = userService != null && userService.Favorites != null ? userService.Favorites.Count : 0;
        bool cloudSynced = userService != null && userService.IsSignedIn;

        if (favoritesLabelText != null)
            favoritesLabelText.text = en ? "FAVORITES" : "KEGEMARAN";

        if (favoritesValueText != null)
            favoritesValueText.text = en ? $"{count} Saved" : $"{count} Lokasi";

        if (favoritesSubText != null)
            favoritesSubText.text = count > 0
                ? (en ? "Tap to navigate" : "Tap untuk navigasi")
                : (en ? "Save your top spots" : "Simpan lokasi kerap");

        if (favoritesBadgeText != null)
            favoritesBadgeText.text = cloudSynced
                ? (en ? "Sync" : "Awan")
                : (en ? "Local" : "Lokal");
    }

    private void RefreshNextClassTile(bool en)
    {
        if (nextClassLabelText != null)
            nextClassLabelText.text = en ? "NEXT CLASS" : "KELAS SETERUSNYA";

        TimetableEntryLite todayClass = FindNextTodayClass();
        if (todayClass == null)
        {
            if (nextClassValueText != null)
                nextClassValueText.text = en ? "Free Today" : "Tiada Kelas";

            if (nextClassSubText != null)
                nextClassSubText.text = en ? "Tap to manage" : "Tap urus jadual";
            return;
        }

        string title = !string.IsNullOrWhiteSpace(todayClass.courseCode)
            ? todayClass.courseCode.Trim()
            : (!string.IsNullOrWhiteSpace(todayClass.subjectName) ? todayClass.subjectName.Trim() : "-");

        string loc = !string.IsNullOrWhiteSpace(todayClass.locationName) ? todayClass.locationName.Trim() : "";
        string time = !string.IsNullOrWhiteSpace(todayClass.startTime) ? todayClass.startTime.Trim() : "";
        string sub = (!string.IsNullOrEmpty(loc) && !string.IsNullOrEmpty(time))
            ? $"{loc} · {time}"
            : (loc + time);

        if (nextClassValueText != null)
            nextClassValueText.text = title;

        if (nextClassSubText != null)
            nextClassSubText.text = string.IsNullOrEmpty(sub)
                ? (en ? "Today" : "Hari ini")
                : sub;
    }

    private TimetableEntryLite FindNextTodayClass()
    {
        string raw = PlayerPrefs.GetString(PrefTimetableKey, string.Empty);
        if (string.IsNullOrEmpty(raw)) return null;

        try
        {
            TimetableWrapperLite wrapper = JsonUtility.FromJson<TimetableWrapperLite>(raw);
            if (wrapper == null || wrapper.entries == null || wrapper.entries.Count == 0) return null;

            int today = (int)DateTime.Now.DayOfWeek;
            TimetableEntryLite firstToday = null;
            for (int i = 0; i < wrapper.entries.Count; i++)
            {
                TimetableEntryLite e = wrapper.entries[i];
                if (e != null && e.dayOfWeek == today)
                {
                    if (firstToday == null)
                    {
                        firstToday = e;
                    }
                    else if (string.CompareOrdinal(e.startTime ?? "", firstToday.startTime ?? "") < 0)
                    {
                        firstToday = e;
                    }
                }
            }
            return firstToday;
        }
        catch
        {
            return null;
        }
    }

    public void OpenFavorites()
    {
        AutoFindReferences();
        if (bottomNav != null)
        {
            bottomNav.SelectProfileTab();
        }
    }

    public void OpenTimetable()
    {
        AutoFindReferences();
        if (bottomNav != null)
        {
            bottomNav.SelectTimetableTab();
        }
    }
}
