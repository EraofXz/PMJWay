using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

/// <summary>
/// Connects a Material 3 Search Bar (TMP_InputField + Clear button + Voice Search mic button)
/// to NavigationUIController. Uses native Android SpeechRecognizer on device (zero paid APIs)
/// and provides a realistic sample-query simulation in the Unity Editor for instant testing.
/// </summary>
public class VoiceSearchController : MonoBehaviour
{
    private static readonly Color IdleMicBg = new Color32(0, 229, 255, 255);     // Solid Cyan (Khairul Material 3 style)
    private static readonly Color ListeningMicBg = new Color32(239, 68, 68, 220); // Red active
    private static readonly Color FeedbackCyan = new Color32(0, 229, 255, 255);
    private static readonly Color FeedbackGreen = new Color32(34, 197, 94, 255);
    private static readonly Color FeedbackAmber = new Color32(245, 158, 11, 255);

    [Header("Search UI References")]
    [Tooltip("Search TMP_InputField wired to NavigationUIController.searchInputField.")]
    public TMP_InputField searchInputField;

    [Tooltip("Optional NavigationUIController (auto-found if empty).")]
    public NavigationUIController navigationUI;

    [Tooltip("Button on the right side of the search bar to trigger Voice Search.")]
    public Button voiceSearchButton;

    [Tooltip("Optional Image on the voice button to highlight listening state.")]
    public Image voiceButtonBackground;

    [Tooltip("Optional Clear (X) button to reset search with one tap.")]
    public Button clearSearchButton;

    [Tooltip("Optional placeholder label inside the search input field.")]
    public TMP_Text placeholderText;

    [Tooltip("Optional live feedback label under the search bar.")]
    public TMP_Text voiceStatusText;

    [Header("Live Search Suggestions (Dropdown Below Bar)")]
    [Tooltip("Card panel shown directly under the search bar when typing or using Voice Search.")]
    public GameObject suggestionsPanel;

    [Tooltip("Vertical container holding spawned suggestion rows.")]
    public Transform suggestionsContent;

    [Tooltip("Inactive template button cloned for each matching location.")]
    public Button suggestionRowTemplate;

    [Tooltip("Optional footer text showing total matches (e.g., '5 daripada 18 hasil').")]
    public TMP_Text suggestionsFooterText;

    [Tooltip("Maximum number of suggestion rows shown directly below the search bar.")]
    public int maxSuggestions = 5;

    [Header("Editor Testing")]
    [Tooltip("Sample voice queries cycled when clicking the Mic button inside Unity Editor.")]
    public string[] editorSampleQueries = { "BK4", "Makmal", "Dewan Mutiara", "Surau" };

    private bool isListening;
    private bool suggestionsDirty;
    private int editorSampleIndex;
    private readonly List<Button> spawnedSuggestionRows = new List<Button>();
    private readonly object queueLock = new object();
    private readonly Queue<Action> mainThreadQueue = new Queue<Action>();

#if UNITY_ANDROID && !UNITY_EDITOR
    private AndroidJavaObject speechRecognizer;
    private SpeechListenerProxy listenerProxy;
    private bool pendingStartAfterPermission;
#endif

    private void Awake()
    {
        if (navigationUI == null)
        {
            navigationUI = FindAnyObjectByType<NavigationUIController>();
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
        StopListening();
    }

    private void Start()
    {
        if (voiceSearchButton != null)
        {
            voiceSearchButton.onClick.RemoveListener(ToggleVoiceSearch);
            voiceSearchButton.onClick.AddListener(ToggleVoiceSearch);
        }

        if (clearSearchButton != null)
        {
            clearSearchButton.onClick.RemoveListener(ClearSearch);
            clearSearchButton.onClick.AddListener(ClearSearch);
        }

        if (searchInputField != null)
        {
            searchInputField.onValueChanged.RemoveListener(HandleInputChanged);
            searchInputField.onValueChanged.AddListener(HandleInputChanged);

            // Ensure NavigationUIController is wired even if created dynamically.
            if (navigationUI != null && navigationUI.searchInputField == null)
            {
                navigationUI.searchInputField = searchInputField;
            }
        }

        RefreshLocalizedText();
        UpdateClearButtonVisibility();
        UpdateMicVisualState(false);

        if (voiceStatusText != null)
        {
            voiceStatusText.text = string.Empty;
        }

        if (suggestionRowTemplate != null)
        {
            suggestionRowTemplate.gameObject.SetActive(false);
        }

        HideSuggestions();
    }

    private void LateUpdate()
    {
        if (suggestionsDirty)
        {
            suggestionsDirty = false;
            RefreshSuggestionsList();
        }
    }

    private void Update()
    {
        lock (queueLock)
        {
            while (mainThreadQueue.Count > 0)
            {
                Action action = mainThreadQueue.Dequeue();
                action?.Invoke();
            }
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        if (pendingStartAfterPermission && Permission.HasUserAuthorizedPermission(Permission.Microphone))
        {
            pendingStartAfterPermission = false;
            StartAndroidListening();
        }
#endif
    }

    private void OnDestroy()
    {
        if (voiceSearchButton != null)
        {
            voiceSearchButton.onClick.RemoveListener(ToggleVoiceSearch);
        }

        if (clearSearchButton != null)
        {
            clearSearchButton.onClick.RemoveListener(ClearSearch);
        }

        if (searchInputField != null)
        {
            searchInputField.onValueChanged.RemoveListener(HandleInputChanged);
        }

        DisposeAndroidRecognizer();
    }

    /// <summary>
    /// Starts or stops Voice Search. Hooked to Btn_VoiceSearch.
    /// </summary>
    public void ToggleVoiceSearch()
    {
        if (isListening)
        {
            StopListening();
            return;
        }

        StartListening();
    }

    /// <summary>
    /// Clears the search input and restores all campus locations (Shneiderman Rule #6: Easy Reversal).
    /// </summary>
    public void ClearSearch()
    {
        if (searchInputField != null)
        {
            searchInputField.text = string.Empty;
        }

        if (navigationUI != null)
        {
            navigationUI.ClearFilters();
        }

        if (voiceStatusText != null)
        {
            voiceStatusText.text = string.Empty;
        }

        HideSuggestions();
        UpdateClearButtonVisibility();
    }

    public void StartListening()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
        {
            pendingStartAfterPermission = true;
            ShowFeedback(
                SettingsManager.UseEnglish
                    ? "Allow microphone permission to use Voice Search."
                    : "Benarkan akses mikrofon untuk guna Carian Suara.",
                FeedbackAmber);

            PermissionCallbacks callbacks = new PermissionCallbacks();
            callbacks.PermissionGranted += _ =>
            {
                EnqueueMainThread(() =>
                {
                    if (pendingStartAfterPermission)
                    {
                        pendingStartAfterPermission = false;
                        StartAndroidListening();
                    }
                });
            };
            callbacks.PermissionDenied += _ =>
            {
                EnqueueMainThread(() =>
                {
                    pendingStartAfterPermission = false;
                    ShowFeedback(
                        SettingsManager.UseEnglish
                            ? "Microphone permission denied. Type to search instead."
                            : "Akses mikrofon ditolak. Sila taip untuk mencari.",
                        FeedbackAmber);
                });
            };
            callbacks.PermissionDeniedAndDontAskAgain += _ =>
            {
                EnqueueMainThread(() =>
                {
                    pendingStartAfterPermission = false;
                    ShowFeedback(
                        SettingsManager.UseEnglish
                            ? "Enable Microphone permission in Android Settings."
                            : "Aktifkan kebenaran Mikrofon di Tetapan Android.",
                        FeedbackAmber);
                });
            };

            Permission.RequestUserPermission(Permission.Microphone, callbacks);
            return;
        }

        StartAndroidListening();
#else
        // Unity Editor simulation so developers can test Voice Search -> live filter immediately.
        string sample = (editorSampleQueries != null && editorSampleQueries.Length > 0)
            ? editorSampleQueries[editorSampleIndex % editorSampleQueries.Length]
            : "Makmal";
        editorSampleIndex++;

        ApplyRecognizedQuery(sample);
        Debug.Log($"[PMJWay VoiceSearch] Editor simulation recognized: \"{sample}\"");
#endif
    }

    public void StopListening()
    {
        isListening = false;
        UpdateMicVisualState(false);

#if UNITY_ANDROID && !UNITY_EDITOR
        RunOnAndroidUiThread(() =>
        {
            if (speechRecognizer != null)
            {
                try
                {
                    speechRecognizer.Call("stopListening");
                }
                catch (Exception)
                {
                    // Ignore if recognizer is already idle.
                }
            }
        });
#endif
    }

    private void ApplyRecognizedQuery(string query)
    {
        isListening = false;
        UpdateMicVisualState(false);

        string cleaned = string.IsNullOrWhiteSpace(query) ? string.Empty : query.Trim();
        if (string.IsNullOrEmpty(cleaned))
        {
            ShowFeedback(
                SettingsManager.UseEnglish
                    ? "Didn't catch that. Please tap the mic and try again."
                    : "Suara tidak jelas. Sila tekan mikrofon dan cuba lagi.",
                FeedbackAmber);
            return;
        }

        if (searchInputField != null)
        {
            // Setting .text automatically triggers NavigationUIController.onValueChanged filtering.
            searchInputField.text = cleaned;
        }

        UpdateClearButtonVisibility();
        suggestionsDirty = true;

        ShowFeedback(
            SettingsManager.UseEnglish
                ? $"Searching: \"{cleaned}\""
                : $"Mencari: \"{cleaned}\"",
            FeedbackGreen);
    }

    private void HandleInputChanged(string value)
    {
        UpdateClearButtonVisibility();
        suggestionsDirty = true;
    }

    private void HideSuggestions()
    {
        if (suggestionsPanel != null)
        {
            suggestionsPanel.SetActive(false);
        }
    }

    private void RefreshSuggestionsList()
    {
        if (suggestionsPanel == null || suggestionsContent == null || suggestionRowTemplate == null)
        {
            return;
        }

        string query = searchInputField != null ? searchInputField.text : string.Empty;
        if (string.IsNullOrWhiteSpace(query) || navigationUI == null)
        {
            HideSuggestions();
            return;
        }

        // Clear previously spawned rows
        for (int i = 0; i < spawnedSuggestionRows.Count; i++)
        {
            if (spawnedSuggestionRows[i] != null)
            {
                Destroy(spawnedSuggestionRows[i].gameObject);
            }
        }
        spawnedSuggestionRows.Clear();

        IReadOnlyList<Transform> matches = navigationUI.GetFilteredDestinations();
        int total = matches != null ? matches.Count : 0;

        if (total == 0)
        {
            suggestionsPanel.SetActive(true);
            if (suggestionsFooterText != null)
            {
                suggestionsFooterText.gameObject.SetActive(true);
                suggestionsFooterText.text = SettingsManager.UseEnglish
                    ? $"No locations found for \"{query.Trim()}\"."
                    : $"Tiada lokasi ditemui untuk \"{query.Trim()}\".";
            }
            return;
        }

        int count = Mathf.Min(total, Mathf.Max(1, maxSuggestions));
        for (int i = 0; i < count; i++)
        {
            Transform dest = matches[i];
            if (dest == null) continue;

            string locName = dest.name;
            LocationData details = navigationUI.GetLocationDetailsByName(locName);
            string subtitle = BuildSubtitle(details);

            Button rowBtn = Instantiate(suggestionRowTemplate, suggestionsContent);
            rowBtn.name = $"Suggestion_{i}";
            rowBtn.gameObject.SetActive(true);

            TMP_Text titleLabel = rowBtn.transform.Find("Text_Title")?.GetComponent<TMP_Text>();
            TMP_Text subLabel = rowBtn.transform.Find("Text_Subtitle")?.GetComponent<TMP_Text>();

            if (titleLabel != null)
            {
                titleLabel.text = locName;
            }

            if (subLabel != null)
            {
                subLabel.text = subtitle;
                subLabel.gameObject.SetActive(!string.IsNullOrEmpty(subtitle));
            }

            string capturedName = locName;
            rowBtn.onClick.RemoveAllListeners();
            rowBtn.onClick.AddListener(() => SelectSuggestion(capturedName));

            spawnedSuggestionRows.Add(rowBtn);
        }

        if (suggestionsFooterText != null)
        {
            if (total > count)
            {
                suggestionsFooterText.gameObject.SetActive(true);
                suggestionsFooterText.text = SettingsManager.UseEnglish
                    ? $"Showing {count} of {total} matches"
                    : $"Menunjukkan {count} daripada {total} hasil";
            }
            else
            {
                suggestionsFooterText.gameObject.SetActive(false);
            }
        }

        suggestionsPanel.SetActive(true);
    }

    private void SelectSuggestion(string destinationName)
    {
        if (navigationUI != null)
        {
            navigationUI.SelectDestinationByName(destinationName);
        }

        if (searchInputField != null)
        {
            searchInputField.SetTextWithoutNotify(destinationName);
        }

        HideSuggestions();
        UpdateClearButtonVisibility();

        ShowFeedback(
            SettingsManager.UseEnglish
                ? $"Destination selected: {destinationName}"
                : $"Destinasi dipilih: {destinationName}",
            FeedbackGreen);
    }

    private static string BuildSubtitle(LocationData details)
    {
        if (details == null)
        {
            return string.Empty;
        }

        bool hasBlock = !string.IsNullOrWhiteSpace(details.block);
        bool hasFloor = !string.IsNullOrWhiteSpace(details.floor);

        if (hasBlock && hasFloor)
        {
            return $"{details.block} • {details.floor}";
        }

        return hasBlock ? details.block : (hasFloor ? details.floor : string.Empty);
    }

    private void UpdateClearButtonVisibility()
    {
        if (clearSearchButton == null)
        {
            return;
        }

        bool hasText = searchInputField != null && !string.IsNullOrEmpty(searchInputField.text);
        clearSearchButton.gameObject.SetActive(hasText);
    }

    private void UpdateMicVisualState(bool listening)
    {
        if (voiceButtonBackground != null)
        {
            voiceButtonBackground.color = listening ? ListeningMicBg : IdleMicBg;
        }
    }

    private void ShowFeedback(string message, Color color)
    {
        if (voiceStatusText == null)
        {
            return;
        }

        voiceStatusText.color = color;
        voiceStatusText.text = message;
    }

    private void HandleLanguageChanged(bool useEnglish)
    {
        RefreshLocalizedText();
    }

    public void RefreshLocalizedText()
    {
        if (placeholderText != null)
        {
            placeholderText.text = SettingsManager.UseEnglish
                ? "Search lab, room, surau..."
                : "Cari makmal, bilik, surau...";
        }
    }

    private void EnqueueMainThread(Action action)
    {
        lock (queueLock)
        {
            mainThreadQueue.Enqueue(action);
        }
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private void StartAndroidListening()
    {
        isListening = true;
        UpdateMicVisualState(true);
        ShowFeedback(
            SettingsManager.UseEnglish
                ? "Listening... say a location name"
                : "Mendengar... sebut nama lokasi",
            FeedbackCyan);

        string languageTag = SettingsManager.UseEnglish ? "en-US" : "ms-MY";

        RunOnAndroidUiThread(() =>
        {
            try
            {
                using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (AndroidJavaClass recognizerClass = new AndroidJavaClass("android.speech.SpeechRecognizer"))
                {
                    bool available = recognizerClass.CallStatic<bool>("isRecognitionAvailable", activity);
                    if (!available)
                    {
                        EnqueueMainThread(() =>
                        {
                            isListening = false;
                            UpdateMicVisualState(false);
                            ShowFeedback(
                                SettingsManager.UseEnglish
                                    ? "Voice recognition is unavailable on this device."
                                    : "Pengecaman suara tidak disokong pada peranti ini.",
                                FeedbackAmber);
                        });
                        return;
                    }

                    if (speechRecognizer == null)
                    {
                        speechRecognizer = recognizerClass.CallStatic<AndroidJavaObject>("createSpeechRecognizer", activity);
                        listenerProxy = new SpeechListenerProxy(this);
                        speechRecognizer.Call("setRecognitionListener", listenerProxy);
                    }

                    using (AndroidJavaObject intent = new AndroidJavaObject("android.content.Intent", "android.speech.action.RECOGNIZE_SPEECH"))
                    {
                        intent.Call<AndroidJavaObject>("putExtra", "android.speech.extra.LANGUAGE_MODEL", "free_form");
                        intent.Call<AndroidJavaObject>("putExtra", "android.speech.extra.LANGUAGE", languageTag);
                        intent.Call<AndroidJavaObject>("putExtra", "android.speech.extra.PARTIAL_RESULTS", true);
                        intent.Call<AndroidJavaObject>("putExtra", "android.speech.extra.MAX_RESULTS", 1);
                        speechRecognizer.Call("startListening", intent);
                    }
                }
            }
            catch (Exception ex)
            {
                EnqueueMainThread(() =>
                {
                    isListening = false;
                    UpdateMicVisualState(false);
                    ShowFeedback(
                        SettingsManager.UseEnglish
                            ? "Could not start voice search."
                            : "Tidak dapat memulakan carian suara.",
                        FeedbackAmber);
                    Debug.LogWarning($"[PMJWay VoiceSearch] Failed to start Android SpeechRecognizer: {ex.Message}");
                });
            }
        });
    }

    private void DisposeAndroidRecognizer()
    {
        if (speechRecognizer == null)
        {
            return;
        }

        AndroidJavaObject toDispose = speechRecognizer;
        speechRecognizer = null;
        listenerProxy = null;

        RunOnAndroidUiThread(() =>
        {
            try
            {
                toDispose.Call("destroy");
                toDispose.Dispose();
            }
            catch (Exception)
            {
                // Ignore cleanup exceptions during shutdown.
            }
        });
    }

    private static void RunOnAndroidUiThread(Action action)
    {
        try
        {
            using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            {
                activity.Call("runOnUiThread", new AndroidJavaRunnable(action));
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[PMJWay VoiceSearch] runOnUiThread failed: {ex.Message}");
        }
    }

    private sealed class SpeechListenerProxy : AndroidJavaProxy
    {
        private readonly VoiceSearchController owner;

        public SpeechListenerProxy(VoiceSearchController owner)
            : base("android.speech.RecognitionListener")
        {
            this.owner = owner;
        }

        public void onReadyForSpeech(AndroidJavaObject bundle) { }
        public void onBeginningOfSpeech() { }
        public void onRmsChanged(float rmsdB) { }
        public void onBufferReceived(byte[] buffer) { }
        public void onEndOfSpeech() { }
        public void onEvent(int eventType, AndroidJavaObject bundle) { }

        public void onError(int error)
        {
            owner.EnqueueMainThread(() =>
            {
                owner.isListening = false;
                owner.UpdateMicVisualState(false);
                owner.ShowFeedback(
                    SettingsManager.UseEnglish
                        ? "No speech detected. Tap the mic to try again."
                        : "Tiada suara dikesan. Tekan mikrofon untuk cuba lagi.",
                    FeedbackAmber);
            });
        }

        public void onResults(AndroidJavaObject results)
        {
            string spoken = ExtractTopMatch(results);
            owner.EnqueueMainThread(() => owner.ApplyRecognizedQuery(spoken));
        }

        public void onPartialResults(AndroidJavaObject partialResults)
        {
            string partial = ExtractTopMatch(partialResults);
            if (!string.IsNullOrEmpty(partial))
            {
                owner.EnqueueMainThread(() =>
                    owner.ShowFeedback($"\"{partial}...\"", FeedbackCyan));
            }
        }

        private static string ExtractTopMatch(AndroidJavaObject bundle)
        {
            if (bundle == null) return string.Empty;
            try
            {
                using (AndroidJavaObject matches = bundle.Call<AndroidJavaObject>("getStringArrayList", "results_recognition"))
                {
                    if (matches != null && matches.Call<int>("size") > 0)
                    {
                        return matches.Call<string>("get", 0) ?? string.Empty;
                    }
                }
            }
            catch (Exception)
            {
                // Ignore malformed result bundle.
            }
            return string.Empty;
        }
    }
#else
    private void DisposeAndroidRecognizer() { }
#endif
}
