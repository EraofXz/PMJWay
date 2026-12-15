#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-click Unity Editor tool that arranges Panel_MainMenu into the clean Material 3
/// top-to-bottom flow:
///   1. TopBar_Header (PMJWay logo + Gear Settings)
///   2. Start Point Pill (matches Search Bar pill + circular GPS Scan Location button on right)
///   3. SearchBar_Container (Search + circular Voice Mic button on right + floating suggestions)
///   4. Section_BlockCarousel (Terokai Blok PMJ in the center)
///   5. Location Info + big Amber Pill CTA (MULA NAVIGASI AR)
/// Hides the redundant legacy Dropdown_Destination while preserving all NavigationUIController bindings.
/// </summary>
public static class MainMenuLayoutOrganizer
{
    private static readonly Color SurfaceColor = new Color32(19, 38, 66, 255);   // #132642
    private static readonly Color AccentCyan = new Color32(0, 229, 255, 255);    // #00E5FF
    private static readonly Color AccentAmber = new Color32(245, 158, 11, 255);  // #F59E0B
    private static readonly Color TextDark = new Color32(11, 25, 44, 255);
    private static readonly Color TextLight = new Color32(226, 232, 240, 255);

    [MenuItem("PMJWay/UI/Organize Main Menu Layout")]
    public static void OrganizeMainMenuLayout()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "PMJWay Layout Organizer",
                "Sila hentikan Play Mode dahulu sebelum jalankan Organize Main Menu Layout supaya perubahan kekal disimpan.",
                "OK");
            return;
        }

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog(
                "PMJWay Layout Organizer",
                "Tiada Canvas dijumpai dalam scene ini.",
                "OK");
            return;
        }

        Transform mainMenu = canvas.transform.Find("Panel_MainMenu");
        if (mainMenu == null)
        {
            EditorUtility.DisplayDialog(
                "PMJWay Layout Organizer",
                "Panel_MainMenu tidak dijumpai di bawah Canvas.",
                "OK");
            return;
        }

        Sprite pillSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Pill_56", 128, 56);

        // 0. Ensure full-screen panels use a solid edge-to-edge background (no rounded corner gaps)
        Image mainBg = mainMenu.GetComponent<Image>();
        if (mainBg != null)
        {
            Undo.RecordObject(mainBg, "Set solid background on Panel_MainMenu");
            mainBg.sprite = null;
            mainBg.type = Image.Type.Simple;
        }
        Transform arrivalPanel = canvas.transform.Find("Panel_Arrival");
        if (arrivalPanel != null && arrivalPanel.GetComponent<Image>() != null)
        {
            Image arrBg = arrivalPanel.GetComponent<Image>();
            Undo.RecordObject(arrBg, "Set solid background on Panel_Arrival");
            arrBg.sprite = null;
            arrBg.type = Image.Type.Simple;
        }

        // 1. TopBar_Header at y = -50
        Transform topBar = mainMenu.Find("TopBar_Header");
        if (topBar != null)
        {
            SetTopStretched(topBar.GetComponent<RectTransform>(), -50f, 110f, 56f);
        }

        // 2. Start Point Pill directly ABOVE Search Bar (matches Bar_SearchPill: UI_Pill_56, #132642, height 104)
        Transform startDropdown = mainMenu.Find("Dropdown_StartPoint");
        if (startDropdown != null)
        {
            Undo.RecordObject(startDropdown.gameObject, "Restyle Dropdown_StartPoint");
            startDropdown.gameObject.SetActive(true);
            SetTopStretched(startDropdown.GetComponent<RectTransform>(), -174f, 104f, 56f);

            Image bg = startDropdown.GetComponent<Image>();
            if (bg != null)
            {
                bg.sprite = pillSprite;
                bg.type = Image.Type.Sliced;
                bg.color = SurfaceColor;
            }

            TMP_Dropdown dd = startDropdown.GetComponent<TMP_Dropdown>();
            if (dd != null && dd.captionText != null)
            {
                dd.captionText.color = Color.white;
                dd.captionText.fontSize = 26f;
                dd.captionText.fontStyle = FontStyles.Bold;
                dd.captionText.alignment = TextAlignmentOptions.MidlineLeft;
                RectTransform capRt = dd.captionText.rectTransform;
                capRt.anchorMin = Vector2.zero;
                capRt.anchorMax = Vector2.one;
                capRt.offsetMin = new Vector2(36f, 8f);
                capRt.offsetMax = new Vector2(-132f, -8f);
            }

            Transform arrow = startDropdown.Find("Arrow");
            if (arrow != null)
            {
                RectTransform arrowRt = arrow.GetComponent<RectTransform>();
                if (arrowRt != null)
                {
                    arrowRt.anchoredPosition = new Vector2(-110f, 0f);
                }
            }
        }

        // 2b. Circular GPS / Scan Location button on the right side of the Start Point Pill (mirrors MIC button)
        Transform existingScanBtn = mainMenu.Find("Btn_ScanLocation");
        if (existingScanBtn != null)
        {
            Undo.DestroyObjectImmediate(existingScanBtn.gameObject);
        }

        GameObject scanBtnObj = new GameObject("Btn_ScanLocation", typeof(RectTransform));
        scanBtnObj.transform.SetParent(mainMenu, false);
        Undo.RegisterCreatedObjectUndo(scanBtnObj, "Create Btn_ScanLocation");

        RectTransform scanRt = scanBtnObj.GetComponent<RectTransform>();
        scanRt.anchorMin = new Vector2(1f, 1f);
        scanRt.anchorMax = new Vector2(1f, 1f);
        scanRt.pivot = new Vector2(1f, 1f);
        scanRt.anchoredPosition = new Vector2(-72f, -188f); // Centered vertically inside Start Point Pill (y=-174, h=104)
        scanRt.sizeDelta = new Vector2(76f, 76f);

        Image scanBg = scanBtnObj.AddComponent<Image>();
        scanBg.sprite = pillSprite;
        scanBg.type = Image.Type.Sliced;
        scanBg.color = new Color32(0, 229, 255, 45);

        Button scanBtn = scanBtnObj.AddComponent<Button>();
        scanBtn.targetGraphic = scanBg;
        ColorBlock scb = scanBtn.colors;
        scb.normalColor = Color.white;
        scb.highlightedColor = new Color32(0, 229, 255, 110);
        scb.pressedColor = new Color32(0, 229, 255, 180);
        scanBtn.colors = scb;

        GameObject scanTxtObj = new GameObject("Text_GpsIcon", typeof(RectTransform));
        scanTxtObj.transform.SetParent(scanBtnObj.transform, false);
        RectTransform scanTxtRt = scanTxtObj.GetComponent<RectTransform>();
        scanTxtRt.anchorMin = Vector2.zero;
        scanTxtRt.anchorMax = Vector2.one;
        scanTxtRt.offsetMin = Vector2.zero;
        scanTxtRt.offsetMax = Vector2.zero;

        TextMeshProUGUI scanTxt = scanTxtObj.AddComponent<TextMeshProUGUI>();
        scanTxt.text = "GPS";
        scanTxt.fontSize = 22f;
        scanTxt.fontStyle = FontStyles.Bold;
        scanTxt.color = AccentCyan;
        scanTxt.alignment = TextAlignmentOptions.Center;
        scanTxt.raycastTarget = false;

        NavigationUIController navUI = Object.FindAnyObjectByType<NavigationUIController>();
        if (navUI != null)
        {
            UnityEventTools.AddPersistentListener(scanBtn.onClick, navUI.SyncPositionFromOutdoorGps);
        }

        // Hide legacy Btn_OutdoorGps if present (replaced by compact circular GPS button)
        Transform legacyGpsBtn = FindChildTrimmed(mainMenu, "Btn_OutdoorGps");
        if (legacyGpsBtn != null)
        {
            Undo.RecordObject(legacyGpsBtn.gameObject, "Hide Legacy Btn_OutdoorGps");
            legacyGpsBtn.gameObject.SetActive(false);
        }

        // 3. Hide legacy Dropdown_Destination (kept in Hierarchy so NavigationUIController never breaks)
        Transform destDropdown = mainMenu.Find("Dropdown_Destination");
        if (destDropdown != null)
        {
            Undo.RecordObject(destDropdown.gameObject, "Hide Legacy Dropdown_Destination");
            destDropdown.gameObject.SetActive(false);
        }

        // 4. SearchBar_Container directly below Start Point Pill (y = -296)
        Transform searchBar = mainMenu.Find("SearchBar_Container");
        if (searchBar != null)
        {
            Undo.RecordObject(searchBar.GetComponent<RectTransform>(), "Move SearchBar_Container");
            SetTopStretched(searchBar.GetComponent<RectTransform>(), -296f, 152f, 56f);
        }

        // 5. Section_BlockCarousel right in the center sweet spot (y = -458)
        Transform carousel = mainMenu.Find("Section_BlockCarousel");
        if (carousel != null)
        {
            Undo.RecordObject(carousel.GetComponent<RectTransform>(), "Move Section_BlockCarousel");
            SetTopStretched(carousel.GetComponent<RectTransform>(), -458f, 386f, 56f);
        }

        // 6. Selected Destination Info text cleanly below the carousel (y = -868)
        Transform locInfo = mainMenu.Find("Text_LocationInfo");
        if (locInfo != null)
        {
            Undo.RecordObject(locInfo.gameObject, "Reposition Text_LocationInfo");
            SetTopStretched(locInfo.GetComponent<RectTransform>(), -868f, 128f, 64f);
            TMP_Text infoTxt = locInfo.GetComponent<TMP_Text>();
            if (infoTxt != null)
            {
                infoTxt.color = TextLight;
                infoTxt.fontSize = 24f;
                infoTxt.alignment = TextAlignmentOptions.Center;
            }
        }

        // 7. Big Material 3 Amber Pill CTA Button ("MULA NAVIGASI AR") below info (y = -1016)
        Transform startBtn = FindChildTrimmed(mainMenu, "Btn_StartNavigation");
        if (startBtn != null)
        {
            Undo.RecordObject(startBtn.gameObject, "Restyle Btn_StartNavigation");
            startBtn.name = "Btn_StartNavigation";
            SetTopStretched(startBtn.GetComponent<RectTransform>(), -1016f, 108f, 56f);

            Image btnImg = startBtn.GetComponent<Image>();
            if (btnImg != null)
            {
                btnImg.sprite = pillSprite;
                btnImg.type = Image.Type.Sliced;
                btnImg.color = AccentAmber;
            }

            TMP_Text btnTxt = startBtn.GetComponentInChildren<TMP_Text>();
            if (btnTxt != null)
            {
                btnTxt.color = TextDark;
                btnTxt.fontSize = 32f;
                btnTxt.fontStyle = FontStyles.Bold;
            }
        }

        // Maintain proper z-order:
        // Dropdown_StartPoint & Btn_ScanLocation sit together; SearchBar_Container floats above Carousel/Buttons; Panel_Settings floats on top.
        if (startDropdown != null) startDropdown.SetAsLastSibling();
        scanBtnObj.transform.SetAsLastSibling();
        if (searchBar != null) searchBar.SetAsLastSibling();
        Transform settingsPanel = mainMenu.Find("Panel_Settings");
        if (settingsPanel != null) settingsPanel.SetAsLastSibling();

        EditorUtility.SetDirty(mainMenu.gameObject);
        Debug.Log("[PMJWay] Panel_MainMenu organized: matched Start Point Pill + GPS Scan button + Search Bar + Carousel + CTA.");
    }

    private static Transform FindChildTrimmed(Transform parent, string targetName)
    {
        if (parent == null) return null;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (string.Equals(child.name.Trim(), targetName, System.StringComparison.OrdinalIgnoreCase))
            {
                return child;
            }
        }
        return null;
    }

    private static void SetTopStretched(RectTransform rt, float topOffsetY, float height, float sideMargin)
    {
        if (rt == null) return;
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, topOffsetY);
        rt.sizeDelta = new Vector2(-(sideMargin * 2f), height);
    }
}
#endif
