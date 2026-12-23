using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Khairul's Department-based Explore section ("Terokai Ikut Jabatan") for Panel_MainMenu.
/// Replaces confusing block letters with clear department chips (Semua, JTMK, JKE, JP, Kemudahan)
/// and horizontally scrollable room/lab cards pulled directly from FirebaseLocationLoader.
/// </summary>
public class DepartmentExploreController : MonoBehaviour
{
    public enum DepartmentFilter
    {
        All,
        JTMK,
        JKE,
        JP,
        Facilities
    }

    [Serializable]
    public class FilterChip
    {
        public DepartmentFilter filter;
        public Button button;
        public Image background;
        public TMP_Text label;
    }

    [Header("Data & Navigation References (Auto-Found if Empty)")]
    public FirebaseLocationLoader locationLoader;
    public NavigationUIController navigationUI;

    [Header("Header Labels")]
    public TMP_Text sectionTitleText;
    public TMP_Text countLabelText;

    [Header("Filter Chips")]
    public List<FilterChip> chips = new List<FilterChip>();

    [Header("Cards Container")]
    public Transform cardsContent;
    public GameObject cardTemplate;
    public ScrollRect cardsScrollRect;

    [Header("Theme Colors")]
    public Color darkAccent = new Color32(0, 229, 255, 255);      // #00E5FF
    public Color lightAccent = new Color32(2, 132, 199, 255);     // #0284C7
    public Color darkCard = new Color32(19, 38, 66, 255);         // #132642
    public Color lightCard = Color.white;
    public Color darkMuted = new Color32(148, 163, 184, 255);     // #94A3B8
    public Color lightMuted = new Color32(71, 85, 105, 255);      // #475569
    public Color darkBorder = new Color32(255, 255, 255, 22);
    public Color lightBorder = new Color32(226, 232, 240, 255);

    private static readonly Color BadgeJtmk = new Color32(6, 182, 212, 255);    // Cyan
    private static readonly Color BadgeJke = new Color32(245, 158, 11, 255);    // Amber
    private static readonly Color BadgeJp = new Color32(139, 92, 246, 255);     // Violet
    private static readonly Color BadgeFac = new Color32(16, 185, 129, 255);    // Emerald

    private DepartmentFilter activeFilter = DepartmentFilter.All;
    private readonly List<LocationData> allLocations = new List<LocationData>();
    private readonly List<GameObject> spawnedCards = new List<GameObject>();

    private const int MaxVisibleCards = 14;

    private void Awake()
    {
        AutoFindReferences();
        if (cardTemplate != null)
        {
            cardTemplate.SetActive(false);
        }
    }

    private void OnEnable()
    {
        AutoFindReferences();

        if (locationLoader != null)
        {
            locationLoader.OnLocationsLoaded -= HandleLocationsLoaded;
            locationLoader.OnLocationsLoaded += HandleLocationsLoaded;
            if (locationLoader.LoadedLocations != null && locationLoader.LoadedLocations.Count > 0)
            {
                allLocations.Clear();
                allLocations.AddRange(locationLoader.LoadedLocations);
            }
        }

        SettingsManager.OnLanguageChanged -= HandleLanguageChanged;
        SettingsManager.OnLanguageChanged += HandleLanguageChanged;
        ThemeManager.OnThemeChanged -= HandleThemeChanged;
        ThemeManager.OnThemeChanged += HandleThemeChanged;

        WireChips();
        RefreshAll();
    }

    private void OnDisable()
    {
        if (locationLoader != null)
        {
            locationLoader.OnLocationsLoaded -= HandleLocationsLoaded;
        }
        SettingsManager.OnLanguageChanged -= HandleLanguageChanged;
        ThemeManager.OnThemeChanged -= HandleThemeChanged;
    }

    private void AutoFindReferences()
    {
        if (locationLoader == null) locationLoader = FindAnyObjectByType<FirebaseLocationLoader>();
        if (navigationUI == null) navigationUI = FindAnyObjectByType<NavigationUIController>();
    }

    private void WireChips()
    {
        for (int i = 0; i < chips.Count; i++)
        {
            FilterChip chip = chips[i];
            if (chip == null || chip.button == null) continue;
            DepartmentFilter captured = chip.filter;
            chip.button.onClick.RemoveAllListeners();
            chip.button.onClick.AddListener(() => SelectFilter(captured));
        }
    }

    private void HandleLocationsLoaded(List<LocationData> loaded)
    {
        allLocations.Clear();
        if (loaded != null)
        {
            allLocations.AddRange(loaded);
        }
        RefreshAll();
    }

    private void HandleLanguageChanged(bool useEnglish)
    {
        RefreshAll();
    }

    private void HandleThemeChanged(bool isLight)
    {
        RefreshChipStyles();
        RebuildCards();
    }

    public void SelectFilter(DepartmentFilter filter)
    {
        activeFilter = filter;
        RefreshChipStyles();
        RebuildCards();
        if (cardsScrollRect != null)
        {
            cardsScrollRect.horizontalNormalizedPosition = 0f;
        }
    }

    public void RefreshAll()
    {
        bool en = SettingsManager.UseEnglish;
        if (sectionTitleText != null)
        {
            sectionTitleText.text = en ? "EXPLORE BY DEPARTMENT" : "TEROKAI IKUT JABATAN";
        }

        for (int i = 0; i < chips.Count; i++)
        {
            FilterChip c = chips[i];
            if (c == null || c.label == null) continue;
            switch (c.filter)
            {
                case DepartmentFilter.All:
                    c.label.text = en ? "All" : "Semua";
                    break;
                case DepartmentFilter.JTMK:
                    c.label.text = "JTMK";
                    break;
                case DepartmentFilter.JKE:
                    c.label.text = "JKE";
                    break;
                case DepartmentFilter.JP:
                    c.label.text = "JP";
                    break;
                case DepartmentFilter.Facilities:
                    c.label.text = en ? "Facilities" : "Kemudahan";
                    break;
            }
        }

        RefreshChipStyles();
        RebuildCards();
    }

    private void RefreshChipStyles()
    {
        bool light = ThemeManager.UseLightTheme;
        Color accent = light ? lightAccent : darkAccent;
        Color inactiveBg = light ? lightCard : darkCard;
        Color inactiveText = light ? lightMuted : darkMuted;
        Color activeText = light ? Color.white : new Color32(11, 25, 44, 255);

        for (int i = 0; i < chips.Count; i++)
        {
            FilterChip c = chips[i];
            if (c == null) continue;
            bool isActive = c.filter == activeFilter;
            if (c.background != null)
            {
                c.background.color = isActive ? accent : inactiveBg;
                Transform chipBorder = c.background.transform.Find("Border");
                if (chipBorder != null)
                {
                    Image cbImg = chipBorder.GetComponent<Image>();
                    if (cbImg != null)
                    {
                        cbImg.color = isActive
                            ? new Color(0f, 0f, 0f, 0f)
                            : (light ? lightBorder : darkBorder);
                    }
                }
            }
            if (c.label != null)
            {
                c.label.color = isActive ? activeText : inactiveText;
            }
        }
    }

    private void RebuildCards()
    {
        for (int i = 0; i < spawnedCards.Count; i++)
        {
            if (spawnedCards[i] != null) Destroy(spawnedCards[i]);
        }
        spawnedCards.Clear();

        if (cardsContent == null || cardTemplate == null) return;

        List<LocationData> source = allLocations.Count > 0 ? allLocations : GetPreviewFallbackLocations();
        List<LocationData> filtered = new List<LocationData>();

        for (int i = 0; i < source.Count; i++)
        {
            LocationData loc = source[i];
            if (loc == null || string.IsNullOrWhiteSpace(loc.locationName)) continue;
            DepartmentFilter dept = ClassifyDepartment(loc);
            if (activeFilter == DepartmentFilter.All || dept == activeFilter)
            {
                filtered.Add(loc);
            }
        }

        bool en = SettingsManager.UseEnglish;
        if (countLabelText != null)
        {
            countLabelText.text = en ? $"{filtered.Count} locations" : $"{filtered.Count} lokasi";
        }

        bool light = ThemeManager.UseLightTheme;
        Color cardBgCol = light ? lightCard : darkCard;
        Color borderCol = light ? lightBorder : darkBorder;
        Color titleCol = light ? new Color32(11, 25, 44, 255) : Color.white;
        Color subCol = light ? lightMuted : darkMuted;
        Color accentCol = light ? lightAccent : darkAccent;

        int renderCount = Mathf.Min(filtered.Count, MaxVisibleCards);
        for (int i = 0; i < renderCount; i++)
        {
            LocationData loc = filtered[i];
            DepartmentFilter dept = ClassifyDepartment(loc);
            Color badgeColor = GetBadgeColor(dept);
            string badgeLabel = GetBadgeLabel(dept);

            GameObject cardObj = Instantiate(cardTemplate, cardsContent);
            cardObj.name = $"DeptCard_{i}_{loc.locationName}";
            cardObj.SetActive(true);
            spawnedCards.Add(cardObj);

            Image bg = cardObj.GetComponent<Image>();
            if (bg != null) bg.color = cardBgCol;

            Transform borderTf = cardObj.transform.Find("Border");
            if (borderTf != null)
            {
                Image bImg = borderTf.GetComponent<Image>();
                if (bImg != null) bImg.color = borderCol;
            }

            Transform badgeTf = cardObj.transform.Find("TopRow/DeptBadge");
            if (badgeTf != null)
            {
                Image bdImg = badgeTf.GetComponent<Image>();
                if (bdImg != null) bdImg.color = new Color(badgeColor.r, badgeColor.g, badgeColor.b, 0.18f);
                TMP_Text bdTxt = badgeTf.GetComponentInChildren<TMP_Text>();
                if (bdTxt != null)
                {
                    bdTxt.text = badgeLabel;
                    bdTxt.color = badgeColor;
                }
            }

            Transform goTf = cardObj.transform.Find("TopRow/Text_Go");
            if (goTf != null)
            {
                TMP_Text goTxt = goTf.GetComponent<TMP_Text>();
                if (goTxt != null) goTxt.color = accentCol;
            }

            Transform nameTf = cardObj.transform.Find("Text_Name");
            if (nameTf != null)
            {
                TMP_Text nameTxt = nameTf.GetComponent<TMP_Text>();
                if (nameTxt != null)
                {
                    nameTxt.text = loc.locationName;
                    nameTxt.color = titleCol;
                }
            }

            Transform subTf = cardObj.transform.Find("Text_Sub");
            if (subTf != null)
            {
                TMP_Text subTxt = subTf.GetComponent<TMP_Text>();
                if (subTxt != null)
                {
                    string sub = !string.IsNullOrWhiteSpace(loc.floor)
                        ? loc.floor
                        : (!string.IsNullOrWhiteSpace(loc.category) ? loc.category : "Politeknik Mersing");
                    subTxt.text = sub;
                    subTxt.color = subCol;
                }
            }

            Button btn = cardObj.GetComponent<Button>();
            if (btn != null)
            {
                string capturedName = loc.locationName;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => OnCardClicked(capturedName));
            }
        }
    }

    private void OnCardClicked(string locationName)
    {
        AutoFindReferences();
        if (navigationUI != null)
        {
            navigationUI.SelectDestinationByName(locationName);
            if (navigationUI.searchInputField != null)
            {
                navigationUI.searchInputField.text = locationName;
            }
        }
    }

    private static DepartmentFilter ClassifyDepartment(LocationData loc)
    {
        string blob = $"{loc.locationName} {loc.category} {loc.description} {loc.block}".ToLowerInvariant();

        if (blob.Contains("jtmk") || blob.Contains("tek. maklumat") || blob.Contains("teknologi maklumat") ||
            blob.Contains("komputer") || blob.Contains("makmal fis") || blob.Contains("makmal fit") ||
            blob.Contains("makmal fnt") || blob.Contains("fccn") || blob.Contains("fhy") ||
            blob.Contains("cad") || blob.Contains("cyber") || blob.Contains("multimedia"))
        {
            return DepartmentFilter.JTMK;
        }

        if (blob.Contains("jke") || blob.Contains("elektrik") || blob.Contains("elektronik") ||
            blob.Contains("power") || blob.Contains("machine") || blob.Contains("bengkel") ||
            blob.Contains("c1 ") || blob.Contains("c6"))
        {
            return DepartmentFilter.JKE;
        }

        if (blob.Contains("perdagangan") || blob.Contains("jp ") || blob.Contains("(jp)") ||
            blob.Contains("akaun") || blob.Contains("bilik kuliah") || blob.Contains("bk ") ||
            blob.Contains("dewan kuliah") || blob.Contains("pembentangan"))
        {
            return DepartmentFilter.JP;
        }

        return DepartmentFilter.Facilities;
    }

    private static Color GetBadgeColor(DepartmentFilter dept)
    {
        switch (dept)
        {
            case DepartmentFilter.JTMK: return BadgeJtmk;
            case DepartmentFilter.JKE: return BadgeJke;
            case DepartmentFilter.JP: return BadgeJp;
            default: return BadgeFac;
        }
    }

    private static string GetBadgeLabel(DepartmentFilter dept)
    {
        switch (dept)
        {
            case DepartmentFilter.JTMK: return "JTMK";
            case DepartmentFilter.JKE: return "JKE";
            case DepartmentFilter.JP: return "JP";
            default: return "FAC";
        }
    }

    private static List<LocationData> GetPreviewFallbackLocations()
    {
        return new List<LocationData>
        {
            new LocationData { locationName = "Makmal FIS", floor = "Teknologi Maklumat", category = "JTMK" },
            new LocationData { locationName = "Makmal FIT 1", floor = "Rangkaian & Sistem", category = "JTMK" },
            new LocationData { locationName = "C1 Power Lab", floor = "Kejuruteraan Elektrik", category = "JKE" },
            new LocationData { locationName = "Bilik Kuliah 4", floor = "Jabatan Perdagangan", category = "JP" },
            new LocationData { locationName = "Perpustakaan Nilan Sari", floor = "Aras Bawah", category = "Kemudahan" },
            new LocationData { locationName = "Surau Al-Irsyad", floor = "Aras Bawah", category = "Kemudahan" }
        };
    }
}
