using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

/// <summary>
/// Manages the PMJWay Terms & Conditions + Permissions (TAC) onboarding screen.
/// Displays Camera (ARCore) and Location (Outdoor GPS) disclosures before entering
/// the Main Menu, persists user consent via PlayerPrefs, and requests Android runtime
/// permissions upon acceptance.
/// </summary>
[DefaultExecutionOrder(50)]
public class TacConsentController : MonoBehaviour
{
    private const string PrefTacAccepted = "PMJWay_TacAccepted_v1";

    /// <summary>
    /// True once the user has accepted the Terms & Conditions and Permissions notice.
    /// </summary>
    public static bool IsAccepted { get; private set; }

    public static event Action OnTacAccepted;

    [Header("Panels")]
    [Tooltip("Root GameObject of Panel_TAC.")]
    public GameObject tacPanel;

    [Tooltip("Main Menu panel to hide until TAC is accepted (e.g., Panel_MainMenu).")]
    public GameObject mainMenuPanel;

    [Header("Interactive Controls")]
    [Tooltip("Checkbox toggle that the user must tick before continuing.")]
    public Toggle agreeToggle;

    [Tooltip("Primary CTA button ('SETUJU & TERUSKAN').")]
    public Button acceptButton;

    [Header("Translatable Labels (Optional)")]
    public TMP_Text eyebrowText;
    public TMP_Text titleText;
    public TMP_Text subtitleText;
    public TMP_Text cameraTitleText;
    public TMP_Text cameraDescText;
    public TMP_Text locationTitleText;
    public TMP_Text locationDescText;
    public TMP_Text checkboxLabelText;
    public TMP_Text acceptButtonText;
    public TMP_Text statusText;

    [Header("Testing & Behavior")]
    [Tooltip("If enabled, always shows TAC in the Unity Editor Play Mode for easy testing.")]
    public bool alwaysShowInEditor = false;

    [Tooltip("If enabled, requests Android Camera and FineLocation permissions on accept.")]
    public bool requestAndroidPermissionsOnAccept = true;

    [Header("Events")]
    public UnityEvent onAccepted;

    private void Awake()
    {
        IsAccepted = PlayerPrefs.GetInt(PrefTacAccepted, 0) == 1;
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
        if (agreeToggle != null)
        {
            agreeToggle.onValueChanged.RemoveListener(HandleAgreeToggleChanged);
            agreeToggle.onValueChanged.AddListener(HandleAgreeToggleChanged);
        }

        if (acceptButton != null)
        {
            acceptButton.onClick.RemoveListener(AcceptAndContinue);
            acceptButton.onClick.AddListener(AcceptAndContinue);
        }

        RefreshLocalizedText();

        bool shouldShowTac = !IsAccepted;
#if UNITY_EDITOR
        if (alwaysShowInEditor)
        {
            shouldShowTac = true;
        }
#endif

        if (shouldShowTac)
        {
            ShowTacPanel();
        }
        else
        {
            if (tacPanel != null)
            {
                tacPanel.SetActive(false);
            }

            if (mainMenuPanel != null)
            {
                mainMenuPanel.SetActive(true);
            }
        }
    }

    private void OnDestroy()
    {
        if (agreeToggle != null)
        {
            agreeToggle.onValueChanged.RemoveListener(HandleAgreeToggleChanged);
        }

        if (acceptButton != null)
        {
            acceptButton.onClick.RemoveListener(AcceptAndContinue);
        }
    }

    /// <summary>
    /// Opens the TAC panel (can also be called from Settings or Profile to review terms).
    /// </summary>
    public void ShowTacPanel()
    {
        if (tacPanel != null)
        {
            tacPanel.SetActive(true);
        }

        if (mainMenuPanel != null)
        {
            mainMenuPanel.SetActive(false);
        }

        if (agreeToggle != null)
        {
            agreeToggle.SetIsOnWithoutNotify(IsAccepted);
        }

        if (statusText != null)
        {
            UpdateStatusFeedback(IsAccepted);
        }

        UpdateAcceptButtonState();
        RefreshLocalizedText();
    }

    /// <summary>
    /// Hook to the 'SETUJU & TERUSKAN' button. Validates consent, saves to PlayerPrefs,
    /// requests Android Camera + GPS permissions, and opens the Main Menu.
    /// </summary>
    public void AcceptAndContinue()
    {
        if (agreeToggle != null && !agreeToggle.isOn)
        {
            if (statusText != null)
            {
                statusText.text = SettingsManager.UseEnglish
                    ? "Please tick the consent box first."
                    : "Sila tandakan kotak persetujuan terlebih dahulu.";
            }
            return;
        }

        IsAccepted = true;
        PlayerPrefs.SetInt(PrefTacAccepted, 1);
        PlayerPrefs.Save();

#if UNITY_ANDROID && !UNITY_EDITOR
        if (requestAndroidPermissionsOnAccept && RequestRequiredAndroidPermissionsWithCallback())
        {
            // Transition to Main Menu as soon as the Android OS permission dialog finishes.
            return;
        }
#else
        if (requestAndroidPermissionsOnAccept)
        {
            Debug.Log("[PMJWay TAC] On Android device, OS popups for Camera & Location permissions will appear here.");
        }
#endif

        CompleteAcceptTransition();
    }

    private void CompleteAcceptTransition()
    {
        if (tacPanel != null)
        {
            tacPanel.SetActive(false);
        }

        if (mainMenuPanel != null)
        {
            mainMenuPanel.SetActive(true);
        }

        OnTacAccepted?.Invoke();
        onAccepted?.Invoke();
    }

    /// <summary>
    /// Resets saved TAC consent so the screen appears again on next launch or immediately.
    /// Useful for testing in the Unity Editor or QA builds.
    /// </summary>
    [ContextMenu("Reset TAC Consent (Testing)")]
    public void ResetConsentForTesting()
    {
        IsAccepted = false;
        PlayerPrefs.DeleteKey(PrefTacAccepted);
        PlayerPrefs.Save();
        ShowTacPanel();
    }

    private void HandleAgreeToggleChanged(bool isOn)
    {
        UpdateStatusFeedback(isOn);
        UpdateAcceptButtonState();
    }

    private void UpdateStatusFeedback(bool isAgreed)
    {
        if (statusText == null)
        {
            return;
        }

        bool en = SettingsManager.UseEnglish;
        if (isAgreed)
        {
            statusText.color = new Color32(34, 197, 94, 255); // #22C55E Green
            statusText.text = en
                ? "Ready! Tap the button below to continue."
                : "Sedia! Tekan butang di bawah untuk teruskan.";
        }
        else
        {
            statusText.color = new Color32(245, 158, 11, 255); // #F59E0B Amber
            statusText.text = en
                ? "Tick the agreement box above to enable the button."
                : "Tandakan kotak persetujuan di atas untuk aktifkan butang.";
        }
    }

    private void UpdateAcceptButtonState()
    {
        if (acceptButton == null)
        {
            return;
        }

        // If no toggle is wired, keep the button clickable so the user is never soft-locked.
        acceptButton.interactable = agreeToggle == null || agreeToggle.isOn;
    }

    private void HandleLanguageChanged(bool useEnglish)
    {
        RefreshLocalizedText();
    }

    public void RefreshLocalizedText()
    {
        bool en = SettingsManager.UseEnglish;

        if (eyebrowText != null)
        {
            eyebrowText.text = en ? "FIRST-TIME SETUP" : "PERSEDIAAN PERTAMA";
        }

        if (titleText != null)
        {
            titleText.text = en ? "Terms & Permissions" : "Terma & Kebenaran Akses";
        }

        if (subtitleText != null)
        {
            subtitleText.text = en
                ? "Before using PMJWay, please review and allow the following permissions for AR navigation."
                : "Sebelum mula menggunakan PMJWay, sila semak dan benarkan akses berikut untuk pengalaman navigasi AR.";
        }

        if (cameraTitleText != null)
        {
            cameraTitleText.text = en ? "Camera Access (ARCore)" : "Akses Kamera (ARCore)";
        }

        if (cameraDescText != null)
        {
            cameraDescText.text = en
                ? "Displays live 3D AR navigation arrows on campus walkways. No video is recorded or stored."
                : "Memaparkan anak panah 3D AR secara langsung di laluan kampus. Tiada rakaman disimpan.";
        }

        if (locationTitleText != null)
        {
            locationTitleText.text = en ? "Location Access (Outdoor GPS)" : "Akses Lokasi (GPS Luar)";
        }

        if (locationDescText != null)
        {
            locationDescText.text = en
                ? "Automatically detects your outdoor position at Politeknik Mersing. Only active while using the app."
                : "Mengesan kedudukan automatik di kawasan terbuka Politeknik Mersing. Hanya aktif semasa digunakan.";
        }

        if (checkboxLabelText != null)
        {
            checkboxLabelText.text = en
                ? "I agree to the PMJWay Terms & Conditions and Privacy Policy."
                : "Saya bersetuju dengan Terma & Syarat serta Dasar Privasi PMJWay.";
        }

        if (acceptButtonText != null)
        {
            acceptButtonText.text = en ? "AGREE & CONTINUE" : "SETUJU & TERUSKAN";
        }

        UpdateStatusFeedback(agreeToggle != null && agreeToggle.isOn);
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private bool RequestRequiredAndroidPermissionsWithCallback()
    {
        List<string> missingPermissions = new List<string>(3);

        if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
        {
            missingPermissions.Add(Permission.Camera);
        }

        if (!Permission.HasUserAuthorizedPermission(Permission.FineLocation))
        {
            missingPermissions.Add(Permission.FineLocation);
            if (!Permission.HasUserAuthorizedPermission(Permission.CoarseLocation))
            {
                missingPermissions.Add(Permission.CoarseLocation);
            }
        }

        if (missingPermissions.Count == 0)
        {
            return false;
        }

        int pendingResponses = missingPermissions.Count;
        bool transitioned = false;

        void HandleSinglePermissionDone(string _)
        {
            pendingResponses--;
            if (!transitioned && pendingResponses <= 0)
            {
                transitioned = true;
                CompleteAcceptTransition();
            }
        }

        PermissionCallbacks callbacks = new PermissionCallbacks();
        callbacks.PermissionGranted += HandleSinglePermissionDone;
        callbacks.PermissionDenied += HandleSinglePermissionDone;
        callbacks.PermissionDeniedAndDontAskAgain += HandleSinglePermissionDone;

        Permission.RequestUserPermissions(missingPermissions.ToArray(), callbacks);
        return true;
    }
#endif
}
