using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls Panel_Profile ("Profil & Akaun"):
/// - Displays current student/visitor profile (Guest or Firebase-authenticated user).
/// - Provides inline Login / Register form backed by FirebaseUserService (with Guest fallback).
/// - Manages cloud-synced Favorite campus locations with 1-tap AR navigation.
/// - Provides direct entry to the Staff Admin Portal and expandable Help guide.
/// </summary>
public class ProfilePanelController : MonoBehaviour
{
    [Header("External Managers")]
    public SettingsManager settingsManager;
    public FirebaseUserService userService;
    public NavigationUIController navigationUI;
    public BottomNavBarController bottomNavBar;
    public GameObject adminPortalPanel;

    [Header("Profile Header & Account Card")]
    public TMP_Text screenTitleText;
    public TMP_Text screenSubtitleText;
    public TMP_Text userNameText;
    public TMP_Text userSubtitleText;
    public GameObject guestButtonsRow;
    public Button openLoginButton;
    public TMP_Text openLoginButtonText;
    public Button openRegisterButton;
    public TMP_Text openRegisterButtonText;
    public Button logoutButton;
    public TMP_Text logoutButtonText;

    [Header("Inline Auth Form")]
    public GameObject authFormCard;
    public TMP_Text authFormTitleText;
    public TMP_InputField nameInput;
    public TMP_InputField emailInput;
    public TMP_InputField passwordInput;
    public Button submitAuthButton;
    public TMP_Text submitAuthButtonText;
    public Button cancelAuthButton;
    public TMP_Text cancelAuthButtonText;
    public TMP_Text authStatusText;

    [Header("Favorites Card (Optional)")]
    public TMP_Text favoritesTitleText;
    public TMP_Text favoritesSubtitleText;
    public TMP_InputField addFavoriteInput;
    public Button addFavoriteButton;
    public TMP_Text addFavoriteButtonText;
    public Transform favoritesContent;
    public GameObject favoriteRowTemplate;
    public TMP_Text favoritesEmptyText;
    public TMP_Text favoritesStatusText;

    [Header("Admin Portal Card")]
    public TMP_Text adminBadgeText;
    public TMP_Text adminTitleText;
    public TMP_Text adminDescText;
    public Button openAdminPortalButton;
    public TMP_Text openAdminPortalButtonText;

    [Header("Help & Guide Card (Optional)")]
    public Button helpToggleButton;
    public TMP_Text helpTitleText;
    public TMP_Text helpSubtitleText;
    public GameObject helpBodyContainer;
    public TMP_Text helpBodyText;

    private bool isRegisterMode;
    private bool isAuthInFlight;
    private readonly List<GameObject> spawnedFavoriteRows = new List<GameObject>();

    private void Awake()
    {
        if (settingsManager == null)
        {
            settingsManager = FindAnyObjectByType<SettingsManager>();
        }

        if (userService == null)
        {
            userService = FindAnyObjectByType<FirebaseUserService>();
        }

        if (navigationUI == null)
        {
            navigationUI = FindAnyObjectByType<NavigationUIController>();
        }

        if (bottomNavBar == null)
        {
            bottomNavBar = FindAnyObjectByType<BottomNavBarController>();
        }
    }

    private void OnEnable()
    {
        SettingsManager.OnLanguageChanged -= HandleLanguageChanged;
        SettingsManager.OnLanguageChanged += HandleLanguageChanged;

        if (userService != null)
        {
            userService.OnUserDataChanged -= HandleUserDataChanged;
            userService.OnUserDataChanged += HandleUserDataChanged;
        }

        RefreshUI();
    }

    private void OnDisable()
    {
        SettingsManager.OnLanguageChanged -= HandleLanguageChanged;

        if (userService != null)
        {
            userService.OnUserDataChanged -= HandleUserDataChanged;
        }
    }

    private void Start()
    {
        if (openLoginButton != null)
        {
            openLoginButton.onClick.RemoveListener(OpenLoginForm);
            openLoginButton.onClick.AddListener(OpenLoginForm);
        }

        if (openRegisterButton != null)
        {
            openRegisterButton.onClick.RemoveListener(OpenRegisterForm);
            openRegisterButton.onClick.AddListener(OpenRegisterForm);
        }

        if (logoutButton != null)
        {
            logoutButton.onClick.RemoveListener(SignOut);
            logoutButton.onClick.AddListener(SignOut);
        }

        if (submitAuthButton != null)
        {
            submitAuthButton.onClick.RemoveListener(SubmitAuthForm);
            submitAuthButton.onClick.AddListener(SubmitAuthForm);
        }

        if (cancelAuthButton != null)
        {
            cancelAuthButton.onClick.RemoveListener(CloseAuthForm);
            cancelAuthButton.onClick.AddListener(CloseAuthForm);
        }

        if (openAdminPortalButton != null)
        {
            openAdminPortalButton.onClick.RemoveListener(OpenAdminPortal);
            openAdminPortalButton.onClick.AddListener(OpenAdminPortal);
        }

        if (helpToggleButton != null)
        {
            helpToggleButton.onClick.RemoveListener(ToggleHelpBody);
            helpToggleButton.onClick.AddListener(ToggleHelpBody);
        }

        if (addFavoriteButton != null)
        {
            addFavoriteButton.onClick.RemoveListener(AddFavoriteFromInput);
            addFavoriteButton.onClick.AddListener(AddFavoriteFromInput);
        }

        if (favoriteRowTemplate != null)
        {
            favoriteRowTemplate.SetActive(false);
        }

        if (helpBodyContainer != null)
        {
            helpBodyContainer.SetActive(false);
        }

        if (authFormCard != null)
        {
            authFormCard.SetActive(false);
        }

        RefreshUI();
    }

    public void OpenLoginForm()
    {
        isRegisterMode = false;
        ShowAuthForm();
    }

    public void OpenRegisterForm()
    {
        isRegisterMode = true;
        ShowAuthForm();
    }

    public void CloseAuthForm()
    {
        if (authFormCard != null)
        {
            authFormCard.SetActive(false);
        }
    }

    public void SubmitAuthForm()
    {
        if (isAuthInFlight) return;

        bool en = SettingsManager.UseEnglish;
        string email = emailInput != null ? emailInput.text.Trim() : string.Empty;
        string password = passwordInput != null ? passwordInput.text : string.Empty;
        string displayName = nameInput != null ? nameInput.text.Trim() : string.Empty;

        if (string.IsNullOrEmpty(email) || !email.Contains("@"))
        {
            SetAuthStatus(
                en ? "Please enter a valid email address." : "Sila masukkan alamat emel yang sah.",
                new Color32(245, 158, 11, 255));
            return;
        }

        if (string.IsNullOrEmpty(password) || password.Length < 6)
        {
            SetAuthStatus(
                en ? "Password must be at least 6 characters." : "Kata laluan mesti sekurang-kurangnya 6 aksara.",
                new Color32(245, 158, 11, 255));
            return;
        }

        if (string.IsNullOrEmpty(displayName))
        {
            int atIndex = email.IndexOf('@');
            displayName = atIndex > 0 ? email.Substring(0, atIndex) : "Pelajar PMJ";
        }

        if (userService == null)
        {
            userService = FindAnyObjectByType<FirebaseUserService>();
        }

        if (userService == null)
        {
            SetAuthStatus(
                en ? "FirebaseUserService is not available in scene." : "FirebaseUserService tiada dalam scene.",
                new Color32(239, 68, 68, 255));
            return;
        }

        isAuthInFlight = true;
        if (submitAuthButton != null) submitAuthButton.interactable = false;
        SetAuthStatus(
            en ? "Connecting to Firebase..." : "Menghubungi Firebase...",
            new Color32(0, 229, 255, 255));

        Action<bool, string> onDone = (success, message) =>
        {
            isAuthInFlight = false;
            if (submitAuthButton != null) submitAuthButton.interactable = true;

            if (success)
            {
                if (passwordInput != null) passwordInput.text = string.Empty;
                CloseAuthForm();
                RefreshUI();
            }
            else
            {
                SetAuthStatus(message, new Color32(245, 158, 11, 255));
            }
        };

        if (isRegisterMode)
        {
            userService.SignUp(email, password, displayName, onDone);
        }
        else
        {
            userService.SignIn(email, password, onDone);
        }
    }

    public void SignOut()
    {
        if (userService != null)
        {
            userService.SignOut();
        }
        CloseAuthForm();
        RefreshUI();
    }

    public void AddFavoriteFromInput()
    {
        if (userService == null) userService = FindAnyObjectByType<FirebaseUserService>();
        if (userService == null) return;

        bool en = SettingsManager.UseEnglish;
        string targetName = addFavoriteInput != null ? addFavoriteInput.text.Trim() : string.Empty;

        // If user leaves input blank, save the currently active search/destination name!
        if (string.IsNullOrEmpty(targetName) && navigationUI != null)
        {
            if (navigationUI.searchInputField != null && !string.IsNullOrWhiteSpace(navigationUI.searchInputField.text))
            {
                targetName = navigationUI.searchInputField.text.Trim();
            }
            else if (navigationUI.destinationDropdown != null && navigationUI.destinationDropdown.options.Count > 0)
            {
                targetName = navigationUI.destinationDropdown.options[navigationUI.destinationDropdown.value].text;
            }
        }

        if (string.IsNullOrEmpty(targetName) || targetName == "Tiada lokasi ditemui" || targetName == "No locations found")
        {
            SetFavoritesStatus(
                en ? "Type a campus location name first." : "Taip nama lokasi kampus dahulu.",
                new Color32(245, 158, 11, 255));
            return;
        }

        userService.AddFavorite(targetName, (ok, msg) =>
        {
            if (ok && addFavoriteInput != null)
            {
                addFavoriteInput.text = string.Empty;
            }
            SetFavoritesStatus(msg, ok ? new Color32(34, 197, 94, 255) : new Color32(245, 158, 11, 255));
            RefreshFavoritesList();
        });
    }

    public void NavigateToFavorite(string locationName)
    {
        if (string.IsNullOrWhiteSpace(locationName)) return;

        if (navigationUI == null) navigationUI = FindAnyObjectByType<NavigationUIController>();
        if (bottomNavBar == null) bottomNavBar = FindAnyObjectByType<BottomNavBarController>();

        if (bottomNavBar != null)
        {
            bottomNavBar.SelectHomeTab();
        }

        if (navigationUI == null) return;

        bool matched = navigationUI.SelectDestinationByName(locationName);
        if (matched)
        {
            if (navigationUI.searchInputField != null)
            {
                navigationUI.searchInputField.SetTextWithoutNotify(locationName);
            }
            navigationUI.StartNavigation();
        }
        else if (navigationUI.searchInputField != null)
        {
            navigationUI.searchInputField.text = locationName;
        }
    }

    private void SetFavoritesStatus(string message, Color color)
    {
        if (favoritesStatusText == null) return;
        favoritesStatusText.color = color;
        favoritesStatusText.text = message;
    }

    private void HandleUserDataChanged()
    {
        RefreshUI();
    }

    public void OpenAdminPortal()
    {
        if (settingsManager != null)
        {
            settingsManager.OpenAdminPortal();
            return;
        }

        if (adminPortalPanel != null)
        {
            adminPortalPanel.SetActive(true);
            adminPortalPanel.transform.SetAsLastSibling();
        }
    }

    public void ToggleHelpBody()
    {
        if (helpBodyContainer != null)
        {
            helpBodyContainer.SetActive(!helpBodyContainer.activeSelf);
        }
    }

    private void ShowAuthForm()
    {
        bool en = SettingsManager.UseEnglish;

        if (authFormCard != null)
        {
            authFormCard.SetActive(true);
        }

        if (nameInput != null)
        {
            nameInput.gameObject.SetActive(isRegisterMode);
        }

        if (authFormTitleText != null)
        {
            authFormTitleText.text = isRegisterMode
                ? (en ? "Create Student Account" : "Daftar Akaun Pelajar")
                : (en ? "Sign In to PMJWay" : "Log Masuk PMJWay");
        }

        if (submitAuthButtonText != null)
        {
            submitAuthButtonText.text = isRegisterMode
                ? (en ? "REGISTER" : "DAFTAR SEKARANG")
                : (en ? "SIGN IN" : "LOG MASUK");
        }

        if (authStatusText != null)
        {
            authStatusText.text = string.Empty;
        }
    }

    private void SetAuthStatus(string message, Color color)
    {
        if (authStatusText == null) return;
        authStatusText.color = color;
        authStatusText.text = message;
    }

    private void HandleLanguageChanged(bool useEnglish)
    {
        RefreshUI();
    }

    public void RefreshUI()
    {
        bool en = SettingsManager.UseEnglish;
        bool signedIn = userService != null && userService.IsSignedIn;

        if (screenTitleText != null)
        {
            screenTitleText.text = en ? "Profile & Account" : "Profil & Akaun";
        }

        if (screenSubtitleText != null)
        {
            screenSubtitleText.text = en
                ? "Manage your account and access."
                : "Urus maklumat akaun dan akses anda.";
        }

        if (signedIn)
        {
            string savedName = !string.IsNullOrWhiteSpace(userService.DisplayName) ? userService.DisplayName : "Pelajar PMJ";
            string savedEmail = userService.Email ?? string.Empty;

            if (userNameText != null) userNameText.text = savedName;
            if (userSubtitleText != null) userSubtitleText.text = savedEmail;
        }
        else
        {
            if (userNameText != null)
            {
                userNameText.text = en ? "PMJ Student / Visitor" : "Pelajar / Pelawat PMJ";
            }

            if (userSubtitleText != null)
            {
                userSubtitleText.text = en
                    ? "Sign in to sync your profile & favorites"
                    : "Log masuk untuk sync profil & kegemaran";
            }
        }

        if (guestButtonsRow != null) guestButtonsRow.SetActive(!signedIn);
        if (logoutButton != null) logoutButton.gameObject.SetActive(signedIn);

        if (openLoginButtonText != null) openLoginButtonText.text = en ? "Sign In" : "Log Masuk";
        if (openRegisterButtonText != null) openRegisterButtonText.text = en ? "Register" : "Daftar Akaun";
        if (logoutButtonText != null) logoutButtonText.text = en ? "Sign Out" : "Log Keluar";
        if (cancelAuthButtonText != null) cancelAuthButtonText.text = en ? "Cancel" : "Batal";

        SetPlaceholder(nameInput, en ? "Full Name" : "Nama Penuh");
        SetPlaceholder(emailInput, en ? "Email (e.g. student@pmj.edu.my)" : "Emel (cth: pelajar@pmj.edu.my)");
        SetPlaceholder(passwordInput, en ? "Password (min 6 characters)" : "Kata Laluan (min 6 aksara)");

        if (favoritesTitleText != null)
        {
            favoritesTitleText.text = en ? "My Favorites" : "Lokasi Kegemaran";
        }

        if (favoritesSubtitleText != null)
        {
            favoritesSubtitleText.text = signedIn
                ? (en ? "Synced to your Firebase account" : "Disegerak ke akaun Firebase anda")
                : (en ? "Saved locally • Sign in to sync" : "Disimpan di peranti • Log masuk untuk sync");
        }

        if (addFavoriteButtonText != null)
        {
            addFavoriteButtonText.text = en ? "+ Save" : "+ Simpan";
        }

        SetPlaceholder(addFavoriteInput, en ? "Add favorite (e.g. Makmal FIS / BK4)" : "Tambah kegemaran (cth: Makmal FIS / BK4)");
        RefreshFavoritesList();

        if (adminBadgeText != null)
        {
            adminBadgeText.text = en ? "For Staff & Administrators" : "Khas Untuk Staf & Pentadbir";
        }

        if (adminTitleText != null)
        {
            adminTitleText.text = en ? "PMJWay Admin Portal" : "Portal Admin PMJWay";
        }

        if (adminDescText != null)
        {
            adminDescText.text = en
                ? "Manage 104+ campus locations, toggle Open/Closed status, and capture live AR coordinates."
                : "Urus 104+ lokasi kampus, tukar status Dibuka/Ditutup, dan tangkap koordinat AR secara langsung.";
        }

        if (openAdminPortalButtonText != null)
        {
            openAdminPortalButtonText.text = en ? "OPEN ADMIN PORTAL" : "BUKA PORTAL ADMIN";
        }

        if (helpTitleText != null)
        {
            helpTitleText.text = en ? "Need Help?" : "Perlukan Bantuan?";
        }

        if (helpSubtitleText != null)
        {
            helpSubtitleText.text = en ? "Quick guide for AR, GPS & search" : "Panduan ringkas AR, GPS & carian";
        }

        if (helpBodyText != null)
        {
            helpBodyText.text = en
                ? "• ARCore: Point your camera at a textured floor to lock 3D arrows.\n• Outdoor GPS: Tap the GPS button beside Start Point when outdoors.\n• Fast Search: Use shortcodes like BK4, DK1, DM, or tap MIC for voice search."
                : "• ARCore: Halakan kamera ke lantai bercorak untuk kunci anak panah 3D.\n• GPS Luar: Tekan butang GPS di sebelah Titik Mula bila di luar bangunan.\n• Carian Pantas: Guna singkatan seperti BK4, DK1, DM, atau tekan MIC untuk suara.";
        }
    }

    private void RefreshFavoritesList()
    {
        bool en = SettingsManager.UseEnglish;

        for (int i = 0; i < spawnedFavoriteRows.Count; i++)
        {
            if (spawnedFavoriteRows[i] != null) Destroy(spawnedFavoriteRows[i]);
        }
        spawnedFavoriteRows.Clear();

        IReadOnlyList<string> items = userService != null ? userService.Favorites : null;
        int count = items != null ? items.Count : 0;

        if (favoritesEmptyText != null)
        {
            favoritesEmptyText.gameObject.SetActive(count == 0);
            favoritesEmptyText.text = en
                ? "No favorite places yet. Add one above."
                : "Tiada lokasi kegemaran lagi. Tambah di atas.";
        }

        if (favoritesContent == null || favoriteRowTemplate == null || count == 0)
        {
            return;
        }

        for (int i = 0; i < count; i++)
        {
            string locName = items[i];
            if (string.IsNullOrWhiteSpace(locName)) continue;

            GameObject row = Instantiate(favoriteRowTemplate, favoritesContent);
            row.name = $"FavoriteRow_{i}";
            row.SetActive(true);

            TMP_Text nameTxt = row.transform.Find("Text_FavName")?.GetComponent<TMP_Text>();
            if (nameTxt != null) nameTxt.text = locName;

            Button goBtn = row.transform.Find("Btn_FavGo")?.GetComponent<Button>();
            TMP_Text goTxt = row.transform.Find("Btn_FavGo/Text")?.GetComponent<TMP_Text>();
            if (goTxt != null) goTxt.text = en ? "Go ->" : "Pergi ->";

            Button delBtn = row.transform.Find("Btn_FavDelete")?.GetComponent<Button>();

            string captured = locName;
            if (goBtn != null)
            {
                goBtn.onClick.RemoveAllListeners();
                goBtn.onClick.AddListener(() => NavigateToFavorite(captured));
            }

            if (delBtn != null)
            {
                delBtn.onClick.RemoveAllListeners();
                delBtn.onClick.AddListener(() =>
                {
                    if (userService != null) userService.RemoveFavorite(captured, (_, __) => RefreshFavoritesList());
                });
            }

            spawnedFavoriteRows.Add(row);
        }
    }

    private static void SetPlaceholder(TMP_InputField field, string text)
    {
        if (field != null && field.placeholder is TMP_Text ph)
        {
            ph.text = text;
        }
    }
}
