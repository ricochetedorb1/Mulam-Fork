using UnityEngine;

namespace MalumMenu;

/// <summary>
/// Charcoal modern theme palette for the MalumMenu UI.
///
/// Colors are kept as exact solid values so they render predictably under
/// Unity IMGUI. Layout (sizes, padding, margins, window rect) is intentionally
/// untouched; only colors, text colors and hover states change.
/// </summary>
public static class Theme
{
    public static Color Background => Parse("#111318"); // outer window background
    public static Color Panel => Parse("#1B1E26");      // panels / boxes
    public static Color Accent => Parse("#8B5CF6");     // violet accent
    public static Color Text => Parse("#E8EAF0");       // primary text
    public static Color MutedText => Parse("#9298A6");  // secondary / muted text
    public static Color Border => Parse("#2A2E3A");     // subtle borders
    public static Color Hover => Parse("#252936");      // hovered panel (slightly lighter than panel)
    public static Color HoverAccent => Parse("#7C4DCD");// hovered accent (restrained violet)

    private static Color Parse(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out var c);
        return c;
    }

    private static Texture2D _texBackground;
    private static Texture2D _texPanel;
    private static Texture2D _texAccent;
    private static Texture2D _texBorder;
    private static Texture2D _texHover;
    private static Texture2D _texHoverAccent;

    public static Texture2D BackgroundTex => _texBackground ??= Solid(Background);
    public static Texture2D PanelTex => _texPanel ??= Solid(Panel);
    public static Texture2D AccentTex => _texAccent ??= Solid(Accent);
    public static Texture2D BorderTex => _texBorder ??= Solid(Border);
    public static Texture2D HoverTex => _texHover ??= Solid(Hover);
    public static Texture2D HoverAccentTex => _texHoverAccent ??= Solid(HoverAccent);

    // A 1x1 solid color texture. Created lazily on the main thread during OnGUI
    // and cached for the lifetime of the session (hideFlags prevents saving).
    private static Texture2D Solid(Color color)
    {
        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave
        };
        tex.SetPixels(new[] { color });
        tex.Apply();
        return tex;
    }
}
