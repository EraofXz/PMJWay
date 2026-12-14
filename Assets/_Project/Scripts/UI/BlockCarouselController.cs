using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the horizontal swipeable "Terokai Blok PMJ" block carousel on Panel_MainMenu.
/// Updates slide indicator dots as the user swipes and filters NavigationUIController /
/// SearchBar when a block card is tapped.
/// </summary>
public class BlockCarouselController : MonoBehaviour
{
    private static readonly Color DotActive = new Color32(0, 229, 255, 255);    // #00E5FF
    private static readonly Color DotInactive = new Color32(71, 85, 105, 255);  // #475569

    [Serializable]
    public class BlockCardBinding
    {
        public string blockTitle;
        public string filterKeyword;
        public Button cardButton;
        public Image cardBorderOrBg;
    }

    [Header("References")]
    public ScrollRect scrollRect;
    public NavigationUIController navigationUI;
    public TMP_InputField searchInputField;

    [Header("Translatable Header Labels (Optional)")]
    public TMP_Text sectionTitleText;
    public TMP_Text swipeHintText;

    [Header("Cards & Indicator Dots")]
    public List<BlockCardBinding> cards = new List<BlockCardBinding>();
    public List<Image> indicatorDots = new List<Image>();

    private int activeDotIndex = -1;

    private void Awake()
    {
        if (navigationUI == null)
        {
            navigationUI = FindAnyObjectByType<NavigationUIController>();
        }

        if (searchInputField == null && navigationUI != null)
        {
            searchInputField = navigationUI.searchInputField;
        }
    }

    private void OnEnable()
    {
        SettingsManager.OnLanguageChanged -= HandleLanguageChanged;
        SettingsManager.OnLanguageChanged += HandleLanguageChanged;
    }

    private void OnDisable()
    {
        SettingsManager.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void Start()
    {
        for (int i = 0; i < cards.Count; i++)
        {
            BlockCardBinding binding = cards[i];
            if (binding == null || binding.cardButton == null) continue;

            string capturedKeyword = binding.filterKeyword;
            binding.cardButton.onClick.RemoveAllListeners();
            binding.cardButton.onClick.AddListener(() => SelectBlockFilter(capturedKeyword));
        }

        if (scrollRect != null)
        {
            scrollRect.onValueChanged.RemoveListener(HandleScrollChanged);
            scrollRect.onValueChanged.AddListener(HandleScrollChanged);
            scrollRect.horizontalNormalizedPosition = 0f;
        }

        RefreshLocalizedText();
        UpdateIndicatorDots(0f);
    }

    private void OnDestroy()
    {
        if (scrollRect != null)
        {
            scrollRect.onValueChanged.RemoveListener(HandleScrollChanged);
        }
    }

    /// <summary>
    /// Applies the selected block's filter keyword to the search bar and destination dropdown.
    /// Passing an empty string resets filters to show all campus locations.
    /// </summary>
    public void SelectBlockFilter(string filterKeyword)
    {
        if (navigationUI == null)
        {
            navigationUI = FindAnyObjectByType<NavigationUIController>();
        }

        if (searchInputField == null && navigationUI != null)
        {
            searchInputField = navigationUI.searchInputField;
        }

        if (string.IsNullOrWhiteSpace(filterKeyword))
        {
            if (navigationUI != null)
            {
                navigationUI.ClearFilters();
            }

            if (searchInputField != null)
            {
                searchInputField.text = string.Empty;
            }
            return;
        }

        if (searchInputField != null)
        {
            // Triggers live filtering + shows matching locations below the search bar.
            searchInputField.text = filterKeyword.Trim();
        }
        else if (navigationUI != null)
        {
            navigationUI.SetCategoryFilter(filterKeyword.Trim());
        }
    }

    private void HandleScrollChanged(Vector2 scrollPos)
    {
        UpdateIndicatorDots(scrollPos.x);
    }

    private void UpdateIndicatorDots(float normalizedX)
    {
        if (indicatorDots == null || indicatorDots.Count == 0)
        {
            return;
        }

        int count = indicatorDots.Count;
        int idx = count <= 1
            ? 0
            : Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(normalizedX) * (count - 1)), 0, count - 1);

        if (idx == activeDotIndex)
        {
            return;
        }

        activeDotIndex = idx;
        for (int i = 0; i < count; i++)
        {
            Image dot = indicatorDots[i];
            if (dot == null) continue;

            bool isActive = i == idx;
            dot.color = isActive ? DotActive : DotInactive;

            LayoutElement le = dot.GetComponent<LayoutElement>();
            if (le != null)
            {
                le.minWidth = isActive ? 38f : 14f;
                le.preferredWidth = isActive ? 38f : 14f;
            }
        }
    }

    private void HandleLanguageChanged(bool useEnglish)
    {
        RefreshLocalizedText();
    }

    public void RefreshLocalizedText()
    {
        bool en = SettingsManager.UseEnglish;

        if (sectionTitleText != null)
        {
            sectionTitleText.text = en ? "Explore PMJ Blocks" : "Terokai Blok PMJ";
        }

        if (swipeHintText != null)
        {
            swipeHintText.text = en ? "Swipe ->" : "Leret ->";
        }

        for (int i = 0; i < cards.Count; i++)
        {
            BlockCardBinding binding = cards[i];
            if (binding == null || binding.cardButton == null) continue;

            Transform cardTf = binding.cardButton.transform;
            TMP_Text statusBadgeTxt = cardTf.Find("Image_BlockPhoto/Badge_Status/Text_Status")?.GetComponent<TMP_Text>();
            if (statusBadgeTxt != null)
            {
                statusBadgeTxt.text = en ? "Open" : "Dibuka";
            }

            if (string.IsNullOrWhiteSpace(binding.filterKeyword))
            {
                TMP_Text cardTitleTxt = cardTf.Find("Text_BlockTitle")?.GetComponent<TMP_Text>();
                TMP_Text cardSubTxt = cardTf.Find("Text_BlockSubtitle")?.GetComponent<TMP_Text>();
                if (cardTitleTxt != null) cardTitleTxt.text = en ? "All PMJ Locations" : "Semua Lokasi PMJ";
                if (cardSubTxt != null) cardSubTxt.text = en ? "Reset filter & show all" : "Reset tapisan & papar semua";
            }
        }
    }
}
