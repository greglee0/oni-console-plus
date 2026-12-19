using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Child widths come from their localized labels. Every row wraps at the available width.
internal sealed class FlowLayout : LayoutGroup
{
    internal float Gap { get; set; } = 6f;
    internal float RowHeight { get; set; } = 32f;

    public override void CalculateLayoutInputHorizontal()
    {
        base.CalculateLayoutInputHorizontal();
        SetLayoutInputForAxis(0f, 0f, 1f, 0);
    }

    public override void CalculateLayoutInputVertical()
    {
        float height = LayoutChildren(false);
        SetLayoutInputForAxis(height, height, -1f, 1);
    }

    public override void SetLayoutHorizontal() => LayoutChildren(true);
    public override void SetLayoutVertical() => LayoutChildren(true);

    private float LayoutChildren(bool apply)
    {
        float width = Mathf.Max(1f, rectTransform.rect.width);
        float x = 0f;
        float y = 0f;
        foreach (RectTransform child in rectChildren)
        {
            float childWidth = Mathf.Min(width, LayoutUtility.GetPreferredWidth(child));
            if (x > 0f && x + childWidth > width + 0.01f)
            {
                x = 0f;
                y += RowHeight + Gap;
            }
            if (apply)
            {
                SetChildAlongAxis(child, 0, x, childWidth);
                SetChildAlongAxis(child, 1, y, RowHeight);
            }
            x += childWidth + Gap;
        }
        return rectChildren.Count == 0 ? 0f : y + RowHeight;
    }
}
