#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-click Unity Editor tool that adds a compact Material 3 / shadcn-styled
/// "On-Track" & rotating compass chevron pill right below Card_TopInstruction
/// inside Panel_Navigation. Non-destructive and safe to re-run.
/// </summary>
public static class OnTrackIndicatorCreator
{
    private const string PillName = "Pill_OnTrackIndicator";
    private const string ArrowIconAssetPath = "Assets/_Project/UI/UI_Icon_CompassArrow.png";

    [MenuItem("PMJWay/UI/Add On-Track Indicator to AR HUD")]
    public static void AddOnTrackIndicator()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "PMJWay On-Track Indicator",
                "Sila hentikan Play Mode dahulu supaya perubahan kekal disimpan.",
                "OK");
            return;
        }

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("PMJWay On-Track Indicator", "Tiada Canvas dijumpai dalam scene ini.", "OK");
            return;
        }

        Transform navPanel = canvas.transform.Find("Panel_Navigation");
        if (navPanel == null)
        {
            EditorUtility.DisplayDialog("PMJWay On-Track Indicator", "Panel_Navigation tidak dijumpai di bawah Canvas.", "OK");
            return;
        }

        // Remove previous copy so this tool is 100% idempotent
        Transform existing = navPanel.Find(PillName);
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing.gameObject);
        }

        Sprite pillSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Pill_56", 128, 56);
        Sprite borderPillSprite = RoundedUiSpriteUtility.GetOrCreateRoundedBorderSprite("UI_Border_Pill_56", 128, 56, 3f);
        Sprite arrowSprite = GetOrCreateCompassArrowSprite();

        // Root pill positioned cleanly below Banner_ArTracking (y: -234, h: 64 -> bottom -298)
        GameObject pillObj = new GameObject(PillName, typeof(RectTransform));
        pillObj.layer = navPanel.gameObject.layer;
        Undo.RegisterCreatedObjectUndo(pillObj, "Create Pill_OnTrackIndicator");
        pillObj.transform.SetParent(navPanel, false);

        RectTransform pillRt = pillObj.GetComponent<RectTransform>();
        pillRt.anchorMin = new Vector2(0.5f, 1f);
        pillRt.anchorMax = new Vector2(0.5f, 1f);
        pillRt.pivot = new Vector2(0.5f, 1f);
        pillRt.anchoredPosition = new Vector2(0f, -318f);
        pillRt.sizeDelta = new Vector2(680f, 108f);

        Image pillBg = pillObj.AddComponent<Image>();
        pillBg.sprite = pillSprite;
        pillBg.type = Image.Type.Sliced;
        pillBg.color = new Color32(11, 25, 44, 224);
        pillBg.raycastTarget = false;

        // Subtle shadcn-style thin border overlay
        GameObject borderObj = new GameObject("Border", typeof(RectTransform));
        borderObj.layer = pillObj.layer;
        borderObj.transform.SetParent(pillObj.transform, false);
        RectTransform borderRt = borderObj.GetComponent<RectTransform>();
        borderRt.anchorMin = Vector2.zero;
        borderRt.anchorMax = Vector2.one;
        borderRt.offsetMin = Vector2.zero;
        borderRt.offsetMax = Vector2.zero;

        Image borderImg = borderObj.AddComponent<Image>();
        borderImg.sprite = borderPillSprite;
        borderImg.type = Image.Type.Sliced;
        borderImg.color = new Color32(16, 185, 129, 140);
        borderImg.raycastTarget = false;

        // Horizontal content layout
        GameObject contentObj = new GameObject("Content", typeof(RectTransform));
        contentObj.layer = pillObj.layer;
        contentObj.transform.SetParent(pillObj.transform, false);
        RectTransform contentRt = contentObj.GetComponent<RectTransform>();
        contentRt.anchorMin = Vector2.zero;
        contentRt.anchorMax = Vector2.one;
        contentRt.offsetMin = new Vector2(18f, 10f);
        contentRt.offsetMax = new Vector2(-28f, -10f);

        HorizontalLayoutGroup hlg = contentObj.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 20f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        // Circular badge holding the rotating directional arrow
        GameObject circleObj = new GameObject("ArrowBadge", typeof(RectTransform));
        circleObj.layer = pillObj.layer;
        circleObj.transform.SetParent(contentObj.transform, false);
        RectTransform circleRt = circleObj.GetComponent<RectTransform>();
        circleRt.sizeDelta = new Vector2(80f, 80f);

        Image circleImg = circleObj.AddComponent<Image>();
        circleImg.sprite = pillSprite;
        circleImg.type = Image.Type.Simple;
        circleImg.preserveAspect = true;
        circleImg.color = new Color32(16, 185, 129, 56);
        circleImg.raycastTarget = false;

        GameObject arrowObj = new GameObject("ArrowIcon", typeof(RectTransform));
        arrowObj.layer = pillObj.layer;
        arrowObj.transform.SetParent(circleObj.transform, false);
        RectTransform arrowRt = arrowObj.GetComponent<RectTransform>();
        arrowRt.anchorMin = new Vector2(0.5f, 0.5f);
        arrowRt.anchorMax = new Vector2(0.5f, 0.5f);
        arrowRt.pivot = new Vector2(0.5f, 0.5f);
        arrowRt.sizeDelta = new Vector2(46f, 46f);
        arrowRt.anchoredPosition = Vector2.zero;

        Image arrowImg = arrowObj.AddComponent<Image>();
        arrowImg.sprite = arrowSprite;
        arrowImg.preserveAspect = true;
        arrowImg.color = new Color32(16, 185, 129, 255);
        arrowImg.raycastTarget = false;

        // Text column
        GameObject textColObj = new GameObject("TextCol", typeof(RectTransform));
        textColObj.layer = pillObj.layer;
        textColObj.transform.SetParent(contentObj.transform, false);
        RectTransform textColRt = textColObj.GetComponent<RectTransform>();
        textColRt.sizeDelta = new Vector2(520f, 84f);

        VerticalLayoutGroup vlg = textColObj.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 2f;
        vlg.childAlignment = TextAnchor.MiddleLeft;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        TMP_Text statusTmp = CreateLabel("Text_Status", textColObj.transform, "DI LALUAN", 30f, FontStyles.Bold, new Color32(16, 185, 129, 255), 38f);
        TMP_Text detailTmp = CreateLabel("Text_Detail", textColObj.transform, "Ikut anak panah AR di depan", 24f, FontStyles.Normal, new Color32(226, 232, 240, 235), 32f);

        // Attach & wire PathGuidanceIndicator
        PathGuidanceIndicator indicator = pillObj.AddComponent<PathGuidanceIndicator>();
        indicator.pathPreview = Object.FindAnyObjectByType<SimplePathPreview>();
        indicator.userTransform = indicator.pathPreview != null && indicator.pathPreview.liveUserTransform != null
            ? indicator.pathPreview.liveUserTransform
            : (Camera.main != null ? Camera.main.transform : null);

        indicator.pillBackground = pillBg;
        indicator.pillBorder = borderImg;
        indicator.arrowCircleBackground = circleImg;
        indicator.directionalArrow = arrowRt;
        indicator.directionalArrowImage = arrowImg;
        indicator.statusLabel = statusTmp;
        indicator.detailLabel = detailTmp;

        // Subtle Material 3 entrance animation when AR HUD opens
        UiPanelAnimator anim = pillObj.AddComponent<UiPanelAnimator>();
        anim.duration = 0.2f;
        anim.startScale = 0.94f;

        EditorUtility.SetDirty(pillObj);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        Selection.activeGameObject = pillObj;
        EditorUtility.DisplayDialog(
            "PMJWay On-Track Indicator",
            "Siap! Pill_OnTrackIndicator telah ditambah ke Panel_Navigation.\n\nSila tekan Ctrl+S untuk simpan scene.",
            "OK");
    }

    private static TMP_Text CreateLabel(string name, Transform parent, string text, float fontSize, FontStyles style, Color color, float height)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.layer = parent.gameObject.layer;
        obj.transform.SetParent(parent, false);

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(0f, height);

        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Truncate;
        tmp.raycastTarget = false;

        LayoutElement le = obj.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.flexibleHeight = 0f;

        return tmp;
    }

    /// <summary>
    /// Generates a crisp upward-pointing navigation chevron arrow PNG (128x128)
    /// so it rotates cleanly in Z to point toward the next NavMesh waypoint.
    /// </summary>
    private static Sprite GetOrCreateCompassArrowSprite()
    {
        Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(ArrowIconAssetPath);
        if (existing != null) return existing;

        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color clear = new Color(1f, 1f, 1f, 0f);

        // Crisp upward navigation pointer triangle with subtle notch at bottom
        Vector2 tip = new Vector2(64f, 112f);
        Vector2 left = new Vector2(20f, 24f);
        Vector2 right = new Vector2(108f, 24f);
        Vector2 notch = new Vector2(64f, 44f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                bool inLeftWing = PointInTriangle(p, tip, left, notch);
                bool inRightWing = PointInTriangle(p, tip, notch, right);
                if (inLeftWing || inRightWing)
                {
                    tex.SetPixel(x, y, Color.white);
                }
                else
                {
                    tex.SetPixel(x, y, clear);
                }
            }
        }

        tex.Apply();
        string fullPath = Path.Combine(Directory.GetCurrentDirectory(), ArrowIconAssetPath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
        File.WriteAllBytes(fullPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(ArrowIconAssetPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(ArrowIconAssetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(ArrowIconAssetPath);
    }

    private static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = Sign(p, a, b);
        float d2 = Sign(p, b, c);
        float d3 = Sign(p, c, a);
        bool hasNeg = (d1 < 0f) || (d2 < 0f) || (d3 < 0f);
        bool hasPos = (d1 > 0f) || (d2 > 0f) || (d3 > 0f);
        return !(hasNeg && hasPos);
    }

    private static float Sign(Vector2 p1, Vector2 p2, Vector2 p3)
    {
        return (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
    }
}
#endif
