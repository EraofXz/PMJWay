using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Triggers a subtle Android haptic vibration for key confirmation actions
/// (e.g. Start Navigation, GPS lock, Save Class, Submit Rating).
/// Intentionally NOT attached to every minor button to avoid overuse.
/// </summary>
[DisallowMultipleComponent]
public class UiHapticTrigger : MonoBehaviour, IPointerClickHandler
{
    [Tooltip("Minimum seconds between vibrations to prevent accidental double-triggers.")]
    public float cooldownSeconds = 0.35f;

    private float lastTriggerTime = -999f;

    public void OnPointerClick(PointerEventData eventData)
    {
        Trigger();
    }

    public void Trigger()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (Time.unscaledTime - lastTriggerTime < cooldownSeconds) return;
        lastTriggerTime = Time.unscaledTime;
        Handheld.Vibrate();
#endif
    }
}
