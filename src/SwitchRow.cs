using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// A caption with a sliding switch. State is shown by position, colour and text.
internal sealed class SwitchRow : MonoBehaviour
{
    private Func<bool> read;
    private Image track;
    private RectTransform knob;
    private TextMeshProUGUI state;

    internal static SwitchRow Create(Transform parent, string caption, Func<bool> read, System.Action flip, float height = 34f)
    {
        SwitchRow row = null;
        var node = UiKit.Clickable("Switch", parent, () =>
        {
            flip();
            // One switch can affect another, for instance when a save fails and is rolled back.
            foreach (var neighbour in row.transform.parent.GetComponentsInChildren<SwitchRow>()) neighbour.Refresh();
        });
        UiKit.Grow(node, height);
        UiKit.Shrink(UiKit.Text(node.transform, caption, 16f, UiTheme.Ink, TextAlignmentOptions.MidlineLeft, 12f, 1f, 86f, 1f), 11f);

        row = node.AddComponent<SwitchRow>();
        row.read = read;
        var slot = UiKit.Node("Track", node.transform, typeof(Image));
        row.track = UiKit.Paint(slot, UiTheme.SwitchOff, UiTheme.Pill);
        row.track.raycastTarget = false;
        Place((RectTransform)slot.transform, 1f, -10f, new Vector2(66f, 24f));
        row.state = UiKit.Shrink(UiKit.Text(slot.transform, "", 12f, Color.white, TextAlignmentOptions.Center), 8f);
        var ball = UiKit.Node("Knob", slot.transform, typeof(Image));
        UiKit.Paint(ball, UiTheme.Ink, UiTheme.Pill).raycastTarget = false;
        row.knob = (RectTransform)ball.transform;
        row.Refresh();
        return row;
    }

    internal void Disable(string reason)
    {
        GetComponent<Button>().interactable = false;
        foreach (var label in GetComponentsInChildren<TextMeshProUGUI>()) label.color = UiTheme.InkMuted;
        HoverCard.Attach(gameObject, LabelText, reason);
    }

    private string LabelText => GetComponentInChildren<TextMeshProUGUI>().text;

    internal void Refresh()
    {
        bool on = read();
        track.color = on ? UiTheme.SwitchOn : UiTheme.SwitchOff;
        state.text = Texts.Get(on ? "state.on" : "state.off");
        state.margin = on ? new Vector4(5f, 0f, 24f, 0f) : new Vector4(24f, 0f, 5f, 0f);
        Place(knob, on ? 1f : 0f, on ? -2f : 2f, new Vector2(20f, 20f));
    }

    private void OnEnable()
    {
        if (read != null) Refresh();
    }

    private static void Place(RectTransform rect, float side, float offset, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(side, .5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = new Vector2(offset, 0f);
    }
}
