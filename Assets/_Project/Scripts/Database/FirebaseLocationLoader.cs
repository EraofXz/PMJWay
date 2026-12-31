using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Fetches one or multiple campus locations from Firebase Realtime Database via REST API (.json)
/// without requiring external JSON packages or heavy SDK setup.
/// Supports both a single flat LocationData JSON object and a multi-location map/dictionary.
/// </summary>
public class FirebaseLocationLoader : MonoBehaviour
{
    [Header("Firebase Realtime Database")]
    [Tooltip("Your Firebase Realtime Database URL (no trailing slash).")]
    public string databaseUrl = "https://pmjway-5cdb1-default-rtdb.asia-southeast1.firebasedatabase.app";

    [Tooltip("Database path to fetch (e.g., 'locations' or 'locations/makmal_fhy1').")]
    public string locationPath = "locations";

    [Header("Optional UI Output")]
    [Tooltip("Optional TextMeshPro text to display the fetched location info on screen.")]
    public TMP_Text locationInfoText;

    [Header("Latest Fetched Data (Read-Only)")]
    [SerializeField] private LocationData loadedLocation;

    [Tooltip("All locations loaded from Firebase Realtime Database.")]
    public List<LocationData> LoadedLocations = new List<LocationData>();

    /// <summary>
    /// Fired whenever FetchLocationRoutine finishes parsing location data from Firebase.
    /// </summary>
    public event Action<List<LocationData>> OnLocationsLoaded;

    private void Start()
    {
        StartCoroutine(FetchLocationRoutine());
    }

    private const string PrefLocationsCacheKey = "PMJWay_LocationsCache_v1";
    private const string PrefLocationsCacheTimeKey = "PMJWay_LocationsCacheTime_v1";

    /// <summary>
    /// True when locations were restored from local offline cache due to network issues.
    /// </summary>
    public bool IsUsingOfflineCache { get; private set; }

    /// <summary>
    /// Downloads JSON from Firebase Realtime Database and parses it into LoadedLocations.
    /// Automatically caches successful responses locally and falls back to offline cache
    /// when campus Wi-Fi or mobile data is unavailable.
    /// </summary>
    public IEnumerator FetchLocationRoutine()
    {
        string url = $"{databaseUrl.TrimEnd('/')}/{locationPath.Trim('/')}.json";
        Debug.Log($"[PMJWay Firebase] Fetching: {url}");

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.timeout = 8;
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"[PMJWay Firebase] Network error: {request.error}. Trying offline cache...");
                if (TryLoadFromOfflineCache())
                {
                    yield break;
                }

                if (locationInfoText != null)
                {
                    locationInfoText.text = SettingsManager.UseEnglish
                        ? "Offline and no cached campus data available."
                        : "Tiada internet & tiada data cache lokasi.";
                }
                yield break;
            }

            string json = request.downloadHandler.text;
            Debug.Log($"[PMJWay Firebase] Raw JSON length: {json?.Length ?? 0}");

            if (string.IsNullOrWhiteSpace(json) || json.Trim() == "null")
            {
                Debug.LogWarning("[PMJWay Firebase] Data kosong (null).");
                LoadedLocations = new List<LocationData>();
                loadedLocation = null;
                IsUsingOfflineCache = false;
                OnLocationsLoaded?.Invoke(LoadedLocations);
                yield break;
            }

            IsUsingOfflineCache = false;
            LoadedLocations = ParseLocationsFromJson(json);
            loadedLocation = LoadedLocations.Count > 0 ? LoadedLocations[0] : null;

            if (LoadedLocations.Count > 0)
            {
                PlayerPrefs.SetString(PrefLocationsCacheKey, json);
                PlayerPrefs.SetString(PrefLocationsCacheTimeKey, DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
                PlayerPrefs.Save();
            }

            Debug.Log($"[PMJWay Firebase] Loaded {LoadedLocations.Count} location(s) & cached offline.");

            if (loadedLocation != null && locationInfoText != null)
            {
                if (LoadedLocations.Count == 1)
                {
                    locationInfoText.text =
                        $"{loadedLocation.locationName} ({loadedLocation.block}, {loadedLocation.floor})\n" +
                        $"Status: {loadedLocation.status} | {loadedLocation.description}";
                }
                else
                {
                    locationInfoText.text =
                        $"{loadedLocation.locationName} ({loadedLocation.block}, {loadedLocation.floor})\n" +
                        $"Status: {loadedLocation.status} | +{LoadedLocations.Count - 1} lokasi lain dimuatkan";
                }
            }

            OnLocationsLoaded?.Invoke(LoadedLocations);
        }
    }

    private bool TryLoadFromOfflineCache()
    {
        string cachedJson = PlayerPrefs.GetString(PrefLocationsCacheKey, string.Empty);
        if (string.IsNullOrWhiteSpace(cachedJson))
        {
            return false;
        }

        List<LocationData> parsed = ParseLocationsFromJson(cachedJson);
        if (parsed == null || parsed.Count == 0)
        {
            return false;
        }

        LoadedLocations = parsed;
        loadedLocation = parsed[0];
        IsUsingOfflineCache = true;

        string cachedTime = PlayerPrefs.GetString(PrefLocationsCacheTimeKey, string.Empty);
        Debug.Log($"[PMJWay Firebase] Loaded {parsed.Count} location(s) from offline cache ({cachedTime}).");

        if (locationInfoText != null)
        {
            locationInfoText.text = SettingsManager.UseEnglish
                ? $"Offline mode: {parsed.Count} cached locations ({cachedTime})"
                : $"Mod luar talian: {parsed.Count} lokasi cache ({cachedTime})";
        }

        OnLocationsLoaded?.Invoke(LoadedLocations);
        return true;
    }

    /// <summary>
    /// Filters LoadedLocations by keyword (case-insensitive substring match on locationName,
    /// block, floor, and description) and optional category (ignored when empty or "Semua").
    /// </summary>
    public List<LocationData> FilterLocations(string keyword, string category = "Semua")
    {
        List<LocationData> results = new List<LocationData>();
        if (LoadedLocations == null || LoadedLocations.Count == 0)
        {
            return results;
        }

        string normalizedKeyword = string.IsNullOrWhiteSpace(keyword) ? string.Empty : keyword.Trim();
        bool filterByCategory = !string.IsNullOrWhiteSpace(category) &&
                                !string.Equals(category.Trim(), "Semua", StringComparison.OrdinalIgnoreCase);
        string normalizedCategory = filterByCategory ? category.Trim() : string.Empty;

        foreach (LocationData loc in LoadedLocations)
        {
            if (loc == null) continue;

            if (filterByCategory)
            {
                if (string.IsNullOrWhiteSpace(loc.category) ||
                    !string.Equals(loc.category.Trim(), normalizedCategory, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
            }

            if (normalizedKeyword.Length > 0)
            {
                bool matches =
                    ContainsIgnoreCase(loc.locationName, normalizedKeyword) ||
                    ContainsIgnoreCase(loc.block, normalizedKeyword) ||
                    ContainsIgnoreCase(loc.floor, normalizedKeyword) ||
                    ContainsIgnoreCase(loc.description, normalizedKeyword);

                if (!matches) continue;
            }

            results.Add(loc);
        }

        return results;
    }

    /// <summary>
    /// Finds the first loaded location matching locationName or id (case-insensitive).
    /// Returns null if no match is found.
    /// </summary>
    public LocationData FindByName(string locationName)
    {
        if (string.IsNullOrWhiteSpace(locationName) || LoadedLocations == null)
        {
            return null;
        }

        string target = locationName.Trim();

        foreach (LocationData loc in LoadedLocations)
        {
            if (loc == null) continue;

            if ((!string.IsNullOrWhiteSpace(loc.locationName) &&
                 string.Equals(loc.locationName.Trim(), target, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(loc.id) &&
                 string.Equals(loc.id.Trim(), target, StringComparison.OrdinalIgnoreCase)))
            {
                return loc;
            }
        }

        return null;
    }

    /// <summary>
    /// Parses Firebase Realtime Database REST JSON into a list of LocationData.
    /// Supports single flat LocationData objects, key-to-object dictionaries, and JSON arrays.
    /// </summary>
    public static List<LocationData> ParseLocationsFromJson(string json)
    {
        List<LocationData> results = new List<LocationData>();
        if (string.IsNullOrWhiteSpace(json))
        {
            return results;
        }

        string trimmed = json.Trim();
        if (trimmed == "null")
        {
            return results;
        }

        if (trimmed[0] == '[')
        {
            List<string> elements = ExtractTopLevelArrayElements(trimmed);
            for (int i = 0; i < elements.Count; i++)
            {
                string elem = elements[i];
                if (string.IsNullOrWhiteSpace(elem) || elem[0] != '{') continue;

                LocationData item = JsonUtility.FromJson<LocationData>(elem);
                if (item != null)
                {
                    if (string.IsNullOrWhiteSpace(item.id))
                    {
                        item.id = i.ToString();
                    }
                    results.Add(item);
                }
            }
            return results;
        }

        if (trimmed[0] != '{')
        {
            return results;
        }

        List<KeyValuePair<string, string>> entries = ExtractTopLevelObjectEntries(trimmed);
        bool isMultiLocationMap = false;

        foreach (KeyValuePair<string, string> entry in entries)
        {
            if (!string.IsNullOrEmpty(entry.Value) && entry.Value[0] == '{')
            {
                isMultiLocationMap = true;
                break;
            }
        }

        if (isMultiLocationMap)
        {
            foreach (KeyValuePair<string, string> entry in entries)
            {
                if (string.IsNullOrEmpty(entry.Value) || entry.Value[0] != '{') continue;

                LocationData item = JsonUtility.FromJson<LocationData>(entry.Value);
                if (item != null)
                {
                    if (string.IsNullOrWhiteSpace(item.id))
                    {
                        item.id = entry.Key;
                    }
                    results.Add(item);
                }
            }
        }
        else
        {
            LocationData single = JsonUtility.FromJson<LocationData>(trimmed);
            if (single != null &&
                (!string.IsNullOrWhiteSpace(single.locationName) || !string.IsNullOrWhiteSpace(single.id)))
            {
                results.Add(single);
            }
        }

        return results;
    }

    private static bool ContainsIgnoreCase(string source, string value)
    {
        return !string.IsNullOrEmpty(source) &&
               source.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static List<KeyValuePair<string, string>> ExtractTopLevelObjectEntries(string json)
    {
        List<KeyValuePair<string, string>> entries = new List<KeyValuePair<string, string>>();
        int len = json.Length;
        int i = 0;

        SkipWhitespace(json, ref i);
        if (i >= len || json[i] != '{') return entries;
        i++; // skip '{'

        while (i < len)
        {
            SkipWhitespace(json, ref i);
            if (i >= len || json[i] == '}') break;

            if (json[i] != '"') break;
            string key = ReadJsonString(json, ref i);

            SkipWhitespace(json, ref i);
            if (i >= len || json[i] != ':') break;
            i++; // skip ':'

            SkipWhitespace(json, ref i);
            if (i >= len) break;

            string rawValue = ReadJsonValueSlice(json, ref i);
            entries.Add(new KeyValuePair<string, string>(key, rawValue));

            SkipWhitespace(json, ref i);
            if (i < len && json[i] == ',')
            {
                i++;
            }
        }

        return entries;
    }

    private static List<string> ExtractTopLevelArrayElements(string json)
    {
        List<string> elements = new List<string>();
        int len = json.Length;
        int i = 0;

        SkipWhitespace(json, ref i);
        if (i >= len || json[i] != '[') return elements;
        i++; // skip '['

        while (i < len)
        {
            SkipWhitespace(json, ref i);
            if (i >= len || json[i] == ']') break;

            string rawValue = ReadJsonValueSlice(json, ref i);
            elements.Add(rawValue);

            SkipWhitespace(json, ref i);
            if (i < len && json[i] == ',')
            {
                i++;
            }
        }

        return elements;
    }

    private static void SkipWhitespace(string s, ref int i)
    {
        while (i < s.Length && char.IsWhiteSpace(s[i]))
        {
            i++;
        }
    }

    private static string ReadJsonString(string s, ref int i)
    {
        StringBuilder sb = new StringBuilder();
        if (i >= s.Length || s[i] != '"') return string.Empty;
        i++; // skip opening '"'

        while (i < s.Length)
        {
            char c = s[i++];
            if (c == '"')
            {
                return sb.ToString();
            }

            if (c == '\\' && i < s.Length)
            {
                char esc = s[i++];
                switch (esc)
                {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u':
                        if (i + 4 <= s.Length &&
                            int.TryParse(s.Substring(i, 4), System.Globalization.NumberStyles.HexNumber, null, out int code))
                        {
                            sb.Append((char)code);
                            i += 4;
                        }
                        break;
                    default:
                        sb.Append(esc);
                        break;
                }
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }

    private static string ReadJsonValueSlice(string s, ref int i)
    {
        int start = i;
        if (i >= s.Length) return string.Empty;

        char first = s[i];
        if (first == '{' || first == '[')
        {
            int depth = 0;
            bool inString = false;
            bool escaped = false;

            while (i < s.Length)
            {
                char c = s[i++];
                if (inString)
                {
                    if (escaped)
                    {
                        escaped = false;
                    }
                    else if (c == '\\')
                    {
                        escaped = true;
                    }
                    else if (c == '"')
                    {
                        inString = false;
                    }
                }
                else
                {
                    if (c == '"')
                    {
                        inString = true;
                    }
                    else if (c == '{' || c == '[')
                    {
                        depth++;
                    }
                    else if (c == '}' || c == ']')
                    {
                        depth--;
                        if (depth == 0)
                        {
                            break;
                        }
                    }
                }
            }

            return s.Substring(start, i - start).Trim();
        }

        if (first == '"')
        {
            ReadJsonString(s, ref i);
            return s.Substring(start, i - start);
        }

        while (i < s.Length && s[i] != ',' && s[i] != '}' && s[i] != ']' && !char.IsWhiteSpace(s[i]))
        {
            i++;
        }

        if (i == start && i < s.Length)
        {
            i++;
        }

        return s.Substring(start, i - start).Trim();
    }
}
