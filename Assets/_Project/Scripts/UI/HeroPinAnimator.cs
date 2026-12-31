using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Lightweight procedural uGUI animator for the PMJWay Main Menu Hero Map Pin.
/// Gives the Home header a friendly, alive focal point (inspired by modern Soft/Bento UIs)
/// using crisp vector sprites at 60 FPS with zero video bloat and full Dark/Light theme support.
/// </summary>
public class HeroPinAnimator : MonoBehaviour, IPointerClickHandler
{
    [Header("Animated Parts")]
    public RectTransform pinRect;
    public RectTransform shadowRect;
    public RectTransform pulseRingRect;
    public Image pinImage;
    public Image pulseRingImage;
    public Image haloImage;
    public Image shadowImage;

    [Header("Motion Settings")]
    [Tooltip("Vertical bobbing amplitude in canvas pixels.")]
    public float floatAmplitude = 9f;

    [Tooltip("Bobbing cycle speed (radians/sec).")]
    public float floatSpeed = 2.1f;

    [Tooltip("Gentle playful sway angle in degrees.")]
    public float tiltAmplitude = 3.5f;

    [Tooltip("How often the GPS pulse ring expands (cycles/sec).")]
    public float pulseCyclesPerSecond = 0.45f;

    [Header("Theme Colors")]
    [Tooltip("Keep true when using a full-color logo sprite so theme tinting does not override its artwork.")]
    public bool preservePinColor = false;
    public Color darkPinColor = new Color32(0, 229, 255, 255);      // #00E5FF
    public Color lightPinColor = new Color32(2, 132, 199, 255);     // #0284C7
    public Color darkShadowColor = new Color32(0, 229, 255, 65);
    public Color lightShadowColor = new Color32(15, 23, 42, 55);

    private Vector2 pinBasePos;
    private Vector3 shadowBaseScale = Vector3.one;
    private CanvasGroup pulseCanvasGroup;
    private float pulsePhase;
    private float bounceEnergy;
    private bool initialized;

    private void Awake()
    {
        CacheBaseTransforms();
    }

    private void OnEnable()
    {
        CacheBaseTransforms();
        ApplyThemeColors(ThemeManager.UseLightTheme);
        ThemeManager.OnThemeChanged -= HandleThemeChanged;
        ThemeManager.OnThemeChanged += HandleThemeChanged;
    }

    private void OnDisable()
    {
        ThemeManager.OnThemeChanged -= HandleThemeChanged;
        if (pinRect != null)
        {
            pinRect.anchoredPosition = pinBasePos;
            pinRect.localRotation = Quaternion.identity;
            pinRect.localScale = Vector3.one;
        }
    }

    private void CacheBaseTransforms()
    {
        if (!initialized)
        {
            if (pinRect != null) pinBasePos = pinRect.anchoredPosition;
            if (shadowRect != null) shadowBaseScale = shadowRect.localScale;
            initialized = true;
        }

        if (pulseRingRect != null && pulseCanvasGroup == null)
        {
            pulseCanvasGroup = pulseRingRect.GetComponent<CanvasGroup>();
            if (pulseCanvasGroup == null)
            {
                pulseCanvasGroup = pulseRingRect.gameObject.AddComponent<CanvasGroup>();
            }
            pulseCanvasGroup.blocksRaycasts = false;
            pulseCanvasGroup.interactable = false;
        }
    }

    private void HandleThemeChanged(bool isLight)
    {
        ApplyThemeColors(isLight);
    }

    public void ApplyThemeColors(bool isLight)
    {
        Color accent = isLight ? lightPinColor : darkPinColor;

        if (pinImage != null)
        {
            pinImage.color = preservePinColor ? Color.white : accent;
        }
        if (haloImage != null)
        {
            haloImage.color = new Color(accent.r, accent.g, accent.b, isLight ? 0.22f : 0.28f);
        }
        if (shadowImage != null)
        {
            shadowImage.color = isLight ? lightShadowColor : darkShadowColor;
        }
        if (pulseRingImage != null)
        {
            pulseRingImage.color = new Color(accent.r, accent.g, accent.b, 1f);
        }
    }

    private void Update()
    {
        float t = Time.unscaledTime;

        // 1. Smooth float wave (-1..1)
        float wave = Mathf.Sin(t * floatSpeed);
        float yOffset = wave * floatAmplitude;
        float tiltZ = Mathf.Sin(t * floatSpeed * 0.5f) * tiltAmplitude;

        // 2. Tap bounce decay
        if (bounceEnergy > 0.001f)
        {
            bounceEnergy = Mathf.MoveTowards(bounceEnergy, 0f, Time.unscaledDeltaTime * 3.5f);
        }
        float bounceScale = 1f + Mathf.Sin(bounceEnergy * Mathf.PI * 2f) * 0.14f * bounceEnergy;

        if (pinRect != null)
        {
            pinRect.anchoredPosition = new Vector2(pinBasePos.x, pinBasePos.y + yOffset);
            pinRect.localEulerAngles = new Vector3(0f, 0f, tiltZ);
            pinRect.localScale = Vector3.one * bounceScale;
        }

        // 3. Depth shadow shrinks slightly when pin floats higher
        if (shadowRect != null)
        {
            float shadowFactor = Mathf.Lerp(1.08f, 0.78f, (wave + 1f) * 0.5f);
            shadowRect.localScale = new Vector3(shadowBaseScale.x * shadowFactor, shadowBaseScale.y * shadowFactor, 1f);
        }

        // 4. Expanding GPS / radar pulse ring (uses CanvasGroup alpha to avoid rebuilding Canvas meshes every frame)
        if (pulseRingRect != null && pulseCanvasGroup != null)
        {
            pulsePhase = Mathf.Repeat(pulsePhase + Time.unscaledDeltaTime * pulseCyclesPerSecond, 1f);
            float easeOut = 1f - Mathf.Pow(1f - pulsePhase, 2f);
            float ringScale = Mathf.Lerp(0.45f, 1.55f, easeOut);
            float ringAlpha = (1f - pulsePhase) * 0.55f;

            pulseRingRect.localScale = new Vector3(ringScale, ringScale * 0.42f, 1f);
            pulseCanvasGroup.alpha = ringAlpha;
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        bounceEnergy = 1f;
    }
}
