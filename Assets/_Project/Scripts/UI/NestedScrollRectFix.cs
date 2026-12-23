using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Forwards vertical drag gestures from a horizontal child ScrollRect (e.g. card carousel
/// or filter chip strip) to the parent vertical ScrollRect (e.g. Scroll_MainMenu) so thumb
/// scrolling works naturally anywhere on the screen.
/// </summary>
[RequireComponent(typeof(ScrollRect))]
public class NestedScrollRectFix : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private ScrollRect selfScroll;
    private ScrollRect parentScroll;
    private bool routeToParent;

    private void Awake()
    {
        selfScroll = GetComponent<ScrollRect>();
        FindParentScroll();
    }

    private void OnEnable()
    {
        if (selfScroll == null) selfScroll = GetComponent<ScrollRect>();
        FindParentScroll();
    }

    private void OnDisable()
    {
        if (routeToParent && selfScroll != null)
        {
            selfScroll.enabled = true;
            routeToParent = false;
        }
    }

    private void FindParentScroll()
    {
        if (transform.parent != null)
        {
            parentScroll = transform.parent.GetComponentInParent<ScrollRect>();
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (parentScroll == null) FindParentScroll();

        if (parentScroll != null && Mathf.Abs(eventData.delta.y) > Mathf.Abs(eventData.delta.x))
        {
            routeToParent = true;
            if (selfScroll != null) selfScroll.enabled = false;
            parentScroll.OnBeginDrag(eventData);
        }
        else
        {
            routeToParent = false;
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (routeToParent && parentScroll != null)
        {
            parentScroll.OnDrag(eventData);
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (routeToParent)
        {
            if (parentScroll != null) parentScroll.OnEndDrag(eventData);
            if (selfScroll != null) selfScroll.enabled = true;
            routeToParent = false;
        }
    }
}
