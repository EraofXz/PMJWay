using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Handles student/visitor Firebase Authentication (Sign Up / Sign In via REST API)
/// and cloud-synced Favorite campus locations under /users/{uid} in Firebase RTDB.
/// Falls back gracefully to local PlayerPrefs when offline or browsing as Guest.
/// </summary>
public class FirebaseUserService : MonoBehaviour
{
    private const string SignUpEndpoint = "https://identitytoolkit.googleapis.com/v1/accounts:signUp";
    private const string SignInEndpoint = "https://identitytoolkit.googleapis.com/v1/accounts:signInWithPassword";

    private const string PrefUid = "PMJWay_UserUid";
    private const string PrefIdToken = "PMJWay_UserIdToken";
    private const string PrefName = "PMJWay_UserName";
    private const string PrefEmail = "PMJWay_UserEmail";
    private const string PrefLocalFavorites = "PMJWay_UserFavorites_v1";

    [Header("Firebase Configuration")]
    [Tooltip("Optional: auto-reads from FirebaseAdminService in scene if left empty.")]
    public string firebaseWebApiKey = "";

    [Tooltip("Your Firebase Realtime Database URL (no trailing slash).")]
    public string databaseUrl = "https://pmjway-5cdb1-default-rtdb.asia-southeast1.firebasedatabase.app";

    public bool IsSignedIn { get; private set; }
    public string UserUid { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public IReadOnlyList<string> Favorites => favorites;

    public event Action OnUserDataChanged;

    private string idToken = string.Empty;
    private readonly List<string> favorites = new List<string>();

    [Serializable]
    private class AuthRequest
    {
        public string email;
        public string password;
        public bool returnSecureToken;
    }

    [Serializable]
    private class AuthResponse
    {
        public string localId;
        public string idToken;
        public string email;
    }

    [Serializable]
    private class AuthErrorWrapper
    {
        public AuthErrorBody error;
    }

    [Serializable]
    private class AuthErrorBody
    {
        public string message;
    }

    [Serializable]
    private class UserCloudProfile
    {
        public string displayName;
        public string email;
        public List<string> favorites = new List<string>();
        public string updatedAtUtc;
    }

    [Serializable]
    private class LocalFavoritesWrapper
    {
        public List<string> items = new List<string>();
    }

    private void Awake()
    {
        ResolveConfigFromAdminService();
        LoadLocalSession();
    }

    private void Start()
    {
        if (IsSignedIn)
        {
            StartCoroutine(LoadCloudProfileRoutine(null));
        }
    }

    public void SignUp(string email, string password, string displayName, Action<bool, string> onComplete)
    {
        StartCoroutine(AuthenticateRoutine(SignUpEndpoint, email, password, displayName, onComplete));
    }

    public void SignIn(string email, string password, Action<bool, string> onComplete)
    {
        StartCoroutine(AuthenticateRoutine(SignInEndpoint, email, password, string.Empty, onComplete));
    }

    public void SignOut()
    {
        IsSignedIn = false;
        UserUid = string.Empty;
        idToken = string.Empty;
        DisplayName = string.Empty;
        Email = string.Empty;

        PlayerPrefs.DeleteKey(PrefUid);
        PlayerPrefs.DeleteKey(PrefIdToken);
        PlayerPrefs.DeleteKey(PrefName);
        PlayerPrefs.DeleteKey(PrefEmail);
        PlayerPrefs.DeleteKey("PMJWay_UserSignedIn");
        PlayerPrefs.Save();

        OnUserDataChanged?.Invoke();
    }

    public bool IsFavorite(string locationName)
    {
        if (string.IsNullOrWhiteSpace(locationName)) return false;
        return favorites.Exists(f => string.Equals(f, locationName.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    public void AddFavorite(string locationName, Action<bool, string> onComplete = null)
    {
        if (string.IsNullOrWhiteSpace(locationName))
        {
            onComplete?.Invoke(false, SettingsManager.UseEnglish ? "No location selected." : "Tiada lokasi dipilih.");
            return;
        }

        string clean = locationName.Trim();
        if (IsFavorite(clean))
        {
            onComplete?.Invoke(true, SettingsManager.UseEnglish ? "Already in favorites." : "Sudah ada dalam kegemaran.");
            return;
        }

        favorites.Insert(0, clean);
        SaveLocalFavorites();
        OnUserDataChanged?.Invoke();

        if (IsSignedIn)
        {
            StartCoroutine(SaveCloudProfileRoutine(onComplete));
        }
        else
        {
            onComplete?.Invoke(true, SettingsManager.UseEnglish ? "Saved locally (Sign in to sync)." : "Disimpan (Log masuk untuk sync ke cloud).");
        }
    }

    public void RemoveFavorite(string locationName, Action<bool, string> onComplete = null)
    {
        int removed = favorites.RemoveAll(f => string.Equals(f, locationName, StringComparison.OrdinalIgnoreCase));
        if (removed <= 0)
        {
            onComplete?.Invoke(false, string.Empty);
            return;
        }

        SaveLocalFavorites();
        OnUserDataChanged?.Invoke();

        if (IsSignedIn)
        {
            StartCoroutine(SaveCloudProfileRoutine(onComplete));
        }
        else
        {
            onComplete?.Invoke(true, string.Empty);
        }
    }

    private IEnumerator AuthenticateRoutine(string endpoint, string email, string password, string requestedName, Action<bool, string> onComplete)
    {
        ResolveConfigFromAdminService();
        bool en = SettingsManager.UseEnglish;

        if (string.IsNullOrWhiteSpace(firebaseWebApiKey))
        {
            onComplete?.Invoke(false, en
                ? "Firebase Web API Key is missing in scene."
                : "Kunci API Firebase tiada dalam scene.");
            yield break;
        }

        AuthRequest payload = new AuthRequest
        {
            email = email.Trim(),
            password = password,
            returnSecureToken = true
        };

        string url = $"{endpoint}?key={firebaseWebApiKey.Trim()}";
        byte[] bodyRaw = Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));

        using (UnityWebRequest req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
        {
            req.uploadHandler = new UploadHandlerRaw(bodyRaw);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.timeout = 15;

            yield return req.SendWebRequest();

            string respBody = req.downloadHandler != null ? req.downloadHandler.text : string.Empty;
            if (req.result != UnityWebRequest.Result.Success)
            {
                string friendly = ParseFriendlyAuthError(respBody, req.error, en);
                onComplete?.Invoke(false, friendly);
                yield break;
            }

            AuthResponse authResp = null;
            try
            {
                authResp = JsonUtility.FromJson<AuthResponse>(respBody);
            }
            catch (Exception) { }

            if (authResp == null || string.IsNullOrEmpty(authResp.idToken) || string.IsNullOrEmpty(authResp.localId))
            {
                onComplete?.Invoke(false, en ? "Authentication failed." : "Pengesahan gagal.");
                yield break;
            }

            IsSignedIn = true;
            UserUid = authResp.localId;
            idToken = authResp.idToken;
            Email = !string.IsNullOrEmpty(authResp.email) ? authResp.email : email.Trim();

            if (!string.IsNullOrWhiteSpace(requestedName))
            {
                DisplayName = requestedName.Trim();
            }
            else if (string.IsNullOrWhiteSpace(DisplayName))
            {
                int atIdx = Email.IndexOf('@');
                DisplayName = atIdx > 0 ? Email.Substring(0, atIdx) : "Pelajar PMJ";
            }

            SaveLocalSession();

            // If registering, push initial profile + any existing local favorites; if signing in, load cloud profile
            if (endpoint == SignUpEndpoint)
            {
                yield return SaveCloudProfileRoutine(null);
            }
            else
            {
                yield return LoadCloudProfileRoutine(null);
            }

            OnUserDataChanged?.Invoke();
            onComplete?.Invoke(true, en ? $"Welcome, {DisplayName}!" : $"Selamat datang, {DisplayName}!");
        }
    }

    private IEnumerator LoadCloudProfileRoutine(Action<bool, string> onComplete)
    {
        if (!IsSignedIn || string.IsNullOrEmpty(UserUid) || string.IsNullOrEmpty(idToken))
        {
            onComplete?.Invoke(false, string.Empty);
            yield break;
        }

        string url = $"{databaseUrl.TrimEnd('/')}/users/{UnityWebRequest.EscapeURL(UserUid)}.json?auth={UnityWebRequest.EscapeURL(idToken)}";
        using (UnityWebRequest req = UnityWebRequest.Get(url))
        {
            req.timeout = 12;
            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                string body = req.downloadHandler != null ? req.downloadHandler.text : string.Empty;
                if (!string.IsNullOrWhiteSpace(body) && body != "null")
                {
                    try
                    {
                        UserCloudProfile cloud = JsonUtility.FromJson<UserCloudProfile>(body);
                        if (cloud != null)
                        {
                            if (!string.IsNullOrWhiteSpace(cloud.displayName))
                            {
                                DisplayName = cloud.displayName;
                                PlayerPrefs.SetString(PrefName, DisplayName);
                                PlayerPrefs.Save();
                            }

                            if (cloud.favorites != null && cloud.favorites.Count > 0)
                            {
                                favorites.Clear();
                                favorites.AddRange(cloud.favorites);
                                SaveLocalFavorites();
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"[PMJWay User] Failed to parse cloud profile: {ex.Message}");
                    }
                }
                else
                {
                    // First-time cloud sync for an existing auth user
                    yield return SaveCloudProfileRoutine(null);
                }
            }
        }

        OnUserDataChanged?.Invoke();
        onComplete?.Invoke(true, string.Empty);
    }

    private IEnumerator SaveCloudProfileRoutine(Action<bool, string> onComplete)
    {
        bool en = SettingsManager.UseEnglish;
        if (!IsSignedIn || string.IsNullOrEmpty(UserUid) || string.IsNullOrEmpty(idToken))
        {
            onComplete?.Invoke(false, string.Empty);
            yield break;
        }

        UserCloudProfile cloud = new UserCloudProfile
        {
            displayName = DisplayName,
            email = Email,
            favorites = new List<string>(favorites),
            updatedAtUtc = DateTime.UtcNow.ToString("o")
        };

        string url = $"{databaseUrl.TrimEnd('/')}/users/{UnityWebRequest.EscapeURL(UserUid)}.json?auth={UnityWebRequest.EscapeURL(idToken)}";
        byte[] bodyRaw = Encoding.UTF8.GetBytes(JsonUtility.ToJson(cloud));

        using (UnityWebRequest req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPUT))
        {
            req.uploadHandler = new UploadHandlerRaw(bodyRaw);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.timeout = 12;

            yield return req.SendWebRequest();

            if (req.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"[PMJWay User] Cloud sync failed: {req.error}");
                onComplete?.Invoke(false, en
                    ? "Saved locally (cloud sync requires updated Firebase Rules)."
                    : "Disimpan secara tempatan (sync cloud perlukan Rules /users).");
                yield break;
            }
        }

        onComplete?.Invoke(true, en ? "Synced to Firebase!" : "Disimpan ke Firebase!");
    }

    private void ResolveConfigFromAdminService()
    {
        if (!string.IsNullOrWhiteSpace(firebaseWebApiKey)) return;

        FirebaseAdminService adminSvc = FindAnyObjectByType<FirebaseAdminService>();
        if (adminSvc != null)
        {
            if (!string.IsNullOrWhiteSpace(adminSvc.firebaseWebApiKey))
            {
                firebaseWebApiKey = adminSvc.firebaseWebApiKey.Trim();
            }

            if (!string.IsNullOrWhiteSpace(adminSvc.databaseUrl))
            {
                databaseUrl = adminSvc.databaseUrl.TrimEnd('/');
            }
        }
    }

    private void LoadLocalSession()
    {
        UserUid = PlayerPrefs.GetString(PrefUid, string.Empty);
        idToken = PlayerPrefs.GetString(PrefIdToken, string.Empty);
        DisplayName = PlayerPrefs.GetString(PrefName, string.Empty);
        Email = PlayerPrefs.GetString(PrefEmail, string.Empty);
        IsSignedIn = !string.IsNullOrEmpty(UserUid) && !string.IsNullOrEmpty(idToken);

        favorites.Clear();
        string favJson = PlayerPrefs.GetString(PrefLocalFavorites, string.Empty);
        if (!string.IsNullOrWhiteSpace(favJson))
        {
            try
            {
                LocalFavoritesWrapper wrap = JsonUtility.FromJson<LocalFavoritesWrapper>(favJson);
                if (wrap != null && wrap.items != null)
                {
                    favorites.AddRange(wrap.items);
                }
            }
            catch (Exception) { }
        }
    }

    private void SaveLocalSession()
    {
        PlayerPrefs.SetInt("PMJWay_UserSignedIn", IsSignedIn ? 1 : 0);
        PlayerPrefs.SetString(PrefUid, UserUid);
        PlayerPrefs.SetString(PrefIdToken, idToken);
        PlayerPrefs.SetString(PrefName, DisplayName);
        PlayerPrefs.SetString(PrefEmail, Email);
        PlayerPrefs.Save();
    }

    private void SaveLocalFavorites()
    {
        LocalFavoritesWrapper wrap = new LocalFavoritesWrapper { items = new List<string>(favorites) };
        PlayerPrefs.SetString(PrefLocalFavorites, JsonUtility.ToJson(wrap));
        PlayerPrefs.Save();
    }

    private static string ParseFriendlyAuthError(string json, string fallback, bool en)
    {
        string code = string.Empty;
        try
        {
            AuthErrorWrapper wrap = JsonUtility.FromJson<AuthErrorWrapper>(json);
            if (wrap != null && wrap.error != null && !string.IsNullOrEmpty(wrap.error.message))
            {
                code = wrap.error.message;
            }
        }
        catch (Exception) { }

        if (code.Contains("EMAIL_EXISTS"))
            return en ? "This email is already registered." : "Emel ini sudah berdaftar.";
        if (code.Contains("INVALID_LOGIN_CREDENTIALS") || code.Contains("INVALID_PASSWORD") || code.Contains("EMAIL_NOT_FOUND"))
            return en ? "Incorrect email or password." : "Emel atau kata laluan salah.";
        if (code.Contains("WEAK_PASSWORD"))
            return en ? "Password must be at least 6 characters." : "Kata laluan mesti sekurang-kurangnya 6 aksara.";
        if (code.Contains("INVALID_EMAIL"))
            return en ? "Please enter a valid email address." : "Sila masukkan alamat emel yang sah.";

        return string.IsNullOrEmpty(code) ? fallback : code;
    }
}
