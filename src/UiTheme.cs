using UnityEngine;

// One palette for every window. The box art is drawn here, so no game prefab has to be
// inspected and no image file ships with the mod.
internal static class UiTheme
{
    internal static readonly Color Surface = new Color32(16, 33, 36, 255);
    internal static readonly Color Header = new Color32(44, 69, 68, 255);
    internal static readonly Color Field = new Color32(26, 46, 48, 255);
    internal static readonly Color Entry = new Color32(9, 21, 24, 255);
    internal static readonly Color Ink = new Color32(242, 235, 215, 255);
    internal static readonly Color InkMuted = new Color32(168, 182, 176, 255);
    internal static readonly Color Accent = new Color32(208, 166, 97, 255);
    internal static readonly Color AccentBright = new Color32(245, 201, 124, 255);
    internal static readonly Color ButtonIdle = new Color32(46, 64, 65, 255);
    internal static readonly Color ButtonActive = new Color32(122, 88, 42, 255);
    internal static readonly Color SwitchOn = new Color32(62, 138, 92, 255);
    internal static readonly Color SwitchOff = new Color32(66, 82, 84, 255);
    internal static readonly Color ScrollTrack = new Color32(100, 145, 143, 70);
    internal static readonly Color Positive = new Color32(146, 225, 166, 255);
    internal static readonly Color Negative = new Color32(255, 163, 164, 255);

    private static Sprite box, pill;

    internal static Sprite Box => box != null ? box : box = Rounded(4, .72f);
    internal static Sprite Pill => pill != null ? pill : pill = Rounded(11, 1f);

    // A white nine-slice square; Image.color supplies the tint. The rim is the outermost pixel.
    private static Sprite Rounded(int radius, float rim)
    {
        int size = radius * 2 + 2;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Abs(x - (size - 1) * .5f) - .5f);
                float dy = Mathf.Max(0f, Mathf.Abs(y - (size - 1) * .5f) - .5f);
                float reach = Mathf.Max(dx, dy);
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float cover = Mathf.Clamp01(radius + .5f - distance);
                bool edge = reach >= radius - .5f || distance > radius - .75f;
                byte shade = (byte)Mathf.RoundToInt(255f * (edge ? rim : 1f));
                pixels[y * size + x] = new Color32(shade, shade, shade, (byte)Mathf.RoundToInt(255f * cover));
            }
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "ONI Console+ box " + radius,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        var sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(.5f, .5f), 100f, 0,
            SpriteMeshType.FullRect, Vector4.one * radius);
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }
}
