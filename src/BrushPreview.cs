using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Outlines the cells a map tool would change, under the console windows.
internal sealed class BrushPreview : MaskableGraphic
{
    private const float LineWidth = 2f;
    private static readonly Color32 Inside = new Color32(91, 223, 220, 34);
    private static readonly Color32 Danger = new Color32(255, 110, 92, 40);
    private static readonly Color32 Line = new Color32(115, 247, 231, 235);
    private static readonly Color32 DangerLine = new Color32(255, 150, 128, 240);

    internal System.Action Track;
    private readonly List<MapActions.BrushRow> rows = new();
    private bool destructive;
    private int cell = -1, radius = -1;
    private Vector2 origin, across, up;

    internal static BrushPreview Create(Transform canvas, bool destructive, System.Action track)
    {
        var node = UiKit.Node("BrushPreview", canvas, typeof(CanvasRenderer), typeof(BrushPreview));
        UiKit.Inset(node, 0f, 0f, 0f, 0f);
        node.transform.SetAsFirstSibling();
        var preview = node.GetComponent<BrushPreview>();
        preview.raycastTarget = false;
        preview.destructive = destructive;
        preview.Track = track;
        return preview;
    }

    internal void Show(int newCell, int newRadius)
    {
        var camera = Camera.main;
        if (camera == null) { Hide(); return; }
        // The map camera is orthographic, so one corner and two cell edges place every cell.
        var corner = Local(camera, 0f, 0f);
        var right = Local(camera, 1f, 0f) - corner;
        var above = Local(camera, 0f, 1f) - corner;
        bool moved = newCell != cell || newRadius != radius;
        if (!moved && corner == origin && right == across && above == up) return;
        if (moved)
        {
            (cell, radius) = (newCell, newRadius);
            rows.Clear();
            rows.AddRange(MapActions.BrushRows(cell, radius));
        }
        (origin, across, up) = (corner, right, above);
        SetVerticesDirty();
    }

    internal void Hide()
    {
        if (rows.Count == 0) return;
        rows.Clear();
        cell = radius = -1;
        SetVerticesDirty();
    }

    private Vector2 Local(Camera camera, float x, float y)
    {
        var screen = camera.WorldToScreenPoint(new Vector3(x * Grid.CellSizeInMeters, y * Grid.CellSizeInMeters, 0f));
        var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screen, uiCamera, out var point);
        return point;
    }

    private void LateUpdate() => Track?.Invoke();

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var line = destructive ? DangerLine : Line;
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            Quad(mesh, row.Left, row.Y, row.Right + 1, row.Y + 1, destructive ? Danger : Inside);
            Edge(mesh, row.Left, row.Y, row.Left, row.Y + 1, line);
            Edge(mesh, row.Right + 1, row.Y, row.Right + 1, row.Y + 1, line);
            if (i == 0) Edge(mesh, row.Left, row.Y, row.Right + 1, row.Y, line);
            if (i == rows.Count - 1) { Edge(mesh, row.Left, row.Y + 1, row.Right + 1, row.Y + 1, line); continue; }
            var next = rows[i + 1];
            Edge(mesh, row.Left, row.Y + 1, next.Left, row.Y + 1, line);
            Edge(mesh, row.Right + 1, row.Y + 1, next.Right + 1, row.Y + 1, line);
        }
    }

    private Vector2 At(int x, int y) => origin + across * x + up * y;

    private void Quad(VertexHelper mesh, int left, int bottom, int right, int top, Color32 tint) =>
        Add(mesh, At(left, bottom), At(right, top), tint);

    private void Edge(VertexHelper mesh, int x1, int y1, int x2, int y2, Color32 tint)
    {
        if (x1 == x2 && y1 == y2) return;
        var half = Vector2.one * (LineWidth * .5f);
        Add(mesh, Vector2.Min(At(x1, y1), At(x2, y2)) - half, Vector2.Max(At(x1, y1), At(x2, y2)) + half, tint);
    }

    internal static void Add(VertexHelper mesh, Vector2 low, Vector2 high, Color32 tint)
    {
        int first = mesh.currentVertCount;
        mesh.AddVert(low, tint, Vector4.zero);
        mesh.AddVert(new Vector2(low.x, high.y), tint, Vector4.zero);
        mesh.AddVert(high, tint, Vector4.zero);
        mesh.AddVert(new Vector2(high.x, low.y), tint, Vector4.zero);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first + 2, first + 3, first);
    }
}
