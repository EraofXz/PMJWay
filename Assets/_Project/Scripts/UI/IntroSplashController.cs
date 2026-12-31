using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Official PMJWay Style #3 ("Compass Snap") procedural uGUI Intro Splash (~1.85s at 60 FPS):
///   1. Dashed cyan Compass Ring spins & snaps north (-210 deg -> +12 deg -> 0 deg).
///   2. Official 4-layer PMJWay Logo assembles cleanly:
///      - Deep Navy outer pin pops in
///      - Electric Cyan inner circle blooms from center
///      - Sharp Navy NE navigation arrow spins (-250 deg -> +14 deg -> 0 deg) & locks NE
///      - Warm Amber dot pops in with playful overshoot
///   3. Sonar cyan pulse ring expands & fades.
///   4. "PMJWay" + "POLITEKNIK MERSING JOHOR" slide & fade up cleanly.
/// Tap anywhere to skip immediately.
/// </summary>
[DefaultExecutionOrder(70)]
public class IntroSplashController : MonoBehaviour
{
    [Header("Splash Root & Controls")]
    public GameObject splashPanel;
    public CanvasGroup rootCanvasGroup;
    public Button skipOverlayButton;

    [Header("Style #3 Compass Snap Layers")]
    public RectTransform compassRingRect;
    public CanvasGroup compassRingGroup;
    public RectTransform pinOuterRect;
    public CanvasGroup pinOuterGroup;
    public RectTransform cyanCircleRect;
    public CanvasGroup cyanCircleGroup;
    public RectTransform navArrowRect;
    public CanvasGroup navArrowGroup;
    public RectTransform amberDotRect;
    public CanvasGroup amberDotGroup;
    public RectTransform shadowRect;
    public RectTransform pulseRingRect;
    public CanvasGroup pulseRingGroup;

    [Header("Wordmark & Tagline")]
    public RectTransform wordmarkRect;
    public CanvasGroup wordmarkGroup;
    public RectTransform taglineRect;
    public CanvasGroup taglineGroup;

    [Header("Timing (seconds)")]
    public bool playOnStart = true;
    public float animTotalDuration = 1.45f;
    public float holdDuration = 0.45f;
    public float exitFadeDuration = 0.30f;

    public static bool HasPlayedThisSession { get; private set; }
    public event Action OnIntroFinished;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        HasPlayedThisSession = false;
    }

    private Coroutine introRoutine;
    private bool isFinishing;

    private Vector2 wordmarkTargetPos = new Vector2(0f, -124f);
    private Vector2 taglineTargetPos = new Vector2(0f, -206f);

    private void Awake()
    {
        if (wordmarkRect != null) wordmarkTargetPos = wordmarkRect.anchoredPosition;
        if (taglineRect != null) taglineTargetPos = taglineRect.anchoredPosition;
    }

    private void Start()
    {
        if (skipOverlayButton != null)
        {
            skipOverlayButton.onClick.RemoveListener(SkipIntro);
            skipOverlayButton.onClick.AddListener(SkipIntro);
        }

        if (playOnStart && !HasPlayedThisSession && splashPanel != null)
        {
            PlayIntro();
        }
        else if (splashPanel != null)
        {
            splashPanel.SetActive(false);
        }
    }

    [ContextMenu("Replay Intro Animation")]
    public void PlayIntro()
    {
        if (splashPanel == null) return;

        HasPlayedThisSession = true;
        isFinishing = false;

        if (introRoutine != null) StopCoroutine(introRoutine);

        splashPanel.SetActive(true);
        splashPanel.transform.SetAsLastSibling();

        if (rootCanvasGroup != null)
        {
            rootCanvasGroup.alpha = 1f;
            rootCanvasGroup.blocksRaycasts = true;
            rootCanvasGroup.interactable = true;
        }

        introRoutine = StartCoroutine(CompassSnapSequence());
    }

    public void SkipIntro()
    {
        if (isFinishing || splashPanel == null || !splashPanel.activeSelf) return;
        isFinishing = true;

        if (introRoutine != null) StopCoroutine(introRoutine);
        introRoutine = StartCoroutine(FadeOutAndHide(0.16f));
    }

    private IEnumerator CompassSnapSequence()
    {
        ResetVisuals();

        float elapsed = 0f;
        while (elapsed < animTotalDuration)
        {
            // Clamp dt so OS dialogs or frame hiccups never skip the Compass Snap animation
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            // 1. Compass Ring: 0.00s -> 1.00s (spin +210 -> 0 deg clockwise-looking in Unity Z, settle subtle alpha)
            if (compassRingRect != null && compassRingGroup != null)
            {
                float u = Mathf.Clamp01(elapsed / 1.00f);
                float angle = u < 0.65f
                    ? Mathf.Lerp(210f, -12f, EaseOutCubic(u / 0.65f))
                    : Mathf.Lerp(-12f, 0f, EaseOutCubic((u - 0.65f) / 0.35f));
                float scale = Mathf.Lerp(1.25f, 1.0f, EaseOutCubic(u));
                float alpha = u < 0.45f
                    ? Mathf.Lerp(0f, 0.90f, u / 0.45f)
                    : Mathf.Lerp(0.90f, 0.28f, (u - 0.45f) / 0.55f);

                compassRingRect.localEulerAngles = new Vector3(0f, 0f, angle);
                compassRingRect.localScale = Vector3.one * scale;
                compassRingGroup.alpha = alpha;
            }

            // 2. Outer Navy Pin: 0.10s -> 0.62s (pop & settle)
            if (pinOuterRect != null && pinOuterGroup != null)
            {
                float u = Mathf.Clamp01((elapsed - 0.10f) / 0.52f);
                float ease = EaseOutBack(u);
                pinOuterRect.localScale = Vector3.one * Mathf.LerpUnclamped(0.50f, 1.0f, ease);
                pinOuterGroup.alpha = Mathf.Clamp01(u * 2.5f);
            }

            // 3. Electric Cyan Circle: 0.22s -> 0.62s (bloom from center)
            if (cyanCircleRect != null && cyanCircleGroup != null)
            {
                float u = Mathf.Clamp01((elapsed - 0.22f) / 0.40f);
                float ease = EaseOutCubic(u);
                cyanCircleRect.localScale = Vector3.one * Mathf.Lerp(0.25f, 1.0f, ease);
                cyanCircleGroup.alpha = Mathf.Clamp01(u * 2.8f);
            }

            // 4. Navy Navigation Arrow: 0.28s -> 1.08s (spin +250 -> -14 -> 0 deg & lock NE)
            if (navArrowRect != null && navArrowGroup != null)
            {
                float u = Mathf.Clamp01((elapsed - 0.28f) / 0.80f);
                float angle = u < 0.72f
                    ? Mathf.Lerp(250f, -14f, EaseOutCubic(u / 0.72f))
                    : Mathf.Lerp(-14f, 0f, EaseOutCubic((u - 0.72f) / 0.28f));
                float scale = Mathf.Lerp(0.50f, 1.0f, EaseOutCubic(u));
                navArrowRect.localEulerAngles = new Vector3(0f, 0f, angle);
                navArrowRect.localScale = Vector3.one * scale;
                navArrowGroup.alpha = Mathf.Clamp01(u * 3.0f);
            }

            // 5. Warm Amber Dot: 0.76s -> 1.14s (playful overshoot pop)
            if (amberDotRect != null && amberDotGroup != null)
            {
                float u = Mathf.Clamp01((elapsed - 0.76f) / 0.38f);
                float ease = EaseOutBack(u);
                amberDotRect.localScale = Vector3.one * Mathf.Max(0f, ease);
                amberDotGroup.alpha = Mathf.Clamp01(u * 3.5f);
            }

            // 6. Ground shadow: 0.40s -> 0.85s
            if (shadowRect != null)
            {
                float u = Mathf.Clamp01((elapsed - 0.40f) / 0.45f);
                shadowRect.localScale = Vector3.one * Mathf.Lerp(0.2f, 1.0f, EaseOutCubic(u));
            }

            // 7. Sonar Cyan Pulse Ring: 0.80s -> 1.45s
            if (pulseRingRect != null && pulseRingGroup != null)
            {
                float u = Mathf.Clamp01((elapsed - 0.80f) / 0.65f);
                float ease = EaseOutCubic(u);
                pulseRingRect.localScale = Vector3.one * Mathf.Lerp(0.55f, 2.25f, ease);
                pulseRingGroup.alpha = u < 0.2f
                    ? Mathf.Lerp(0f, 0.85f, u / 0.2f)
                    : Mathf.Lerp(0.85f, 0f, (u - 0.2f) / 0.8f);
            }

            // 8. Wordmark "PMJWay": 0.72s -> 1.18s
            if (wordmarkRect != null && wordmarkGroup != null)
            {
                float u = Mathf.Clamp01((elapsed - 0.72f) / 0.46f);
                float ease = EaseOutCubic(u);
                wordmarkGroup.alpha = ease;
                wordmarkRect.anchoredPosition = Vector2.Lerp(wordmarkTargetPos + new Vector2(0f, -34f), wordmarkTargetPos, ease);
            }

            // 9. Tagline: 0.96s -> 1.38s
            if (taglineRect != null && taglineGroup != null)
            {
                float u = Mathf.Clamp01((elapsed - 0.96f) / 0.42f);
                float ease = EaseOutCubic(u);
                taglineGroup.alpha = ease;
                taglineRect.anchoredPosition = Vector2.Lerp(taglineTargetPos + new Vector2(0f, -24f), taglineTargetPos, ease);
            }

            yield return null;
        }

        // Hold briefly so user admires the snapped logo
        float hold = 0f;
        while (hold < holdDuration)
        {
            hold += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            yield return null;
        }

        isFinishing = true;
        yield return FadeOutAndHide(exitFadeDuration);
    }

    private void ResetVisuals()
    {
        if (compassRingGroup != null) compassRingGroup.alpha = 0f;
        if (pinOuterGroup != null) pinOuterGroup.alpha = 0f;
        if (cyanCircleGroup != null) cyanCircleGroup.alpha = 0f;
        if (navArrowGroup != null) navArrowGroup.alpha = 0f;
        if (amberDotGroup != null) amberDotGroup.alpha = 0f;
        if (pulseRingGroup != null) pulseRingGroup.alpha = 0f;
        if (wordmarkGroup != null) wordmarkGroup.alpha = 0f;
        if (taglineGroup != null) taglineGroup.alpha = 0f;
        if (shadowRect != null) shadowRect.localScale = Vector3.one * 0.2f;
    }

    private IEnumerator FadeOutAndHide(float duration)
    {
        if (rootCanvasGroup != null)
        {
            float startAlpha = rootCanvasGroup.alpha;
            float t = 0f;
            while (t < duration)
            {
                t += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                float u = Mathf.Clamp01(t / Mathf.Max(0.01f, duration));
                rootCanvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, EaseOutCubic(u));
                yield return null;
            }
            rootCanvasGroup.alpha = 0f;
            rootCanvasGroup.blocksRaycasts = false;
            rootCanvasGroup.interactable = false;
        }

        if (splashPanel != null)
        {
            splashPanel.SetActive(false);
        }

        introRoutine = null;
        OnIntroFinished?.Invoke();
    }

    private static float EaseOutCubic(float x)
    {
        float inv = 1f - x;
        return 1f - inv * inv * inv;
    }

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float t = x - 1f;
        return 1f + c3 * t * t * t + c1 * t * t;
    }
}
