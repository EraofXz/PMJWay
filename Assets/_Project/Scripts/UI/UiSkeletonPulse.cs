using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Subtle shadcn-style loading skeleton pulse for placeholder bars while fetching
/// Firebase locations, favorites, or timetable data.
/// </summary>
[DisallowMultipleComponent]
public class UiSkeletonPulse : MonoBehaviour
{
    public float minAlpha = 0.35f;
    public float maxAlpha = 0.78f;
    public float speed = 2.6f;

    private CanvasGroup canvasGroup;
    private Graphic targetGraphic;
    private Color baseColor = Color.white;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            targetGraphic = GetComponent<Graphic>();
            if (targetGraphic != null)
            {
                baseColor = targetGraphic.color;
            }
        }
    }

    private void Update()
    {
        float wave = (Mathf.Sin(Time.unscaledTime * speed) + 1f) * 0.5f;
        float alpha = Mathf.Lerp(minAlpha, maxAlpha, wave);

        if (canvasGroup != null)
        {
            canvasGroup.alpha = alpha;
        }
        else if (targetGraphic != null)
        {
            Color c = baseColor;
            c.a = baseColor.a * alpha;
            targetGraphic.color = c;
        }
    }
}
