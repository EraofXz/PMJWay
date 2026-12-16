#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Networking;

/// <summary>
/// Editor workflow tool for blocking out Politeknik Mersing buildings over the 1:1
/// CampusMapPlane satellite map so AR NavMesh paths never cut through walls:
///   1. "Spawn Building Obstacle Cube" -> creates a visible semi-transparent blockout cube under Campus_Buildings.
///   2. "Hide Obstacles & Bake NavMesh" -> marks all Campus_Buildings children Not Walkable, bakes NavMeshSurface,
///      and hides all building MeshRenderers so they stay invisible in the AR camera.
///   3. "Toggle Building Cubes Visibility" -> show/hide cubes anytime while editing on the map.
/// </summary>
public static class CampusObstacleBaker
{
    private const string BuildingsRootName = "Campus_Buildings";

    [MenuItem("PMJWay/Navigation/1. Spawn Building Obstacle Cube")]
    public static void SpawnObstacleCube()
    {
        GameObject root = GameObject.Find(BuildingsRootName);
        if (root == null)
        {
            root = new GameObject(BuildingsRootName);
            Undo.RegisterCreatedObjectUndo(root, "Create Campus_Buildings");
        }

        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = $"Block_Obstacle_{root.transform.childCount + 1}";
        Undo.RegisterCreatedObjectUndo(cube, "Spawn Building Obstacle Cube");
        cube.transform.SetParent(root.transform, false);

        // Place near center of current Scene view camera at Y=2 (4m tall wall)
        Vector3 spawnPos = Vector3.zero;
        if (SceneView.lastActiveSceneView != null)
        {
            Vector3 pivot = SceneView.lastActiveSceneView.pivot;
            spawnPos = new Vector3(pivot.x, 2f, pivot.z);
        }
        else
        {
            spawnPos = new Vector3(0f, 2f, 0f);
        }

        cube.transform.position = spawnPos;
        cube.transform.localScale = new Vector3(14f, 4f, 32f);

        NavMeshModifier mod = cube.AddComponent<NavMeshModifier>();
        mod.overrideArea = true;
        mod.area = 1; // Built-in "Not Walkable"

        Selection.activeGameObject = cube;
        EditorUtility.SetDirty(cube);
        Debug.Log($"[PMJWay Nav] Spawned {cube.name} under {BuildingsRootName}. Move/Rotate/Scale over the satellite roof, then run '2. Hide Obstacles & Bake NavMesh'.");
    }

    [MenuItem("PMJWay/Navigation/2. Hide Obstacles & Bake NavMesh")]
    public static void HideObstaclesAndBakeNavMesh()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("PMJWay NavMesh Baker", "Sila hentikan Play Mode dahulu sebelum Bake NavMesh.", "OK");
            return;
        }

        NavMeshSurface surface = UnityEngine.Object.FindAnyObjectByType<NavMeshSurface>();
        if (surface == null)
        {
            EditorUtility.DisplayDialog("PMJWay NavMesh Baker", "Tiada NavMeshSurface dijumpai dalam scene ini.", "OK");
            return;
        }

        GameObject root = GameObject.Find(BuildingsRootName);
        int carvedCount = 0;

        if (root != null)
        {
            MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            foreach (MeshRenderer mr in renderers)
            {
                if (mr == null) continue;
                Undo.RecordObject(mr.gameObject, "Configure Building Obstacle");

                NavMeshModifier mod = mr.GetComponent<NavMeshModifier>();
                if (mod == null)
                {
                    mod = Undo.AddComponent<NavMeshModifier>(mr.gameObject);
                }
                mod.overrideArea = true;
                mod.area = 1; // Not Walkable

                // Temporarily enable MeshRenderer so NavMeshSurface.BuildNavMesh() carves every block cleanly
                mr.enabled = true;
                carvedCount++;
            }
        }

        Undo.RecordObject(surface, "Bake PMJWay NavMesh");
        surface.BuildNavMesh();
        EditorUtility.SetDirty(surface);

        // Immediately hide all building MeshRenderers and CampusMapPlane so they stay invisible in the AR camera
        if (root != null)
        {
            MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            foreach (MeshRenderer mr in renderers)
            {
                if (mr == null) continue;
                mr.enabled = false;
                EditorUtility.SetDirty(mr);
            }
        }

        GameObject mapPlane = GameObject.Find("CampusMapPlane");
        if (mapPlane != null && mapPlane.TryGetComponent<MeshRenderer>(out MeshRenderer mapMr) && mapMr.enabled)
        {
            Undo.RecordObject(mapMr, "Hide CampusMapPlane MeshRenderer for AR");
            mapMr.enabled = false;
            EditorUtility.SetDirty(mapMr);
        }

        Debug.Log($"[PMJWay Nav] Baked NavMesh with {carvedCount} invisible building obstacle(s) carved out!");
        EditorUtility.DisplayDialog(
            "PMJWay NavMesh Baker",
            $"Siap! NavMesh telah di-bake dengan {carvedCount} blok halangan bangunan (halimunan dalam kamera AR).\n\nJangan lupa tekan Ctrl + S untuk simpan scene!",
            "OK");
    }

    [MenuItem("PMJWay/Navigation/3. Toggle Building Cubes Visibility")]
    public static void ToggleBuildingCubesVisibility()
    {
        GameObject root = GameObject.Find(BuildingsRootName);
        if (root == null)
        {
            EditorUtility.DisplayDialog("PMJWay NavMesh Baker", "Tiada objek Campus_Buildings dijumpai.", "OK");
            return;
        }

        MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>(true);
        if (renderers.Length == 0) return;

        bool targetVisible = !renderers[0].enabled;
        foreach (MeshRenderer mr in renderers)
        {
            if (mr == null) continue;
            Undo.RecordObject(mr, "Toggle Building Obstacle Visibility");
            mr.enabled = targetVisible;
            EditorUtility.SetDirty(mr);
        }

        Debug.Log($"[PMJWay Nav] Building obstacle cubes are now {(targetVisible ? "VISIBLE" : "HIDDEN")}.");
    }

    [MenuItem("PMJWay/Navigation/4. Preview Firebase Pins on Map")]
    public static void PreviewFirebasePinsOnMap()
    {
        const string url = "https://pmjway-5cdb1-default-rtdb.asia-southeast1.firebasedatabase.app/.json";
        string json;
        using (UnityWebRequest req = UnityWebRequest.Get(url))
        {
            req.timeout = 10;
            UnityWebRequestAsyncOperation op = req.SendWebRequest();
            while (!op.isDone)
            {
                System.Threading.Thread.Sleep(15);
            }

            if (req.result != UnityWebRequest.Result.Success)
            {
                EditorUtility.DisplayDialog("PMJWay Pin Preview", $"Gagal baca Firebase: {req.error}", "OK");
                return;
            }
            json = req.downloadHandler.text;
        }

        ClearFirebasePreviewPins();

        GameObject root = new GameObject("Preview_FirebasePins");
        root.tag = "EditorOnly"; // Automatically stripped from Android APK builds!
        Undo.RegisterCreatedObjectUndo(root, "Create Preview_FirebasePins");

        List<LocationData> locations = ParseLocationsFromRootJson(json);
        int pinCount = 0;
        int offMeshCount = 0;

        Material pinMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        pinMat.color = new Color32(0, 229, 255, 255); // Cyan

        Material warnMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        warnMat.color = new Color32(239, 68, 68, 255); // Red if inside obstacle / off NavMesh

        foreach (LocationData loc in locations)
        {
            if (loc == null) continue;
            bool hasCoords = loc.hasCoordinates || Mathf.Abs(loc.posX) > 0.001f || Mathf.Abs(loc.posZ) > 0.001f;
            if (!hasCoords) continue;

            Vector3 pos = new Vector3(loc.posX, 1.5f, loc.posZ);
            bool onNavMesh = NavMesh.SamplePosition(new Vector3(loc.posX, 0f, loc.posZ), out _, 2.0f, NavMesh.AllAreas);
            if (!onNavMesh) offMeshCount++;

            GameObject pin = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pin.name = $"{loc.locationName} ({loc.posX:F1}, {loc.posZ:F1})";
            pin.tag = "EditorOnly";
            pin.transform.SetParent(root.transform, false);
            pin.transform.position = pos;
            pin.transform.localScale = Vector3.one * 2.4f;
            UnityEngine.Object.DestroyImmediate(pin.GetComponent<Collider>());

            Renderer r = pin.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = onNavMesh ? pinMat : warnMat;

            pinCount++;
        }

        Selection.activeGameObject = root;
        Debug.Log($"[PMJWay Nav] Paparkan {pinCount} pin Firebase atas peta ({offMeshCount} pin merah di luar NavMesh).");
        EditorUtility.DisplayDialog(
            "PMJWay Pin Preview",
            $"Berjaya paparkan {pinCount} lokasi Firebase atas peta!\n\n• Pin Biru/Cyan: Atas laluan NavMesh (OK)\n• Pin Merah ({offMeshCount}): Di luar NavMesh / dalam blok bangunan (perlu semak jika ada).",
            "OK");
    }

    [MenuItem("PMJWay/Navigation/5. Clear Firebase Preview Pins")]
    public static void ClearFirebasePreviewPins()
    {
        GameObject existing = GameObject.Find("Preview_FirebasePins");
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing);
        }
    }

    [MenuItem("PMJWay/Navigation/6. Sync Moved Pins to Firebase")]
    public static void OpenPinSyncWindow()
    {
        PinSyncEditorWindow.ShowWindow();
    }

    private sealed class PinSyncEditorWindow : EditorWindow
    {
        private string adminEmail = "admin@pmjway.com";
        private string adminPassword = string.Empty;
        private string statusMessage = "Masukkan kata laluan Admin untuk simpan koordinat pin ke Firebase.";

        public static void ShowWindow()
        {
            PinSyncEditorWindow win = GetWindow<PinSyncEditorWindow>(true, "Sync Pins ke Firebase", true);
            win.minSize = new Vector2(420f, 220f);
            win.maxSize = new Vector2(520f, 260f);
            win.ShowUtility();
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Simpan Koordinat Preview_FirebasePins ke Firebase", EditorStyles.boldLabel);
            EditorGUILayout.Space(6);

            adminEmail = EditorGUILayout.TextField("Emel Admin", adminEmail);
            adminPassword = EditorGUILayout.PasswordField("Kata Laluan", adminPassword);

            EditorGUILayout.Space(10);
            if (GUILayout.Button("SYNC KE FIREBASE SEKARANG", GUILayout.Height(36)))
            {
                SyncPinsNow();
            }

            EditorGUILayout.Space(8);
            EditorGUILayout.HelpBox(statusMessage, MessageType.Info);
        }

        private void SyncPinsNow()
        {
            GameObject root = GameObject.Find("Preview_FirebasePins");
            if (root == null || root.transform.childCount == 0)
            {
                statusMessage = "Tiada Preview_FirebasePins dijumpai dalam scene.";
                return;
            }

            FirebaseAdminService adminSvc = UnityEngine.Object.FindAnyObjectByType<FirebaseAdminService>();
            if (adminSvc == null || string.IsNullOrWhiteSpace(adminSvc.firebaseWebApiKey))
            {
                statusMessage = "Ralat: FirebaseAdminService atau Web API Key tidak dijumpai dalam scene.";
                return;
            }

            if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
            {
                statusMessage = "Sila isi Emel dan Kata Laluan Admin dahulu.";
                return;
            }

            // 1. Sign in via Firebase Auth REST API
            string authUrl = $"https://identitytoolkit.googleapis.com/v1/accounts:signInWithPassword?key={adminSvc.firebaseWebApiKey.Trim()}";
            string authPayload = $"{{\"email\":\"{EscapeJson(adminEmail.Trim())}\",\"password\":\"{EscapeJson(adminPassword)}\",\"returnSecureToken\":true}}";
            string authResp = SendJsonRequest(authUrl, "POST", authPayload, out string authErr);
            if (authResp == null)
            {
                statusMessage = $"Log masuk gagal: {authErr}";
                return;
            }

            Match tokenMatch = Regex.Match(authResp, "\"idToken\"\\s*:\\s*\"([^\"]+)\"");
            if (!tokenMatch.Success)
            {
                statusMessage = "Token pengesahan Firebase tidak ditemui.";
                return;
            }
            string idToken = tokenMatch.Groups[1].Value;

            // 2. Fetch current Firebase locations to map locationName -> Firebase key
            const string dbBase = "https://pmjway-5cdb1-default-rtdb.asia-southeast1.firebasedatabase.app";
            string rootJson = SendGetRequest($"{dbBase}/.json", out string getErr);
            if (rootJson == null)
            {
                statusMessage = $"Gagal baca Firebase: {getErr}";
                return;
            }

            Dictionary<string, KeyedLocation> nameToRecord = ParseKeyedLocations(rootJson);

            int updated = 0;
            int unchanged = 0;
            int unmatched = 0;

            for (int i = 0; i < root.transform.childCount; i++)
            {
                Transform pin = root.transform.GetChild(i);
                string cleanName = StripCoordSuffix(pin.name);

                if (!nameToRecord.TryGetValue(cleanName.ToLowerInvariant(), out KeyedLocation rec))
                {
                    unmatched++;
                    continue;
                }

                float newX = pin.position.x;
                float newZ = pin.position.z;
                bool changed = !rec.data.hasCoordinates ||
                               Mathf.Abs(newX - rec.data.posX) > 0.05f ||
                               Mathf.Abs(newZ - rec.data.posZ) > 0.05f;

                if (!changed)
                {
                    unchanged++;
                    continue;
                }

                rec.data.hasCoordinates = true;
                rec.data.posX = (float)Math.Round(newX, 4);
                rec.data.posZ = (float)Math.Round(newZ, 4);

                string putBody = JsonUtility.ToJson(rec.data);
                string putUrl = $"{dbBase}/{Uri.EscapeDataString(rec.key)}.json?auth={Uri.EscapeDataString(idToken)}";
                string putResp = SendJsonRequest(putUrl, UnityWebRequest.kHttpVerbPUT, putBody, out string putErr);
                if (putResp == null)
                {
                    statusMessage = $"Gagal simpan {cleanName}: {putErr}";
                    return;
                }

                pin.name = $"{rec.data.locationName} ({newX:F1}, {newZ:F1})";
                EditorUtility.SetDirty(pin.gameObject);
                updated++;
            }

            statusMessage = $"Siap! {updated} pin dikemas kini ke Firebase ({unchanged} tidak berubah, {unmatched} tidak dipadan).";
            Debug.Log($"[PMJWay Nav] {statusMessage}");
        }

        private static string StripCoordSuffix(string pinName)
        {
            return Regex.Replace(pinName ?? string.Empty, "\\s*\\([-0-9.]+,\\s*[-0-9.]+\\)$", string.Empty).Trim();
        }

        private static string EscapeJson(string s)
        {
            return (s ?? string.Empty).Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        private static string SendGetRequest(string url, out string error)
        {
            using (UnityWebRequest req = UnityWebRequest.Get(url))
            {
                req.timeout = 15;
                UnityWebRequestAsyncOperation op = req.SendWebRequest();
                while (!op.isDone) System.Threading.Thread.Sleep(15);
                if (req.result != UnityWebRequest.Result.Success)
                {
                    error = req.error;
                    return null;
                }
                error = null;
                return req.downloadHandler.text;
            }
        }

        private static string SendJsonRequest(string url, string method, string jsonBody, out string error)
        {
            string actualMethod = method == "PATCH" ? UnityWebRequest.kHttpVerbPOST : method;
            using (UnityWebRequest req = new UnityWebRequest(url, actualMethod))
            {
                byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
                req.uploadHandler = new UploadHandlerRaw(bodyRaw);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                if (method == "PATCH")
                {
                    req.SetRequestHeader("X-HTTP-Method-Override", "PATCH");
                }
                req.timeout = 15;
                UnityWebRequestAsyncOperation op = req.SendWebRequest();
                while (!op.isDone) System.Threading.Thread.Sleep(15);
                if (req.result != UnityWebRequest.Result.Success)
                {
                    error = $"{req.error} ({req.downloadHandler.text})";
                    return null;
                }
                error = null;
                return req.downloadHandler.text;
            }
        }

        private struct KeyedLocation
        {
            public string key;
            public LocationData data;
        }

        private static Dictionary<string, KeyedLocation> ParseKeyedLocations(string json)
        {
            Dictionary<string, KeyedLocation> map = new Dictionary<string, KeyedLocation>();
            MatchCollection matches = Regex.Matches(json ?? string.Empty, "\"([^\"]+)\"\\s*:\\s*(\\{[^{}]*\\})");
            foreach (Match m in matches)
            {
                string key = m.Groups[1].Value;
                if (string.Equals(key, "feedback", StringComparison.OrdinalIgnoreCase)) continue;
                try
                {
                    LocationData item = JsonUtility.FromJson<LocationData>(m.Groups[2].Value);
                    if (item != null && !string.IsNullOrWhiteSpace(item.locationName))
                    {
                        map[item.locationName.Trim().ToLowerInvariant()] = new KeyedLocation { key = key, data = item };
                    }
                }
                catch (Exception) { }
            }
            return map;
        }
    }

    private static List<LocationData> ParseLocationsFromRootJson(string json)
    {
        List<LocationData> list = new List<LocationData>();
        if (string.IsNullOrWhiteSpace(json)) return list;

        // Match each top-level object entry excluding "feedback"
        MatchCollection matches = Regex.Matches(json, "\"([^\"]+)\"\\s*:\\s*(\\{[^{}]*\\})");
        foreach (Match m in matches)
        {
            string key = m.Groups[1].Value;
            if (string.Equals(key, "feedback", StringComparison.OrdinalIgnoreCase)) continue;
            string objJson = m.Groups[2].Value;
            try
            {
                LocationData item = JsonUtility.FromJson<LocationData>(objJson);
                if (item != null && !string.IsNullOrWhiteSpace(item.locationName))
                {
                    list.Add(item);
                }
            }
            catch (Exception)
            {
                // Skip non-location objects
            }
        }
        return list;
    }
}
#endif
