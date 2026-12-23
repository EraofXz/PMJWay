#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-click rebuild + reflow of the Bento Main Menu inside a smooth vertical ScrollRect
/// (Scroll_MainMenu) so typography, chips, cards, and Bento tiles stay large and user-friendly
/// on every Android screen size without clipping behind Panel_BottomNavBar.
/// Floating modals (Panel_TimetableModal, Panel_Settings) stay pinned outside the scroll view.
/// </summary>
public static class MainMenuBentoLayoutReflow
{
    private const float Dp4 = 12f;
    private const float Dp12 = 36f;
    private const float Dp16 = 48f;
    private const float Dp20 = 60f;
    private const float Dp24 = 72f;

    // Section heights (1080px reference width, 1dp = 3px)
    private const float TopBarH = 112f;
    private const float HeroH = 156f;
    private const float LabelH = 34f;
    private const float PillH = 120f;
    private const float ExploreH = 386f;
    private const float TimetableH = 384f;
    private const float BentoH = 292f;
    private const float CtaH = 136f;
    private const float BottomNavClearance = 256f;

    private static readonly string[] ScrollableSectionNames =
    {
        "TopBar_Header",
        "Hero_Welcome",
        "Hero_AnimatedPin",
        "Label_LokasiMula",
        "Dropdown_StartPoint",
        "Btn_ScanLocation",
        "Label_NakKeMana",
        "SearchBar_Container",
        "Section_DepartmentExplore",
        "Card_TodaysTimetable",
        "Section_BentoSummary",
        "Btn_StartNavigation"
    };

    [MenuItem("PMJWay/UI/Rebuild Main Menu (Bento Layout) - All in One")]
    public static void RebuildAll()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("PMJWay Bento Main Menu", "Sila hentikan Play Mode dahulu.", "OK");
            return;
        }

        DepartmentExploreCreator.Build(false);
        BentoSummaryCreator.Build(false);
        float bottom = Reflow();

        EditorUtility.DisplayDialog(
            "PMJWay Bento Main Menu",
            $"Siap! Main Menu kini boleh scroll & semua teks/kad dibesarkan untuk telefon.\nTinggi kandungan: {Mathf.Abs(bottom):0}px (+{BottomNavClearance:0}px ruang navbar).\n\nSila tekan Ctrl+S untuk simpan scene.",
            "OK");
    }

    [MenuItem("PMJWay/UI/Reflow Main Menu Spacing Only")]
    public static void ReflowOnly()
    {
        if (EditorApplication.isPlaying) return;
        float bottom = Reflow();
        Debug.Log($"[PMJWay] Main Menu reflowed (scrollable). Content bottom y = {bottom:0}px");
    }

    private static float Reflow()
    {
        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null) return 0f;
        Transform mainMenu = canvas.transform.Find("Panel_MainMenu");
        if (mainMenu == null) return 0f;

        // 1. Ensure vertical Scroll_MainMenu wraps scrollable content
        ScrollRect scrollRect;
        RectTransform contentRt = EnsureMainMenuScrollView(mainMenu, out scrollRect);

        // 2. Move any scrollable sections that are still direct children of Panel_MainMenu into Content
        MoveScrollableChildrenInto(mainMenu, contentRt);

        float y = -Dp24;

        // 1. Top Bar
        Place(contentRt, "TopBar_Header", ref y, TopBarH, Dp16, Dp16);

        // 2. Hero + Animated Pin (pin floats on the right, vertically centred with hero)
        float heroY = y;
        Place(contentRt, "Hero_Welcome", ref y, HeroH, Dp16, Dp16, rightMargin: 216f);
        Transform pin = contentRt.Find("Hero_AnimatedPin");
        if (pin != null)
        {
            RectTransform pRt = pin.GetComponent<RectTransform>();
            Undo.RecordObject(pRt, "Reflow Hero_AnimatedPin");
            pRt.anchoredPosition = new Vector2(-Dp16, heroY);
            pRt.sizeDelta = new Vector2(156f, 156f);
        }

        // 3. Route A: Lokasi Mula
        Place(contentRt, "Label_LokasiMula", ref y, LabelH, Dp16 + 4f, Dp4);
        float startPillY = y;
        Place(contentRt, "Dropdown_StartPoint", ref y, PillH, Dp16, Dp12);
        Transform scanBtn = contentRt.Find("Btn_ScanLocation");
        if (scanBtn != null)
        {
            RectTransform sRt = scanBtn.GetComponent<RectTransform>();
            Undo.RecordObject(sRt, "Reflow Btn_ScanLocation");
            sRt.anchoredPosition = new Vector2(-(Dp16 + 14f), startPillY - 14f);
            sRt.sizeDelta = new Vector2(92f, 92f);
        }

        // 4. Route B: Nak Ke Mana (search container keeps suggestions dropdown below)
        Place(contentRt, "Label_NakKeMana", ref y, LabelH, Dp16 + 4f, Dp4);
        Transform search = contentRt.Find("SearchBar_Container");
        if (search != null)
        {
            SetTopStretched(search.GetComponent<RectTransform>(), y, 160f, Dp16);
            y -= (PillH + Dp20);
        }

        // 5. Terokai Ikut Jabatan (larger readable chips & cards)
        Place(contentRt, "Section_DepartmentExplore", ref y, ExploreH, Dp16, Dp12);

        // 6. Jadual Hari Ini (generous 384px so helper text never clips)
        Place(contentRt, "Card_TodaysTimetable", ref y, TimetableH, Dp16, Dp12);

        // 7. Bento Tiles (larger readable KPIs & icons)
        Place(contentRt, "Section_BentoSummary", ref y, BentoH, Dp16, Dp12);

        // 8. Primary CTA (bright Cyan/Blue matching reference mockup)
        Transform cta = FindChildTrimmed(contentRt, "Btn_StartNavigation");
        if (cta != null)
        {
            SetTopStretched(cta.GetComponent<RectTransform>(), y, CtaH, Dp16);

            bool light = ThemeManager.UseLightTheme;
            Image ctaImg = cta.GetComponent<Image>();
            if (ctaImg != null)
            {
                Undo.RecordObject(ctaImg, "Style Btn_StartNavigation Cyan/Blue");
                ctaImg.color = light ? new Color32(2, 132, 199, 255) : new Color32(0, 229, 255, 255);
                EditorUtility.SetDirty(ctaImg);
            }

            TMP_Text ctaTxt = cta.GetComponentInChildren<TMP_Text>(true);
            if (ctaTxt != null)
            {
                Undo.RecordObject(ctaTxt, "Style Btn_StartNavigation text");
                ctaTxt.color = light ? Color.white : new Color32(11, 25, 44, 255);
                EditorUtility.SetDirty(ctaTxt);
            }

            y -= CtaH;
        }

        // Size Content height so the bottom CTA clears Panel_BottomNavBar cleanly on every screen
        Undo.RecordObject(contentRt, "Resize Scroll_MainMenu Content");
        contentRt.sizeDelta = new Vector2(0f, Mathf.Abs(y) + BottomNavClearance);
        EditorUtility.SetDirty(contentRt);

        if (scrollRect != null)
        {
            scrollRect.verticalNormalizedPosition = 1f;
        }

        // Keep SearchBar suggestions above Explore section inside Content
        if (search != null) search.SetAsLastSibling();

        // Keep floating full-screen modals pinned directly under Panel_MainMenu above Scroll_MainMenu
        Transform ttModal = mainMenu.Find("Panel_TimetableModal");
        if (ttModal != null) ttModal.SetAsLastSibling();
        Transform settings = mainMenu.Find("Panel_Settings");
        if (settings != null) settings.SetAsLastSibling();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        return y;
    }

    private static RectTransform EnsureMainMenuScrollView(Transform mainMenu, out ScrollRect scrollRect)
    {
        Transform existingScroll = mainMenu.Find("Scroll_MainMenu");
        GameObject scrollObj;

        if (existingScroll != null)
        {
            scrollObj = existingScroll.gameObject;
        }
        else
        {
            scrollObj = new GameObject("Scroll_MainMenu", typeof(RectTransform));
            scrollObj.layer = mainMenu.gameObject.layer;
            Undo.RegisterCreatedObjectUndo(scrollObj, "Create Scroll_MainMenu");
            scrollObj.transform.SetParent(mainMenu, false);
        }

        RectTransform scrollRt = scrollObj.GetComponent<RectTransform>();
        StretchFull(scrollRt);

        // Isolate Main Menu scrolling/swiping on its own sub-Canvas so it doesn't rebuild the entire UI every frame
        Canvas subCanvas = scrollObj.GetComponent<Canvas>();
        if (subCanvas == null)
        {
            subCanvas = scrollObj.AddComponent<Canvas>();
            subCanvas.pixelPerfect = false;
        }
        subCanvas.overrideSorting = false;
        if (scrollObj.GetComponent<GraphicRaycaster>() == null)
        {
            scrollObj.AddComponent<GraphicRaycaster>();
        }

        // Transparent raycast target so users can drag empty navy space to scroll
        Image hitBg = scrollObj.GetComponent<Image>();
        if (hitBg == null) hitBg = scrollObj.AddComponent<Image>();
        hitBg.color = new Color(0f, 0f, 0f, 0f);
        hitBg.raycastTarget = true;

        scrollRect = scrollObj.GetComponent<ScrollRect>();
        if (scrollRect == null) scrollRect = scrollObj.AddComponent<ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Elastic;
        scrollRect.elasticity = 0.1f;
        scrollRect.inertia = true;
        scrollRect.decelerationRate = 0.135f;
        scrollRect.scrollSensitivity = 35f;

        Transform existingVp = scrollObj.transform.Find("Viewport");
        GameObject vpObj;
        if (existingVp != null)
        {
            vpObj = existingVp.gameObject;
        }
        else
        {
            vpObj = new GameObject("Viewport", typeof(RectTransform));
            vpObj.layer = scrollObj.layer;
            vpObj.transform.SetParent(scrollObj.transform, false);
        }
        RectTransform vpRt = vpObj.GetComponent<RectTransform>();
        StretchFull(vpRt);
        if (vpObj.GetComponent<RectMask2D>() == null) vpObj.AddComponent<RectMask2D>();
        scrollRect.viewport = vpRt;

        Transform existingContent = vpObj.transform.Find("Content");
        GameObject contentObj;
        if (existingContent != null)
        {
            contentObj = existingContent.gameObject;
        }
        else
        {
            contentObj = new GameObject("Content", typeof(RectTransform));
            contentObj.layer = vpObj.layer;
            contentObj.transform.SetParent(vpObj.transform, false);
        }

        RectTransform contentRt = contentObj.GetComponent<RectTransform>();
        contentRt.anchorMin = new Vector2(0f, 1f);
        contentRt.anchorMax = new Vector2(1f, 1f);
        contentRt.pivot = new Vector2(0.5f, 1f);
        contentRt.offsetMin = new Vector2(0f, contentRt.offsetMin.y);
        contentRt.offsetMax = new Vector2(0f, 0f);
        contentRt.anchoredPosition = Vector2.zero;
        scrollRect.content = contentRt;

        return contentRt;
    }

    private static void MoveScrollableChildrenInto(Transform mainMenu, RectTransform contentRt)
    {
        for (int i = 0; i < ScrollableSectionNames.Length; i++)
        {
            Transform child = FindChildTrimmed(mainMenu, ScrollableSectionNames[i]);
            if (child != null && child.parent == mainMenu)
            {
                Undo.SetTransformParent(child, contentRt, $"Move {child.name} into Scroll_MainMenu");
            }
        }
    }

    private static Transform FindChildTrimmed(Transform parent, string targetName)
    {
        Transform exact = parent.Find(targetName);
        if (exact != null) return exact;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform c = parent.GetChild(i);
            if (c.name.Trim() == targetName) return c;
        }
        return null;
    }

    private static void Place(Transform parent, string name, ref float y, float height, float sideMargin, float gapAfter, float rightMargin = -1f)
    {
        Transform t = parent.Find(name);
        if (t == null || !t.gameObject.activeSelf) return;
        RectTransform rt = t.GetComponent<RectTransform>();
        SetTopStretched(rt, y, height, sideMargin);
        if (rightMargin > 0f)
        {
            rt.offsetMax = new Vector2(-rightMargin, rt.offsetMax.y);
        }
        y -= (height + gapAfter);
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void SetTopStretched(RectTransform rt, float topY, float height, float sideMargin)
    {
        if (rt == null) return;
        Undo.RecordObject(rt, $"Reflow {rt.name}");
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, topY);
        rt.sizeDelta = new Vector2(-(sideMargin * 2f), height);
        EditorUtility.SetDirty(rt);
    }
}
#endif
