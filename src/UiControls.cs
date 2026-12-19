using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class UiControls
{
    internal static Transform Flow(Transform parent, string name) =>
        UiKit.Node(name, parent, typeof(FlowLayout)).transform;

    internal static GameObject FlowChip(Transform parent, string label, System.Action onClick, bool selected = false)
    {
        var chip = UiKit.Button(parent, label, onClick);
        float width = UiKit.LabelOf(chip).GetPreferredValues(label).x + 24f;
        UiKit.Fixed(chip, Mathf.Clamp(width, 64f, 460f), 32f);
        UiKit.Mark(chip, selected);
        return chip;
    }

    internal static Transform TextFlow(Transform parent, string name)
    {
        var flow = UiKit.Node(name, parent, typeof(FlowLayout)).GetComponent<FlowLayout>();
        flow.RowHeight = 28f;
        flow.Gap = 7f;
        return flow.transform;
    }

    internal static TextMeshProUGUI TextOption(Transform parent, string text, System.Action onClick,
        bool selected = false, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
    {
        var label = UiKit.Text(parent, text, 16f, UiTheme.Ink, align, 5f, 0f, 5f);
        label.raycastTarget = true;
        label.richText = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.margin = new Vector4(5f, 0f, 5f, 0f);
        label.fontStyle = FontStyles.Bold;
        float width = Mathf.Ceil(label.GetPreferredValues(text).x) + 14f;
        UiKit.Fixed(label.gameObject, width, 28f);
        UiKit.Shrink(label, 11f);
        SetTextOptionSelected(label, selected);
        var button = label.gameObject.AddComponent<Button>();
        button.targetGraphic = label;
        var colors = button.colors;
        colors.highlightedColor = colors.selectedColor = new Color32(255, 228, 180, 255);
        colors.pressedColor = new Color32(227, 202, 163, 255);
        button.colors = colors;
        button.onClick.AddListener(() => onClick());
        return label;
    }

    internal static void SetTextOptionSelected(TextMeshProUGUI label, bool selected)
    {
        label.color = selected ? UiTheme.AccentBright : UiTheme.Ink;
        label.fontStyle = selected ? FontStyles.Bold | FontStyles.Underline : FontStyles.Normal;
    }

    internal static void Tooltip(GameObject target, string text)
    {
        var hint = target.TryGetComponent<ToolTip>(out var existing) ? existing : target.AddComponent<ToolTip>();
        hint.SizingSetting = ToolTip.ToolTipSizeSetting.MaxWidthWrapContent;
        hint.WrapWidth = 360f;
        hint.SetSimpleTooltip(text);
    }

    internal static TextMeshProUGUI Caption(Transform parent, string text)
    {
        var label = UiKit.Shrink(UiKit.Text(parent, text, 15f, UiTheme.Ink, TextAlignmentOptions.MidlineLeft, 2f, 0f, 2f), 11f);
        UiKit.Grow(label.gameObject, 30f);
        return label;
    }

    internal static TMP_InputField Input(Transform parent, string placeholder, string value, Action<string> changed, bool integer = false)
    {
        var node = UiKit.Node(integer ? "Amount" : "Search", parent, typeof(Image), typeof(TMP_InputField));
        UiKit.Grow(node, 36f);
        var field = node.GetComponent<TMP_InputField>();
        field.targetGraphic = UiKit.Paint(node, UiTheme.Entry, UiTheme.Box);
        var textArea = UiKit.Node("Text Area", node.transform, typeof(RectMask2D));
        field.textViewport = UiKit.Inset(textArea, 10f, 2f, 10f, 2f);
        field.textComponent = UiKit.Text(textArea.transform, "", 15f, Color.white, TextAlignmentOptions.MidlineLeft);
        field.placeholder = UiKit.Text(textArea.transform, placeholder, 14f, UiTheme.InkMuted, TextAlignmentOptions.MidlineLeft);
        field.textComponent.richText = false;
        field.lineType = TMP_InputField.LineType.SingleLine;
        field.contentType = integer ? TMP_InputField.ContentType.IntegerNumber : TMP_InputField.ContentType.Standard;
        field.characterLimit = integer ? 5 : 80;
        field.SetTextWithoutNotify(value ?? "");
        field.onValueChanged.AddListener(text => changed(text));
        return field;
    }

    internal static void Clear(Transform parent)
    {
        if (parent == null) return;
        for (int index = parent.childCount - 1; index >= 0; index--) UiKit.Discard(parent.GetChild(index).gameObject);
    }
}
