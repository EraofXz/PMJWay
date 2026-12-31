#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-click Editor tool that places a sleek animated Map Pin beside Hero_Welcome
/// on Panel_MainMenu (balanced right-side focal element inspired by modern Soft/Bento UIs).
/// Safe to run repeatedly (idempotent) and automatically reserves space so Hero text never overlaps.
/// </summary>
public static class HeroPinCreator
{
    private const string PinContainerName = "Hero_AnimatedPin";

    [MenuItem("PMJWay/UI/Add Animated Hero Pin (Main Menu)")]
    public static void AddAnimatedHeroPin()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "PMJWay Animated Hero Pin",
                "Sila hentikan Play Mode dahulu supaya perubahan kekal disimpan.",
                "OK");
            return;
        }

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("PMJWay Animated Hero Pin", "Tiada Canvas dijumpai dalam scene ini.", "OK");
            return;
        }

        Transform mainMenu = canvas.transform.Find("Panel_MainMenu");
        if (mainMenu == null)
        {
            EditorUtility.DisplayDialog("PMJWay Animated Hero Pin", "Panel_MainMenu tidak dijumpai di bawah Canvas.", "OK");
            return;
        }

        Transform contentRoot = mainMenu.Find("Scroll_MainMenu/Viewport/Content");
        if (contentRoot == null) contentRoot = mainMenu;

        Transform hero = contentRoot.Find("Hero_Welcome");
        if (hero == null && contentRoot != mainMenu) hero = mainMenu.Find("Hero_Welcome");
        if (hero == null)
        {
            EditorUtility.DisplayDialog("PMJWay Animated Hero Pin", "Hero_Welcome tidak dijumpai di dalam Panel_MainMenu.", "OK");
            return;
        }

        RectTransform heroRt = hero.GetComponent<RectTransform>();
        if (heroRt == null) return;

        // Remove existing instances so tool is 100% idempotent
        Transform existing = contentRoot.Find(PinContainerName);
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing.gameObject);
        }
        if (contentRoot != mainMenu)
        {
            Transform existingOuter = mainMenu.Find(PinContainerName);
            if (existingOuter != null)
            {
                Undo.DestroyObjectImmediate(existingOuter.gameObject);
            }
        }

        // Reserve clean breathing room on the right of Hero_Welcome so text never collides with the pin
        Undo.RecordObject(heroRt, "Make room for Hero_AnimatedPin");
        heroRt.offsetMax = new Vector2(-216f, heroRt.offsetMax.y);
        EditorUtility.SetDirty(heroRt);

        AssetDatabase.Refresh();
        Sprite heroLogo = LoadOrImportSprite("Assets/_Project/UI/Splash/UI_Hero_PMJWayPin.png");
        Sprite radialGlow = LoadOrImportSprite("Assets/_Project/UI/Splash/UI_RadialGlow.png");
        Sprite pinSprite = heroLogo != null ? heroLogo : RoundedUiSpriteUtility.GetOrCreateIconSprite("Pin");
        Sprite circleSprite = RoundedUiSpriteUtility.GetOrCreateRoundedSprite("UI_Pill_56", 128, 56);
        Sprite borderCircle = RoundedUiSpriteUtility.GetOrCreateRoundedBorderSprite("UI_Border_Circle_64", 128, 64, 4f);

        // Container anchored top-right aligned vertically with Hero_Welcome
        GameObject container = new GameObject(PinContainerName, typeof(RectTransform));
        container.layer = contentRoot.gameObject.layer;
        Undo.RegisterCreatedObjectUndo(container, "Create Hero_AnimatedPin");
        container.transform.SetParent(contentRoot, false);

        RectTransform cRt = container.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(1f, 1f);
        cRt.anchorMax = new Vector2(1f, 1f);
        cRt.pivot = new Vector2(1f, 1f);
        cRt.anchoredPosition = new Vector2(-48f, heroRt.anchoredPosition.y + 4f);
        cRt.sizeDelta = new Vector2(156f, 156f);

        // Transparent raycast target so user can tap the pin for bounce feedback
        Image hitArea = container.AddComponent<Image>();
        hitArea.color = new Color(1f, 1f, 1f, 0f);
        hitArea.raycastTarget = true;

        // 1. Soft feathered radial glow halo behind the pin
        GameObject haloObj = CreateChild("Halo", container.transform, new Vector2(180f, 180f), new Vector2(0f, 4f));
        Image haloImg = haloObj.AddComponent<Image>();
        haloImg.sprite = radialGlow != null ? radialGlow : circleSprite;
        haloImg.type = Image.Type.Simple;
        haloImg.preserveAspect = true;
        haloImg.color = new Color32(0, 229, 255, 72);
        haloImg.raycastTarget = false;

        // 2. Expanding true circular radar / GPS pulse ring at the base
        GameObject pulseObj = CreateChild("PulseRing", container.transform, new Vector2(116f, 116f), new Vector2(0f, -38f));
        Image pulseImg = pulseObj.AddComponent<Image>();
        pulseImg.sprite = borderCircle;
        pulseImg.type = Image.Type.Simple;
        pulseImg.preserveAspect = true;
        pulseImg.color = new Color32(0, 229, 255, 145);
        pulseImg.raycastTarget = false;

        // 3. Ground oval shadow
        GameObject shadowObj = CreateChild("Shadow", container.transform, new Vector2(74f, 20f), new Vector2(0f, -52f));
        Image shadowImg = shadowObj.AddComponent<Image>();
        shadowImg.sprite = circleSprite;
        shadowImg.type = Image.Type.Sliced;
        shadowImg.color = new Color32(0, 229, 255, 65);
        shadowImg.raycastTarget = false;

        // 4. Glossy official PMJWay Hero Pin
        GameObject pinObj = CreateChild("PinIcon", container.transform, new Vector2(124f, 124f), new Vector2(0f, 8f));
        Image pinImg = pinObj.AddComponent<Image>();
        pinImg.sprite = pinSprite;
        pinImg.preserveAspect = true;
        pinImg.color = heroLogo != null ? Color.white : (Color)new Color32(0, 229, 255, 255);
        pinImg.raycastTarget = false;

        // Wire HeroPinAnimator
        HeroPinAnimator anim = container.AddComponent<HeroPinAnimator>();
        anim.preservePinColor = heroLogo != null;
        anim.pinRect = pinObj.GetComponent<RectTransform>();
        anim.shadowRect = shadowObj.GetComponent<RectTransform>();
        anim.pulseRingRect = pulseObj.GetComponent<RectTransform>();
        anim.pinImage = pinImg;
        anim.pulseRingImage = pulseImg;
        anim.haloImage = haloImg;
        anim.shadowImage = shadowImg;
        anim.ApplyThemeColors(ThemeManager.UseLightTheme);

        EditorUtility.SetDirty(container);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        Selection.activeGameObject = container;
        EditorUtility.DisplayDialog(
            "PMJWay Animated Hero Pin",
            "Siap! Pin peta animasi telah ditambah di sebelah kanan Hero_Welcome.\n\nSila tekan Ctrl+S untuk simpan scene dan tekan Play untuk lihat animasinya!",
            "OK");
    }

    private static Sprite LoadOrImportSprite(string assetPath)
    {
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp != null && (imp.textureType != TextureImporterType.Sprite || !imp.alphaIsTransparency))
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static GameObject CreateChild(string name, Transform parent, Vector2 size, Vector2 pos)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return go;
    }
}
#endif
