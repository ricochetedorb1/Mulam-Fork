using UnityEngine;

namespace MalumMenu;

public class ConfigTab : ITab
{
    public string name => "Config";
    public Texture2D icon => Assets.TabIcons.Config;

    public void Draw()
    {
        GUILayout.BeginVertical(GUILayout.Width(MenuUI.windowWidth * 0.41f));

        DrawGeneral();

        DrawMenuAppearance();

        GUILayout.EndVertical();
    }

    private void DrawGeneral()
    {
        CheatToggles.openConfig = GUILayout.Toggle(CheatToggles.openConfig, " Open Config");

        CheatToggles.reloadConfig = GUILayout.Toggle(CheatToggles.reloadConfig, " Reload Config");

        CheatToggles.saveProfile = GUILayout.Toggle(CheatToggles.saveProfile, " Save to Profile");

        CheatToggles.loadProfile = GUILayout.Toggle(CheatToggles.loadProfile, " Load from Profile");
    }

    private void DrawMenuAppearance()
    {
        GUILayout.Space(10f);

        GUILayout.Label("Menu", GUIStylePreset.TabSubtitle);

        GUILayout.Label($"Menu Opacity: {MalumMenu.menuOpacity.Value * 100:F0}%");

        // Ported from Hydra's MenuSection: a single opacity value applied every
        // frame, so the menu never flips between transparent and full opacity.
        float newOpacity = Mathf.Round(
            GUILayout.HorizontalSlider(MalumMenu.menuOpacity.Value, 0f, 1f) * 10000f
        ) / 10000f;

        if (newOpacity != MalumMenu.menuOpacity.Value)
        {
            MalumMenu.menuOpacity.Value = newOpacity;
            MalumMenu.Plugin.Config.Save();
        }
    }
}
