#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Generates and caches crisp anti-aliased 9-sliced rounded rectangle sprites in Assets/_Project/UI/
/// so uGUI cards, badges, checkboxes, and pill buttons render with smooth Material 3 corners.
/// </summary>
public static class RoundedUiSpriteUtility
{
    private const string UiFolder = "Assets/_Project/UI";

    public static Sprite GetOrCreateRoundedSprite(string fileName, int size, int radius)
    {
        if (!AssetDatabase.IsValidFolder("Assets/_Project"))
        {
            AssetDatabase.CreateFolder("Assets", "_Project");
        }

        if (!AssetDatabase.IsValidFolder(UiFolder))
        {
            AssetDatabase.CreateFolder("Assets/_Project", "UI");
        }

        string assetPath = $"{UiFolder}/{fileName}.png";
        Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (existing != null)
        {
            return existing;
        }

        Texture2D tex = BuildRoundedRectTexture(size, radius);
        byte[] pngBytes = tex.EncodeToPNG();
        Object.DestroyImmediate(tex);

        string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
        File.WriteAllBytes(fullPath, pngBytes);

        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.filterMode = FilterMode.Bilinear;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;

            float b = Mathf.Min(radius + 2, size / 2f - 1f);
            importer.spriteBorder = new Vector4(b, b, b, b);
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    /// <summary>
    /// Generates and caches a crisp 128x128 white anti-aliased Settings Gear icon sprite
    /// in Assets/_Project/UI/ so UI buttons don't depend on missing TMP unicode glyphs.
    /// </summary>
    public static Sprite GetOrCreateGearIconSprite()
    {
        if (!AssetDatabase.IsValidFolder("Assets/_Project"))
        {
            AssetDatabase.CreateFolder("Assets", "_Project");
        }

        if (!AssetDatabase.IsValidFolder(UiFolder))
        {
            AssetDatabase.CreateFolder("Assets/_Project", "UI");
        }

        string assetPath = $"{UiFolder}/UI_Icon_Gear.png";
        Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (existing != null)
        {
            return existing;
        }

        const int size = 128;
        Texture2D tex = BuildGearTexture(size);
        byte[] pngBytes = tex.EncodeToPNG();
        Object.DestroyImmediate(tex);

        string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
        File.WriteAllBytes(fullPath, pngBytes);

        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.filterMode = FilterMode.Bilinear;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static Texture2D BuildGearTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[size * size];

        float half = size * 0.5f;
        float outerBase = size * 0.34f;
        float toothAmp = size * 0.085f;
        float holeRadius = size * 0.15f;
        const int teeth = 8;

        for (int y = 0; y < size; y++)
        {
            float dy = (y + 0.5f) - half;
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) - half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float angle = Mathf.Atan2(dy, dx);

                // Smoothly squared cosine wave for 8 gear teeth
                float wave = Mathf.Cos(angle * teeth);
                float toothFactor = Mathf.Clamp01((wave + 0.15f) * 2.2f);
                float gearRadius = outerBase + toothFactor * toothAmp;

                float outerAlpha = Mathf.Clamp01(0.5f - (r - gearRadius) / 1.8f);
                float innerAlpha = Mathf.Clamp01(0.5f + (r - holeRadius) / 1.8f);
                float alpha = outerAlpha * innerAlpha;

                byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, a);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();
        return tex;
    }

    private static Texture2D BuildRoundedRectTexture(int size, int radius)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[size * size];

        float r = Mathf.Clamp(radius, 1f, size * 0.5f);
        float half = size * 0.5f;
        float innerHalf = half - r;

        for (int y = 0; y < size; y++)
        {
            float dy = Mathf.Abs((y + 0.5f) - half) - innerHalf;
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs((x + 0.5f) - half) - innerHalf;
                float qx = Mathf.Max(dx, 0f);
                float qy = Mathf.Max(dy, 0f);
                float dist = Mathf.Sqrt(qx * qx + qy * qy) + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;

                // 1.5px anti-aliased edge
                float alpha = Mathf.Clamp01(0.5f - dist / 1.5f);
                byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, a);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();
        return tex;
    }
}
#endif
