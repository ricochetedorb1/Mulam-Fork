using UnityEngine;

namespace MalumMenu;

public static class UIHelpers
{
    public static void ApplyUIColor()
    {
        // The alpha channel carries the menu opacity so backgrounds fade evenly
        // while text stays fully opaque. It is applied every frame from a single
        // config value, so the opacity never flips between transparent and full.
        //
        // GUI.color is global IMGUI state that persists across frames. External
        // IMGUI code (vanilla Among Us) can pollute it to opaque black after this
        // menu's OnGUI runs in the same frame. Since final rendering is
        // elementColor * GUI.color * GUI.backgroundColor, a polluted GUI.color
        // forces backgrounds opaque black regardless of GUI.backgroundColor.
        // Reset both every frame so the menu never depends on leaked state.
        float opacity = MalumMenu.menuOpacity.Value;

        GUI.color = Color.white;
        GUI.backgroundColor = new Color(1f, 1f, 1f, opacity);

        if (CheatToggles.rgbMode)
        {
            var rgb = Color.HSVToRGB(MenuUI.hue, 1f, 1f); // Set background color based on hue
            GUI.backgroundColor = new Color(rgb.r, rgb.g, rgb.b, opacity);
            return;
        }

        var configHtmlColor = MalumMenu.menuHtmlColor.Value;

        if (string.IsNullOrEmpty(configHtmlColor))
        {
            return;
        }

        var htmlColor = configHtmlColor;
        if (!htmlColor.StartsWith("#"))
        {
            htmlColor = "#" + htmlColor;
        }

        if (ColorUtility.TryParseHtmlString(htmlColor, out var uiColor))
        {
            GUI.backgroundColor = new Color(uiColor.r, uiColor.g, uiColor.b, opacity);
        }
    }
}
