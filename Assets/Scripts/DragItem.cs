using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// UI element that can be dragged with the mouse. Reports where it was dropped (in its parent's coordinates)
/// and clicks without dragging; whoever creates it decides what happens.
/// </summary>
public class DragItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    private RectTransform rect;
    private Vector2 grabOffset;
    private bool isDragging;

    public Action<Vector2> Dropped { get; set; }
    public Action Clicked { get; set; }

    /// <summary>When it returns false, the item can't be dragged or clicked.</summary>
    public Func<bool> CanUse { get; set; }

    private bool IsUsable => CanUse == null || CanUse();

    private void Awake()
    {
        rect = (RectTransform)transform;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        isDragging = false;
        if (!IsUsable || !TryGetPoint(eventData, out Vector2 point)) return;

        isDragging = true;
        grabOffset = rect.anchoredPosition - point;
        transform.SetAsLastSibling(); // above the other items
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging || !IsUsable) return;
        if (TryGetPoint(eventData, out Vector2 point)) rect.anchoredPosition = point + grabOffset;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging) return;
        isDragging = false;
        if (IsUsable) Dropped?.Invoke(rect.anchoredPosition);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        // Unity also sends a click at the end of a drag
        if (!eventData.dragging && IsUsable) Clicked?.Invoke();
    }

    private bool TryGetPoint(PointerEventData eventData, out Vector2 point)
    {
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(
            (RectTransform)rect.parent, eventData.position, eventData.pressEventCamera, out point);
    }
}
