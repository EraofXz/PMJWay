using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

/// <summary>
/// Controls PMJWay's 3-screen first-launch onboarding flow:
///   1/3 Welcome & Language (BM / EN)
///   2/3 Choose Your Class (all 22 JTMK DIT classes -> auto-syncs Firebase timetable)
///   3/3 Ready to Navigate (AR Camera, Microphone, Offline Storage + T&C consent)
///
/// Interoperates cleanly with TacConsentController (shares PMJWay_TacAccepted_v1)
/// so existing users are never prompted twice. Also supports opening Step 2 directly
/// as a quick class-picker modal from Panel_Profile ("Kelas Saya -> Tukar").
/// </summary>
[DefaultExecutionOrder(60)]
public class OnboardingFlowController : MonoBehaviour
{
    public const string PrefOnboardingDoneKey = "PMJWay_OnboardingDone_v1";
    private const string PrefTacAcceptedKey = "PMJWay_TacAccepted_v1";

    [Serializable]
    public class ClassChipBinding
    {
        public string classCode;
        public Button button;
        public Image background;
        public Image border;
        public TMP_Text label;
    }

    [Header("Root & Step Screens")]
    public GameObject onboardingPanel;
    public GameObject stepWelcome;
    public GameObject stepClassPicker;
    public GameObject stepPermissions;

    [Header("External References")]
    public GameObject mainMenuPanel;
    public GameObject legacyTacPanel;
    public SettingsManager settingsManager;
    public FirebaseTimetableService timetableService;
    public TimetableController timetableController;
    public ARSession arSession;
    public ARCameraManager arCameraManager;

    [Header("Profile Shortcut (Optional)")]
    public TMP_Text profileClassValueText;
    public Button profileChangeClassButton;
    public TMP_Text profileChangeClassButtonText;
    public TMP_Text profileClassLabelText;

    [Header("Step Dots")]
    public Image[] stepDots;
    public TMP_Text stepBadgeText;

    [Header("Step 1: Welcome & Language")]
    public TMP_Text welcomeTitleText;
    public TMP_Text welcomeSubtitleText;
    public Button langBmButton;
    public Image langBmBg;
    public TMP_Text langBmLabel;
    public Button langEnButton;
    public Image langEnBg;
    public TMP_Text langEnLabel;
    public Button welcomeNextButton;
    public TMP_Text welcomeNextButtonText;

    [Header("Step 2: Class Picker (All 22 DIT Classes)")]
    public Button skipClassButton;
    public TMP_Text skipClassButtonText;
    public TMP_Text classTitleText;
    public TMP_Text classSubtitleText;
    public TMP_Text classStatusText;
    public Image classStatusBg;
    public Button saveClassButton;
    public TMP_Text saveClassButtonText;
    public TMP_Text classHintText;
    public List<ClassChipBinding> classChips = new List<ClassChipBinding>();

    [Header("Step 3: Permissions & Ready")]
    public TMP_Text permTitleText;
    public TMP_Text permSubtitleText;
    public TMP_Text camTitleText;
    public TMP_Text camDescText;
    public TMP_Text micTitleText;
    public TMP_Text micDescText;
    public TMP_Text offlineTitleText;
    public TMP_Text offlineDescText;
    public Toggle tacAgreeToggle;
    public TMP_Text tacAgreeLabel;
    public TMP_Text permStatusText;
    public Button finishButton;
    public TMP_Text finishButtonText;

    [Header("Testing")]
    public bool alwaysShowInEditor = false;
    public bool requestAndroidPermissionsOnFinish = true;

    private string selectedClassCode = "DIT5C";
    private bool isPickerOnlyMode;
    private int currentStep;
    private Coroutine stepTransitionRoutine;
    private GameObject[] stepObjects;
    private CanvasGroup[] stepGroups;

    // Palette matching PMJWay Dark Bento mockup
    private static readonly Color AccentCyan = new Color32(0, 229, 255, 255);
    private static readonly Color ChipIdleBg = new Color32(19, 38, 66, 255);
    private static readonly Color ChipIdleBorder = new Color32(255, 255, 255, 34);
    private static readonly Color TextDark = new Color32(11, 25, 44, 255);
    private static readonly Color TextLight = new Color32(226, 232, 240, 255);
    private static readonly Color TextMuted = new Color32(148, 163, 184, 255);
    private static readonly Color DotDim = new Color32(51, 65, 85, 255);
    private static readonly Color StatusGreenBg = new Color32(16, 185, 129, 36);
    private static readonly Color StatusGreenText = new Color32(52, 211, 153, 255);
    private static readonly Color StatusAmberText = new Color32(251, 191, 36, 255);

    private void Awake()
    {
        if (settingsManager == null) settingsManager = FindAnyObjectByType<SettingsManager>(FindObjectsInactive.Include);
        if (timetableService == null) timetableService = FindAnyObjectByType<FirebaseTimetableService>(FindObjectsInactive.Include);
        if (timetableController == null) timetableController = FindAnyObjectByType<TimetableController>(FindObjectsInactive.Include);
        if (arSession == null) arSession = FindAnyObjectByType<ARSession>(FindObjectsInactive.Include);
        if (arCameraManager == null) arCameraManager = FindAnyObjectByType<ARCameraManager>(FindObjectsInactive.Include);

        selectedClassCode = FirebaseTimetableService.GetSavedClassCode();
        CacheStepArrays();
    }

    private void CacheStepArrays()
    {
        stepObjects = new[] { stepWelcome, stepClassPicker, stepPermissions };
        stepGroups = new CanvasGroup[3];
        for (int i = 0; i < 3; i++)
        {
            if (stepObjects[i] == null) continue;
            CanvasGroup cg = stepObjects[i].GetComponent<CanvasGroup>();
            if (cg == null) cg = stepObjects[i].AddComponent<CanvasGroup>();
            stepGroups[i] = cg;
        }
    }

    private void OnEnable()
    {
        SettingsManager.OnLanguageChanged -= HandleLanguageChanged;
        SettingsManager.OnLanguageChanged += HandleLanguageChanged;
        FirebaseTimetableService.OnClassChanged -= HandleExternalClassChanged;
        FirebaseTimetableService.OnClassChanged += HandleExternalClassChanged;
    }

    private void OnDisable()
    {
        SettingsManager.OnLanguageChanged -= HandleLanguageChanged;
        FirebaseTimetableService.OnClassChanged -= HandleExternalClassChanged;
    }

    private void Start()
    {
        WireListeners();
        RefreshProfileClassBadge();
        RefreshLanguageToggleVisuals();
        RefreshChipVisuals();
        RefreshLocalizedText();

        bool onboardingDone = PlayerPrefs.GetInt(PrefOnboardingDoneKey, 0) == 1
                              || PlayerPrefs.GetInt(PrefTacAcceptedKey, 0) == 1;

#if UNITY_EDITOR
        if (alwaysShowInEditor) onboardingDone = false;
#endif

        if (!onboardingDone)
        {
            SetArComponentsEnabled(false);
            StartOnboardingFlow();
        }
        else
        {
            if (onboardingPanel != null) onboardingPanel.SetActive(false);
            // Keep AR paused on Main Menu for native 60-120 FPS scrolling; NavigationUIController enables AR on StartNavigation().
            SetArComponentsEnabled(false);
        }
    }

    private void SetArComponentsEnabled(bool enabled)
    {
        if (arSession != null)
        {
            arSession.matchFrameRateRequested = false;
            arSession.enabled = enabled;
        }
        if (arCameraManager != null) arCameraManager.enabled = enabled;
    }

    private void WireListeners()
    {
        if (langBmButton != null)
        {
            langBmButton.onClick.RemoveListener(SelectMalay);
            langBmButton.onClick.AddListener(SelectMalay);
        }
        if (langEnButton != null)
        {
            langEnButton.onClick.RemoveListener(SelectEnglish);
            langEnButton.onClick.AddListener(SelectEnglish);
        }
        if (welcomeNextButton != null)
        {
            welcomeNextButton.onClick.RemoveListener(GoToClassStep);
            welcomeNextButton.onClick.AddListener(GoToClassStep);
        }
        if (skipClassButton != null)
        {
            skipClassButton.onClick.RemoveListener(SkipClassStep);
            skipClassButton.onClick.AddListener(SkipClassStep);
        }
        if (saveClassButton != null)
        {
            saveClassButton.onClick.RemoveListener(SaveClassAndContinue);
            saveClassButton.onClick.AddListener(SaveClassAndContinue);
        }
        if (tacAgreeToggle != null)
        {
            tacAgreeToggle.onValueChanged.RemoveListener(HandleTacToggleChanged);
            tacAgreeToggle.onValueChanged.AddListener(HandleTacToggleChanged);
        }
        if (finishButton != null)
        {
            finishButton.onClick.RemoveListener(FinishOnboarding);
            finishButton.onClick.AddListener(FinishOnboarding);
        }
        if (profileChangeClassButton != null)
        {
            profileChangeClassButton.onClick.RemoveListener(OpenClassPickerFromProfile);
            profileChangeClassButton.onClick.AddListener(OpenClassPickerFromProfile);
        }

        for (int i = 0; i < classChips.Count; i++)
        {
            ClassChipBinding chip = classChips[i];
            if (chip == null || chip.button == null || string.IsNullOrWhiteSpace(chip.classCode)) continue;
            string capturedCode = chip.classCode.Trim().ToUpperInvariant();
            chip.button.onClick.RemoveAllListeners();
            chip.button.onClick.AddListener(() => SelectClassChip(capturedCode));
        }
    }

    public void StartOnboardingFlow()
    {
        isPickerOnlyMode = false;
        selectedClassCode = FirebaseTimetableService.GetSavedClassCode();

        if (legacyTacPanel != null) legacyTacPanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);

        if (onboardingPanel != null)
        {
            onboardingPanel.SetActive(true);
            onboardingPanel.transform.SetAsLastSibling();
        }

        if (tacAgreeToggle != null)
        {
            tacAgreeToggle.SetIsOnWithoutNotify(true);
        }

        ShowStep(0, immediate: true);
    }

    /// <summary>
    /// Opens Step 2 (Pilih Kelas Anda) directly as a quick class-picker modal from Profile.
    /// </summary>
    public void OpenClassPickerFromProfile()
    {
        isPickerOnlyMode = true;
        selectedClassCode = FirebaseTimetableService.GetSavedClassCode();

        if (onboardingPanel != null)
        {
            onboardingPanel.SetActive(true);
            onboardingPanel.transform.SetAsLastSibling();
        }

        ShowStep(1, immediate: true);
    }

    private void ShowStep(int stepIndex, bool immediate = false)
    {
        int nextStep = Mathf.Clamp(stepIndex, 0, 2);
        int prevStep = currentStep;
        currentStep = nextStep;

        if (stepObjects == null || stepObjects.Length != 3) CacheStepArrays();

        if (stepBadgeText != null)
        {
            stepBadgeText.text = $"{currentStep + 1}/3";
            stepBadgeText.gameObject.SetActive(!isPickerOnlyMode);
        }

        if (immediate || prevStep == nextStep || !gameObject.activeInHierarchy || !onboardingPanel.activeInHierarchy)
        {
            if (stepTransitionRoutine != null)
            {
                StopCoroutine(stepTransitionRoutine);
                stepTransitionRoutine = null;
            }
            ApplyStepImmediate(nextStep);
        }
        else
        {
            if (stepTransitionRoutine != null) StopCoroutine(stepTransitionRoutine);
            stepTransitionRoutine = StartCoroutine(AnimateStepTransition(prevStep, nextStep));
        }

        RefreshLanguageToggleVisuals();
        RefreshChipVisuals();
        RefreshLocalizedText();
        UpdateFinishButtonState();
    }

    private void ApplyStepImmediate(int activeIndex)
    {
        for (int i = 0; i < 3; i++)
        {
            GameObject go = stepObjects[i];
            if (go == null) continue;
            bool isActive = i == activeIndex;
            go.SetActive(isActive);
            RectTransform rt = go.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchoredPosition = Vector2.zero;
            }
            if (stepGroups[i] != null)
            {
                stepGroups[i].alpha = isActive ? 1f : 0f;
                stepGroups[i].interactable = isActive;
                stepGroups[i].blocksRaycasts = isActive;
            }
        }

        if (stepDots != null)
        {
            for (int i = 0; i < stepDots.Length; i++)
            {
                if (stepDots[i] == null) continue;
                stepDots[i].gameObject.SetActive(!isPickerOnlyMode);
                bool active = i == activeIndex;
                stepDots[i].color = active ? AccentCyan : DotDim;
                stepDots[i].rectTransform.sizeDelta = new Vector2(active ? 64f : 20f, 18f);
            }
        }
    }

    private IEnumerator AnimateStepTransition(int fromIdx, int toIdx)
    {
        GameObject fromGo = stepObjects[fromIdx];
        GameObject toGo = stepObjects[toIdx];
        CanvasGroup fromCg = stepGroups[fromIdx];
        CanvasGroup toCg = stepGroups[toIdx];
        RectTransform fromRt = fromGo != null ? fromGo.GetComponent<RectTransform>() : null;
        RectTransform toRt = toGo != null ? toGo.GetComponent<RectTransform>() : null;

        float direction = toIdx > fromIdx ? 1f : -1f;
        const float slideOffset = 90f;
        const float duration = 0.28f;

        if (toGo != null) toGo.SetActive(true);
        if (toCg != null)
        {
            toCg.alpha = 0f;
            toCg.interactable = false;
            toCg.blocksRaycasts = false;
        }
        if (fromCg != null)
        {
            fromCg.interactable = false;
            fromCg.blocksRaycasts = false;
        }
        if (toRt != null) toRt.anchoredPosition = new Vector2(direction * slideOffset, 0f);

        float[] dotStartWidths = null;
        if (stepDots != null)
        {
            dotStartWidths = new float[stepDots.Length];
            for (int i = 0; i < stepDots.Length; i++)
            {
                if (stepDots[i] == null) continue;
                stepDots[i].gameObject.SetActive(!isPickerOnlyMode);
                dotStartWidths[i] = stepDots[i].rectTransform.sizeDelta.x;
            }
        }

        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(t / duration);
            float ease = 1f - Mathf.Pow(1f - u, 3f);

            if (fromCg != null) fromCg.alpha = 1f - ease;
            if (fromRt != null) fromRt.anchoredPosition = new Vector2(-direction * slideOffset * 0.65f * ease, 0f);

            if (toCg != null) toCg.alpha = ease;
            if (toRt != null) toRt.anchoredPosition = new Vector2(direction * slideOffset * (1f - ease), 0f);

            if (stepDots != null && dotStartWidths != null)
            {
                for (int i = 0; i < stepDots.Length; i++)
                {
                    if (stepDots[i] == null) continue;
                    bool active = i == toIdx;
                    float targetW = active ? 64f : 20f;
                    stepDots[i].rectTransform.sizeDelta = new Vector2(Mathf.Lerp(dotStartWidths[i], targetW, ease), 18f);
                    stepDots[i].color = Color.Lerp(stepDots[i].color, active ? AccentCyan : DotDim, ease);
                }
            }

            yield return null;
        }

        stepTransitionRoutine = null;
        ApplyStepImmediate(toIdx);
    }

    private void SelectMalay()
    {
        if (settingsManager != null) settingsManager.SetLanguageEnglish(false);
        RefreshLanguageToggleVisuals();
        RefreshLocalizedText();
    }

    private void SelectEnglish()
    {
        if (settingsManager != null) settingsManager.SetLanguageEnglish(true);
        RefreshLanguageToggleVisuals();
        RefreshLocalizedText();
    }

    private void GoToClassStep()
    {
        ShowStep(1);
    }

    private void SelectClassChip(string classCode)
    {
        selectedClassCode = classCode;
        RefreshChipVisuals();
        UpdateClassStatusReady();
    }

    private void SkipClassStep()
    {
        if (isPickerOnlyMode)
        {
            CloseOverlayOnly();
            return;
        }
        ShowStep(2);
    }

    private void SaveClassAndContinue()
    {
        FirebaseTimetableService.SaveSelectedClassCode(selectedClassCode);
        RefreshProfileClassBadge();

        if (timetableService != null)
        {
            timetableService.SyncClassByCode(selectedClassCode, null);
        }

        if (isPickerOnlyMode)
        {
            CloseOverlayOnly();
            return;
        }

        ShowStep(2);
    }

    private void HandleTacToggleChanged(bool isOn)
    {
        UpdateFinishButtonState();
    }

    private void UpdateFinishButtonState()
    {
        bool agreed = tacAgreeToggle == null || tacAgreeToggle.isOn;
        if (finishButton != null)
        {
            finishButton.interactable = agreed;
        }

        if (permStatusText != null)
        {
            bool en = SettingsManager.UseEnglish;
            permStatusText.color = agreed ? StatusGreenText : StatusAmberText;
            permStatusText.text = agreed
                ? (en ? "All set! Tap below to enter PMJWay." : "Semua sedia! Tekan butang di bawah untuk mula.")
                : (en ? "Tick the agreement box to continue." : "Tandakan kotak persetujuan untuk teruskan.");
        }
    }

    private void FinishOnboarding()
    {
        if (tacAgreeToggle != null && !tacAgreeToggle.isOn)
        {
            UpdateFinishButtonState();
            return;
        }

        PlayerPrefs.SetInt(PrefOnboardingDoneKey, 1);
        PlayerPrefs.SetInt(PrefTacAcceptedKey, 1);
        PlayerPrefs.Save();

#if UNITY_ANDROID && !UNITY_EDITOR
        if (requestAndroidPermissionsOnFinish && RequestRequiredAndroidPermissions())
        {
            return;
        }
#endif

        CompleteOnboardingEnterApp();
    }

    private void CompleteOnboardingEnterApp()
    {
        if (onboardingPanel != null) onboardingPanel.SetActive(false);
        if (legacyTacPanel != null) legacyTacPanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);

        // Keep AR paused while browsing Main Menu so scrolling stays 60-120 FPS;
        // NavigationUIController turns AR on automatically when the user taps Start Navigation.
        SetArComponentsEnabled(false);
        MobileFrameRateBootstrap.ApplyHighRefreshRate();

        if (timetableController != null)
        {
            timetableController.RefreshSummaryCard();
        }
        RefreshProfileClassBadge();
    }

    private void CloseOverlayOnly()
    {
        isPickerOnlyMode = false;
        if (onboardingPanel != null) onboardingPanel.SetActive(false);
        if (timetableController != null) timetableController.RefreshSummaryCard();
        RefreshProfileClassBadge();
    }

    private void RefreshLanguageToggleVisuals()
    {
        bool en = SettingsManager.UseEnglish;

        if (langBmBg != null) langBmBg.color = en ? ChipIdleBg : AccentCyan;
        if (langBmLabel != null) langBmLabel.color = en ? TextMuted : TextDark;

        if (langEnBg != null) langEnBg.color = en ? AccentCyan : ChipIdleBg;
        if (langEnLabel != null) langEnLabel.color = en ? TextDark : TextMuted;
    }

    private void RefreshChipVisuals()
    {
        for (int i = 0; i < classChips.Count; i++)
        {
            ClassChipBinding chip = classChips[i];
            if (chip == null) continue;
            bool selected = string.Equals(chip.classCode, selectedClassCode, StringComparison.OrdinalIgnoreCase);

            if (chip.background != null) chip.background.color = selected ? AccentCyan : ChipIdleBg;
            if (chip.border != null) chip.border.color = selected ? AccentCyan : ChipIdleBorder;
            if (chip.label != null)
            {
                chip.label.color = selected ? TextDark : TextLight;
                chip.label.fontStyle = selected ? FontStyles.Bold : FontStyles.Normal;
                chip.label.text = chip.classCode;
            }
        }
    }

    private void UpdateClassStatusReady()
    {
        if (classStatusText == null) return;
        bool en = SettingsManager.UseEnglish;
        classStatusText.color = StatusGreenText;
        classStatusText.text = en
            ? $"{selectedClassCode} - Official timetable ready to sync"
            : $"{selectedClassCode} - Jadual rasmi sedia disegerak";
        if (classStatusBg != null) classStatusBg.color = StatusGreenBg;
    }

    private void RefreshProfileClassBadge()
    {
        string code = FirebaseTimetableService.GetSavedClassCode();
        bool en = SettingsManager.UseEnglish;
        if (profileClassLabelText != null) profileClassLabelText.text = en ? "My Class" : "Kelas Saya";
        if (profileClassValueText != null) profileClassValueText.text = code;
        if (profileChangeClassButtonText != null) profileChangeClassButtonText.text = en ? "Change" : "Tukar";
    }

    private void HandleExternalClassChanged(string code)
    {
        selectedClassCode = code;
        RefreshProfileClassBadge();
        RefreshChipVisuals();
        UpdateClassStatusReady();
    }

    private void HandleLanguageChanged(bool _)
    {
        RefreshLanguageToggleVisuals();
        RefreshLocalizedText();
        RefreshProfileClassBadge();
    }

    public void RefreshLocalizedText()
    {
        bool en = SettingsManager.UseEnglish;

        // Step 1
        if (welcomeTitleText != null)
            welcomeTitleText.text = en ? "Welcome to PMJWay" : "Selamat Datang ke PMJWay";
        if (welcomeSubtitleText != null)
            welcomeSubtitleText.text = en
                ? "AR campus navigation & class timetable for Politeknik Mersing in one app."
                : "Navigasi AR & jadual kelas Politeknik Mersing dalam satu aplikasi.";
        if (welcomeNextButtonText != null)
            welcomeNextButtonText.text = en ? "Get Started" : "Mula Sekarang";

        // Step 2
        if (skipClassButtonText != null)
            skipClassButtonText.text = isPickerOnlyMode ? (en ? "Close" : "Tutup") : (en ? "Skip" : "Langkau");
        if (classTitleText != null)
            classTitleText.text = en ? "Choose Your Class" : "Pilih Kelas Anda";
        if (classSubtitleText != null)
            classSubtitleText.text = en
                ? "Official class timetable will be auto-filled."
                : "Jadual waktu rasmi akan diisi secara automatik.";
        if (saveClassButtonText != null)
            saveClassButtonText.text = isPickerOnlyMode
                ? (en ? "Save & Sync" : "Simpan & Segerak")
                : (en ? "Save & Continue" : "Simpan & Teruskan");
        if (classHintText != null)
            classHintText.text = en
                ? "Change anytime under Timetable or Profile"
                : "Boleh tukar bila-bila masa di tab Jadual / Profil";
        UpdateClassStatusReady();

        // Step 3
        if (permTitleText != null)
            permTitleText.text = en ? "Ready to Navigate" : "Sedia untuk Navigasi";
        if (permSubtitleText != null)
            permSubtitleText.text = en
                ? "Allow basic access so AR arrows & voice search work smoothly."
                : "Benarkan akses asas supaya AR & carian suara lancar.";
        if (camTitleText != null) camTitleText.text = en ? "AR Camera" : "Kamera AR";
        if (camDescText != null) camDescText.text = en ? "For live 3D guidance arrows" : "Untuk anak panah panduan arah";
        if (micTitleText != null) micTitleText.text = en ? "Microphone" : "Mikrofon";
        if (micDescText != null) micDescText.text = en ? "For voice room search" : "Untuk carian bilik dengan suara";
        if (offlineTitleText != null) offlineTitleText.text = en ? "Offline Storage" : "Storan Offline";
        if (offlineDescText != null) offlineDescText.text = en ? "Save map & timetable without data" : "Simpan peta & jadual tanpa data";
        if (tacAgreeLabel != null)
            tacAgreeLabel.text = en
                ? "I agree to PMJWay Terms & Privacy Policy."
                : "Saya bersetuju dengan Terma & Dasar Privasi PMJWay.";
        if (finishButtonText != null)
            finishButtonText.text = en ? "Enter PMJWay" : "Masuk ke PMJWay";

        UpdateFinishButtonState();
    }

    [ContextMenu("Reset Onboarding (Testing)")]
    public void ResetOnboardingForTesting()
    {
        PlayerPrefs.DeleteKey(PrefOnboardingDoneKey);
        PlayerPrefs.DeleteKey(PrefTacAcceptedKey);
        PlayerPrefs.Save();
        StartOnboardingFlow();
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private bool RequestRequiredAndroidPermissions()
    {
        List<string> missing = new List<string>(4);
        if (!Permission.HasUserAuthorizedPermission(Permission.Camera)) missing.Add(Permission.Camera);
        if (!Permission.HasUserAuthorizedPermission(Permission.Microphone)) missing.Add(Permission.Microphone);
        if (!Permission.HasUserAuthorizedPermission(Permission.FineLocation))
        {
            missing.Add(Permission.FineLocation);
            if (!Permission.HasUserAuthorizedPermission(Permission.CoarseLocation))
                missing.Add(Permission.CoarseLocation);
        }

        if (missing.Count == 0) return false;

        int remaining = missing.Count;
        bool done = false;

        void OnSingleDone(string _)
        {
            remaining--;
            if (!done && remaining <= 0)
            {
                done = true;
                CompleteOnboardingEnterApp();
            }
        }

        PermissionCallbacks cb = new PermissionCallbacks();
        cb.PermissionGranted += OnSingleDone;
        cb.PermissionDenied += OnSingleDone;
        cb.PermissionDeniedAndDontAskAgain += OnSingleDone;

        Permission.RequestUserPermissions(missing.ToArray(), cb);
        return true;
    }
#endif
}
