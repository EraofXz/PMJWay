#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-click Editor tool that upgrades all TMP_Dropdown popovers (e.g. Start Location)
/// from the raw default Unity white square into sleek floating Dark Navy Material 3 / shadcn
/// rounded popovers with generous padding, subtle hairline borders, crisp typography,
/// and Cyan active checkmark highlights.
/// </summary>
public static class DropdownStyleUpgrader
{
    private static readonly Color PopoverBg = new Color32(19, 38, 66, 252);       // #132642
    private static readonly Color PopoverBorder = new Color32(255, 255, 255, 36); // Crisp hairline
    private static readonly Color ItemHoverBg = new Color32(27, 50, 82, 255);     // #1B3252
    private static readonly Color ItemSelectedBg = new Color32(0, 229, 255, 34);  // Soft cyan tint
    private static readonly Color TextPrimary = new Color32(241, 245, 249, 255);  // #F1F5F9
    private static readonly Color AccentCyan = new Color32(0, 229, 255, 255);     // #00E5FF
    private static readonly Color ScrollTrack = new Color32(11, 25, 44, 180);     // #0B192C
    private static readonly Color ScrollThumb = new Color32(100, 116, 139, 220);  // #64748B

    [MenuItem("PMJWay/UI/Upgrade All Dropdowns (Dark Popover)")]
    public static void UpgradeAllDropdowns()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "PMJWay Dropdown Upgrader",
                "Sila hentikan Play Mode dahulu supaya perubahan kekal disimpan.",
                "OK");
            return;
        }

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("PMJWay Dropdown Upgrader", "Tiada Canvas dijumpai dalam scene ini.", "OK");
            return;
        }

        Sprite roundedCard = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Rounded_20", 128, 20);
        Sprite borderCard = RoundedUiSpriteUtility.GetOrCreateRoundedBorderSprite("UI_Border_28", 128, 28, 3f);
        Sprite pillSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Pill_56", 128, 56);

        ThemeManager theme = Object.FindAnyObjectByType<ThemeManager>();
        TMP_Dropdown[] dropdowns = canvas.GetComponentsInChildren<TMP_Dropdown>(true);
        int upgraded = 0;

        foreach (TMP_Dropdown dd in dropdowns)
        {
            if (dd == null || dd.template == null) continue;

            RectTransform tpl = dd.template;
            Undo.RecordObject(tpl, "Upgrade Dropdown Template");

            // Float slightly below the pill trigger with generous max height
            tpl.anchoredPosition = new Vector2(0f, -12f);
            tpl.sizeDelta = new Vector2(tpl.sizeDelta.x, 460f);

            // Popover rounded dark navy background
            Image tplImg = tpl.GetComponent<Image>();
            if (tplImg != null)
            {
                Undo.RecordObject(tplImg, "Style Dropdown Background");
                tplImg.sprite = roundedCard;
                tplImg.type = Image.Type.Sliced;
                tplImg.color = PopoverBg;
                EditorUtility.SetDirty(tplImg);

                if (theme != null && !theme.cardSurfaces.Contains(tplImg))
                {
                    theme.cardSurfaces.Add(tplImg);
                }
            }

            // Crisp hairline border overlay inside template
            Transform existingBorder = tpl.Find("Border");
            if (existingBorder == null)
            {
                GameObject borderObj = new GameObject("Border", typeof(RectTransform));
                borderObj.layer = tpl.gameObject.layer;
                Undo.RegisterCreatedObjectUndo(borderObj, "Add Dropdown Border");
                borderObj.transform.SetParent(tpl, false);
                borderObj.transform.SetAsLastSibling();

                RectTransform brt = borderObj.GetComponent<RectTransform>();
                brt.anchorMin = Vector2.zero;
                brt.anchorMax = Vector2.one;
                brt.offsetMin = Vector2.zero;
                brt.offsetMax = Vector2.zero;

                Image bImg = borderObj.AddComponent<Image>();
                bImg.sprite = borderCard;
                bImg.type = Image.Type.Sliced;
                bImg.color = PopoverBorder;
                bImg.raycastTarget = false;

                if (theme != null && !theme.borderImages.Contains(bImg))
                {
                    theme.borderImages.Add(bImg);
                }
            }

            // Add vertical padding to Viewport so top/bottom items never clip
            Transform viewport = tpl.Find("Viewport");
            if (viewport != null)
            {
                RectTransform vpRt = viewport.GetComponent<RectTransform>();
                if (vpRt != null)
                {
                    Undo.RecordObject(vpRt, "Pad Dropdown Viewport");
                    vpRt.offsetMin = new Vector2(8f, 12f);
                    vpRt.offsetMax = new Vector2(-22f, -12f);
                }

                // Style Content / Item
                Transform content = viewport.Find("Content");
                if (content != null)
                {
                    Transform item = content.Find("Item");
                    if (item != null)
                    {
                        RectTransform itemRt = item.GetComponent<RectTransform>();
                        if (itemRt != null)
                        {
                            Undo.RecordObject(itemRt, "Resize Dropdown Item");
                            itemRt.sizeDelta = new Vector2(itemRt.sizeDelta.x, 84f);
                        }

                        // Sync Content height slightly larger than item
                        RectTransform contentRt = content.GetComponent<RectTransform>();
                        if (contentRt != null)
                        {
                            Undo.RecordObject(contentRt, "Resize Dropdown Content");
                            contentRt.sizeDelta = new Vector2(contentRt.sizeDelta.x, 96f);
                        }

                        Toggle itemToggle = item.GetComponent<Toggle>();
                        if (itemToggle != null)
                        {
                            Undo.RecordObject(itemToggle, "Style Dropdown Toggle");
                            ColorBlock cb = itemToggle.colors;
                            cb.normalColor = new Color(1f, 1f, 1f, 0f);
                            cb.highlightedColor = ItemHoverBg;
                            cb.pressedColor = ItemSelectedBg;
                            cb.selectedColor = ItemSelectedBg;
                            itemToggle.colors = cb;
                        }

                        Transform itemBg = item.Find("Item Background");
                        if (itemBg != null)
                        {
                            Image bgImg = itemBg.GetComponent<Image>();
                            if (bgImg != null)
                            {
                                Undo.RecordObject(bgImg, "Style Item Background");
                                bgImg.sprite = roundedCard;
                                bgImg.type = Image.Type.Sliced;
                                bgImg.color = Color.white;
                            }
                            RectTransform bgRt = itemBg.GetComponent<RectTransform>();
                            if (bgRt != null)
                            {
                                bgRt.offsetMin = new Vector2(6f, 4f);
                                bgRt.offsetMax = new Vector2(-6f, -4f);
                            }
                        }

                        Transform checkmark = item.Find("Item Checkmark");
                        if (checkmark != null)
                        {
                            Image cmImg = checkmark.GetComponent<Image>();
                            if (cmImg != null)
                            {
                                Undo.RecordObject(cmImg, "Style Item Checkmark");
                                cmImg.color = AccentCyan;
                            }
                            RectTransform cmRt = checkmark.GetComponent<RectTransform>();
                            if (cmRt != null)
                            {
                                cmRt.anchorMin = new Vector2(0f, 0.5f);
                                cmRt.anchorMax = new Vector2(0f, 0.5f);
                                cmRt.pivot = new Vector2(0.5f, 0.5f);
                                cmRt.anchoredPosition = new Vector2(30f, 0f);
                                cmRt.sizeDelta = new Vector2(28f, 28f);
                            }
                        }

                        Transform itemLabel = item.Find("Item Label");
                        if (itemLabel != null)
                        {
                            TMP_Text labelTmp = itemLabel.GetComponent<TMP_Text>();
                            if (labelTmp != null)
                            {
                                Undo.RecordObject(labelTmp, "Style Item Label");
                                labelTmp.color = TextPrimary;
                                labelTmp.fontSize = 26f;
                                labelTmp.alignment = TextAlignmentOptions.MidlineLeft;
                                labelTmp.textWrappingMode = TextWrappingModes.NoWrap;
                                labelTmp.overflowMode = TextOverflowModes.Truncate;
                                if (theme != null && !theme.primaryTexts.Contains(labelTmp))
                                {
                                    theme.primaryTexts.Add(labelTmp);
                                }
                            }
                            RectTransform lblRt = itemLabel.GetComponent<RectTransform>();
                            if (lblRt != null)
                            {
                                lblRt.offsetMin = new Vector2(58f, 4f);
                                lblRt.offsetMax = new Vector2(-24f, -4f);
                            }
                        }
                    }
                }
            }

            // Style Scrollbar into sleek dark pill thumb
            Transform scrollbar = tpl.Find("Scrollbar");
            if (scrollbar != null)
            {
                RectTransform sbRt = scrollbar.GetComponent<RectTransform>();
                if (sbRt != null)
                {
                    Undo.RecordObject(sbRt, "Style Scrollbar");
                    sbRt.sizeDelta = new Vector2(10f, sbRt.sizeDelta.y);
                    sbRt.anchoredPosition = new Vector2(-8f, 0f);
                }

                Image sbBg = scrollbar.GetComponent<Image>();
                if (sbBg != null)
                {
                    Undo.RecordObject(sbBg, "Style Scrollbar Track");
                    sbBg.sprite = pillSprite;
                    sbBg.type = Image.Type.Sliced;
                    sbBg.color = ScrollTrack;
                }

                Transform handle = scrollbar.Find("Sliding Area/Handle");
                if (handle != null)
                {
                    Image hImg = handle.GetComponent<Image>();
                    if (hImg != null)
                    {
                        Undo.RecordObject(hImg, "Style Scrollbar Thumb");
                        hImg.sprite = pillSprite;
                        hImg.type = Image.Type.Sliced;
                        hImg.color = ScrollThumb;
                    }
                }
            }

            // Make dropdown header caption crisp white with ellipsis
            if (dd.captionText != null)
            {
                Undo.RecordObject(dd.captionText, "Style Dropdown Caption");
                dd.captionText.overflowMode = TextOverflowModes.Truncate;
                dd.captionText.textWrappingMode = TextWrappingModes.NoWrap;
            }

            EditorUtility.SetDirty(dd.gameObject);
            upgraded++;
        }

        if (theme != null)
        {
            EditorUtility.SetDirty(theme);
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        EditorUtility.DisplayDialog(
            "PMJWay Dropdown Upgrader",
            $"Siap! {upgraded} dropdown telah dinaik taraf kepada gaya Dark Navy Popover (rounded, padding selesa, tiada teks terpotong).\n\nSila tekan Ctrl+S untuk simpan scene.",
            "OK");
    }
}
#endif
