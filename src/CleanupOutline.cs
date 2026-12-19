using UnityEngine;
using UnityEngine.UI;

internal sealed class CleanupOutline : MonoBehaviour
{
    private RectTransform outline, host;
    private Canvas canvas;
    private System.Action track, focusLost;

    internal void Initialize(System.Action track, System.Action focusLost)
    {
        this.track = track;
        this.focusLost = focusLost;
        host = (RectTransform)transform;
        canvas = GetComponentInParent<Canvas>()?.rootCanvas;
        var box = UiKit.Node("CleanupRectangleOutline", host, typeof(Image));
        box.transform.SetAsFirstSibling();
        outline = (RectTransform)box.transform;
        outline.anchorMin = outline.anchorMax = outline.pivot = new Vector2(.5f, .5f);
        Tint(box, new Color32(91, 223, 220, 32));
        Edge("Bottom", Vector2.zero, Vector2.right, new Vector2(.5f, 0f), new Vector2(0f, 3f));
        Edge("Top", Vector2.up, Vector2.one, new Vector2(.5f, 1f), new Vector2(0f, 3f));
        Edge("Left", Vector2.zero, Vector2.up, new Vector2(0f, .5f), new Vector2(3f, 0f));
        Edge("Right", Vector2.right, Vector2.one, new Vector2(1f, .5f), new Vector2(3f, 0f));
        box.SetActive(false);
    }

    private void Edge(string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 size)
    {
        var edge = UiKit.Node(name, outline, typeof(Image));
        Tint(edge, new Color32(115, 247, 231, 244));
        var rect = (RectTransform)edge.transform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
    }

    private static void Tint(GameObject go, Color color)
    {
        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }

    internal void Draw(MapActions.CleanupArea? area)
    {
        var camera = Camera.main;
        if (canvas == null || camera == null || !area.HasValue)
        {
            outline.gameObject.SetActive(false);
            return;
        }
        var corners = area.Value;
        var first = camera.WorldToScreenPoint(new Vector3(corners.MinX * Grid.CellSizeInMeters, corners.MinY * Grid.CellSizeInMeters, 0f));
        var last = camera.WorldToScreenPoint(new Vector3((corners.MaxX + 1) * Grid.CellSizeInMeters, (corners.MaxY + 1) * Grid.CellSizeInMeters, 0f));
        var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (first.z <= 0f || last.z <= 0f ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(host, first, uiCamera, out var localFirst) ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(host, last, uiCamera, out var localLast))
        {
            outline.gameObject.SetActive(false);
            return;
        }
        var size = localLast - localFirst;
        outline.anchoredPosition = (localFirst + localLast) * .5f - host.rect.center;
        outline.sizeDelta = new Vector2(Mathf.Abs(size.x), Mathf.Abs(size.y));
        outline.gameObject.SetActive(true);
    }

    private void LateUpdate() => track?.Invoke();

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) focusLost?.Invoke();
    }
}
