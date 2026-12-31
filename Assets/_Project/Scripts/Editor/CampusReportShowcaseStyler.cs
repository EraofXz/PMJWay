#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// One-click Editor tool that toggles Campus_Buildings between:
/// 1. "3D Architectural Report View" — crisp matte clay/slate stylized 3D buildings
///    ideal for FYP Chapter 4 screenshots, presentation slides, and cover banners.
/// 2. "Restore Hidden AR Mode" — hides Campus_Buildings & CampusMapPlane renderers
///    so live Android AR navigation remains clean and fast at 60 FPS.
/// </summary>
public static class CampusReportShowcaseStyler
{
    private const string BuildingsRootName = "Campus_Buildings";
    private const string MapPlaneName = "CampusMapPlane";
    private const string MaterialFolder = "Assets/_Project/Materials";
    private const string ClayMaterialPath = "Assets/_Project/Materials/Mat_ReportBuildingClay.mat";
    private const string GroundMaterialPath = "Assets/_Project/Materials/Mat_ReportGroundSlate.mat";
    private const string OrigGroundMatPrefKey = "PMJWay_ReportView_OrigGroundMatPath";

    [MenuItem("PMJWay/Campus Map/1. Enable 3D Architectural Report View")]
    public static void EnableArchitecturalView()
    {
        GameObject root = GameObject.Find(BuildingsRootName);
        if (root == null)
        {
            EditorUtility.DisplayDialog(
                "PMJWay 3D Report View",
                $"'{BuildingsRootName}' tidak dijumpai dalam scene ini.",
                "OK");
            return;
        }

        Material clayMat = GetOrCreateClayMaterial();
        MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>(true);
        int count = 0;

        foreach (MeshRenderer mr in renderers)
        {
            if (mr == null) continue;
            Undo.RecordObject(mr, "Apply Architectural Clay Material");
            mr.sharedMaterial = clayMat;
            mr.enabled = true;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;
            EditorUtility.SetDirty(mr);
            count++;
        }

        // Switch CampusMapPlane to matte dark slate (removes Chrome browser frame & sun glare)
        GameObject mapPlane = GameObject.Find(MapPlaneName);
        if (mapPlane != null)
        {
            MeshRenderer mapMr = mapPlane.GetComponent<MeshRenderer>();
            if (mapMr != null)
            {
                if (mapMr.sharedMaterial != null && AssetDatabase.GetAssetPath(mapMr.sharedMaterial) != GroundMaterialPath)
                {
                    EditorPrefs.SetString(OrigGroundMatPrefKey, AssetDatabase.GetAssetPath(mapMr.sharedMaterial));
                }
                Undo.RecordObject(mapMr, "Apply Dark Slate Blueprint Ground");
                mapMr.sharedMaterial = GetOrCreateGroundMaterial();
                mapMr.enabled = true;
                mapMr.receiveShadows = true;
                EditorUtility.SetDirty(mapMr);
            }
        }

        // Automatically tilt Scene View into a crisp 3D Isometric angle centered on Campus_Buildings
        Selection.activeGameObject = root;
        if (SceneView.lastActiveSceneView != null)
        {
            SceneView sv = SceneView.lastActiveSceneView;
            sv.orthographic = false;
            sv.rotation = Quaternion.Euler(38f, -32f, 0f);
            sv.FrameSelected();
            sv.Repaint();
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorUtility.DisplayDialog(
            "PMJWay 3D Report View",
            $"Siap! {count} blok bangunan kini dipaparkan dalam gaya '3D Architectural Blueprint' (lantai matte #0F172A, tiada silau & tiada bar Chrome)!\n\n" +
            "Tips Screenshot Laporan:\n" +
            "• Scene View dah dilaras terus ke sudut 3D serong — cuma zoom sikit ikut citarasa.\n" +
            "• Bila siap screenshot, klik menu:\n" +
            "  'PMJWay > Campus Map > 2. Restore Hidden AR Mode'\n" +
            "  sebelum Build APK supaya kamera AR kekal bersih!",
            "OK");
    }

    [MenuItem("PMJWay/Campus Map/2. Restore Hidden AR Mode")]
    public static void RestoreHiddenArMode()
    {
        int hidden = 0;

        GameObject root = GameObject.Find(BuildingsRootName);
        if (root != null)
        {
            MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            foreach (MeshRenderer mr in renderers)
            {
                if (mr == null) continue;
                Undo.RecordObject(mr, "Hide Campus_Buildings for AR");
                mr.enabled = false;
                EditorUtility.SetDirty(mr);
                hidden++;
            }
        }

        GameObject mapPlane = GameObject.Find(MapPlaneName);
        if (mapPlane != null)
        {
            MeshRenderer mapMr = mapPlane.GetComponent<MeshRenderer>();
            if (mapMr != null)
            {
                Undo.RecordObject(mapMr, "Restore CampusMapPlane material & hide for AR");
                string origPath = EditorPrefs.GetString(OrigGroundMatPrefKey, string.Empty);
                if (!string.IsNullOrEmpty(origPath))
                {
                    Material origMat = AssetDatabase.LoadAssetAtPath<Material>(origPath);
                    if (origMat != null)
                    {
                        mapMr.sharedMaterial = origMat;
                    }
                }
                mapMr.enabled = false;
                EditorUtility.SetDirty(mapMr);
            }
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorUtility.DisplayDialog(
            "PMJWay AR Mode Restored",
            $"Selesai! {hidden} blok bangunan & CampusMapPlane telah disorok semula untuk mod AR 60 FPS.\n\nSila tekan Ctrl+S sebelum Build APK.",
            "OK");
    }

    private static Material GetOrCreateClayMaterial()
    {
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(ClayMaterialPath);
        if (existing != null) return existing;

        if (!AssetDatabase.IsValidFolder(MaterialFolder))
        {
            AssetDatabase.CreateFolder("Assets/_Project", "Materials");
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Material mat = new Material(shader);
        mat.name = "Mat_ReportBuildingClay";

        // Crisp architectural matte off-white/slate tone (#DCE5EF)
        Color clayColor = new Color32(220, 229, 239, 255);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", clayColor);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", clayColor);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.18f);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.05f);

        AssetDatabase.CreateAsset(mat, ClayMaterialPath);
        AssetDatabase.SaveAssets();
        return mat;
    }

    private static Material GetOrCreateGroundMaterial()
    {
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(GroundMaterialPath);
        if (existing != null) return existing;

        if (!AssetDatabase.IsValidFolder(MaterialFolder))
        {
            AssetDatabase.CreateFolder("Assets/_Project", "Materials");
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Material mat = new Material(shader);
        mat.name = "Mat_ReportGroundSlate";

        // Matte dark blueprint slate (#0F172A) — zero glare, clean Apple Maps vibe
        Color slateColor = new Color32(15, 23, 42, 255);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", slateColor);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", slateColor);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.0f);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.0f);

        AssetDatabase.CreateAsset(mat, GroundMaterialPath);
        AssetDatabase.SaveAssets();
        return mat;
    }
}
#endif
