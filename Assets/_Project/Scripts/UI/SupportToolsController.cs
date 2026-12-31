using System;
using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

/// <summary>
/// Manages the Profile page's two new user support tools:
/// 1. AR Calibration Guide modal (step-by-step instructions to lock ARCore quickly)
/// 2. Report Problem modal (submits technical issue reports straight to Firebase RTDB /reports,
///    with offline PlayerPrefs fallback queue).
/// </summary>
public class SupportToolsController : MonoBehaviour
{
    private const string PrefPendingReportsKey = "PMJWay_PendingReports_v1";

    [Serializable]
    private class IssueReportPayload
    {
        public string category;
        public string description;
        public string contact;
        public string appVersion;
        public string deviceModel;
        public string timestamp;
    }

    [Header("Firebase Configuration")]
    public string databaseUrl = "https://pmjway-5cdb1-default-rtdb.asia-southeast1.firebasedatabase.app";

    [Header("Profile Entry Buttons")]
    public Button openCalibrationButton;
    public Button openReportButton;

    [Header("AR Calibration Guide Modal")]
    public GameObject calibrationModal;
    public Button closeCalibrationButton;
    public TMP_Text calibrationTitleText;
    public TMP_Text calibrationBodyText;

    [Header("Report Problem Modal")]
    public GameObject reportModal;
    public Button closeReportButton;
    public TMP_Dropdown categoryDropdown;
    public TMP_InputField descriptionInput;
    public TMP_InputField contactInput;
    public Button submitReportButton;
    public TMP_Text reportStatusText;
    public TMP_Text reportTitleText;

    private bool isSubmitting;

    // Theme Palette (matches ThemeManager.cs)
    private static readonly Color DarkCard = new Color32(19, 38, 66, 255);
    private static readonly Color DarkRow = new Color32(27, 50, 82, 255);
    private static readonly Color DarkBorder = new Color32(255, 255, 255, 28);
    private static readonly Color DarkText = Color.white;
    private static readonly Color DarkMuted = new Color32(148, 163, 184, 255);

    private static readonly Color LightCard = Color.white;
    private static readonly Color LightRow = new Color32(226, 232, 240, 255);
    private static readonly Color LightBorder = new Color32(15, 23, 42, 24);
    private static readonly Color LightText = new Color32(11, 25, 44, 255);
    private static readonly Color LightMuted = new Color32(71, 85, 105, 255);

    private void Start()
    {
        if (openCalibrationButton != null)
        {
            openCalibrationButton.onClick.RemoveListener(OpenCalibrationGuide);
            openCalibrationButton.onClick.AddListener(OpenCalibrationGuide);
        }
        if (closeCalibrationButton != null)
        {
            closeCalibrationButton.onClick.RemoveListener(CloseCalibrationGuide);
            closeCalibrationButton.onClick.AddListener(CloseCalibrationGuide);
        }
        if (openReportButton != null)
        {
            openReportButton.onClick.RemoveListener(OpenReportModal);
            openReportButton.onClick.AddListener(OpenReportModal);
        }
        if (closeReportButton != null)
        {
            closeReportButton.onClick.RemoveListener(CloseReportModal);
            closeReportButton.onClick.AddListener(CloseReportModal);
        }
        if (submitReportButton != null)
        {
            submitReportButton.onClick.RemoveListener(SubmitReport);
            submitReportButton.onClick.AddListener(SubmitReport);
        }

        if (calibrationModal != null) calibrationModal.SetActive(false);
        if (reportModal != null) reportModal.SetActive(false);

        RefreshLocalizedText();
        ApplyModalTheme(ThemeManager.UseLightTheme);
    }

    private void OnEnable()
    {
        SettingsManager.OnLanguageChanged -= HandleLanguageChanged;
        SettingsManager.OnLanguageChanged += HandleLanguageChanged;
        ThemeManager.OnThemeChanged -= HandleThemeChanged;
        ThemeManager.OnThemeChanged += HandleThemeChanged;
    }

    private void OnDisable()
    {
        SettingsManager.OnLanguageChanged -= HandleLanguageChanged;
        ThemeManager.OnThemeChanged -= HandleThemeChanged;
    }

    private void HandleThemeChanged(bool isLight)
    {
        ApplyModalTheme(isLight);
    }

    private void HandleLanguageChanged(bool en)
    {
        RefreshLocalizedText();
    }

    public void RefreshLocalizedText()
    {
        bool en = SettingsManager.UseEnglish;

        if (calibrationTitleText != null)
            calibrationTitleText.text = en ? "AR Calibration Guide" : "Panduan Kalibrasi AR";

        if (calibrationBodyText != null)
        {
            calibrationBodyText.text = en
                ? "1. Stand in a bright area with clear floor texture.\n\n" +
                  "2. Point your phone gently downward at the walkway.\n\n" +
                  "3. Move slowly side to side until ARCore locks onto the floor.\n\n" +
                  "4. Follow the rotating compass pill if arrows are out of view.\n\n" +
                  "5. Tap Reset AR anytime if the route drifts off the walkway."
                : "1. Berdiri di kawasan cerah dengan permukaan lantai bercorak.\n\n" +
                  "2. Halakan kamera perlahan ke arah laluan pejalan kaki.\n\n" +
                  "3. Gerakkan telefon perlahan ke kiri dan kanan sehingga ARCore mengunci lantai.\n\n" +
                  "4. Ikut anak panah kompas berputar jika laluan berada di luar skrin.\n\n" +
                  "5. Tekan Reset AR bila-bila masa jika laluan kelihatan lari.";
        }

        if (reportTitleText != null)
            reportTitleText.text = en ? "Report a Problem" : "Lapor Masalah";

        SetButtonLabel(closeCalibrationButton, en ? "Close" : "Tutup");
        SetButtonLabel(closeReportButton, en ? "Close" : "Tutup");
        SetButtonLabel(submitReportButton, en ? "SUBMIT REPORT" : "HANTAR LAPORAN");

        if (descriptionInput != null && descriptionInput.placeholder is TMP_Text dPh)
        {
            dPh.text = en
                ? "Describe the issue (e.g. mic not working / AR drifted)..."
                : "Terangkan masalah (cth: mic tak keluar / AR lari)...";
        }
        if (contactInput != null && contactInput.placeholder is TMP_Text cPh)
        {
            cPh.text = en ? "Name / Email (optional)" : "Nama / Emel (pilihan)";
        }

        if (categoryDropdown != null)
        {
            int cur = categoryDropdown.value;
            categoryDropdown.ClearOptions();
            categoryDropdown.AddOptions(en
                ? new System.Collections.Generic.List<string> { "AR Tracking", "Voice Search", "Timetable", "Wrong Coordinates", "UI / Performance" }
                : new System.Collections.Generic.List<string> { "Penjejakan AR", "Carian Suara", "Jadual Kelas", "Koordinat Salah", "UI / Prestasi" });
            categoryDropdown.SetValueWithoutNotify(Mathf.Clamp(cur, 0, 4));
            categoryDropdown.RefreshShownValue();
        }
    }

    public void OpenCalibrationGuide()
    {
        RefreshLocalizedText();
        ApplyModalTheme(ThemeManager.UseLightTheme);
        if (calibrationModal != null)
        {
            calibrationModal.SetActive(true);
            calibrationModal.transform.SetAsLastSibling();
        }
    }

    public void CloseCalibrationGuide()
    {
        if (calibrationModal != null) calibrationModal.SetActive(false);
    }

    public void OpenReportModal()
    {
        RefreshLocalizedText();
        ApplyModalTheme(ThemeManager.UseLightTheme);
        if (reportStatusText != null) reportStatusText.text = string.Empty;
        if (reportModal != null)
        {
            reportModal.SetActive(true);
            reportModal.transform.SetAsLastSibling();
        }
    }

    public void ApplyModalTheme(bool light)
    {
        Color card = light ? LightCard : DarkCard;
        Color row = light ? LightRow : DarkRow;
        Color border = light ? LightBorder : DarkBorder;
        Color txt = light ? LightText : DarkText;
        Color muted = light ? LightMuted : DarkMuted;

        StyleModalShell(calibrationModal, card, border, row, txt);
        StyleModalShell(reportModal, card, border, row, txt);

        if (calibrationTitleText != null) calibrationTitleText.color = txt;
        if (calibrationBodyText != null) calibrationBodyText.color = txt;
        if (reportTitleText != null) reportTitleText.color = txt;

        StyleInput(descriptionInput, row, txt, muted);
        StyleInput(contactInput, row, txt, muted);

        if (categoryDropdown != null)
        {
            Image ddImg = categoryDropdown.GetComponent<Image>();
            if (ddImg != null) ddImg.color = row;
            if (categoryDropdown.captionText != null) categoryDropdown.captionText.color = txt;
            if (categoryDropdown.template != null)
            {
                Image tplImg = categoryDropdown.template.GetComponent<Image>();
                if (tplImg != null) tplImg.color = card;
            }
            if (categoryDropdown.itemText != null) categoryDropdown.itemText.color = txt;
        }
    }

    private static void StyleModalShell(GameObject modal, Color card, Color border, Color row, Color txt)
    {
        if (modal == null) return;
        Transform cardTr = modal.transform.Find("Card");
        if (cardTr == null) return;

        Image cImg = cardTr.GetComponent<Image>();
        if (cImg != null) cImg.color = card;

        Image bImg = cardTr.Find("Border")?.GetComponent<Image>();
        if (bImg != null) bImg.color = border;

        Transform closeBtn = cardTr.Find("Header/Btn_Close");
        if (closeBtn != null)
        {
            Image clImg = closeBtn.GetComponent<Image>();
            if (clImg != null) clImg.color = row;
            TMP_Text clTxt = closeBtn.Find("Label")?.GetComponent<TMP_Text>();
            if (clTxt != null) clTxt.color = txt;
        }
    }

    private static void StyleInput(TMP_InputField field, Color row, Color txt, Color muted)
    {
        if (field == null) return;
        Image bg = field.GetComponent<Image>();
        if (bg != null) bg.color = row;
        if (field.textComponent != null) field.textComponent.color = txt;
        if (field.placeholder is TMP_Text ph) ph.color = muted;
    }

    private static void SetButtonLabel(Button btn, string text)
    {
        if (btn == null) return;
        TMP_Text lbl = btn.GetComponentInChildren<TMP_Text>(true);
        if (lbl != null) lbl.text = text;
    }

    public void CloseReportModal()
    {
        if (reportModal != null) reportModal.SetActive(false);
    }

    public void SubmitReport()
    {
        if (isSubmitting) return;
        bool en = SettingsManager.UseEnglish;

        string desc = descriptionInput != null ? descriptionInput.text.Trim() : string.Empty;
        if (string.IsNullOrEmpty(desc))
        {
            SetReportStatus(
                en ? "Please describe the issue first." : "Sila terangkan masalah terlebih dahulu.",
                new Color32(245, 158, 11, 255));
            return;
        }

        string category = (categoryDropdown != null && categoryDropdown.options.Count > 0)
            ? categoryDropdown.options[categoryDropdown.value].text
            : "General";
        string contact = contactInput != null ? contactInput.text.Trim() : string.Empty;

        IssueReportPayload payload = new IssueReportPayload
        {
            category = category,
            description = desc,
            contact = contact,
            appVersion = Application.version,
            deviceModel = SystemInfo.deviceModel,
            timestamp = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss 'UTC'")
        };

        StartCoroutine(SendReportRoutine(payload));
    }

    private IEnumerator SendReportRoutine(IssueReportPayload payload)
    {
        isSubmitting = true;
        bool en = SettingsManager.UseEnglish;
        SetReportStatus(en ? "Sending report..." : "Menghantar laporan...", new Color32(0, 229, 255, 255));

        string json = JsonUtility.ToJson(payload);
        string url = $"{databaseUrl.TrimEnd('/')}/reports.json";

        using (UnityWebRequest req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
            req.uploadHandler = new UploadHandlerRaw(bodyRaw);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.timeout = 8;

            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                if (descriptionInput != null) descriptionInput.text = string.Empty;
                SetReportStatus(
                    en ? "Thank you! Report sent to PMJWay team." : "Terima kasih! Laporan dihantar ke pasukan PMJWay.",
                    new Color32(16, 185, 129, 255));
            }
            else
            {
                // Save locally so user never loses their feedback offline
                string existing = PlayerPrefs.GetString(PrefPendingReportsKey, string.Empty);
                PlayerPrefs.SetString(PrefPendingReportsKey, string.IsNullOrEmpty(existing) ? json : existing + "\n" + json);
                PlayerPrefs.Save();

                SetReportStatus(
                    en ? "Offline — report saved locally on device." : "Tiada internet — laporan disimpan secara lokal.",
                    new Color32(245, 158, 11, 255));
            }
        }

        isSubmitting = false;
    }

    private void SetReportStatus(string msg, Color col)
    {
        if (reportStatusText == null) return;
        reportStatusText.color = col;
        reportStatusText.text = msg;
    }
}
