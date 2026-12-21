using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages PMJWay Dark / Light Material 3 theme switching with PlayerPrefs persistence.
/// Safely recolors registered page backgrounds, cards, input rows, and primary/muted text
/// while preserving brand-colored CTAs, the Amber Timetable card, and the AR Camera HUD.
/// </summary>
public class ThemeManager : MonoBehaviour
{
    private const string PrefUseLightTheme = "PMJWay_UseLightTheme";

    public static bool UseLightTheme { get; private set; }
    public static event Action<bool> OnThemeChanged;

    // Dark Palette
    private static readonly Color DarkBg = new Color32(11, 25, 44, 255);          // #0B192C
    private static readonly Color DarkCard = new Color32(19, 38, 66, 255);        // #132642
    private static readonly Color DarkRow = new Color32(27, 50, 82, 255);         // #1B3252
    private static readonly Color DarkTextPrimary = Color.white;
    private static readonly Color DarkTextMuted = new Color32(148, 163, 184, 255);// #94A3B8

    // Light Palette
    private static readonly Color LightBg = new Color32(241, 245, 249, 255);      // #F1F5F9
    private static readonly Color LightCard = Color.white;                        // #FFFFFF
    private static readonly Color LightRow = new Color32(226, 232, 240, 255);     // #E2E8F0
    private static readonly Color LightTextPrimary = new Color32(11, 25, 44, 255);// #0B192C
    private static readonly Color LightTextMuted = new Color32(71, 85, 105, 255); // #475569
    private static readonly Color DarkAccentCyan = new Color32(0, 229, 255, 255); // #00E5FF
    private static readonly Color LightAccentTeal = new Color32(2, 132, 199, 255);// #0284C7 (high contrast on light bg)

    // Semantic Tokens (shadcn / Material 3 audit)
    public static readonly Color DarkBorder = new Color32(255, 255, 255, 22);     // ~8.5% white hairline
    public static readonly Color LightBorder = new Color32(226, 232, 240, 255);   // #E2E8F0 crisp slate
    public static readonly Color DarkDestructive = new Color32(239, 68, 68, 255); // #EF4444
    public static readonly Color LightDestructive = new Color32(220, 38, 38, 255);// #DC2626
    public static readonly Color DarkSuccess = new Color32(16, 185, 129, 255);    // #10B981
    public static readonly Color LightSuccess = new Color32(5, 150, 105, 255);    // #059669

    public static Color CurrentBorder => UseLightTheme ? LightBorder : DarkBorder;
    public static Color CurrentDestructive => UseLightTheme ? LightDestructive : DarkDestructive;
    public static Color CurrentSuccess => UseLightTheme ? LightSuccess : DarkSuccess;

    [Header("Settings UI Controls (Optional)")]
    public TMP_Text themeStatusLabel;
    public TMP_Text themeToggleButtonLabel;

    [Header("Themed Elements")]
    public List<Image> pageBackgrounds = new List<Image>();
    public List<Image> cardSurfaces = new List<Image>();
    public List<Image> rowSurfaces = new List<Image>();
    public List<Image> borderImages = new List<Image>();
    public List<TMP_Text> primaryTexts = new List<TMP_Text>();
    public List<TMP_Text> mutedTexts = new List<TMP_Text>();
    public List<TMP_Text> accentTexts = new List<TMP_Text>();
    public List<TMP_Text> brandLogoTexts = new List<TMP_Text>();

    private void Awake()
    {
        UseLightTheme = PlayerPrefs.GetInt(PrefUseLightTheme, 0) == 1;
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
        ApplyTheme(UseLightTheme);
    }

    /// <summary>
    /// Hook to the Theme button inside Panel_Settings.
    /// </summary>
    public void ToggleTheme()
    {
        SetLightTheme(!UseLightTheme);
    }

    public void SetLightTheme(bool light)
    {
        UseLightTheme = light;
        PlayerPrefs.SetInt(PrefUseLightTheme, light ? 1 : 0);
        PlayerPrefs.Save();

        ApplyTheme(light);
        OnThemeChanged?.Invoke(light);
    }

    public void ApplyTheme(bool light)
    {
        Color bg = light ? LightBg : DarkBg;
        Color card = light ? LightCard : DarkCard;
        Color row = light ? LightRow : DarkRow;
        Color txtPrimary = light ? LightTextPrimary : DarkTextPrimary;
        Color txtMuted = light ? LightTextMuted : DarkTextMuted;

        SetImageColors(pageBackgrounds, bg);
        SetImageColors(cardSurfaces, card);
        SetImageColors(rowSurfaces, row);
        SetImageColors(borderImages, light ? LightBorder : DarkBorder);
        SetTextColors(primaryTexts, txtPrimary);
        SetTextColors(mutedTexts, txtMuted);
        SetTextColors(accentTexts, light ? LightAccentTeal : DarkAccentCyan);

        string brandRich = light
            ? "<color=#0B192C>PMJ</color><color=#0284C7>Way</color>"
            : "PMJ<color=#00E5FF>Way</color>";

        for (int i = 0; i < brandLogoTexts.Count; i++)
        {
            if (brandLogoTexts[i] != null)
            {
                brandLogoTexts[i].text = brandRich;
            }
        }

        RefreshThemeLabels();
    }

    private void HandleLanguageChanged(bool useEnglish)
    {
        RefreshThemeLabels();
    }

    public void RefreshThemeLabels()
    {
        bool en = SettingsManager.UseEnglish;

        if (themeStatusLabel != null)
        {
            themeStatusLabel.text = en
                ? (UseLightTheme ? "App Theme: Light" : "App Theme: Dark")
                : (UseLightTheme ? "Tema Aplikasi: Cerah" : "Tema Aplikasi: Gelap");
        }

        if (themeToggleButtonLabel != null)
        {
            themeToggleButtonLabel.text = en
                ? (UseLightTheme ? "Dark" : "Light")
                : (UseLightTheme ? "Gelap" : "Cerah");
        }
    }

    private static void SetImageColors(List<Image> list, Color color)
    {
        if (list == null) return;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null) list[i].color = color;
        }
    }

    private static void SetTextColors(List<TMP_Text> list, Color color)
    {
        if (list == null) return;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null) list[i].color = color;
        }
    }
}
