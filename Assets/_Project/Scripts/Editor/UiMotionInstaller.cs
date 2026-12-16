#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-click Unity Editor tool that attaches Material 3 micro-animations:
///   - UiPanelAnimator (Fade + Soft Scale-In) on all major panels, modals, and HUD cards
///   - UiButtonBounce (Tactile Press Spring) on all interactive Buttons inside Canvas
/// Safe to re-run (idempotent — skips objects that already have the component).
/// </summary>
public static class UiMotionInstaller
{
    [MenuItem("PMJWay/UI/Add Material 3 UI Animations")]
    public static void AddMaterial3Animations()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "PMJWay UI Motion Installer",
                "Sila hentikan Play Mode dahulu supaya perubahan kekal disimpan.",
                "OK");
            return;
        }

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("PMJWay UI Motion Installer", "Tiada Canvas dijumpai dalam scene ini.", "OK");
            return;
        }

        int panelCount = 0;
        int buttonCount = 0;

        // 1. Attach UiPanelAnimator to screens, modals, and floating HUD cards
        string[] animatedPaths =
        {
            "Panel_TAC",
            "Panel_MainMenu",
            "Panel_Profile",
            "Panel_AdminPortal",
            "Panel_Arrival",
            "Panel_MainMenu/Panel_Settings",
            "Panel_MainMenu/Panel_TimetableModal",
            "Panel_MainMenu/SearchBar_Container/Panel_SearchSuggestions",
            "Panel_Navigation/Card_TopInstruction",
            "Panel_Navigation/Card_BottomHud"
        };

        foreach (string path in animatedPaths)
        {
            Transform tf = canvas.transform.Find(path);
            if (tf == null) continue;

            UiPanelAnimator anim = tf.GetComponent<UiPanelAnimator>();
            if (anim == null)
            {
                anim = Undo.AddComponent<UiPanelAnimator>(tf.gameObject);
                // Slightly crisper pop-in for floating cards & suggestions
                if (path.Contains("Suggestions") || path.Contains("Card_"))
                {
                    anim.duration = 0.18f;
                    anim.startScale = 0.94f;
                }
                else
                {
                    anim.duration = 0.22f;
                    anim.startScale = 0.97f;
                }
                EditorUtility.SetDirty(tf.gameObject);
                panelCount++;
            }
        }

        // 2. Attach UiButtonBounce to every interactive Button under Canvas (including inactive panels)
        Button[] allButtons = canvas.GetComponentsInChildren<Button>(true);
        foreach (Button btn in allButtons)
        {
            if (btn == null) continue;
            if (btn.GetComponent<UiButtonBounce>() != null) continue;

            UiButtonBounce bounce = Undo.AddComponent<UiButtonBounce>(btn.gameObject);
            // Make card buttons bounce slightly gentler than small pills
            RectTransform rt = btn.GetComponent<RectTransform>();
            if (rt != null && rt.rect.width > 400f)
            {
                bounce.pressedScale = 0.97f;
            }
            else
            {
                bounce.pressedScale = 0.94f;
            }

            EditorUtility.SetDirty(btn.gameObject);
            buttonCount++;
        }

        EditorUtility.SetDirty(canvas.gameObject);
        Debug.Log($"[PMJWay] Material 3 UI Animations installed: {panelCount} panels/cards + {buttonCount} buttons.");
    }
}
#endif
