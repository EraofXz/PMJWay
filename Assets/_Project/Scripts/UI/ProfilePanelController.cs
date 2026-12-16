using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls Panel_Profile ("Profil & Akaun"):
/// - Displays current student/visitor profile (Guest or Signed-In) with local persistence.
/// - Provides inline Login / Register form (easy reversal via Cancel / Logout).
/// - Provides direct entry to the Staff Admin Portal (Portal Admin PMJWay).
/// </summary>
public class ProfilePanelController : MonoBehaviour
{
    private const string PrefUserSignedIn = "PMJWay_UserSignedIn";
    private const string PrefUserName = "PMJWay_UserName";
    private const string PrefUserEmail = "PMJWay_UserEmail";

    [Header("External Managers")]
    public SettingsManager settingsManager;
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

    private void Awake()
    {
        if (settingsManager == null)
        {
            settingsManager = FindAnyObjectByType<SettingsManager>();
        }
    }

    private void OnEnable()
    {
        SettingsManager.OnLanguageChanged -= HandleLanguageChanged;
        SettingsManager.OnLanguageChanged += HandleLanguageChanged;
        RefreshUI();
    }

    private void OnDisable()
    {
        SettingsManager.OnLanguageChanged -= HandleLanguageChanged;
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

        PlayerPrefs.SetInt(PrefUserSignedIn, 1);
        PlayerPrefs.SetString(PrefUserName, displayName);
        PlayerPrefs.SetString(PrefUserEmail, email);
        PlayerPrefs.Save();

        if (passwordInput != null) passwordInput.text = string.Empty;
        CloseAuthForm();
        RefreshUI();
    }

    public void SignOut()
    {
        PlayerPrefs.DeleteKey(PrefUserSignedIn);
        PlayerPrefs.DeleteKey(PrefUserName);
        PlayerPrefs.DeleteKey(PrefUserEmail);
        PlayerPrefs.Save();
        CloseAuthForm();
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
        bool signedIn = PlayerPrefs.GetInt(PrefUserSignedIn, 0) == 1;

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
            string savedName = PlayerPrefs.GetString(PrefUserName, "Pelajar PMJ");
            string savedEmail = PlayerPrefs.GetString(PrefUserEmail, string.Empty);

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
                    ? "Sign in to save your profile & favorites"
                    : "Log masuk untuk simpan profil & lokasi kegemaran";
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

    private static void SetPlaceholder(TMP_InputField field, string text)
    {
        if (field != null && field.placeholder is TMP_Text ph)
        {
            ph.text = text;
        }
    }
}
