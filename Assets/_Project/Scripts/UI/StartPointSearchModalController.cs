using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the searchable Start Point picker modal ("Cari Lokasi Mula") so students
/// can quickly pick ANY campus room or landmark (e.g. TEC 3, BK10, Makmal FIT 1)
/// as their starting point without scrolling through 100+ dropdown items.
/// </summary>
public class StartPointSearchModalController : MonoBehaviour
{
    [Header("References")]
    public NavigationUIController navigationUI;
    public Button openSearchButton;

    [Header("Modal UI")]
    public GameObject modalPanel;
    public Image modalCardBg;
    public Image modalCardBorder;
    public TMP_Text titleText;
    public Button closeButton;
    public Image closeButtonBg;
    public TMP_Text closeButtonText;
    public TMP_InputField searchInput;
    public Image searchInputBg;
    public Button clearSearchButton;
    public Image clearButtonBg;
    public TMP_Text clearButtonText;
    public TMP_Text resultCountText;
    public Transform resultsContent;
    public GameObject resultRowTemplate;
    public TMP_Text emptyText;

    private readonly List<GameObject> spawnedRows = new List<GameObject>();

    // Theme Palette (matches ThemeManager.cs)
    private static readonly Color DarkCard = new Color32(19, 38, 66, 255);
    private static readonly Color DarkRow = new Color32(27, 50, 82, 255);
    private static readonly Color DarkBorder = new Color32(255, 255, 255, 28);
    private static readonly Color DarkText = Color.white;
    private static readonly Color DarkMuted = new Color32(148, 163, 184, 255);
    private static readonly Color DarkAccent = new Color32(0, 229, 255, 255);

    private static readonly Color LightCard = Color.white;
    private static readonly Color LightRow = new Color32(226, 232, 240, 255);
    private static readonly Color LightBorder = new Color32(15, 23, 42, 24);
    private static readonly Color LightText = new Color32(11, 25, 44, 255);
    private static readonly Color LightMuted = new Color32(71, 85, 105, 255);
    private static readonly Color LightAccent = new Color32(2, 132, 199, 255);

    private void Awake()
    {
        if (navigationUI == null)
        {
            navigationUI = FindAnyObjectByType<NavigationUIController>(FindObjectsInactive.Include);
        }
    }

    private void OnEnable()
    {
        SettingsManager.OnLanguageChanged -= HandleLanguageChanged;
        SettingsManager.OnLanguageChanged += HandleLanguageChanged;
        ThemeManager.OnThemeChanged -= HandleThemeChanged;
        ThemeManager.OnThemeChanged += HandleThemeChanged;
    }

    private void OnDisable()
    {
        SettingsManager.OnLanguageChanged -= HandleLanguageChanged;
        ThemeManager.OnThemeChanged -= HandleThemeChanged;
    }

    private void Start()
    {
        if (openSearchButton != null)
        {
            openSearchButton.onClick.RemoveListener(OpenModal);
            openSearchButton.onClick.AddListener(OpenModal);
        }

        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(CloseModal);
            closeButton.onClick.AddListener(CloseModal);
        }

        if (clearSearchButton != null)
        {
            clearSearchButton.onClick.RemoveListener(ClearSearch);
            clearSearchButton.onClick.AddListener(ClearSearch);
        }

        if (searchInput != null)
        {
            searchInput.onValueChanged.RemoveListener(HandleSearchChanged);
            searchInput.onValueChanged.AddListener(HandleSearchChanged);
        }

        if (resultRowTemplate != null) resultRowTemplate.SetActive(false);
        if (modalPanel != null) modalPanel.SetActive(false);

        RefreshLocalizedText();
        ApplyTheme(ThemeManager.UseLightTheme);
    }

    public void OpenModal()
    {
        if (modalPanel == null) return;

        modalPanel.SetActive(true);
        modalPanel.transform.SetAsLastSibling();

        if (searchInput != null)
        {
            searchInput.SetTextWithoutNotify(string.Empty);
        }

        RefreshLocalizedText();
        ApplyTheme(ThemeManager.UseLightTheme);
        RebuildResults(string.Empty);

        if (searchInput != null)
        {
            searchInput.ActivateInputField();
        }
    }

    public void CloseModal()
    {
        if (modalPanel != null)
        {
            modalPanel.SetActive(false);
        }
    }

    private void ClearSearch()
    {
        if (searchInput != null)
        {
            searchInput.text = string.Empty;
            searchInput.ActivateInputField();
        }
        RebuildResults(string.Empty);
    }

    private void HandleSearchChanged(string query)
    {
        RebuildResults(query);
    }

    private void RebuildResults(string rawQuery)
    {
        for (int i = 0; i < spawnedRows.Count; i++)
        {
            if (spawnedRows[i] != null) Destroy(spawnedRows[i]);
        }
        spawnedRows.Clear();

        if (navigationUI == null)
        {
            navigationUI = FindAnyObjectByType<NavigationUIController>(FindObjectsInactive.Include);
        }

        List<StartPointAnchor> allAnchors = navigationUI != null ? navigationUI.startAnchors : null;
        if (allAnchors == null || resultsContent == null || resultRowTemplate == null)
        {
            return;
        }

        string query = (rawQuery ?? string.Empty).Trim();
        string expanded = ExpandCampusShortcut(query);
        bool en = SettingsManager.UseEnglish;
        bool light = ThemeManager.UseLightTheme;

        int matchCount = 0;
        const int maxVisible = 60; // Keep scroll snappy on mobile while searching

        for (int i = 0; i < allAnchors.Count; i++)
        {
            StartPointAnchor anchor = allAnchors[i];
            if (anchor == null) continue;

            string display = anchor.GetDisplayLabel();
            string name = anchor.anchorName ?? string.Empty;
            string block = anchor.blockName ?? string.Empty;
            string floor = anchor.floorLevel ?? string.Empty;

            if (!string.IsNullOrEmpty(query) && !MatchesQuery(display, name, block, floor, query, expanded))
            {
                continue;
            }

            matchCount++;
            if (spawnedRows.Count >= maxVisible) continue;

            GameObject row = Instantiate(resultRowTemplate, resultsContent);
            row.name = $"StartResult_{i}";
            row.SetActive(true);
            spawnedRows.Add(row);

            TMP_Text nameTxt = row.transform.Find("Text_Name")?.GetComponent<TMP_Text>();
            TMP_Text metaTxt = row.transform.Find("Text_Meta")?.GetComponent<TMP_Text>();
            Image rowBg = row.GetComponent<Image>();

            if (nameTxt != null)
            {
                nameTxt.text = !string.IsNullOrWhiteSpace(name) ? name : display;
                nameTxt.color = light ? LightText : DarkText;
            }
            if (metaTxt != null)
            {
                string meta = !string.IsNullOrWhiteSpace(block) && !string.IsNullOrWhiteSpace(floor)
                    ? $"{block} - {floor}"
                    : (!string.IsNullOrWhiteSpace(floor) ? floor : block);
                metaTxt.text = string.IsNullOrWhiteSpace(meta) ? (en ? "Campus Start Point" : "Lokasi Mula Kampus") : meta;
                metaTxt.color = light ? LightMuted : DarkMuted;
            }
            if (rowBg != null)
            {
                rowBg.color = light ? LightRow : DarkRow;
            }

            Button btn = row.GetComponent<Button>();
            if (btn != null)
            {
                string capturedName = !string.IsNullOrWhiteSpace(name) ? name : display;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => SelectStartAnchor(capturedName));
            }
        }

        if (resultCountText != null)
        {
            if (string.IsNullOrEmpty(query))
            {
                resultCountText.text = en
                    ? $"Showing {spawnedRows.Count} of {matchCount} locations (type to filter)"
                    : $"Memaparkan {spawnedRows.Count} daripada {matchCount} lokasi (taip untuk tapis)";
            }
            else
            {
                resultCountText.text = en
                    ? $"{matchCount} match(es) for \"{query}\""
                    : $"{matchCount} padanan untuk \"{query}\"";
            }
        }

        if (emptyText != null)
        {
            emptyText.gameObject.SetActive(matchCount == 0);
            emptyText.text = en
                ? $"No start location found for \"{query}\"."
                : $"Tiada lokasi mula ditemui untuk \"{query}\".";
        }
    }

    private void SelectStartAnchor(string anchorName)
    {
        if (navigationUI != null)
        {
            navigationUI.SetStartPointByName(anchorName);
        }
        CloseModal();
    }

    private static bool MatchesQuery(string display, string name, string block, string floor, string query, string expanded)
    {
        if (ContainsIgnoreCase(display, query) || ContainsIgnoreCase(name, query)
            || ContainsIgnoreCase(block, query) || ContainsIgnoreCase(floor, query))
        {
            return true;
        }

        if (!string.IsNullOrEmpty(expanded) &&
            (ContainsIgnoreCase(display, expanded) || ContainsIgnoreCase(name, expanded)))
        {
            return true;
        }

        // Also match space-stripped form (e.g. "bk10" matches "Bilik Kuliah 10", "tec3" matches "TEC 3")
        string compactQuery = query.Replace(" ", string.Empty);
        string compactExpanded = expanded.Replace(" ", string.Empty);
        string compactDisplay = display.Replace(" ", string.Empty);

        return ContainsIgnoreCase(compactDisplay, compactQuery)
            || (!string.IsNullOrEmpty(compactExpanded) && ContainsIgnoreCase(compactDisplay, compactExpanded));
    }

    private static string ExpandCampusShortcut(string q)
    {
        if (string.IsNullOrWhiteSpace(q)) return string.Empty;
        string upper = q.Trim().ToUpperInvariant();
        if (upper.StartsWith("BK"))
        {
            return "Bilik Kuliah " + upper.Substring(2).Trim();
        }
        if (upper.StartsWith("MK"))
        {
            return "Makmal " + upper.Substring(2).Trim();
        }
        if (upper.StartsWith("BT"))
        {
            return "Bilik Tutorial " + upper.Substring(2).Trim();
        }
        return string.Empty;
    }

    private static bool ContainsIgnoreCase(string source, string value)
    {
        return !string.IsNullOrEmpty(source) && !string.IsNullOrEmpty(value)
            && source.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private void HandleLanguageChanged(bool _)
    {
        RefreshLocalizedText();
        if (modalPanel != null && modalPanel.activeSelf)
        {
            RebuildResults(searchInput != null ? searchInput.text : string.Empty);
        }
    }

    private void HandleThemeChanged(bool isLight)
    {
        ApplyTheme(isLight);
        if (modalPanel != null && modalPanel.activeSelf)
        {
            RebuildResults(searchInput != null ? searchInput.text : string.Empty);
        }
    }

    public void RefreshLocalizedText()
    {
        bool en = SettingsManager.UseEnglish;
        if (titleText != null) titleText.text = en ? "Search Start Point" : "Cari Lokasi Mula";
        if (closeButtonText != null) closeButtonText.text = en ? "Close" : "Tutup";
        if (searchInput != null && searchInput.placeholder is TMP_Text ph)
        {
            ph.text = en ? "Type room (e.g. TEC 3, BK10, Library)..." : "Taip bilik (cth: TEC 3, BK10, Surau)...";
        }
    }

    public void ApplyTheme(bool light)
    {
        Color card = light ? LightCard : DarkCard;
        Color row = light ? LightRow : DarkRow;
        Color border = light ? LightBorder : DarkBorder;
        Color txt = light ? LightText : DarkText;
        Color muted = light ? LightMuted : DarkMuted;

        if (modalCardBg != null) modalCardBg.color = card;
        if (modalCardBorder != null) modalCardBorder.color = border;
        if (titleText != null) titleText.color = txt;
        if (closeButtonBg != null) closeButtonBg.color = row;
        if (closeButtonText != null) closeButtonText.color = txt;
        if (searchInputBg != null) searchInputBg.color = row;
        if (clearButtonBg != null) clearButtonBg.color = row;
        if (clearButtonText != null) clearButtonText.color = muted;
        if (searchInput != null)
        {
            if (searchInput.textComponent != null) searchInput.textComponent.color = txt;
            if (searchInput.placeholder is TMP_Text ph) ph.color = muted;
        }
        if (resultCountText != null) resultCountText.color = muted;
        if (emptyText != null) emptyText.color = muted;
    }
}
