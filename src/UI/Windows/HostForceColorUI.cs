using UnityEngine;

namespace MalumMenu;

public class HostForceColorUI : MonoBehaviour
{
    public static int windowHeight = 440;
    public static int windowWidth = 500;
    public static Rect windowRect;

    private static readonly string[] ColorNames =
    {
        "Red", "Blue", "Green", "Pink", "Orange", "Yellow", "Black", "White",
        "Purple", "Brown", "Cyan", "Lime", "Maroon", "Rose", "Banana", "Grey", "Tan", "Coral"
    };

    // Exact opaque Among Us ingame hex colors (fully opaque, alpha = 1)
    private static readonly Color[] ColorSwatches =
    {
        new Color(1.000f, 0.165f, 0.165f),   // Red    #FF2A2A
        new Color(0.165f, 0.329f, 1.000f),   // Blue   #2A54FF
        new Color(0.165f, 1.000f, 0.200f),   // Green  #2AFF33
        new Color(1.000f, 0.271f, 0.671f),   // Pink   #FF45AB
        new Color(1.000f, 0.675f, 0.071f),   // Orange #FFAC12
        new Color(1.000f, 1.000f, 0.165f),   // Yellow #FFFF2A
        new Color(0.071f, 0.071f, 0.071f),   // Black  #121212
        new Color(1.000f, 1.000f, 1.000f),   // White  #FFFFFF
        new Color(0.671f, 0.271f, 1.000f),   // Purple #AB45FF
        new Color(0.671f, 0.400f, 0.133f),   // Brown  #AB6622
        new Color(0.133f, 1.000f, 1.000f),   // Cyan   #22FFFF
        new Color(0.529f, 1.000f, 0.071f),   // Lime   #87FF12
        new Color(0.500f, 0.000f, 0.000f),   // Maroon #800000
        new Color(1.000f, 0.329f, 0.400f),   // Rose   #FF5466
        new Color(1.000f, 0.949f, 0.000f),   // Banana #FFF200
        new Color(0.500f, 0.500f, 0.500f),   // Grey   #808080
        new Color(0.871f, 0.722f, 0.529f),   // Tan    #DEB887
        new Color(1.000f, 0.498f, 0.314f),   // Coral  #FF7F50
    };

    // Black text on light colors, white text on dark colors
    private static readonly bool[] UseBlackText =
    {
        false, // Red
        false, // Blue
        false, // Green
        false, // Pink
        false, // Orange
        true,  // Yellow
        false, // Black
        true,  // White
        false, // Purple
        false, // Brown
        true,  // Cyan
        true,  // Lime
        false, // Maroon
        false, // Rose
        true,  // Banana
        true,  // Grey
        true,  // Tan
        false, // Coral
    };

    private Vector2 _scrollPosition;

    private void Start()
    {
        windowRect = new(
            Screen.width / 2f - windowWidth / 2f,
            Screen.height / 2f - windowHeight / 2f,
            windowWidth,
            windowHeight
        );
    }

    private void OnGUI()
    {
        if (!CheatToggles.hostForceColor || !(MenuUI.isGUIActive || MalumMenu.menuKeepSubwindowsOpen.Value) || MalumMenu.isPanicked || !Utils.isHost)
        {
            CheatToggles.hostForceColor = false;
            return;
        }

        UIHelpers.ApplyUIColor();

        windowRect = GUI.Window((int)WindowId.HostForceColorUI, windowRect, (GUI.WindowFunction)HostForceColorWindow, "Host Force Color");
    }

    private void HostForceColorWindow(int windowID)
    {
        if (GUI.Button(new Rect(windowRect.width - 40f, 2f, 40f, 15f), "✕", GUIStylePreset.FlatButton))
            CheatToggles.hostForceColor = false;

        // Capture the opacity-tinted background color (set by ApplyUIColor) so that
        // drawing opaque player/color swatches below doesn't leak a fully opaque
        // GUI.backgroundColor into the rest of the UI (global IMGUI state). This
        // keeps the menu transparency consistent across subwindows.
        Color standardBackgroundColor = GUI.backgroundColor;

        GUILayout.BeginVertical();

        GUILayout.Label("Select a player:", GUIStylePreset.TabSubtitle);

        _scrollPosition = GUILayout.BeginScrollView(_scrollPosition, false, true, GUILayout.Height(100f));

        var players = GetPlayers();
        if (players.Count == 0)
        {
            GUILayout.Label("No players available.");
        }
        else
        {
            int cols = 6;
            int rows = Mathf.CeilToInt((float)players.Count / cols);
            for (int r = 0; r < rows; r++)
            {
                GUILayout.BeginHorizontal();
                for (int c = 0; c < cols; c++)
                {
                    int idx = r * cols + c;
                    if (idx >= players.Count) break;

                    var player = players[idx];
                    bool isSelected = MalumAppearanceCheats.SelectedTargetPlayerId == player.PlayerId;

                    var playerColor = GetPlayerColor((byte)player.Data.DefaultOutfit.ColorId);
                    Color textColor = GetContrastColor(playerColor);

                    Color bg = isSelected ? new Color(0.35f, 0.35f, 0.35f) : playerColor;
                    GUI.backgroundColor = bg;
                    GUI.contentColor = textColor;

                    if (GUILayout.Button(player.Data.PlayerName, GUILayout.Height(28f)))
                    {
                        MalumAppearanceCheats.SelectedTargetPlayerId = player.PlayerId;
                    }

                    GUI.backgroundColor = standardBackgroundColor;
                    GUI.contentColor = Color.white;
                }
                GUILayout.EndHorizontal();
            }
        }

        GUILayout.EndScrollView();

        GUILayout.Space(12f);

        GUILayout.Label("Select color:", GUIStylePreset.TabSubtitle);
        GUILayout.Space(6f);

        int colorCols = 6;
        int colorRows = 3;
        for (int r = 0; r < colorRows; r++)
        {
            GUILayout.BeginHorizontal();
            for (int c = 0; c < colorCols; c++)
            {
                int idx = r * colorCols + c;
                if (idx >= ColorNames.Length) break;

                bool isSelected = MalumAppearanceCheats.SelectedTargetColor == idx;
                Color swatchColor = ColorSwatches[idx];

                Color bg = isSelected ? new Color(0.35f, 0.35f, 0.35f) : swatchColor;
                GUI.backgroundColor = bg;
                GUI.contentColor = UseBlackText[idx] ? Color.black : Color.white;

                if (GUILayout.Button(ColorNames[idx], GUILayout.Height(42f), GUILayout.Width(60f)))
                {
                    MalumAppearanceCheats.SelectedTargetColor = (byte)idx;
                    MalumAppearanceCheats.HandleHostForceColor();
                }

                GUI.backgroundColor = standardBackgroundColor;
                GUI.contentColor = Color.white;
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(6f);
        }

        GUILayout.Space(10f);

        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Close", GUILayout.Width(100f), GUILayout.Height(32f)))
            CheatToggles.hostForceColor = false;
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        GUILayout.EndVertical();

        GUI.DragWindow();
    }

    private static Color GetPlayerColor(byte colorId)
    {
        return colorId < ColorSwatches.Length ? ColorSwatches[colorId] : Color.white;
    }

    private static Color GetContrastColor(Color bg)
    {
        float luminance = 0.299f * bg.r + 0.587f * bg.g + 0.114f * bg.b;
        return luminance > 0.5f ? Color.black : Color.white;
    }

    private static System.Collections.Generic.List<PlayerControl> GetPlayers()
    {
        var players = new System.Collections.Generic.List<PlayerControl>();
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player && player.Data != null)
                players.Add(player);
        }
        return players;
    }
}
