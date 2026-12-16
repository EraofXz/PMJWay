#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-click Unity Editor tool that upgrades PMJWay typography and CanvasScaler
/// to true Material 3 mobile scale (1080px reference width = 3x of 360dp):
///   - Sets CanvasScaler.matchWidthOrHeight = 0 (Width) so tall 20:9 phones don't shrink text
///   - Boosts body, label, title, and button font sizes with Auto-Size safety bounds
///     so text is bold, readable, and never clips.
/// </summary>
public static class TypographyAndScaleUpgrader
{
    private const string BoostedMarkerKey = "PMJWay_FontBoostApplied";

    [MenuItem("PMJWay/UI/Boost Font Sizes & Readability (Mobile Scale)")]
    public static void BoostFontSizes()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "PMJWay Typography Upgrader",
                "Sila hentikan Play Mode dahulu supaya perubahan kekal disimpan.",
                "OK");
            return;
        }

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("PMJWay Typography Upgrader", "Tiada Canvas dijumpai dalam scene ini.", "OK");
            return;
        }

        // 1. Set CanvasScaler to Match Width (0f) so 1080px reference width stays full-size on tall 20:9 phones
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            Undo.RecordObject(scaler, "Set CanvasScaler Match Width");
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0f;
            EditorUtility.SetDirty(scaler);
        }

        // 2. Boost all TMP_Text elements across all PMJWay panels with safe Auto-Size bounds
        string[] panels =
        {
            "Panel_TAC",
            "Panel_MainMenu",
            "Panel_BottomNavBar",
            "Panel_Profile",
            "Panel_AdminPortal",
            "Panel_Navigation",
            "Panel_Arrival"
        };

        int updatedCount = 0;
        foreach (string panelName in panels)
        {
            Transform panel = canvas.transform.Find(panelName);
            if (panel == null) continue;

            TMP_Text[] texts = panel.GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text txt in texts)
            {
                if (txt == null) continue;
                // Skip empty placeholder glyph labels
                if (string.IsNullOrEmpty(txt.text) && txt.name.StartsWith("Text_Icon")) continue;

                Undo.RecordObject(txt, "Boost Mobile Font Size");

                float current = txt.fontSize;
                float targetSize = ComputeMobileTargetSize(txt.name, current);

                txt.fontSize = targetSize;
                txt.enableAutoSizing = true;
                txt.fontSizeMin = Mathf.Max(22f, Mathf.Round(targetSize * 0.68f));
                txt.fontSizeMax = targetSize;

                EditorUtility.SetDirty(txt);
                updatedCount++;
            }
        }

        // 3. Also ensure Dropdown_StartPoint & SearchBar_Container have comfortable height for larger fonts
        Transform mainMenu = canvas.transform.Find("Panel_MainMenu");
        if (mainMenu != null)
        {
            Transform dd = mainMenu.Find("Dropdown_StartPoint");
            if (dd != null)
            {
                RectTransform rt = dd.GetComponent<RectTransform>();
                if (rt != null && rt.sizeDelta.y < 110f)
                {
                    Undo.RecordObject(rt, "Increase Dropdown_StartPoint height");
                    rt.sizeDelta = new Vector2(rt.sizeDelta.x, 110f);
                }
            }

            Transform searchPill = mainMenu.Find("SearchBar_Container/Bar_SearchPill");
            if (searchPill != null)
            {
                LayoutElement le = searchPill.GetComponent<LayoutElement>();
                if (le != null && le.preferredHeight < 112f)
                {
                    Undo.RecordObject(le, "Increase Bar_SearchPill height");
                    le.minHeight = 112f;
                    le.preferredHeight = 112f;
                }
            }
        }

        EditorUtility.SetDirty(canvas.gameObject);
        Debug.Log($"[PMJWay] Mobile Scale applied (Match Width = 0) and {updatedCount} text labels boosted!");
    }

    private static float ComputeMobileTargetSize(string objName, float currentSize)
    {
        // Prevent runaway scaling if clicked twice by capping per-tier targets
        if (objName.Contains("Headline") || objName.Contains("Distance"))
        {
            return Mathf.Clamp(Mathf.Max(currentSize, 58f), 58f, 64f);
        }

        if (objName.Contains("Title") || objName.Contains("BrandLogo") || objName == "Text_Brand")
        {
            return Mathf.Clamp(Mathf.Max(currentSize, 42f), 42f, 56f);
        }

        if (objName.Contains("Eyebrow") || objName.Contains("Label_"))
        {
            return 28f;
        }

        if (objName.Contains("Subtitle") || objName.Contains("Desc") || objName.Contains("Placeholder") ||
            objName.Contains("HeroSub") || objName.Contains("Text_Meta"))
        {
            return Mathf.Clamp(Mathf.Max(currentSize * 1.28f, 30f), 30f, 34f);
        }

        if (objName.Contains("AcceptBtn") || objName.Contains("StartNav") || objName.Contains("Submit"))
        {
            return 38f;
        }

        if (currentSize < 26f)
        {
            return Mathf.Clamp(Mathf.Round(currentSize * 1.32f), 28f, 34f);
        }

        if (currentSize < 34f)
        {
            return Mathf.Clamp(Mathf.Round(currentSize * 1.22f), 32f, 40f);
        }

        return Mathf.Clamp(currentSize, 34f, 64f);
    }
}
#endif
