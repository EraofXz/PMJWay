using System;
using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

/// <summary>
/// Controls the Arrival & 5-Star Route Accuracy Rating screen (Figure 15 in PMJWay proposal)
/// and submits UAT feedback entries directly to Firebase Realtime Database (/feedback.json).
/// </summary>
public class ArrivalFeedbackController : MonoBehaviour
{
    [Serializable]
    private class RouteFeedbackData
    {
        public string startAnchor;
        public string destination;
        public int rating;
        public string timestampUtc;
        public string appVersion;
    }

    [Header("Firebase Settings")]
    [Tooltip("Your Firebase Realtime Database URL (no trailing slash).")]
    public string databaseUrl = "https://pmjway-5cdb1-default-rtdb.asia-southeast1.firebasedatabase.app";

    [Tooltip("Database node where student route ratings are saved (e.g. 'feedback').")]
    public string feedbackNode = "feedback";

    [Header("Navigation Reference")]
    public NavigationUIController navigationUI;

    [Header("UI Elements (Optional)")]
    [Tooltip("Drag your Panel_Arrival GameObject here.")]
    public GameObject arrivalPanel;

    [Tooltip("Shows 'Anda Telah Tiba!' / 'You Have Arrived!'.")]
    public TMP_Text titleText;

    [Tooltip("Shows the arrived destination name (e.g., 'MakmalFHY1').")]
    public TMP_Text destinationNameText;

    [Tooltip("Shows rating prompt and submission confirmation.")]
    public TMP_Text promptStatusText;

    [Tooltip("Assign the 5 Star Image components in order (Star 1 to Star 5).")]
    public Image[] starImages;

    [Tooltip("Optional Submit button (disabled after submitting to prevent duplicate entries).")]
    public Button submitButton;

    [Tooltip("Optional TMP_Text inside Btn_SubmitFeedback for BM/EN translation.")]
    public TMP_Text submitButtonLabel;

    [Tooltip("Optional TMP_Text inside Btn_BackHome for BM/EN translation.")]
    public TMP_Text backHomeButtonLabel;

    [Header("Star Colors")]
    public Color activeStarColor = new Color(0.96f, 0.62f, 0.04f, 1f);   // PMJWay Amber (#F59E0B)
    public Color inactiveStarColor = new Color(0.35f, 0.42f, 0.52f, 1f); // Muted Slate

    private int selectedRating = 5;
    private string currentStartName = string.Empty;
    private string currentDestinationName = string.Empty;
    private bool isSubmitting;
    private bool hasSubmitted;

    private void Start()
    {
        if (navigationUI == null)
        {
            navigationUI = FindFirstObjectByType<NavigationUIController>();
        }

        if (arrivalPanel != null)
        {
            arrivalPanel.SetActive(false);
        }

        UpdateStarVisuals();
    }

    /// <summary>
    /// Displays the Arrival screen for the given route. Called automatically by NavigationUIController.
    /// </summary>
    public void ShowArrival(string destinationName, string startAnchorName)
    {
        currentDestinationName = string.IsNullOrWhiteSpace(destinationName) ? "Destinasi" : destinationName;
        currentStartName = string.IsNullOrWhiteSpace(startAnchorName) ? "Unknown" : startAnchorName;
        selectedRating = 5;
        hasSubmitted = false;
        isSubmitting = false;

        if (submitButton != null)
        {
            submitButton.interactable = true;
        }

        bool en = SettingsManager.UseEnglish;

        if (titleText != null)
        {
            titleText.text = en ? "You Have Arrived!" : "Anda Telah Tiba!";
        }

        if (destinationNameText != null)
        {
            destinationNameText.text = currentDestinationName;
        }

        if (promptStatusText != null)
        {
            promptStatusText.text = en
                ? "How accurate was this route?"
                : "Bagaimana ketepatan laluan ini?";
        }

        if (submitButtonLabel != null)
        {
            submitButtonLabel.text = en ? "SUBMIT FEEDBACK" : "HANTAR MAKLUM BALAS";
        }

        if (backHomeButtonLabel != null)
        {
            backHomeButtonLabel.text = en ? "BACK TO MAIN MENU" : "KEMBALI KE LAMAN UTAMA";
        }

        UpdateStarVisuals();

        if (arrivalPanel != null)
        {
            arrivalPanel.SetActive(true);
        }
    }

    /// <summary>
    /// Hides the Arrival panel without changing navigation state.
    /// </summary>
    public void HideArrival()
    {
        if (arrivalPanel != null)
        {
            arrivalPanel.SetActive(false);
        }
    }

    /// <summary>
    /// Hook to each of the 5 star buttons with parameter 1, 2, 3, 4, or 5.
    /// </summary>
    public void SelectRating(int stars)
    {
        selectedRating = Mathf.Clamp(stars, 1, 5);
        UpdateStarVisuals();
    }

    /// <summary>
    /// Hook to the 'HANTAR MAKLUM BALAS' button.
    /// </summary>
    public void SubmitFeedback()
    {
        if (isSubmitting || hasSubmitted) return;
        StartCoroutine(SubmitFeedbackRoutine());
    }

    /// <summary>
    /// Hook to the 'KEMBALI KE LAMAN UTAMA' button.
    /// </summary>
    public void ReturnToMainMenu()
    {
        HideArrival();
        if (navigationUI != null)
        {
            navigationUI.StopNavigation();
        }
    }

    private void UpdateStarVisuals()
    {
        if (starImages == null) return;

        for (int i = 0; i < starImages.Length; i++)
        {
            if (starImages[i] != null)
            {
                starImages[i].color = (i < selectedRating) ? activeStarColor : inactiveStarColor;
            }
        }
    }

    private IEnumerator SubmitFeedbackRoutine()
    {
        isSubmitting = true;
        bool en = SettingsManager.UseEnglish;

        if (submitButton != null)
        {
            submitButton.interactable = false;
        }

        if (promptStatusText != null)
        {
            promptStatusText.text = en ? "Sending feedback..." : "Menghantar maklum balas...";
        }

        RouteFeedbackData payload = new RouteFeedbackData
        {
            startAnchor = currentStartName,
            destination = currentDestinationName,
            rating = selectedRating,
            timestampUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            appVersion = Application.version
        };

        string json = JsonUtility.ToJson(payload);
        string url = $"{databaseUrl.TrimEnd('/')}/{feedbackNode.Trim('/')}.json";

        using (UnityWebRequest request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            isSubmitting = false;

            if (request.result == UnityWebRequest.Result.Success)
            {
                hasSubmitted = true;
                if (promptStatusText != null)
                {
                    promptStatusText.text = en
                        ? $"Thank you! Rated {selectedRating}/5 stars."
                        : $"Terima kasih! Penilaian {selectedRating}/5 bintang disimpan.";
                }
            }
            else
            {
                Debug.LogWarning($"[PMJWay Feedback] Failed to submit: {request.error}");
                if (submitButton != null)
                {
                    submitButton.interactable = true;
                }
                if (promptStatusText != null)
                {
                    promptStatusText.text = en
                        ? "Failed to send feedback. Please try again."
                        : "Gagal menghantar maklum balas. Sila cuba lagi.";
                }
            }
        }
    }
}
