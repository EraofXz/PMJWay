using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Fetches location details from Firebase Realtime Database via REST API (.json)
/// without requiring any heavy SDK setup first.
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

    private void Start()
    {
        StartCoroutine(FetchLocationRoutine());
    }

    /// <summary>
    /// Downloads JSON from Firebase Realtime Database and parses it into LocationData.
    /// </summary>
    public IEnumerator FetchLocationRoutine()
    {
        string url = $"{databaseUrl.TrimEnd('/')}/{locationPath.Trim('/')}.json";
        Debug.Log($"[PMJWay Firebase] Fetching: {url}");

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"[PMJWay Firebase] Error: {request.error}");
                if (locationInfoText != null)
                {
                    locationInfoText.text = "Gagal muat turun data Firebase.";
                }
                yield break;
            }

            string json = request.downloadHandler.text;
            Debug.Log($"[PMJWay Firebase] Raw JSON: {json}");

            if (string.IsNullOrEmpty(json) || json == "null")
            {
                Debug.LogWarning("[PMJWay Firebase] Data kosong (null).");
                yield break;
            }

            loadedLocation = JsonUtility.FromJson<LocationData>(json);

            if (loadedLocation != null && locationInfoText != null)
            {
                locationInfoText.text =
                    $"{loadedLocation.locationName} ({loadedLocation.block}, {loadedLocation.floor})\n" +
                    $"Status: {loadedLocation.status} | {loadedLocation.description}";
            }
        }
    }
}
