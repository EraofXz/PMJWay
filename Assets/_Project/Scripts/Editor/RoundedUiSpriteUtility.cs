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
    /// Generates and caches a crisp 9-sliced hollow rounded border sprite in Assets/_Project/UI/
    /// so cards and pills get Figma-sharp Cyan/Amber strokes without jagged Outline artifacts.
    /// </summary>
    public static Sprite GetOrCreateRoundedBorderSprite(string fileName, int size, int radius, float strokeWidth = 3f)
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

        Texture2D tex = BuildRoundedBorderTexture(size, radius, strokeWidth);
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

    private static Texture2D BuildRoundedBorderTexture(int size, int radius, float strokeWidth)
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

                // Outer edge at dist = 0, inner edge at dist = -strokeWidth
                float outerAlpha = Mathf.Clamp01(0.5f - dist / 1.5f);
                float innerAlpha = Mathf.Clamp01(0.5f + (dist + strokeWidth) / 1.5f);
                float alpha = outerAlpha * innerAlpha;

                byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, a);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();
        return tex;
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

    public static Sprite GetOrCreateIconSprite(string iconName)
    {
        if (!AssetDatabase.IsValidFolder("Assets/_Project"))
        {
            AssetDatabase.CreateFolder("Assets", "_Project");
        }

        if (!AssetDatabase.IsValidFolder(UiFolder))
        {
            AssetDatabase.CreateFolder("Assets/_Project", "UI");
        }

        string assetPath = $"{UiFolder}/UI_Icon_{iconName}.png";
        Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (existing != null)
        {
            return existing;
        }

        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            float ny = ((y + 0.5f) / size) * 2f - 1f; // -1 (bottom) .. +1 (top)
            for (int x = 0; x < size; x++)
            {
                float nx = ((x + 0.5f) / size) * 2f - 1f; // -1 (left) .. +1 (right)
                float sd = EvalIconSdf(iconName, nx, ny);
                float alpha = Mathf.Clamp01(0.5f - sd / 0.032f);
                byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, a);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();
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

    private static float EvalIconSdf(string name, float x, float y)
    {
        switch (name)
        {
            case "Search":
            {
                float ring = Mathf.Abs(Mathf.Sqrt((x + 0.14f) * (x + 0.14f) + (y - 0.14f) * (y - 0.14f)) - 0.42f) - 0.075f;
                float handle = SdSegment(x, y, 0.16f, -0.16f, 0.62f, -0.62f) - 0.08f;
                return Mathf.Min(ring, handle);
            }
            case "Mic":
            {
                float capsule = SdSegment(x, y, 0f, 0.08f, 0f, 0.46f) - 0.20f;
                float arcRing = Mathf.Abs(Mathf.Sqrt(x * x + (y - 0.08f) * (y - 0.08f)) - 0.36f) - 0.065f;
                float arcMask = y > 0.12f ? 1f : arcRing;
                float stem = SdSegment(x, y, 0f, -0.28f, 0f, -0.60f) - 0.065f;
                float baseBar = SdSegment(x, y, -0.24f, -0.60f, 0.24f, -0.60f) - 0.065f;
                return Mathf.Min(Mathf.Min(capsule, arcMask), Mathf.Min(stem, baseBar));
            }
            case "Gps":
            {
                float ring = Mathf.Abs(Mathf.Sqrt(x * x + y * y) - 0.44f) - 0.065f;
                float dot = Mathf.Sqrt(x * x + y * y) - 0.16f;
                float t1 = SdSegment(x, y, 0f, 0.44f, 0f, 0.72f) - 0.06f;
                float t2 = SdSegment(x, y, 0f, -0.44f, 0f, -0.72f) - 0.06f;
                float t3 = SdSegment(x, y, 0.44f, 0f, 0.72f, 0f) - 0.06f;
                float t4 = SdSegment(x, y, -0.44f, 0f, -0.72f, 0f) - 0.06f;
                return Mathf.Min(Mathf.Min(ring, dot), Mathf.Min(Mathf.Min(t1, t2), Mathf.Min(t3, t4)));
            }
            case "Home":
            {
                float r1 = SdSegment(x, y, -0.62f, 0.08f, 0f, 0.62f) - 0.075f;
                float r2 = SdSegment(x, y, 0f, 0.62f, 0.62f, 0.08f) - 0.075f;
                float w1 = SdSegment(x, y, -0.44f, 0.18f, -0.44f, -0.56f) - 0.075f;
                float w2 = SdSegment(x, y, 0.44f, 0.18f, 0.44f, -0.56f) - 0.075f;
                float fl = SdSegment(x, y, -0.44f, -0.56f, 0.44f, -0.56f) - 0.075f;
                float door = SdBox(x, y + 0.34f, 0.15f, 0.22f);
                return Mathf.Min(Mathf.Min(Mathf.Min(r1, r2), Mathf.Min(w1, w2)), Mathf.Min(fl, door));
            }
            case "Nav":
            {
                float e1 = SdSegment(x, y, 0f, 0.66f, -0.52f, -0.56f) - 0.075f;
                float e2 = SdSegment(x, y, 0f, 0.66f, 0.52f, -0.56f) - 0.075f;
                float e3 = SdSegment(x, y, -0.52f, -0.56f, 0f, -0.26f) - 0.075f;
                float e4 = SdSegment(x, y, 0.52f, -0.56f, 0f, -0.26f) - 0.075f;
                return Mathf.Min(Mathf.Min(e1, e2), Mathf.Min(e3, e4));
            }
            case "Profile":
            {
                float head = Mathf.Abs(Mathf.Sqrt(x * x + (y - 0.32f) * (y - 0.32f)) - 0.24f) - 0.07f;
                float shoulders = Mathf.Abs(Mathf.Sqrt(x * x + (y + 0.56f) * (y + 0.56f)) - 0.52f) - 0.075f;
                float shoulderMask = y < -0.56f ? 1f : shoulders;
                return Mathf.Min(head, shoulderMask);
            }
            case "Calendar":
            {
                float outer = Mathf.Abs(SdBox(x, y + 0.06f, 0.54f, 0.46f)) - 0.065f;
                float bar = SdSegment(x, y, -0.52f, 0.16f, 0.52f, 0.16f) - 0.06f;
                float p1 = SdSegment(x, y, -0.26f, 0.36f, -0.26f, 0.60f) - 0.065f;
                float p2 = SdSegment(x, y, 0.26f, 0.36f, 0.26f, 0.60f) - 0.065f;
                return Mathf.Min(Mathf.Min(outer, bar), Mathf.Min(p1, p2));
            }
            case "Camera":
            {
                float body = Mathf.Abs(SdBox(x, y + 0.08f, 0.58f, 0.38f)) - 0.065f;
                float topBump = Mathf.Abs(SdBox(x, y - 0.36f, 0.22f, 0.10f)) - 0.06f;
                float lens = Mathf.Abs(Mathf.Sqrt(x * x + (y + 0.08f) * (y + 0.08f)) - 0.21f) - 0.06f;
                return Mathf.Min(Mathf.Min(body, topBump), lens);
            }
            case "Star":
            {
                // 5-pointed star SDF centered at (0, 0)
                float angle = Mathf.Atan2(y, x) - Mathf.PI * 0.5f;
                float sector = Mathf.PI * 2f / 5f;
                float a = ((angle % sector) + sector) % sector;
                if (a > sector * 0.5f) a = sector - a;
                float r = Mathf.Sqrt(x * x + y * y);
                float px = r * Mathf.Cos(a);
                float py = r * Mathf.Sin(a);
                // Line from outer tip (0.72, 0) to inner valley (0.31*cos(36°), 0.31*sin(36°))
                float vx = 0.31f * Mathf.Cos(sector * 0.5f);
                float vy = 0.31f * Mathf.Sin(sector * 0.5f);
                float ex = vx - 0.72f;
                float ey = vy;
                float len = Mathf.Sqrt(ex * ex + ey * ey);
                // Signed distance to star edge (negative inside)
                float nxEdge = ey / len;
                float nyEdge = -ex / len;
                return (px - 0.72f) * nxEdge + py * nyEdge;
            }
            case "Pin":
            default:
            {
                float head = Mathf.Sqrt(x * x + (y - 0.18f) * (y - 0.18f)) - 0.44f;
                float tail1 = SdSegment(x, y, -0.28f, -0.06f, 0f, -0.66f) - 0.14f;
                float tail2 = SdSegment(x, y, 0.28f, -0.06f, 0f, -0.66f) - 0.14f;
                float body = Mathf.Min(head, Mathf.Min(tail1, tail2));
                float hole = Mathf.Sqrt(x * x + (y - 0.18f) * (y - 0.18f)) - 0.18f;
                return Mathf.Max(body, -hole);
            }
        }
    }

    private static float SdSegment(float px, float py, float ax, float ay, float bx, float by)
    {
        float pax = px - ax, pay = py - ay;
        float bax = bx - ax, bay = by - ay;
        float h = Mathf.Clamp01((pax * bax + pay * bay) / Mathf.Max(0.0001f, bax * bax + bay * bay));
        float dx = pax - bax * h;
        float dy = pay - bay * h;
        return Mathf.Sqrt(dx * dx + dy * dy);
    }

    private static float SdBox(float px, float py, float bx, float by)
    {
        float dx = Mathf.Abs(px) - bx;
        float dy = Mathf.Abs(py) - by;
        float ox = Mathf.Max(dx, 0f);
        float oy = Mathf.Max(dy, 0f);
        return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(dx, dy), 0f);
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
