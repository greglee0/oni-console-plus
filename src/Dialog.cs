using TMPro;
using UnityEngine;
using UnityEngine.UI;

// A modal window above every screen of the game. One exists at a time; Esc closes it.
internal sealed class Dialog
{
    // Portraits and care packages are drawn on canvases of their own, with their own order.
    private const int AboveGameScreens = 3000;

    internal static GameObject Current { get; private set; }

    internal Transform Body { get; private set; }
    private Transform buttons;
    private TextMeshProUGUI status;

    internal static Dialog Open(Transform parent, string name, string title, Vector2 size)
    {
        Close();
        UiKit.UseCurrentLanguage();
        var backdrop = UiKit.Node(name, parent, typeof(Image), typeof(Canvas), typeof(GraphicRaycaster), typeof(LayoutElement), typeof(OwnedWindow));
        Current = backdrop;
        backdrop.GetComponent<LayoutElement>().ignoreLayout = true;
        UiKit.Inset(backdrop, 0f, 0f, 0f, 0f);
        backdrop.GetComponent<Image>().color = new Color(0f, 0f, 0f, .6f);
        var canvas = backdrop.GetComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = AboveGameScreens;
        // TextMesh Pro keeps its outline data in these channels.
        canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2 |
            AdditionalCanvasShaderChannels.TexCoord3 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;

        var window = UiKit.Node("Window", backdrop.transform, typeof(Image));
        UiKit.Paint(window, UiTheme.Surface, UiTheme.Box);
        var rect = (RectTransform)window.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = Vector2.Min(size, ((RectTransform)backdrop.transform).rect.size - Vector2.one * 20f);

        var bar = UiKit.Node("DialogTitle", window.transform, typeof(Image), typeof(WindowDrag));
        UiKit.Paint(bar, UiTheme.Header, UiTheme.Box);
        UiKit.FromTop(bar, 0f, 44f, 0f, 0f);
        bar.GetComponent<WindowDrag>().target = rect;
        UiKit.Shrink(UiKit.Text(bar.transform, title, 19f, UiTheme.Ink, TextAlignmentOptions.MidlineLeft, 14f, 0f, 50f), 12f);
        var close = (RectTransform)UiKit.Button(bar.transform, "×", Close).transform;
        close.name = "DialogClose";
        close.anchorMin = close.anchorMax = close.pivot = new Vector2(1f, .5f);
        close.sizeDelta = Vector2.one * 30f;
        close.anchoredPosition = Vector2.left * 7f;

        var body = UiKit.Node("DialogBody", window.transform);
        UiKit.Inset(body, 12f, 56f, 12f, 54f);
        var footer = UiKit.Row(window.transform, 36f, 8f);
        footer.name = "DialogFooter";
        var foot = (RectTransform)footer.transform;
        (foot.anchorMin, foot.anchorMax, foot.pivot) = (Vector2.zero, Vector2.right, new Vector2(.5f, 0f));
        (foot.offsetMin, foot.offsetMax) = (new Vector2(12f, 10f), new Vector2(-12f, 46f));
        var made = new Dialog { Body = body.transform, buttons = footer.transform };
        made.status = UiControls.Caption(footer.transform, "");
        made.status.color = UiTheme.Accent;
        return made;
    }

    internal static void Close()
    {
        if (Current != null) UiKit.Discard(Current);
        Current = null;
    }

    internal void Report(string message)
    {
        if (status != null) status.text = message ?? "";
    }

    internal Button AddButton(string name, string caption, System.Action action, bool primary = false)
    {
        var node = UiKit.Button(buttons, caption, action);
        node.name = name;
        UiKit.Fixed(node, 150f, 36f);
        UiKit.Mark(node, primary);
        return node.GetComponent<Button>();
    }
}
