using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// Speaks navigation turn-by-turn and arrival announcements using Android's built-in
/// TextToSpeech engine (zero third-party plugins required), with Console logging in Unity Editor.
/// Automatically respects SettingsManager.VoiceEnabled and SettingsManager.UseEnglish.
/// </summary>
public class VoiceGuidanceManager : MonoBehaviour
{
    [Header("Speech Settings")]
    [Tooltip("Minimum seconds between automatic announcements (prevents rapid repetition).")]
    public float minSecondsBetweenAnnouncements = 4.0f;

    [Tooltip("Speech rate multiplier (1.0 = normal speed).")]
    [Range(0.5f, 1.5f)]
    public float speechRate = 1.0f;

    private string lastSpokenText = string.Empty;
    private float lastSpeakTime = -999f;

#if UNITY_ANDROID && !UNITY_EDITOR
    private AndroidJavaObject tts;
    private bool isTtsReady;

    private class TtsInitListener : AndroidJavaProxy
    {
        private readonly VoiceGuidanceManager owner;

        public TtsInitListener(VoiceGuidanceManager owner)
            : base("android.speech.tts.TextToSpeech$OnInitListener")
        {
            this.owner = owner;
        }

        public void onInit(int status)
        {
            // TextToSpeech.SUCCESS == 0
            if (status == 0)
            {
                owner.OnAndroidTtsInitialized();
            }
            else
            {
                Debug.LogWarning($"[PMJWay Voice TTS] Android TTS init failed with status {status}.");
            }
        }
    }
#endif

    private void OnEnable()
    {
        SettingsManager.OnVoiceSettingChanged += HandleVoiceSettingChanged;
        SettingsManager.OnLanguageChanged += HandleLanguageChanged;
    }

    private void OnDisable()
    {
        SettingsManager.OnVoiceSettingChanged -= HandleVoiceSettingChanged;
        SettingsManager.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void Start()
    {
        InitializeTts();
    }

    private void OnDestroy()
    {
        ShutdownTts();
    }

    /// <summary>
    /// Speaks a navigation instruction if Voice Guidance is enabled in SettingsManager.
    /// Set force=true for important announcements like navigation start or arrival.
    /// </summary>
    public void Speak(string rawText, bool force = false)
    {
        if (!SettingsManager.VoiceEnabled) return;
        if (string.IsNullOrWhiteSpace(rawText)) return;

        // Strip TMP rich-text tags like <b>...</b> before speaking
        string cleanText = Regex.Replace(rawText, "<.*?>", string.Empty).Trim();
        if (string.IsNullOrEmpty(cleanText)) return;

        if (!force)
        {
            if (cleanText == lastSpokenText) return;
            if (Time.unscaledTime - lastSpeakTime < minSecondsBetweenAnnouncements) return;
        }

        lastSpokenText = cleanText;
        lastSpeakTime = Time.unscaledTime;

#if UNITY_ANDROID && !UNITY_EDITOR
        if (isTtsReady && tts != null)
        {
            // TextToSpeech.QUEUE_FLUSH == 0 (interrupts older instruction with the newest one)
            string utteranceId = $"pmjway_{Time.frameCount}";
            tts.Call<int>("speak", cleanText, 0, null, utteranceId);
        }
#else
        string lang = SettingsManager.UseEnglish ? "EN" : "BM";
        Debug.Log($"[PMJWay Voice TTS] ({lang}): {cleanText}");
#endif
    }

    /// <summary>
    /// Immediately stops any ongoing voice announcement and resets deduplication state.
    /// </summary>
    public void StopSpeaking()
    {
        lastSpokenText = string.Empty;

#if UNITY_ANDROID && !UNITY_EDITOR
        if (isTtsReady && tts != null)
        {
            tts.Call<int>("stop");
        }
#endif
    }

    private void HandleVoiceSettingChanged(bool enabled)
    {
        if (!enabled)
        {
            StopSpeaking();
        }
    }

    private void HandleLanguageChanged(bool useEnglish)
    {
        lastSpokenText = string.Empty;
        ApplyTtsLocale(useEnglish);
    }

    private void InitializeTts()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            {
                tts = new AndroidJavaObject("android.speech.tts.TextToSpeech", activity, new TtsInitListener(this));
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[PMJWay Voice TTS] Failed to create Android TextToSpeech: {ex.Message}");
        }
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private void OnAndroidTtsInitialized()
    {
        isTtsReady = true;
        if (tts != null)
        {
            tts.Call<int>("setSpeechRate", speechRate);
        }
        ApplyTtsLocale(SettingsManager.UseEnglish);
    }
#endif

    private void ApplyTtsLocale(bool useEnglish)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!isTtsReady || tts == null) return;

        try
        {
            string langCode = useEnglish ? "en" : "ms";
            string countryCode = useEnglish ? "US" : "MY";

            using (AndroidJavaObject locale = new AndroidJavaObject("java.util.Locale", langCode, countryCode))
            {
                int result = tts.Call<int>("setLanguage", locale);
                // LANG_MISSING_DATA (-1) or LANG_NOT_SUPPORTED (-2) -> fallback to English US
                if (result < 0 && !useEnglish)
                {
                    using (AndroidJavaObject fallbackLocale = new AndroidJavaObject("java.util.Locale", "en", "US"))
                    {
                        tts.Call<int>("setLanguage", fallbackLocale);
                    }
                }
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[PMJWay Voice TTS] Failed to set locale: {ex.Message}");
        }
#endif
    }

    private void ShutdownTts()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (tts != null)
        {
            try
            {
                tts.Call<int>("stop");
                tts.Call("shutdown");
                tts.Dispose();
            }
            catch (System.Exception)
            {
                // Ignore cleanup errors on app exit
            }
            tts = null;
            isTtsReady = false;
        }
#endif
    }
}
