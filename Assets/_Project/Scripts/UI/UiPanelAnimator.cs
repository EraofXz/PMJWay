using System.Collections;
using UnityEngine;

/// <summary>
/// Lightweight Material 3 panel entrance animation (Fade + Soft Scale-In with cubic ease-out).
/// Automatically plays whenever the GameObject is activated via SetActive(true) and cleanly
/// restores scale/alpha on disable so panels never get stuck mid-transition.
/// </summary>
[DisallowMultipleComponent]
public class UiPanelAnimator : MonoBehaviour
{
    [Header("Animation Settings")]
    [Tooltip("Duration of the Material 3 emphasized decelerate entrance in seconds.")]
    public float duration = 0.22f;

    [Tooltip("Starting scale multiplier (e.g. 0.96 gives a subtle, crisp pop-in).")]
    [Range(0.85f, 1f)]
    public float startScale = 0.96f;

    private CanvasGroup canvasGroup;
    private Coroutine animRoutine;

    private void Awake()
    {
        EnsureCanvasGroup();
    }

    private void OnEnable()
    {
        EnsureCanvasGroup();

        if (animRoutine != null)
        {
            StopCoroutine(animRoutine);
        }

        animRoutine = StartCoroutine(PlayEntranceRoutine());
    }

    private void OnDisable()
    {
        if (animRoutine != null)
        {
            StopCoroutine(animRoutine);
            animRoutine = null;
        }

        transform.localScale = Vector3.one;
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
        }
    }

    private void EnsureCanvasGroup()
    {
        if (canvasGroup == null)
        {
            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }
        }
    }

    private IEnumerator PlayEntranceRoutine()
    {
        float dur = Mathf.Max(0.05f, duration);
        float elapsed = 0f;

        canvasGroup.alpha = 0f;
        transform.localScale = Vector3.one * startScale;

        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dur);

            // Material 3 Emphasized Decelerate (cubic ease-out)
            float eased = 1f - Mathf.Pow(1f - t, 3f);

            canvasGroup.alpha = eased;
            float s = Mathf.LerpUnclamped(startScale, 1f, eased);
            transform.localScale = new Vector3(s, s, 1f);
            yield return null;
        }

        canvasGroup.alpha = 1f;
        transform.localScale = Vector3.one;
        animRoutine = null;
    }
}
