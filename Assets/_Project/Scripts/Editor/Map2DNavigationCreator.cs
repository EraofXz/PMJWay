#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// One-click idempotent Editor builder that installs PMJWay's Google-Maps-style 2D Top-Down
/// Campus Map Navigation + automatic Non-ARCore fallback:
///   1. Creates Camera_Map2D (orthographic top-down camera looking onto CampusMapPlane).
///   2. Adds transparent Map2D_TouchLayer behind HUD cards in Panel_Navigation for drag pan & zoom.
///   3. Adds floating segmented pill toggle "AR | 2D" + "Recenter" button + subtle 2D hint pill
///      cleanly positioned above Card_BottomHud.
///   4. Wires Map2DNavigationController into NavigationUIController automatically.
/// </summary>
public static class Map2DNavigationCreator
{
    private static readonly Color HudSurface = new Color32(11, 25, 44, 232);
    private static readonly Color SurfaceDark = new Color32(19, 38, 66, 235);
    private static readonly Color BorderCyan = new Color32(8, 225, 255, 110);
    private static readonly Color AccentCyan = new Color32(8, 225, 255, 255);
    private static readonly Color TextDark = new Color32(11, 25, 44, 255);
    private static readonly Color TextMuted = new Color32(148, 163, 184, 255);

    [MenuItem("PMJWay/UI/Add 2D Map Navigation Fallback (AR | 2D)")]
    public static void Install2DMapNavigation()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("PMJWay 2D Map", "Sila hentikan Play Mode dahulu.", "OK");
            return;
        }

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("PMJWay 2D Map", "Tiada Canvas dijumpai dalam scene.", "OK");
            return;
        }

        Transform navPanel = canvas.transform.Find("Panel_Navigation");
        if (navPanel == null)
        {
            EditorUtility.DisplayDialog("PMJWay 2D Map", "Panel_Navigation tidak dijumpai di bawah Canvas.", "OK");
            return;
        }

        // Remove previous instances cleanly (idempotent)
        RemoveIfExists(navPanel, "Map2D_TouchLayer");
        RemoveIfExists(navPanel, "Pill_NavModeToggle");
        RemoveIfExists(navPanel, "Btn_Map2DRecenter");
        RemoveIfExists(navPanel, "Btn_Map2DStyle");
        RemoveIfExists(navPanel, "Banner_Map2DHint");

        GameObject oldCam = GameObject.Find("Camera_Map2D");
        if (oldCam != null) Undo.DestroyObjectImmediate(oldCam);

        Transform oldMgr = canvas.transform.Find("Manager_Map2DNavigation");
        if (oldMgr != null) Undo.DestroyObjectImmediate(oldMgr.gameObject);

        Sprite pillSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Pill_56", 128, 56);
        Sprite borderPillSprite = RoundedUiSpriteUtility.GetOrCreateRoundedBorderSprite("UI_Border_Pill_56", 128, 56, 3f);
        Sprite gpsIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/UI/UI_Icon_Gps.png")
                         ?? RoundedUiSpriteUtility.GetOrCreateIconSprite("Gps");

        // 1. Create Top-Down Orthographic Camera_Map2D
        GameObject camObj = new GameObject("Camera_Map2D");
        Undo.RegisterCreatedObjectUndo(camObj, "Create Camera_Map2D");
        Camera mapCam = camObj.AddComponent<Camera>();
        mapCam.orthographic = true;
        mapCam.orthographicSize = 55f;
        mapCam.nearClipPlane = 0.5f;
        mapCam.farClipPlane = 400f;
        mapCam.depth = 5f; // Renders cleanly above AR Camera when enabled
        mapCam.clearFlags = CameraClearFlags.SolidColor;
        mapCam.backgroundColor = new Color32(11, 25, 44, 255);
        mapCam.enabled = false; // Enabled only in 2D Map Mode

        GameObject mapPlane = GameObject.Find("CampusMapPlane");
        Vector3 startCenter = mapPlane != null ? mapPlane.transform.position : Vector3.zero;
        camObj.transform.position = new Vector3(startCenter.x, 120f, startCenter.z);
        camObj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        // 2. Transparent full-screen Touch Layer at the VERY BACK of Panel_Navigation (behind HUD cards!)
        GameObject touchLayer = CreateObj("Map2D_TouchLayer", navPanel);
        Undo.RegisterCreatedObjectUndo(touchLayer, "Create Map2D_TouchLayer");
        StretchFull(touchLayer.GetComponent<RectTransform>());
        Image tlImg = touchLayer.AddComponent<Image>();
        tlImg.color = new Color(0f, 0f, 0f, 0f);
        tlImg.raycastTarget = true;
        Map2DTouchSurface touchSurface = touchLayer.AddComponent<Map2DTouchSurface>();
        touchLayer.transform.SetAsFirstSibling();
        touchLayer.SetActive(false);

        // 3. Subtle 2D Mode Info Pill (same vertical zone as Banner_ArTracking, shown only in 2D mode)
        GameObject hintBanner = CreateObj("Banner_Map2DHint", navPanel);
        Undo.RegisterCreatedObjectUndo(hintBanner, "Create Banner_Map2DHint");
        RectTransform hbRt = hintBanner.GetComponent<RectTransform>();
        hbRt.anchorMin = new Vector2(0f, 1f);
        hbRt.anchorMax = new Vector2(1f, 1f);
        hbRt.pivot = new Vector2(0.5f, 1f);
        hbRt.anchoredPosition = new Vector2(0f, -234f);
        hbRt.sizeDelta = new Vector2(-140f, 68f);

        Image hbBg = hintBanner.AddComponent<Image>();
        hbBg.sprite = pillSprite;
        hbBg.type = Image.Type.Sliced;
        hbBg.color = HudSurface;

        GameObject hbBorder = CreateObj("Border", hintBanner.transform);
        StretchFull(hbBorder.GetComponent<RectTransform>());
        Image hbBImg = hbBorder.AddComponent<Image>();
        hbBImg.sprite = borderPillSprite;
        hbBImg.type = Image.Type.Sliced;
        hbBImg.color = BorderCyan;
        hbBImg.raycastTarget = false;

        TMP_Text hintTxt = CreateText("Text_Hint", hintBanner.transform, "Peta Kampus 2D - Seret & Zoom", 24f, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Center);
        StretchFull(hintTxt.GetComponent<RectTransform>());
        hintBanner.SetActive(false);

        // 4. Floating Segmented Toggle Pill ("AR | 2D") right above Card_BottomHud on the LEFT
        GameObject toggleRoot = CreateObj("Pill_NavModeToggle", navPanel);
        Undo.RegisterCreatedObjectUndo(toggleRoot, "Create Pill_NavModeToggle");
        RectTransform tgRt = toggleRoot.GetComponent<RectTransform>();
        tgRt.anchorMin = new Vector2(0f, 0f);
        tgRt.anchorMax = new Vector2(0f, 0f);
        tgRt.pivot = new Vector2(0f, 0f);
        tgRt.anchoredPosition = new Vector2(48f, 424f);
        tgRt.sizeDelta = new Vector2(276f, 84f);

        Image tgBg = toggleRoot.AddComponent<Image>();
        tgBg.sprite = pillSprite;
        tgBg.type = Image.Type.Sliced;
        tgBg.color = HudSurface;

        GameObject tgBorder = CreateObj("Border", toggleRoot.transform);
        StretchFull(tgBorder.GetComponent<RectTransform>());
        Image tgBImg = tgBorder.AddComponent<Image>();
        tgBImg.sprite = borderPillSprite;
        tgBImg.type = Image.Type.Sliced;
        tgBImg.color = BorderCyan;
        tgBImg.raycastTarget = false;
        tgBorder.AddComponent<LayoutElement>().ignoreLayout = true;

        HorizontalLayoutGroup thl = toggleRoot.AddComponent<HorizontalLayoutGroup>();
        thl.padding = new RectOffset(8, 8, 8, 8);
        thl.spacing = 8f;
        thl.childControlWidth = true;
        thl.childControlHeight = true;
        thl.childForceExpandWidth = true;
        thl.childForceExpandHeight = true;

        Button arBtn = CreateSegmentBtn("Btn_ModeAR", toggleRoot.transform, "AR", pillSprite, AccentCyan, TextDark, out Image arBg, out TMP_Text arLbl);
        Button mapBtn = CreateSegmentBtn("Btn_Mode2D", toggleRoot.transform, "2D", pillSprite, SurfaceDark, TextMuted, out Image mapBg, out TMP_Text mapLbl);
        tgBorder.transform.SetAsLastSibling();

        // 5. Floating Recenter Button right above Card_BottomHud on the RIGHT (shown only in 2D mode)
        GameObject recObj = CreateObj("Btn_Map2DRecenter", navPanel);
        Undo.RegisterCreatedObjectUndo(recObj, "Create Btn_Map2DRecenter");
        RectTransform recRt = recObj.GetComponent<RectTransform>();
        recRt.anchorMin = new Vector2(1f, 0f);
        recRt.anchorMax = new Vector2(1f, 0f);
        recRt.pivot = new Vector2(1f, 0f);
        recRt.anchoredPosition = new Vector2(-48f, 424f);
        recRt.sizeDelta = new Vector2(88f, 88f);

        Image recBg = recObj.AddComponent<Image>();
        recBg.sprite = pillSprite;
        recBg.type = Image.Type.Sliced;
        recBg.color = HudSurface;

        GameObject recBorder = CreateObj("Border", recObj.transform);
        StretchFull(recBorder.GetComponent<RectTransform>());
        Image recBImg = recBorder.AddComponent<Image>();
        recBImg.sprite = borderPillSprite;
        recBImg.type = Image.Type.Sliced;
        recBImg.color = BorderCyan;
        recBImg.raycastTarget = false;

        Button recBtn = recObj.AddComponent<Button>();
        recBtn.targetGraphic = recBg;
        recObj.AddComponent<UiButtonBounce>();

        if (gpsIcon != null)
        {
            GameObject icObj = CreateObj("Icon_Recenter", recObj.transform);
            RectTransform icRt = icObj.GetComponent<RectTransform>();
            icRt.anchorMin = icRt.anchorMax = new Vector2(0.5f, 0.5f);
            icRt.sizeDelta = new Vector2(44f, 44f);
            Image icImg = icObj.AddComponent<Image>();
            icImg.sprite = gpsIcon;
            icImg.preserveAspect = true;
            icImg.color = AccentCyan;
            icImg.raycastTarget = false;
        }
        else
        {
            TMP_Text rTxt = CreateText("Label", recObj.transform, "C", 34f, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Center);
            StretchFull(rTxt.GetComponent<RectTransform>());
        }
        recObj.SetActive(false);

        // 5b. Floating Style Toggle Button ("Blueprint" / "Satelit") left of Recenter (shown only in 2D mode)
        GameObject styleObj = CreateObj("Btn_Map2DStyle", navPanel);
        Undo.RegisterCreatedObjectUndo(styleObj, "Create Btn_Map2DStyle");
        RectTransform stRt = styleObj.GetComponent<RectTransform>();
        stRt.anchorMin = new Vector2(1f, 0f);
        stRt.anchorMax = new Vector2(1f, 0f);
        stRt.pivot = new Vector2(1f, 0f);
        stRt.anchoredPosition = new Vector2(-152f, 424f);
        stRt.sizeDelta = new Vector2(196f, 84f);

        Image stBg = styleObj.AddComponent<Image>();
        stBg.sprite = pillSprite;
        stBg.type = Image.Type.Sliced;
        stBg.color = HudSurface;

        GameObject stBorder = CreateObj("Border", styleObj.transform);
        StretchFull(stBorder.GetComponent<RectTransform>());
        Image stBImg = stBorder.AddComponent<Image>();
        stBImg.sprite = borderPillSprite;
        stBImg.type = Image.Type.Sliced;
        stBImg.color = BorderCyan;
        stBImg.raycastTarget = false;

        Button styleBtn = styleObj.AddComponent<Button>();
        styleBtn.targetGraphic = stBg;
        styleObj.AddComponent<UiButtonBounce>();

        TMP_Text styleLbl = CreateText("Label", styleObj.transform, "Blueprint", 26f, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Center);
        StretchFull(styleLbl.GetComponent<RectTransform>());
        styleObj.SetActive(false);

        // 6. Wire always-active Manager_Map2DNavigation under Canvas + connect to NavigationUIController
        GameObject mgrObj = CreateObj("Manager_Map2DNavigation", canvas.transform);
        Undo.RegisterCreatedObjectUndo(mgrObj, "Create Manager_Map2DNavigation");
        Map2DNavigationController ctrl = mgrObj.AddComponent<Map2DNavigationController>();
        ctrl.navigationUI = Object.FindAnyObjectByType<NavigationUIController>(FindObjectsInactive.Include);
        ctrl.pathPreview = Object.FindAnyObjectByType<SimplePathPreview>(FindObjectsInactive.Include);
        ctrl.map2DCamera = mapCam;
        ctrl.campusMapRenderer = mapPlane != null ? mapPlane.GetComponent<MeshRenderer>() : null;
        ctrl.campusBuildingsRoot = GameObject.Find("Campus_Buildings");
        ctrl.blueprintBuildingMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_ReportBuildingClay.mat");
        ctrl.blueprintGroundMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_ReportGroundSlate.mat");
        ctrl.arSession = Object.FindAnyObjectByType<ARSession>(FindObjectsInactive.Include);
        ctrl.arCameraManager = Object.FindAnyObjectByType<ARCameraManager>(FindObjectsInactive.Include);
        ctrl.arTrackingBanner = navPanel.Find("Banner_ArTracking")?.gameObject;
        ctrl.onTrackPill = navPanel.Find("Pill_OnTrackIndicator")?.gameObject;
        ctrl.modeToggleRoot = toggleRoot;
        ctrl.arModeButton = arBtn;
        ctrl.arModeBg = arBg;
        ctrl.arModeLabel = arLbl;
        ctrl.map2DModeButton = mapBtn;
        ctrl.map2DModeBg = mapBg;
        ctrl.map2DModeLabel = mapLbl;
        ctrl.recenterButton = recBtn;
        ctrl.mapStyleToggleButton = styleBtn;
        ctrl.mapStyleToggleLabel = styleLbl;
        ctrl.touchLayerObject = touchLayer;
        ctrl.modeHintBanner = hintBanner;
        ctrl.modeHintText = hintTxt;
        touchSurface.controller = ctrl;

        if (ctrl.navigationUI != null)
        {
            Undo.RecordObject(ctrl.navigationUI, "Wire Map2DNavigationController to NavigationUIController");
            ctrl.navigationUI.map2DController = ctrl;
            EditorUtility.SetDirty(ctrl.navigationUI);
        }

        EditorUtility.SetDirty(ctrl);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        EditorUtility.DisplayDialog(
            "PMJWay 2D Map Navigation Siap!",
            "- Camera_Map2D (top-down ortografik) dicipta!\n" +
            "- Butang toggle 'AR | 2D', 'Blueprint / Satelit' & 'Recenter' ditambah di Panel_Navigation!\n" +
            "- Sokongan Drag Pan & Pinch Zoom (New Input System) aktif!\n" +
            "- Auto-fallback ke Mod Peta 2D aktif untuk peranti tanpa ARCore (Honor, Vivo, dll.)!\n\n" +
            "Tekan Ctrl+S untuk simpan scene.",
            "OK");
    }

    private static void RemoveIfExists(Transform parent, string name)
    {
        Transform existing = parent.Find(name);
        if (existing != null) Undo.DestroyObjectImmediate(existing.gameObject);
    }

    private static Button CreateSegmentBtn(string name, Transform parent, string label, Sprite sprite, Color bgCol, Color txtCol, out Image bgOut, out TMP_Text lblOut)
    {
        GameObject obj = CreateObj(name, parent);
        bgOut = obj.AddComponent<Image>();
        bgOut.sprite = sprite;
        bgOut.type = Image.Type.Sliced;
        bgOut.color = bgCol;
        Button btn = obj.AddComponent<Button>();
        btn.targetGraphic = bgOut;
        obj.AddComponent<UiButtonBounce>();
        lblOut = CreateText("Label", obj.transform, label, 28f, FontStyles.Bold, txtCol, TextAlignmentOptions.Center);
        StretchFull(lblOut.GetComponent<RectTransform>());
        return btn;
    }

    private static GameObject CreateObj(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static TMP_Text CreateText(string name, Transform parent, string text, float size, FontStyles style, Color color, TextAlignmentOptions align)
    {
        GameObject obj = CreateObj(name, parent);
        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }
}
#endif
