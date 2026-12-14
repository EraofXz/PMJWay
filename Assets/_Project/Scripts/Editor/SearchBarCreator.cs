#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-click Unity Editor tool that adds a rounded Material 3 Search Bar with a
/// Voice Search microphone button and Clear (X) button to Panel_MainMenu and wires
/// it automatically to NavigationUIController and VoiceSearchController.
/// </summary>
public static class SearchBarCreator
{
    private static readonly Color SurfaceColor = new Color32(19, 38, 66, 255);   // #132642
    private static readonly Color RowSurface = new Color32(27, 50, 82, 255);     // #1B3252
    private static readonly Color AccentCyan = new Color32(0, 229, 255, 255);    // #00E5FF
    private static readonly Color TextMuted = new Color32(148, 163, 184, 255);   // #94A3B8

    [MenuItem("PMJWay/UI/Add Search & Voice Bar")]
    public static void AddSearchAndVoiceBar()
    {
        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog(
                "PMJWay Search Bar Builder",
                "Tiada Canvas dijumpai dalam scene ini. Sila buka scene PMJ_ARNavigation terlebih dahulu.",
                "OK");
            return;
        }

        Transform mainMenu = canvas.transform.Find("Panel_MainMenu");
        if (mainMenu == null)
        {
            EditorUtility.DisplayDialog(
                "PMJWay Search Bar Builder",
                "Panel_MainMenu tidak dijumpai di bawah Canvas.",
                "OK");
            return;
        }

        Transform existing = mainMenu.Find("SearchBar_Container");
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing.gameObject);
        }

        Sprite pillSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Pill_56", 128, 56);
        Sprite cardSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_28", 128, 28);
        Sprite rowSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_20", 128, 20);
        Sprite badgeSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_16", 96, 16);

        // Container anchored near the top of Panel_MainMenu (leaves room for header/logo above)
        GameObject container = CreateUiObject("SearchBar_Container", mainMenu);
        Undo.RegisterCreatedObjectUndo(container, "Create SearchBar_Container");

        RectTransform containerRt = container.GetComponent<RectTransform>();
        containerRt.anchorMin = new Vector2(0f, 1f);
        containerRt.anchorMax = new Vector2(1f, 1f);
        containerRt.pivot = new Vector2(0.5f, 1f);
        containerRt.anchoredPosition = new Vector2(0f, -190f);
        containerRt.sizeDelta = new Vector2(-112f, 152f); // 56px margin on left & right

        VerticalLayoutGroup containerLayout = container.AddComponent<VerticalLayoutGroup>();
        containerLayout.spacing = 10;
        containerLayout.childAlignment = TextAnchor.UpperCenter;
        containerLayout.childControlWidth = true;
        containerLayout.childControlHeight = true;
        containerLayout.childForceExpandWidth = true;
        containerLayout.childForceExpandHeight = false;

        ContentSizeFitter containerFitter = container.AddComponent<ContentSizeFitter>();
        containerFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Pill Search Bar Row
        GameObject barObj = CreateUiObject("Bar_SearchPill", container.transform);
        AddLayoutHeight(barObj, 104);
        Image barImg = barObj.AddComponent<Image>();
        barImg.sprite = pillSprite;
        barImg.type = Image.Type.Sliced;
        barImg.color = SurfaceColor;

        HorizontalLayoutGroup barLayout = barObj.AddComponent<HorizontalLayoutGroup>();
        barLayout.padding = new RectOffset(28, 16, 14, 14);
        barLayout.spacing = 16;
        barLayout.childAlignment = TextAnchor.MiddleLeft;
        barLayout.childControlWidth = true;
        barLayout.childControlHeight = true;
        barLayout.childForceExpandWidth = false;
        barLayout.childForceExpandHeight = false;

        // Left Search Badge (Khairul can swap with magnifying glass PNG)
        TMP_Text searchIcon = CreateTmpText("Icon_Search", barObj.transform, "Q", 30, FontStyles.Bold, TextMuted, TextAlignmentOptions.Center);
        LayoutElement iconLe = searchIcon.gameObject.AddComponent<LayoutElement>();
        iconLe.minWidth = 42;
        iconLe.preferredWidth = 42;
        iconLe.minHeight = 56;
        iconLe.preferredHeight = 56;

        // TMP_InputField in the center
        GameObject inputObj = CreateUiObject("Input_SearchLocation", barObj.transform);
        LayoutElement inputLe = inputObj.AddComponent<LayoutElement>();
        inputLe.flexibleWidth = 1f;
        inputLe.minHeight = 70;
        inputLe.preferredHeight = 70;

        GameObject textArea = CreateUiObject("Text Area", inputObj.transform);
        StretchFull(textArea.GetComponent<RectTransform>());
        textArea.AddComponent<RectMask2D>();

        TMP_Text placeholder = CreateTmpText(
            "Placeholder",
            textArea.transform,
            "Cari makmal, bilik, surau...",
            28,
            FontStyles.Normal,
            TextMuted,
            TextAlignmentOptions.MidlineLeft);
        StretchFull(placeholder.GetComponent<RectTransform>());

        TMP_Text inputText = CreateTmpText(
            "Text",
            textArea.transform,
            string.Empty,
            28,
            FontStyles.Normal,
            Color.white,
            TextAlignmentOptions.MidlineLeft);
        StretchFull(inputText.GetComponent<RectTransform>());

        TMP_InputField inputField = inputObj.AddComponent<TMP_InputField>();
        inputField.textViewport = textArea.GetComponent<RectTransform>();
        inputField.textComponent = inputText;
        inputField.placeholder = placeholder;
        inputField.caretColor = AccentCyan;
        inputField.selectionColor = new Color32(0, 229, 255, 80);

        // Clear (X) Button (auto-hides when input is empty)
        GameObject clearObj = CreateUiObject("Btn_ClearSearch", barObj.transform);
        LayoutElement clearLe = clearObj.AddComponent<LayoutElement>();
        clearLe.minWidth = 60;
        clearLe.preferredWidth = 60;
        clearLe.minHeight = 60;
        clearLe.preferredHeight = 60;
        Image clearImg = clearObj.AddComponent<Image>();
        clearImg.sprite = badgeSprite;
        clearImg.type = Image.Type.Sliced;
        clearImg.color = RowSurface;
        Button clearBtn = clearObj.AddComponent<Button>();
        clearBtn.targetGraphic = clearImg;

        TMP_Text clearTxt = CreateTmpText("Text_Clear", clearObj.transform, "X", 26, FontStyles.Bold, TextMuted, TextAlignmentOptions.Center);
        StretchFull(clearTxt.GetComponent<RectTransform>());
        clearObj.SetActive(false);

        // Right Voice Search Mic Button (circular pill)
        GameObject micObj = CreateUiObject("Btn_VoiceSearch", barObj.transform);
        LayoutElement micLe = micObj.AddComponent<LayoutElement>();
        micLe.minWidth = 76;
        micLe.preferredWidth = 76;
        micLe.minHeight = 76;
        micLe.preferredHeight = 76;
        Image micImg = micObj.AddComponent<Image>();
        micImg.sprite = pillSprite;
        micImg.type = Image.Type.Sliced;
        micImg.color = new Color32(0, 229, 255, 45);
        Button micBtn = micObj.AddComponent<Button>();
        micBtn.targetGraphic = micImg;

        TMP_Text micTxt = CreateTmpText("Text_Mic", micObj.transform, "MIC", 22, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Center);
        StretchFull(micTxt.GetComponent<RectTransform>());

        // Status Feedback Label underneath the bar
        TMP_Text statusText = CreateTmpText("Text_VoiceStatus", container.transform, string.Empty, 22, FontStyles.Normal, AccentCyan, TextAlignmentOptions.Center);
        AddLayoutHeight(statusText.gameObject, 34);

        // Live Search Suggestions Card directly below the search bar
        GameObject suggestionsPanel = CreateUiObject("Panel_SearchSuggestions", container.transform);
        Image sugPanelImg = suggestionsPanel.AddComponent<Image>();
        sugPanelImg.sprite = cardSprite;
        sugPanelImg.type = Image.Type.Sliced;
        sugPanelImg.color = new Color32(19, 38, 66, 250);

        VerticalLayoutGroup sugPanelLayout = suggestionsPanel.AddComponent<VerticalLayoutGroup>();
        sugPanelLayout.padding = new RectOffset(20, 20, 20, 20);
        sugPanelLayout.spacing = 12;
        sugPanelLayout.childControlWidth = true;
        sugPanelLayout.childControlHeight = true;
        sugPanelLayout.childForceExpandWidth = true;
        sugPanelLayout.childForceExpandHeight = false;

        GameObject sugContent = CreateUiObject("SuggestionsContent", suggestionsPanel.transform);
        VerticalLayoutGroup contentLayout = sugContent.AddComponent<VerticalLayoutGroup>();
        contentLayout.spacing = 10;
        contentLayout.childControlWidth = true;
        contentLayout.childControlHeight = true;
        contentLayout.childForceExpandWidth = true;
        contentLayout.childForceExpandHeight = false;

        // Reusable Suggestion Row Template (inactive by default)
        GameObject rowTemplateObj = CreateUiObject("SuggestionRow_Template", sugContent.transform);
        AddLayoutHeight(rowTemplateObj, 92);
        Image rowImg = rowTemplateObj.AddComponent<Image>();
        rowImg.sprite = rowSprite;
        rowImg.type = Image.Type.Sliced;
        rowImg.color = RowSurface;

        Button rowBtn = rowTemplateObj.AddComponent<Button>();
        rowBtn.targetGraphic = rowImg;
        ColorBlock rcb = rowBtn.colors;
        rcb.normalColor = Color.white;
        rcb.highlightedColor = new Color32(0, 229, 255, 60);
        rcb.pressedColor = new Color32(0, 229, 255, 110);
        rowBtn.colors = rcb;

        VerticalLayoutGroup rowLayout = rowTemplateObj.AddComponent<VerticalLayoutGroup>();
        rowLayout.padding = new RectOffset(24, 24, 12, 12);
        rowLayout.spacing = 4;
        rowLayout.childAlignment = TextAnchor.MiddleLeft;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = true;
        rowLayout.childForceExpandHeight = false;

        TMP_Text rowTitle = CreateTmpText("Text_Title", rowTemplateObj.transform, "Bilik Kuliah 4", 28, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
        AddLayoutHeight(rowTitle.gameObject, 36);

        TMP_Text rowSub = CreateTmpText("Text_Subtitle", rowTemplateObj.transform, "Blok Akademik • Aras 1", 21, FontStyles.Normal, TextMuted, TextAlignmentOptions.Left);
        AddLayoutHeight(rowSub.gameObject, 28);

        rowTemplateObj.SetActive(false);

        TMP_Text footerText = CreateTmpText("Text_SuggestionsFooter", suggestionsPanel.transform, string.Empty, 21, FontStyles.Normal, TextMuted, TextAlignmentOptions.Center);
        AddLayoutHeight(footerText.gameObject, 32);

        suggestionsPanel.SetActive(false);

        // Wire VoiceSearchController & NavigationUIController
        VoiceSearchController voiceController = container.AddComponent<VoiceSearchController>();
        voiceController.searchInputField = inputField;
        voiceController.voiceSearchButton = micBtn;
        voiceController.voiceButtonBackground = micImg;
        voiceController.clearSearchButton = clearBtn;
        voiceController.placeholderText = placeholder;
        voiceController.voiceStatusText = statusText;
        voiceController.suggestionsPanel = suggestionsPanel;
        voiceController.suggestionsContent = sugContent.transform;
        voiceController.suggestionRowTemplate = rowBtn;
        voiceController.suggestionsFooterText = footerText;
        voiceController.maxSuggestions = 5;

        // Float above Dropdown_StartPoint & Dropdown_Destination inside Panel_MainMenu
        container.transform.SetAsLastSibling();

        NavigationUIController navUI = Object.FindAnyObjectByType<NavigationUIController>();
        if (navUI != null)
        {
            voiceController.navigationUI = navUI;
            Undo.RecordObject(navUI, "Wire SearchInputField to NavigationUIController");
            navUI.searchInputField = inputField;
            EditorUtility.SetDirty(navUI);
        }

        Selection.activeGameObject = container;
        EditorUtility.SetDirty(container);

        Debug.Log("[PMJWay] Search & Voice Bar created in Panel_MainMenu and wired to NavigationUIController.");
    }

    private static GameObject CreateUiObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static TMP_Text CreateTmpText(
        string name,
        Transform parent,
        string content,
        float fontSize,
        FontStyles style,
        Color color,
        TextAlignmentOptions alignment)
    {
        GameObject go = CreateUiObject(name, parent);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void AddLayoutHeight(GameObject go, float height)
    {
        LayoutElement le = go.GetComponent<LayoutElement>();
        if (le == null)
        {
            le = go.AddComponent<LayoutElement>();
        }
        le.minHeight = height;
        le.preferredHeight = height;
    }
}
#endif
