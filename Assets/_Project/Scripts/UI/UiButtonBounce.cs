using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Lightweight Material 3 tactile press bounce for uGUI Buttons, Cards, Tabs, and Star Ratings.
/// Scales smoothly down on pointer press and springs back cleanly on release.
/// Respects Button.interactable and resets cleanly in OnDisable().
/// </summary>
[DisallowMultipleComponent]
public class UiButtonBounce : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [Header("Bounce Settings")]
    [Range(0.88f, 0.99f)]
    public float pressedScale = 0.95f;

    public float pressDuration = 0.08f;
    public float releaseDuration = 0.14f;

    private Button cachedButton;
    private Coroutine scaleRoutine;
    private bool isPressed;

    private void Awake()
    {
        cachedButton = GetComponent<Button>();
    }

    private void OnDisable()
    {
        isPressed = false;
        if (scaleRoutine != null)
        {
            StopCoroutine(scaleRoutine);
            scaleRoutine = null;
        }
        transform.localScale = Vector3.one;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (cachedButton != null && !cachedButton.interactable)
        {
            return;
        }

        isPressed = true;
        StartScaleTransition(pressedScale, pressDuration, overshoot: false);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!isPressed) return;
        isPressed = false;
        StartScaleTransition(1f, releaseDuration, overshoot: true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!isPressed) return;
        isPressed = false;
        StartScaleTransition(1f, releaseDuration, overshoot: false);
    }

    private void StartScaleTransition(float targetScale, float duration, bool overshoot)
    {
        if (!gameObject.activeInHierarchy)
        {
            transform.localScale = Vector3.one;
            return;
        }

        if (scaleRoutine != null)
        {
            StopCoroutine(scaleRoutine);
        }

        scaleRoutine = StartCoroutine(AnimateScaleRoutine(targetScale, duration, overshoot));
    }

    private IEnumerator AnimateScaleRoutine(float targetScale, float duration, bool overshoot)
    {
        float startScale = transform.localScale.x;
        float dur = Mathf.Max(0.03f, duration);
        float elapsed = 0f;

        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dur);

            float eased;
            if (overshoot)
            {
                // Subtle spring-back overshoot (easeOutBack with mild tension)
                const float c1 = 1.15f;
                const float c3 = c1 + 1f;
                float u = t - 1f;
                eased = 1f + c3 * u * u * u + c1 * u * u;
            }
            else
            {
                eased = 1f - Mathf.Pow(1f - t, 2f);
            }

            float s = Mathf.LerpUnclamped(startScale, targetScale, eased);
            transform.localScale = new Vector3(s, s, 1f);
            yield return null;
        }

        transform.localScale = new Vector3(targetScale, targetScale, 1f);
        scaleRoutine = null;
    }
}
