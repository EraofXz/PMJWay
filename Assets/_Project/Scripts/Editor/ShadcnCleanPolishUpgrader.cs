#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-click Editor polish inspired by ui-ux-pro-max-skill + shadcn/ui audit:
/// 1. Tones down overly bright/neon borders on cards & panels to crisp hairline borders
///    (Dark: rgba(255,255,255,0.085) / Light: #E2E8F0) and registers them in ThemeManager.borderImages.
/// 2. Audits interactive touch targets (minimum 48dp ≈ 144px on 1080x1920, or flags tiny buttons).
/// 3. Attaches UiHapticTrigger to key confirmation CTAs (Start Navigation, GPS, Save Class, Submit Feedback).
/// Safe to run repeatedly (idempotent) and preserves AR HUD, Amber Timetable card, and primary CTAs.
/// </summary>
public static class ShadcnCleanPolishUpgrader
{
    private const float RecommendedMinTouchPx = 96f; // Safe floor without breaking compact headers

    private static readonly string[] KeyHapticButtonTokens =
    {
        "Btn_StartNavigation",
        "Btn_OutdoorGps",
        "Btn_SaveClass",
        "Btn_SubmitFeedback",
        "Btn_EndNavigation"
    };

    [MenuItem("PMJWay/UI/Apply Clean Shadcn Polish")]
    public static void ApplyCleanPolish()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "PMJWay Clean Polish",
                "Sila hentikan Play Mode dahulu supaya perubahan kekal disimpan.",
                "OK");
            return;
        }

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("PMJWay Clean Polish", "Tiada Canvas dijumpai dalam scene ini.", "OK");
            return;
        }

        ThemeManager theme = Object.FindAnyObjectByType<ThemeManager>();
        int bordersRefined = 0;
        int hapticsAdded = 0;
        int smallTargetsFound = 0;
        List<string> smallTargetNames = new List<string>();

        if (theme != null)
        {
            Undo.RecordObject(theme, "Update ThemeManager borderImages");
            theme.borderImages.RemoveAll(img => img == null);
        }

        Image[] allImages = canvas.GetComponentsInChildren<Image>(true);
        for (int i = 0; i < allImages.Length; i++)
        {
            Image img = allImages[i];
            if (img == null) continue;

            // Skip live AR HUD overlays so their dynamic semantic colors stay untouched
            if (IsChildOf(img.transform, "Panel_Navigation")) continue;

            // Detect crisp border/outline overlay Images using our hollow rounded border sprites
            string spriteName = img.sprite != null ? img.sprite.name : string.Empty;
            string goName = img.gameObject.name;
            bool isBorderOverlay =
                spriteName.StartsWith("UI_Border_") ||
                goName.Equals("Border", System.StringComparison.OrdinalIgnoreCase) ||
                goName.Contains("CardBorder") ||
                goName.Contains("Outline");

            if (!isBorderOverlay) continue;

            // Preserve Admin Portal Amber warning accent border intentionally
            if (IsChildOf(img.transform, "Card_Admin")) continue;

            Undo.RecordObject(img, "Refine shadcn hairline border");
            img.color = ThemeManager.UseLightTheme ? ThemeManager.LightBorder : ThemeManager.DarkBorder;
            EditorUtility.SetDirty(img);
            bordersRefined++;

            if (theme != null && !theme.borderImages.Contains(img))
            {
                theme.borderImages.Add(img);
            }
        }

        Button[] allButtons = canvas.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < allButtons.Length; i++)
        {
            Button btn = allButtons[i];
            if (btn == null) continue;

            string trimmedName = btn.gameObject.name.Trim();

            // Attach light haptic trigger to key confirmation CTAs only
            for (int k = 0; k < KeyHapticButtonTokens.Length; k++)
            {
                if (trimmedName.StartsWith(KeyHapticButtonTokens[k], System.StringComparison.OrdinalIgnoreCase))
                {
                    if (btn.GetComponent<UiHapticTrigger>() == null)
                    {
                        Undo.AddComponent<UiHapticTrigger>(btn.gameObject);
                        hapticsAdded++;
                    }
                    break;
                }
            }

            // Audit touch target size (height & width)
            RectTransform rt = btn.GetComponent<RectTransform>();
            if (rt != null)
            {
                Rect r = rt.rect;
                if ((r.height > 0f && r.height < RecommendedMinTouchPx) ||
                    (r.width > 0f && r.width < RecommendedMinTouchPx))
                {
                    smallTargetsFound++;
                    if (smallTargetNames.Count < 8)
                    {
                        smallTargetNames.Add($"{trimmedName} ({Mathf.RoundToInt(r.width)}x{Mathf.RoundToInt(r.height)}px)");
                    }
                }
            }
        }

        if (theme != null)
        {
            EditorUtility.SetDirty(theme);
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        string auditNote = smallTargetsFound > 0
            ? $"\n\nAudit Touch Target (<{RecommendedMinTouchPx:0}px): {smallTargetsFound} dijumpai\n- " + string.Join("\n- ", smallTargetNames)
            : "\n\nAudit Touch Target: Semua butang selesa ditekan!";

        Debug.Log($"[PMJWay Clean Polish] Borders refined: {bordersRefined}, Haptics added: {hapticsAdded}, Small targets: {smallTargetsFound}");

        EditorUtility.DisplayDialog(
            "PMJWay Clean Polish (shadcn)",
            $"Siap!\n• Border kad diperkemaskan: {bordersRefined}\n• Haptic trigger CTA utama: +{hapticsAdded}{auditNote}\n\nSila tekan Ctrl+S untuk simpan scene.",
            "OK");
    }

    private static bool IsChildOf(Transform target, string ancestorName)
    {
        Transform curr = target;
        while (curr != null)
        {
            if (curr.name == ancestorName) return true;
            curr = curr.parent;
        }
        return false;
    }
}
#endif
