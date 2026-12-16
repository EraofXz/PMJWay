using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the Material 3 Bottom Navigation Bar (Home | Navigation | Profile)
/// and automatically hides it during full-screen flows (TAC, AR Navigation, Arrival Rating,
/// Settings, Timetable Modal, or Admin Portal).
/// </summary>
public class BottomNavBarController : MonoBehaviour
{
    private static readonly Color ActivePillBg = new Color32(0, 229, 255, 45);
    private static readonly Color InactivePillBg = new Color32(0, 0, 0, 0);
    private static readonly Color ActiveLabelColor = new Color32(0, 229, 255, 255);  // #00E5FF
    private static readonly Color InactiveLabelColor = new Color32(148, 163, 184, 255); // #94A3B8

    public enum NavTab
    {
        Home = 0,
        Timetable = 1,
        Profile = 2
    }

    [Header("Bar Root")]
    public GameObject navBarRoot;

    [Header("Panels Managed")]
    public GameObject mainMenuPanel;
    public GameObject profilePanel;
    public TimetableController timetableController;
    public NavigationUIController navigationUI;

    [Header("Full-Screen Overlays (Auto-Hide Bar When Active)")]
    public GameObject tacPanel;
    public GameObject navigationHudPanel;
    public GameObject arrivalPanel;
    public GameObject settingsPanel;
    public GameObject timetableModalPanel;
    public GameObject adminPortalPanel;

    [Header("Tab Buttons & Visuals")]
    public Button homeTabButton;
    public Image homeTabBg;
    public TMP_Text homeTabIcon;
    public Image homeTabIconImage;
    public TMP_Text homeTabLabel;

    public Button navigationTabButton;
    public Image navigationTabBg;
    public TMP_Text navigationTabIcon;
    public Image navigationTabIconImage;
    public TMP_Text navigationTabLabel;

    public Button profileTabButton;
    public Image profileTabBg;
    public TMP_Text profileTabIcon;
    public Image profileTabIconImage;
    public TMP_Text profileTabLabel;

    private NavTab currentTab = NavTab.Home;

    private void Awake()
    {
        if (navigationUI == null)
        {
            navigationUI = FindAnyObjectByType<NavigationUIController>();
        }

        if (timetableController == null)
        {
            timetableController = FindAnyObjectByType<TimetableController>(FindObjectsInactive.Include);
        }

        if (timetableModalPanel == null && timetableController != null)
        {
            timetableModalPanel = timetableController.timetableModalPanel;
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
        if (homeTabButton != null)
        {
            homeTabButton.onClick.RemoveListener(SelectHomeTab);
            homeTabButton.onClick.AddListener(SelectHomeTab);
        }

        if (navigationTabButton != null)
        {
            navigationTabButton.onClick.RemoveListener(SelectTimetableTab);
            navigationTabButton.onClick.AddListener(SelectTimetableTab);
        }

        if (profileTabButton != null)
        {
            profileTabButton.onClick.RemoveListener(SelectProfileTab);
            profileTabButton.onClick.AddListener(SelectProfileTab);
        }

        if (profilePanel != null)
        {
            profilePanel.SetActive(false);
        }

        RefreshLocalizedLabels();
        ApplyTabVisuals(NavTab.Home);
    }

    private void LateUpdate()
    {
        if (navBarRoot == null) return;

        bool hideForOverlay =
            IsActive(tacPanel) ||
            IsActive(navigationHudPanel) ||
            IsActive(arrivalPanel) ||
            IsActive(settingsPanel) ||
            IsActive(adminPortalPanel);

        bool onTimetable = IsActive(timetableModalPanel);
        bool onProfile = IsActive(profilePanel);
        bool onHome = IsActive(mainMenuPanel) && !onTimetable;

        bool shouldShow = !hideForOverlay && (onHome || onTimetable || onProfile);
        if (navBarRoot.activeSelf != shouldShow)
        {
            navBarRoot.SetActive(shouldShow);
        }

        if (shouldShow)
        {
            NavTab expected = onTimetable
                ? NavTab.Timetable
                : (onProfile ? NavTab.Profile : NavTab.Home);

            if (currentTab != expected)
            {
                ApplyTabVisuals(expected);
            }
        }
    }

    public void SelectHomeTab()
    {
        if (profilePanel != null) profilePanel.SetActive(false);
        if (timetableController != null && IsActive(timetableModalPanel))
        {
            timetableController.CloseModal();
        }
        else if (timetableModalPanel != null)
        {
            timetableModalPanel.SetActive(false);
        }

        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        if (navBarRoot != null) navBarRoot.transform.SetAsLastSibling();
        ApplyTabVisuals(NavTab.Home);
    }

    public void SelectTimetableTab()
    {
        if (profilePanel != null) profilePanel.SetActive(false);

        if (timetableController == null)
        {
            timetableController = FindAnyObjectByType<TimetableController>(FindObjectsInactive.Include);
        }

        if (timetableController != null)
        {
            timetableController.OpenModal();
            if (timetableModalPanel == null) timetableModalPanel = timetableController.timetableModalPanel;
        }
        else if (timetableModalPanel != null)
        {
            timetableModalPanel.SetActive(true);
        }

        if (navBarRoot != null)
        {
            navBarRoot.transform.SetAsLastSibling();
        }

        ApplyTabVisuals(NavTab.Timetable);
    }

    public void SelectNavigationTab()
    {
        SelectTimetableTab();
    }

    public void SelectProfileTab()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (timetableModalPanel != null) timetableModalPanel.SetActive(false);
        if (profilePanel != null)
        {
            profilePanel.SetActive(true);
        }

        if (navBarRoot != null)
        {
            navBarRoot.transform.SetAsLastSibling();
        }

        ApplyTabVisuals(NavTab.Profile);
    }

    private void ApplyTabVisuals(NavTab active)
    {
        currentTab = active;

        SetTabStyle(homeTabBg, homeTabIcon, homeTabIconImage, homeTabLabel, active == NavTab.Home);
        SetTabStyle(navigationTabBg, navigationTabIcon, navigationTabIconImage, navigationTabLabel, active == NavTab.Timetable);
        SetTabStyle(profileTabBg, profileTabIcon, profileTabIconImage, profileTabLabel, active == NavTab.Profile);
    }

    private static void SetTabStyle(Image bg, TMP_Text icon, Image iconImg, TMP_Text label, bool isActive)
    {
        if (bg != null) bg.color = isActive ? ActivePillBg : InactivePillBg;
        if (icon != null) icon.color = isActive ? ActiveLabelColor : InactiveLabelColor;
        if (iconImg != null) iconImg.color = isActive ? ActiveLabelColor : InactiveLabelColor;
        if (label != null) label.color = isActive ? ActiveLabelColor : InactiveLabelColor;
    }

    private void HandleLanguageChanged(bool useEnglish)
    {
        RefreshLocalizedLabels();
    }

    public void RefreshLocalizedLabels()
    {
        bool en = SettingsManager.UseEnglish;
        if (homeTabLabel != null) homeTabLabel.text = en ? "Home" : "Utama";
        if (navigationTabLabel != null) navigationTabLabel.text = en ? "Timetable" : "Jadual";
        if (profileTabLabel != null) profileTabLabel.text = en ? "Profile" : "Profil";
    }

    private static bool IsActive(GameObject go)
    {
        return go != null && go.activeInHierarchy;
    }
}
