using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Handles Firebase Authentication (Email/Password REST API) and Firebase Realtime Database
/// admin write operations (create/update/delete locations) using pure UnityWebRequest and JsonUtility.
/// </summary>
public class FirebaseAdminService : MonoBehaviour
{
    private const string SignInEndpoint = "https://identitytoolkit.googleapis.com/v1/accounts:signInWithPassword";

    [Header("Firebase Configuration")]
    [Tooltip("Paste your Web API Key from Firebase Console -> Project Settings -> General -> Web API Key. Never hardcode secrets in source control.")]
    public string firebaseWebApiKey = "";

    [Tooltip("Your Firebase Realtime Database URL (no trailing slash).")]
    public string databaseUrl = "https://pmjway-5cdb1-default-rtdb.asia-southeast1.firebasedatabase.app";

    [Tooltip("Database path where locations are stored (leave empty for root RTDB layout, or e.g. 'locations').")]
    public string locationsPath = "";

    [Header("Optional Refresh Hook")]
    [Tooltip("Optional FirebaseLocationLoader to refresh LoadedLocations automatically after Save or Delete.")]
    public FirebaseLocationLoader locationLoader;

    private string idToken;

    public bool IsSignedIn { get; private set; }
    public string SignedInEmail { get; private set; }

    [Serializable]
    private class SignInRequest
    {
        public string email;
        public string password;
        public bool returnSecureToken;
    }

    [Serializable]
    private class SignInResponse
    {
        public string idToken;
        public string email;
        public string refreshToken;
        public string expiresIn;
        public string localId;
    }

    [Serializable]
    private class AuthErrorWrapper
    {
        public AuthErrorDetail error;
    }

    [Serializable]
    private class AuthErrorDetail
    {
        public int code;
        public string message;
    }

    [Serializable]
    private class RtdbErrorResponse
    {
        public string error;
    }

    /// <summary>
    /// Signs in an admin user with Firebase Authentication Email/Password REST API.
    /// </summary>
    public void SignIn(string email, string password, Action<bool, string> onComplete)
    {
        if (!isActiveAndEnabled)
        {
            onComplete?.Invoke(false, "FirebaseAdminService is not active.");
            return;
        }

        if (string.IsNullOrWhiteSpace(firebaseWebApiKey))
        {
            onComplete?.Invoke(false, "Firebase Web API Key is not configured.");
            return;
        }

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
        {
            onComplete?.Invoke(false, "Email and password are required.");
            return;
        }

        StartCoroutine(SignInRoutine(email.Trim(), password, onComplete));
    }

    /// <summary>
    /// Clears the current admin session and authentication token.
    /// </summary>
    public void SignOut()
    {
        idToken = null;
        SignedInEmail = null;
        IsSignedIn = false;
    }

    /// <summary>
    /// Creates or updates a location in Firebase Realtime Database using PUT.
    /// Requires an active signed-in session.
    /// </summary>
    public void SaveLocation(LocationData data, Action<bool, string> onComplete)
    {
        if (!isActiveAndEnabled)
        {
            onComplete?.Invoke(false, "FirebaseAdminService is not active.");
            return;
        }

        if (!IsSignedIn || string.IsNullOrEmpty(idToken))
        {
            onComplete?.Invoke(false, "Not signed in. Please sign in first.");
            return;
        }

        if (string.IsNullOrWhiteSpace(databaseUrl))
        {
            onComplete?.Invoke(false, "Firebase Database URL is not configured.");
            return;
        }

        if (data == null)
        {
            onComplete?.Invoke(false, "Location data cannot be null.");
            return;
        }

        string key = !string.IsNullOrWhiteSpace(data.id)
            ? StripInvalidKeyChars(data.id.Trim())
            : SanitizeKey(data.locationName);

        if (string.IsNullOrEmpty(key))
        {
            onComplete?.Invoke(false, "A valid location ID or location name is required.");
            return;
        }

        data.id = key;
        StartCoroutine(SaveLocationRoutine(key, data, onComplete));
    }

    /// <summary>
    /// Deletes a location from Firebase Realtime Database by key.
    /// Requires an active signed-in session.
    /// </summary>
    public void DeleteLocation(string locationId, Action<bool, string> onComplete)
    {
        if (!isActiveAndEnabled)
        {
            onComplete?.Invoke(false, "FirebaseAdminService is not active.");
            return;
        }

        if (!IsSignedIn || string.IsNullOrEmpty(idToken))
        {
            onComplete?.Invoke(false, "Not signed in. Please sign in first.");
            return;
        }

        if (string.IsNullOrWhiteSpace(databaseUrl))
        {
            onComplete?.Invoke(false, "Firebase Database URL is not configured.");
            return;
        }

        string cleanKey = StripInvalidKeyChars((locationId ?? string.Empty).Trim());
        if (string.IsNullOrEmpty(cleanKey))
        {
            onComplete?.Invoke(false, "Location ID is required.");
            return;
        }

        StartCoroutine(DeleteLocationRoutine(cleanKey, onComplete));
    }

    /// <summary>
    /// Converts a raw string (such as a location name) into a valid lowercase Firebase RTDB key.
    /// Converts spaces to underscores and strips invalid Firebase key characters (. # $ [ ] /).
    /// </summary>
    public static string SanitizeKey(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        string lower = raw.Trim().ToLowerInvariant();
        StringBuilder sb = new StringBuilder(lower.Length);
        bool lastWasUnderscore = false;

        for (int i = 0; i < lower.Length; i++)
        {
            char c = lower[i];

            if (char.IsWhiteSpace(c))
            {
                if (!lastWasUnderscore && sb.Length > 0)
                {
                    sb.Append('_');
                    lastWasUnderscore = true;
                }
                continue;
            }

            if (IsInvalidFirebaseKeyChar(c))
            {
                continue;
            }

            sb.Append(c);
            lastWasUnderscore = (c == '_');
        }

        return sb.ToString().Trim('_');
    }

    private IEnumerator SignInRoutine(string email, string password, Action<bool, string> onComplete)
    {
        string url = $"{SignInEndpoint}?key={Uri.EscapeDataString(firebaseWebApiKey.Trim())}";
        SignInRequest payload = new SignInRequest
        {
            email = email,
            password = password,
            returnSecureToken = true
        };
        string jsonPayload = JsonUtility.ToJson(payload);
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonPayload);

        using (UnityWebRequest request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
        {
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            string responseBody = request.downloadHandler != null ? request.downloadHandler.text : string.Empty;

            if (request.result != UnityWebRequest.Result.Success)
            {
                string errorMessage = ParseAuthError(responseBody, request.error);
                Debug.LogWarning($"[PMJWay FirebaseAdmin] Sign-in failed: {errorMessage}");
                onComplete?.Invoke(false, errorMessage);
                yield break;
            }

            SignInResponse response = null;
            try
            {
                response = JsonUtility.FromJson<SignInResponse>(responseBody);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[PMJWay FirebaseAdmin] Failed to parse sign-in response: {ex.Message}");
            }

            if (response == null || string.IsNullOrEmpty(response.idToken))
            {
                onComplete?.Invoke(false, "Sign-in succeeded but no authentication token was returned.");
                yield break;
            }

            idToken = response.idToken;
            SignedInEmail = !string.IsNullOrEmpty(response.email) ? response.email : email;
            IsSignedIn = true;

            Debug.Log($"[PMJWay FirebaseAdmin] Signed in as {SignedInEmail}");
            onComplete?.Invoke(true, $"Signed in as {SignedInEmail}");
        }
    }

    private IEnumerator SaveLocationRoutine(string key, LocationData data, Action<bool, string> onComplete)
    {
        string url = BuildLocationUrl(key);
        string jsonPayload = JsonUtility.ToJson(data);
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonPayload);

        using (UnityWebRequest request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPUT))
        {
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            string responseBody = request.downloadHandler != null ? request.downloadHandler.text : string.Empty;

            if (request.result != UnityWebRequest.Result.Success)
            {
                string errorMessage = ParseRtdbError(responseBody, request.error);
                Debug.LogError($"[PMJWay FirebaseAdmin] Save failed for '{key}': {errorMessage}");
                onComplete?.Invoke(false, errorMessage);
                yield break;
            }

            Debug.Log($"[PMJWay FirebaseAdmin] Saved location '{key}'.");
            RefreshLocationLoader();
            onComplete?.Invoke(true, $"Saved '{data.locationName}' ({key}).");
        }
    }

    private IEnumerator DeleteLocationRoutine(string key, Action<bool, string> onComplete)
    {
        string url = BuildLocationUrl(key);

        using (UnityWebRequest request = UnityWebRequest.Delete(url))
        {
            request.downloadHandler = new DownloadHandlerBuffer();

            yield return request.SendWebRequest();

            string responseBody = request.downloadHandler != null ? request.downloadHandler.text : string.Empty;

            if (request.result != UnityWebRequest.Result.Success)
            {
                string errorMessage = ParseRtdbError(responseBody, request.error);
                Debug.LogError($"[PMJWay FirebaseAdmin] Delete failed for '{key}': {errorMessage}");
                onComplete?.Invoke(false, errorMessage);
                yield break;
            }

            Debug.Log($"[PMJWay FirebaseAdmin] Deleted location '{key}'.");
            RefreshLocationLoader();
            onComplete?.Invoke(true, $"Deleted '{key}'.");
        }
    }

    private string BuildLocationUrl(string key)
    {
        string baseUrl = databaseUrl.Trim().TrimEnd('/');
        string trimmedPath = string.IsNullOrWhiteSpace(locationsPath)
            ? string.Empty
            : locationsPath.Trim().Trim('/');
        string escapedKey = Uri.EscapeDataString(key);
        string escapedToken = Uri.EscapeDataString(idToken);

        if (string.IsNullOrEmpty(trimmedPath))
        {
            return $"{baseUrl}/{escapedKey}.json?auth={escapedToken}";
        }

        return $"{baseUrl}/{trimmedPath}/{escapedKey}.json?auth={escapedToken}";
    }

    private void RefreshLocationLoader()
    {
        if (locationLoader != null)
        {
            StartCoroutine(locationLoader.FetchLocationRoutine());
        }
    }

    private static string StripInvalidKeyChars(string raw)
    {
        if (string.IsNullOrEmpty(raw))
        {
            return string.Empty;
        }

        StringBuilder sb = new StringBuilder(raw.Length);
        for (int i = 0; i < raw.Length; i++)
        {
            char c = raw[i];
            if (!IsInvalidFirebaseKeyChar(c))
            {
                sb.Append(c);
            }
        }
        return sb.ToString();
    }

    private static bool IsInvalidFirebaseKeyChar(char c)
    {
        return c == '.' || c == '#' || c == '$' || c == '[' || c == ']' || c == '/' || char.IsControl(c);
    }

    private static string ParseAuthError(string responseBody, string fallbackError)
    {
        if (!string.IsNullOrWhiteSpace(responseBody))
        {
            try
            {
                AuthErrorWrapper wrapper = JsonUtility.FromJson<AuthErrorWrapper>(responseBody);
                string code = wrapper?.error?.message;
                if (!string.IsNullOrWhiteSpace(code))
                {
                    return FormatAuthErrorMessage(code.Trim());
                }
            }
            catch
            {
                // Ignore malformed error JSON and fall back to UnityWebRequest.error
            }
        }

        return string.IsNullOrWhiteSpace(fallbackError) ? "Authentication failed." : fallbackError;
    }

    private static string FormatAuthErrorMessage(string rawMessage)
    {
        // Firebase sometimes appends details after " : ", e.g. "TOO_MANY_ATTEMPTS_TRY_LATER : Access..."
        int colonIndex = rawMessage.IndexOf(':');
        string code = colonIndex > 0 ? rawMessage.Substring(0, colonIndex).Trim() : rawMessage;

        switch (code)
        {
            case "INVALID_LOGIN_CREDENTIALS":
            case "INVALID_PASSWORD":
            case "EMAIL_NOT_FOUND":
                return "Invalid email or password.";
            case "INVALID_EMAIL":
                return "Invalid email address format.";
            case "USER_DISABLED":
                return "This admin account has been disabled.";
            case "TOO_MANY_ATTEMPTS_TRY_LATER":
                return "Too many login attempts. Please try again later.";
            case "OPERATION_NOT_ALLOWED":
                return "Email/Password sign-in is not enabled in Firebase Authentication.";
            default:
                if (rawMessage.IndexOf("API key", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    code.IndexOf("API_KEY", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return "Invalid Firebase Web API Key.";
                }
                return rawMessage;
        }
    }

    private static string ParseRtdbError(string responseBody, string fallbackError)
    {
        if (!string.IsNullOrWhiteSpace(responseBody))
        {
            try
            {
                RtdbErrorResponse parsed = JsonUtility.FromJson<RtdbErrorResponse>(responseBody);
                if (parsed != null && !string.IsNullOrWhiteSpace(parsed.error))
                {
                    return parsed.error.Trim();
                }
            }
            catch
            {
                // Ignore malformed error JSON and fall back to UnityWebRequest.error
            }
        }

        return string.IsNullOrWhiteSpace(fallbackError) ? "Firebase Realtime Database request failed." : fallbackError;
    }
}
