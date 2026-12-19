using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The one visible card. The first waits a moment; after that, moving on to the next control
// shows its card at once, until the pointer has been away for a while.
internal sealed class HoverCardView : MonoBehaviour
{
    private const float Width = 350f, Gap = 10f, Margin = 8f, WarmSeconds = .6f;
    private static HoverCardView view;
    private static double lastSeen = double.MinValue;

    private HoverCard target;
    private double due;
    private RectTransform card;
    private TextMeshProUGUI title, note, body, footer;

    internal static HoverCard Shown => view != null && view.card.gameObject.activeSelf ? view.target : null;

    internal static void Enter(HoverCard source, bool restart = false)
    {
        var canvas = source.GetComponentInParent<Canvas>();
        if (canvas == null || source.Allowed?.Invoke() == false) return;
        if (view == null || view.transform.parent != canvas.transform)
        {
            if (view != null) UiKit.Discard(view.gameObject);
            view = Create(canvas.transform);
        }
        double now = Time.unscaledTimeAsDouble;
        if (restart) view.card.gameObject.SetActive(false);
        bool warm = !restart && now - lastSeen < WarmSeconds;
        view.target = source;
        view.due = warm ? now : now + Preferences.Current.SpawnDescriptionDelay;
        if (warm) view.Show();
    }

    internal static void Leave(HoverCard source)
    {
        // The card stays up until Update, so going straight to a neighbour does not flicker.
        if (view != null && view.target == source) view.target = null;
    }

    private static HoverCardView Create(Transform canvas)
    {
        var host = UiKit.Node("HoverCardHost", canvas, typeof(LayoutElement), typeof(HoverCardView));
        host.GetComponent<LayoutElement>().ignoreLayout = true;
        UiKit.Inset(host, 0f, 0f, 0f, 0f);
        var made = host.GetComponent<HoverCardView>();
        var node = UiKit.Node("HoverCard", host.transform, typeof(Image), typeof(Outline), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        UiKit.Paint(node, UiTheme.Surface, UiTheme.Box).raycastTarget = false;
        var outline = node.GetComponent<Outline>();
        outline.effectColor = UiTheme.Accent;
        outline.effectDistance = new Vector2(1f, -1f);
        var layout = node.GetComponent<VerticalLayoutGroup>();
        UiKit.Arrange(layout, 5f);
        layout.padding = new RectOffset(12, 12, 9, 10);
        node.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        made.card = (RectTransform)node.transform;
        made.card.anchorMin = made.card.anchorMax = new Vector2(.5f, .5f);
        made.card.pivot = Vector2.up;
        made.title = made.Line(17f, UiTheme.AccentBright, FontStyles.Bold);
        made.note = made.Line(13f, UiTheme.InkMuted, FontStyles.Normal);
        made.body = made.Line(15f, UiTheme.Ink, FontStyles.Normal);
        made.footer = made.Line(12f, UiTheme.InkMuted, FontStyles.Normal);
        node.SetActive(false);
        return made;
    }

    private TextMeshProUGUI Line(float size, Color color, FontStyles style)
    {
        var line = UiKit.Text(card, "", size, color, TextAlignmentOptions.TopLeft);
        line.fontStyle = style;
        line.textWrappingMode = TextWrappingModes.Normal;
        return line;
    }

    private void Update()
    {
        bool up = card.gameObject.activeSelf;
        if (target == null)
        {
            if (up) card.gameObject.SetActive(false);
            return;
        }
        if (up) lastSeen = Time.unscaledTimeAsDouble;
        else if (Time.unscaledTimeAsDouble >= due) Show();
    }

    private void Show()
    {
        Write(title, target.Title);
        Write(note, target.Note);
        Write(body, target.Body);
        Write(footer, target.Footer);
        bool brief = string.IsNullOrEmpty(target.Body) && string.IsNullOrEmpty(target.Note);
        float width = brief ? Mathf.Min(Width, Mathf.Ceil(title.GetPreferredValues(target.Title).x) + 26f) : Width;
        card.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        card.gameObject.SetActive(true);
        transform.SetAsLastSibling();
        LayoutRebuilder.ForceRebuildLayoutImmediate(card);
        Place();
        lastSeen = Time.unscaledTimeAsDouble;
    }

    private static void Write(TextMeshProUGUI line, string text)
    {
        line.gameObject.SetActive(!string.IsNullOrEmpty(text));
        line.text = text ?? "";
    }

    private void Place()
    {
        var space = ((RectTransform)transform).rect;
        var at = BoundsOf((RectTransform)target.transform);
        var size = card.rect.size;
        float x, y = at.yMax;
        if (target.Near || !TryBeside(space, at, size.x, out x))
        {
            x = at.center.x - size.x * .5f;
            bool below = at.yMin - Gap - size.y >= space.yMin + Margin;
            y = below ? at.yMin - Gap * .6f : at.yMax + Gap * .6f + size.y;
        }
        x = Mathf.Clamp(x, space.xMin + Margin, Mathf.Max(space.xMin + Margin, space.xMax - Margin - size.x));
        y = Mathf.Clamp(y, Mathf.Min(space.yMax - Margin, space.yMin + Margin + size.y), space.yMax - Margin);
        card.anchoredPosition = new Vector2(x, y) - space.center;
    }

    // Outside the window if the screen is wide enough, otherwise over the neighbouring pane.
    private bool TryBeside(Rect space, Rect at, float width, out float x)
    {
        x = 0f;
        var pane = target.GetComponentInParent<HoverZone>();
        if (pane == null) return false;
        var zone = BoundsOf((RectTransform)pane.transform);
        var owner = target.GetComponentInParent<OwnedWindow>();
        var window = owner != null ? BoundsOf((RectTransform)owner.transform) : zone;
        float need = width + Gap;
        if (at.center.x > window.center.x && space.xMax - Margin - window.xMax >= need) x = window.xMax + Gap;
        else if (at.center.x <= window.center.x && window.xMin - space.xMin - Margin >= need) x = window.xMin - need;
        else if (zone.xMin - space.xMin - Margin >= need) x = zone.xMin - need;
        else if (space.xMax - Margin - zone.xMax >= need) x = zone.xMax + Gap;
        else return false;
        return true;
    }

    private Rect BoundsOf(RectTransform rect)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        Vector2 low = transform.InverseTransformPoint(corners[0]), high = transform.InverseTransformPoint(corners[2]);
        return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
    }
}
