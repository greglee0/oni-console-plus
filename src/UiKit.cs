using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Small builders shared by every window. Each returns the object it made; anything that
// changes after creation (switches, tabs, window hit areas) lives in its own component.
internal static class UiKit
{
    internal static TMP_FontAsset Font { get; private set; }

    // Call before building a window: the language or font may have changed since the last one.
    internal static void UseCurrentLanguage()
    {
        GameLocale.Apply();
        Font = GameLocale.Font();
    }

    internal static GameObject Node(string name, Transform parent, params Type[] parts)
    {
        var node = new GameObject(name, parts.Prepend(typeof(RectTransform)).ToArray());
        node.transform.SetParent(parent, false);
        return node;
    }

    // Fills the parent, less the given margins.
    internal static RectTransform Inset(GameObject node, float left, float bottom, float right, float top)
    {
        var rect = (RectTransform)node.transform;
        (rect.anchorMin, rect.anchorMax) = (Vector2.zero, Vector2.one);
        (rect.offsetMin, rect.offsetMax) = (new Vector2(left, bottom), new Vector2(-right, -top));
        return rect;
    }

    // Spans the parent's width at a fixed distance from its top edge.
    internal static RectTransform FromTop(GameObject node, float offset, float height, float left, float right)
    {
        var rect = (RectTransform)node.transform;
        (rect.anchorMin, rect.anchorMax) = (Vector2.up, Vector2.one);
        (rect.offsetMin, rect.offsetMax) = (new Vector2(left, -offset - height), new Vector2(-right, -offset));
        return rect;
    }

    internal static LayoutElement Fixed(GameObject node, float width, float height)
    {
        var cell = Cell(node);
        (cell.preferredWidth, cell.preferredHeight) = (width, height);
        cell.flexibleWidth = cell.flexibleHeight = 0f;
        return cell;
    }

    // Takes an equal share of whatever width the row has left.
    internal static LayoutElement Grow(GameObject node, float height)
    {
        var cell = Fixed(node, 0f, height);
        cell.flexibleWidth = 1f;
        return cell;
    }

    private static LayoutElement Cell(GameObject node) =>
        node.TryGetComponent<LayoutElement>(out var cell) ? cell : node.AddComponent<LayoutElement>();

    internal static TextMeshProUGUI Text(Transform parent, string text, float size, Color color,
        TextAlignmentOptions align, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
    {
        var node = Node("Text", parent, typeof(TextMeshProUGUI));
        Inset(node, left, bottom, right, top);
        var label = node.GetComponent<TextMeshProUGUI>();
        label.font = Font;
        label.fontSize = size;
        label.color = color;
        label.alignment = align;
        label.raycastTarget = false;
        label.text = text;
        return label;
    }

    // Long translations shrink to the minimum size first and are cut off only after that.
    internal static TextMeshProUGUI Shrink(TextMeshProUGUI label, float minimum)
    {
        (label.fontSizeMin, label.fontSizeMax) = (minimum, label.fontSize);
        label.enableAutoSizing = true;
        label.overflowMode = TextOverflowModes.Ellipsis;
        return label;
    }

    internal static Image Paint(GameObject node, Color color, Sprite shape = null)
    {
        var image = node.TryGetComponent<Image>(out var existing) ? existing : node.AddComponent<Image>();
        image.color = color;
        if (shape != null) (image.sprite, image.type) = (shape, Image.Type.Sliced);
        return image;
    }

    internal static GameObject Clickable(string name, Transform parent, System.Action onClick)
    {
        var node = Node(name, parent, typeof(Image), typeof(Button));
        var button = node.GetComponent<Button>();
        button.targetGraphic = Paint(node, UiTheme.ButtonIdle, UiTheme.Box);
        button.onClick.AddListener(() => onClick());
        Grow(node, 26f);
        return node;
    }

    internal static GameObject Button(Transform parent, string text, System.Action onClick)
    {
        var node = Clickable("Button", parent, onClick);
        Shrink(Text(node.transform, text, 15f, UiTheme.Ink, TextAlignmentOptions.Center, 5f, 0f, 5f, 0f), 10f);
        return node;
    }

    internal static TextMeshProUGUI LabelOf(GameObject button) => button.GetComponentInChildren<TextMeshProUGUI>(true);

    internal static void Mark(GameObject button, bool on) =>
        button.GetComponent<Image>().color = on ? UiTheme.ButtonActive : UiTheme.ButtonIdle;

    // The stock tint fades only the button face, so fade its caption as well.
    internal static void Enable(Button button, bool on)
    {
        button.interactable = on;
        LabelOf(button.gameObject).alpha = on ? 1f : .4f;
    }

    internal static Image Icon(Transform parent, string name, Tuple<Sprite, Color> art)
    {
        var image = Node(name, parent, typeof(Image)).GetComponent<Image>();
        image.preserveAspect = true;
        image.raycastTarget = false;
        SetIcon(image, art);
        return image;
    }

    internal static void SetIcon(Image image, Tuple<Sprite, Color> art)
    {
        image.sprite = art?.first;
        image.color = art?.second ?? Color.white;
        image.enabled = image.sprite != null;
    }

    internal static GameObject Row(Transform parent, float height, float spacing)
    {
        var node = Node("Row", parent, typeof(HorizontalLayoutGroup));
        var group = node.GetComponent<HorizontalLayoutGroup>();
        Arrange(group, spacing);
        // Fixed controls keep their width here; only those made with Grow share what is left.
        group.childForceExpandWidth = false;
        group.childAlignment = TextAnchor.MiddleLeft;
        Grow(node, height);
        return node;
    }

    internal static GameObject Column(Transform parent, string name, float spacing = 6f)
    {
        var node = Node(name, parent, typeof(VerticalLayoutGroup));
        Arrange(node.GetComponent<VerticalLayoutGroup>(), spacing);
        return node;
    }

    internal static void Arrange(HorizontalOrVerticalLayoutGroup group, float spacing)
    {
        group.spacing = spacing;
        group.childControlWidth = group.childControlHeight = group.childForceExpandWidth = true;
        group.childForceExpandHeight = false;
    }

    // Unity destroys objects at the end of the frame. Detach them now so they neither take
    // part in this frame's layout nor turn up in a lookup by name.
    internal static void Discard(GameObject node)
    {
        if (node == null) return;
        node.SetActive(false);
        node.transform.SetParent(null, false);
        UnityEngine.Object.Destroy(node);
    }

    internal static void OpenUrl(string url)
    {
        try { Application.OpenURL(url); }
        catch (Exception error) { ErrorGuard.Log("open " + url, error); }
    }
}
