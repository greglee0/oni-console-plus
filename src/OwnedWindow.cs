using System.Collections.Generic;
using UnityEngine;

// Marks a visible console window. Input code asks this list whether the pointer or the
// focused field belongs to the console, instead of keeping track of each window itself.
internal sealed class OwnedWindow : MonoBehaviour
{
    private static readonly List<OwnedWindow> Visible = new();
    private Canvas canvas;

    private void OnEnable()
    {
        canvas = GetComponentInParent<Canvas>()?.rootCanvas;
        Visible.Add(this);
    }

    private void OnDisable() => Visible.Remove(this);

    internal static bool Owns(Transform control) => control.GetComponentInParent<OwnedWindow>() != null;

    internal static bool Contains(Vector2 screenPoint)
    {
        foreach (var window in Visible)
        {
            var camera = window.canvas == null || window.canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : window.canvas.worldCamera;
            if (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)window.transform, screenPoint, camera)) return true;
        }
        return false;
    }
}
