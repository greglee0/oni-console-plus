using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One non-interactive mesh, not one UI object per map cell. Coordinates are relative
// to the active asteroid's lower left, including on multi-world DLC grids.
internal sealed class PlanningGrid : MaskableGraphic
{
    private static readonly Color32 Minor = new(145, 220, 255, 48), Major = new(145, 220, 255, 125);
    private static readonly Color32 AddCell = new(60, 255, 197, 175), CutCell = new(255, 88, 90, 198);
    private static readonly Color32 Cursor = new(255, 215, 90, 210);
    private Vector2 zero, step;
    private Vector2I offset, size, pointer;
    private int spacing;
    private BorderPlan plan;
    private RectTransform badge;
    private TextMeshProUGUI label;

    internal static float FitSize(int width, int height, float aspect) =>
        System.Math.Max(height, width / System.Math.Max(.1f, aspect)) * .58f;

    internal static int GridStep(int requested, float unitsPerCell, int totalSpan)
    {
        int stride = System.Math.Max(1, requested);
        while (stride < totalSpan && (stride * unitsPerCell < 9f || totalSpan / stride > 4096)) stride *= 2;
        return stride;
    }

    internal static PlanningGrid Create(Transform parent)
    {
        var node = UiKit.Node("OniPlanningGrid", parent, typeof(CanvasRenderer), typeof(PlanningGrid));
        UiKit.Inset(node, 0, 0, 0, 0);
        node.transform.SetAsFirstSibling();
        var grid = node.GetComponent<PlanningGrid>();
        grid.raycastTarget = false;
        var box = UiKit.Node("Coordinates", node.transform, typeof(Image));
        var bg = box.GetComponent<Image>();
        bg.color = new Color32(13, 23, 41, 235);
        bg.raycastTarget = false;
        grid.badge = (RectTransform)box.transform;
        grid.badge.anchorMin = grid.badge.anchorMax = grid.badge.pivot = new Vector2(.5f, .5f);
        grid.badge.sizeDelta = new Vector2(190f, 32f);
        grid.label = UiKit.Text(grid.badge, "", 17f, Cursor, TextAlignmentOptions.Center);
        grid.label.fontStyle = FontStyles.Bold;
        return grid;
    }

    internal void UpdateView(WorldContainer world, int interval, int cell, BorderPlan preview)
    {
        var camera = Camera.main;
        if (camera == null || canvas == null) return;
        Vector2 Local(Vector3 position)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, camera.WorldToScreenPoint(position),
                canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out var point);
            return point;
        }
        var origin = world.WorldOffset;
        var pos = new Vector3(origin.x, origin.y, 0f) * Grid.CellSizeInMeters;
        var corner = Local(pos);
        var scale = Local(pos + new Vector3(1, 1, 0) * Grid.CellSizeInMeters) - corner;
        var xy = cell == Grid.InvalidCell ? new Vector2I(-1, -1) : Grid.CellToXY(cell) - origin;
        bool mouse = xy.x >= 0 && xy.y >= 0 && xy.x < world.Width && xy.y < world.Height;
        if (badge.gameObject.activeSelf != mouse) badge.gameObject.SetActive(mouse);
        if (mouse)
        {
            if (pointer != xy || label.text.Length == 0) label.text = $"X {xy.x}    Y {xy.y}";
            var rect = rectTransform.rect;
            var screen = KInputManager.GetMousePos();
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screen,
                canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out var local);
            badge.anchoredPosition = new Vector2(Mathf.Clamp(local.x + 118f, rect.xMin + 96f, rect.xMax - 96f),
                Mathf.Clamp(local.y + 34f, rect.yMin + 18f, rect.yMax - 18f));
        }
        if (corner == zero && scale == step && origin == offset && world.WorldSize == size && pointer == xy &&
            interval == spacing && preview == plan) return;
        (zero, step, offset, size, pointer, spacing, plan) = (corner, scale, origin, world.WorldSize, xy, interval, preview);
        SetVerticesDirty();
    }

    private Vector2 Point(float x, float y) => zero + new Vector2(step.x * x, step.y * y);

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (step.x <= 0 || step.y <= 0 || spacing <= 0) return;
        var high = Point(size.x, size.y);
        int stride = GridStep(spacing, step.x, size.x + size.y);
        for (int x = 0; x <= size.x; x += stride)
            Line(mesh, Point(x, 0), Point(x, size.y), x % (5 * stride) == 0 ? Major : Minor);
        for (int y = 0; y <= size.y; y += stride)
            Line(mesh, Point(0, y), Point(size.x, y), y % (5 * stride) == 0 ? Major : Minor);
        Line(mesh, Point(size.x, 0), high, Major);
        Line(mesh, Point(0, size.y), high, Major);
        if (pointer.x >= 0 && pointer.y >= 0)
        {
            Line(mesh, Point(pointer.x + .5f, 0), Point(pointer.x + .5f, size.y), Cursor);
            Line(mesh, Point(0, pointer.y + .5f), Point(size.x, pointer.y + .5f), Cursor);
        }
        if (plan == null || plan.TooLarge) return;
        foreach (var (cell, before) in plan.Changes)
        {
            var p = Grid.CellToXY(cell) - offset;
            BrushPreview.Add(mesh, Point(p.x, p.y), Point(p.x + 1, p.y + 1), before == SimHashes.Unobtanium ? CutCell : AddCell);
        }
    }

    private static void Line(VertexHelper mesh, Vector2 a, Vector2 b, Color32 color) =>
        BrushPreview.Add(mesh, a - Vector2.one * .55f, b + Vector2.one * .55f, color);
}
