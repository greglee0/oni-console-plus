using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class WindowDrag : MonoBehaviour, IDragHandler, IEndDragHandler
{
	public RectTransform target;
    public bool allowOutside;
    internal System.Action DragFinished;
    private bool moved;

    public void OnEndDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || !moved) return;
        moved = false;
        DragFinished?.Invoke();
    }

    internal static WindowDrag AttachTitle(Graphic title, RectTransform window)
    {
        title.raycastTarget = true;
        var drag = title.gameObject.AddComponent<WindowDrag>();
        drag.target = window;
        return drag;
    }

	public void OnDrag(PointerEventData eventData)
	{
		if (eventData.button != PointerEventData.InputButton.Left || target == null || !(target.parent is RectTransform parent))
			return;
		Camera camera = eventData.pressEventCamera;
		if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, eventData.position, camera, out var point)
			|| !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, eventData.position - eventData.delta, camera, out var previous))
			return;
		eventData.eligibleForClick = false;
		target.anchoredPosition += point - previous;
        if (allowOutside) KeepTitleReachable(target);
        else ClampToParent(target);
        if (DragFinished != null && point != previous) moved = true;
	}

    internal static void KeepTitleReachable(RectTransform panel)
    {
        Rect bounds = ((RectTransform)panel.parent).rect;
        var size = panel.rect.size;
        var position = panel.anchoredPosition;
        float left = bounds.xMin - size.x * .5f + 72f;
        float right = bounds.xMax + size.x * .5f - 72f;
        float bottom = bounds.yMin - size.y * .5f + 22f;
        float top = bounds.yMax - size.y * .5f + 32f;
        panel.anchoredPosition = new Vector2(Mathf.Clamp(position.x,left,right), Mathf.Clamp(position.y,bottom,top));
    }

    internal static Vector2 PositionLimit(RectTransform panel)
    {
        Rect bounds = ((RectTransform)panel.parent).rect;
        return Vector2.Max(Vector2.zero, (bounds.size - panel.rect.size) * .5f - new Vector2(4f, 4f));
    }

    internal static void ClampToParent(RectTransform panel)
    {
        var limit = PositionLimit(panel);
        var pos = panel.anchoredPosition;
        panel.anchoredPosition = new Vector2(Mathf.Clamp(pos.x, -limit.x, limit.x), Mathf.Clamp(pos.y, -limit.y, limit.y));
    }
}
