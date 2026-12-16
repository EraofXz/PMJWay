using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages PMJWay user settings (Voice Guidance ON/OFF, Language BM/EN, Admin Portal entry,
/// and App Version display) with automatic persistence via PlayerPrefs.
/// </summary>
public class SettingsManager : MonoBehaviour
{
    private const string PrefVoiceEnabled = "PMJWay_VoiceEnabled";
    private const string PrefUseEnglish = "PMJWay_UseEnglish";

    /// <summary>
    /// Global read-only flags so any script (NavigationUIController, ARTrackingMonitor, TTS)
    /// can check current user preferences safely.
    /// </summary>
    public static bool VoiceEnabled { get; private set; } = true;
    public static bool UseEnglish { get; private set; } = false;

    public static event Action<bool> OnVoiceSettingChanged;
    public static event Action<bool> OnLanguageChanged;

    [Header("Panels")]
    [Tooltip("Drag your Panel_Settings GameObject here.")]
    public GameObject settingsPanel;

    [Tooltip("Optional: drag your future Panel_AdminPortal GameObject here.")]
    public GameObject adminPortalPanel;

    [Header("Settings UI Controls (Optional)")]
    [Tooltip("Optional Toggle for Voice Guidance ON/OFF.")]
    public Toggle voiceToggle;

    [Tooltip("Optional label showing current Voice state (e.g., 'Panduan Suara: AKTIF').")]
    public TMP_Text voiceStatusLabel;

    [Tooltip("Optional label showing current Language (e.g., 'Bahasa: Bahasa Melayu').")]
    public TMP_Text languageStatusLabel;

    [Tooltip("Optional label that auto-fills with Unity's Project Settings Version (e.g., 'PMJWay v0.1.4').")]
    public TMP_Text versionText;

    [Header("Translatable Labels (Optional)")]
    public TMP_Text settingsEyebrowLabel;
    public TMP_Text settingsTitleLabel;
    public TMP_Text startNavigationButtonLabel;
    public TMP_Text stopNavigationButtonLabel;
    public TMP_Text arGuideLabel;
    public TMP_Text closeSettingsButtonLabel;
    public TMP_Text preferencesHeadingLabel;
    public TMP_Text arTipHeadingLabel;
    public TMP_Text systemHeadingLabel;
    public TMP_Text viewTacButtonLabel;
    public TMP_Text openAdminButtonLabel;
    public TMP_Text heroEyebrowLabel;
    public TMP_Text heroHeadlineLabel;
    public TMP_Text heroSubtitleLabel;
    public TMP_Text startLocationFieldLabel;
    public TMP_Text destinationFieldLabel;

    private void Awake()
    {
        // Load saved preferences (defaults: Voice ON, Bahasa Melayu)
        VoiceEnabled = PlayerPrefs.GetInt(PrefVoiceEnabled, 1) == 1;
        UseEnglish = PlayerPrefs.GetInt(PrefUseEnglish, 0) == 1;
    }

    private void Start()
    {
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }

        if (adminPortalPanel != null)
        {
            adminPortalPanel.SetActive(false);
        }

        if (voiceToggle != null)
        {
            voiceToggle.SetIsOnWithoutNotify(VoiceEnabled);
            voiceToggle.onValueChanged.AddListener(SetVoiceEnabled);
        }

        RefreshUI();
    }

    private void OnDestroy()
    {
        if (voiceToggle != null)
        {
            voiceToggle.onValueChanged.RemoveListener(SetVoiceEnabled);
        }
    }

    /// <summary>
    /// Hook to the Gear (Settings) button on Panel_MainMenu.
    /// </summary>
    public void OpenSettings()
    {
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(true);
        }
        RefreshUI();
    }

    /// <summary>
    /// Hook to the Close / Back button inside Panel_Settings.
    /// </summary>
    public void CloseSettings()
    {
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }
    }

    /// <summary>
    /// Hook to an optional Admin Portal button inside Panel_Settings.
    /// </summary>
    public void OpenAdminPortal()
    {
        if (adminPortalPanel != null)
        {
            adminPortalPanel.SetActive(true);
            adminPortalPanel.transform.SetAsLastSibling();
        }
    }

    public void CloseAdminPortal()
    {
        if (adminPortalPanel != null)
        {
            adminPortalPanel.SetActive(false);
        }
    }

    /// <summary>
    /// Hook to a Toggle or Button to turn Voice Guidance ON/OFF.
    /// </summary>
    public void SetVoiceEnabled(bool enabled)
    {
        VoiceEnabled = enabled;
        PlayerPrefs.SetInt(PrefVoiceEnabled, enabled ? 1 : 0);
        PlayerPrefs.Save();

        if (voiceToggle != null)
        {
            voiceToggle.SetIsOnWithoutNotify(enabled);
        }

        RefreshUI();
        OnVoiceSettingChanged?.Invoke(enabled);
    }

    public void ToggleVoice()
    {
        SetVoiceEnabled(!VoiceEnabled);
    }

    /// <summary>
    /// Hook to a Language button (switches between Bahasa Melayu and English).
    /// </summary>
    public void ToggleLanguage()
    {
        SetLanguageEnglish(!UseEnglish);
    }

    /// <summary>
    /// Hook to a Dropdown (0 = Bahasa Melayu, 1 = English).
    /// </summary>
    public void SetLanguageByIndex(int index)
    {
        SetLanguageEnglish(index == 1);
    }

    public void SetLanguageEnglish(bool english)
    {
        UseEnglish = english;
        PlayerPrefs.SetInt(PrefUseEnglish, english ? 1 : 0);
        PlayerPrefs.Save();

        RefreshUI();
        OnLanguageChanged?.Invoke(english);
    }

    private void RefreshUI()
    {
        if (versionText != null)
        {
            versionText.text = $"PMJWay {Application.version}";
        }

        if (voiceStatusLabel != null)
        {
            voiceStatusLabel.text = UseEnglish
                ? (VoiceEnabled ? "Voice Guidance: ON" : "Voice Guidance: OFF")
                : (VoiceEnabled ? "Panduan Suara: AKTIF" : "Panduan Suara: MATI");
        }

        if (languageStatusLabel != null)
        {
            languageStatusLabel.text = UseEnglish
                ? "Language: English"
                : "Bahasa: Bahasa Melayu";
        }

        if (settingsEyebrowLabel != null)
        {
            settingsEyebrowLabel.text = UseEnglish ? "APP SETTINGS" : "TETAPAN APLIKASI";
        }

        if (settingsTitleLabel != null)
        {
            settingsTitleLabel.text = UseEnglish ? "SETTINGS" : "TETAPAN";
        }

        if (startNavigationButtonLabel != null)
        {
            startNavigationButtonLabel.text = UseEnglish ? "START NAVIGATION" : "MULA NAVIGASI";
        }

        if (stopNavigationButtonLabel != null)
        {
            stopNavigationButtonLabel.text = UseEnglish ? "End" : "Tamat";
        }

        if (arGuideLabel != null)
        {
            arGuideLabel.text = UseEnglish
                ? "Tip: Point camera at a textured floor to lock AR tracking. Tap Reset AR if arrows drift."
                : "Tip: Halakan kamera ke lantai bercorak untuk kunci AR. Tekan Reset AR jika anak panah tersasar.";
        }

        if (closeSettingsButtonLabel != null)
        {
            closeSettingsButtonLabel.text = UseEnglish ? "Close" : "Tutup";
        }

        if (preferencesHeadingLabel != null)
        {
            preferencesHeadingLabel.text = UseEnglish ? "Navigation & Language" : "Pilihan Navigasi & Bahasa";
        }

        if (arTipHeadingLabel != null)
        {
            arTipHeadingLabel.text = UseEnglish ? "AR Stability Guide" : "Panduan Kestabilan AR";
        }

        if (systemHeadingLabel != null)
        {
            systemHeadingLabel.text = UseEnglish ? "Privacy & Administration" : "Privasi & Pentadbiran";
        }

        if (viewTacButtonLabel != null)
        {
            viewTacButtonLabel.text = UseEnglish ? "Review Terms & Permissions (TAC)" : "Semak Terma & Kebenaran (TAC)";
        }

        if (openAdminButtonLabel != null)
        {
            openAdminButtonLabel.text = UseEnglish ? "Open PMJWay Admin Portal" : "Buka Portal Admin PMJWay";
        }

        if (heroEyebrowLabel != null)
        {
            heroEyebrowLabel.text = UseEnglish ? "WELCOME" : "SELAMAT DATANG";
        }

        if (heroHeadlineLabel != null)
        {
            heroHeadlineLabel.text = UseEnglish ? "Where would you like to go?" : "Nak pergi ke mana?";
        }

        if (heroSubtitleLabel != null)
        {
            heroSubtitleLabel.text = UseEnglish ? "Find your campus destination below." : "Cari destinasi kampus anda di bawah.";
        }

        if (startLocationFieldLabel != null)
        {
            startLocationFieldLabel.text = UseEnglish ? "START LOCATION" : "LOKASI MULA";
        }

        if (destinationFieldLabel != null)
        {
            destinationFieldLabel.text = UseEnglish ? "WHERE TO?" : "NAK KE MANA?";
        }
    }
}
