using UnityEngine;

namespace MalumMenu;

/// <summary>Local elapsed-time display for the current match.</summary>
public static class SpeedrunTimer
{
    private static float _elapsedSeconds;
    private static bool _running;
    private static GUIStyle _overlayStyle;

    public static void Tick()
    {
        if (!CheatToggles.speedrunTimer)
            return;

        if (!Utils.isInGame)
        {
            _running = false;
            return;
        }

        _running = true;
        _elapsedSeconds += Time.deltaTime;
    }

    public static void Reset()
    {
        _elapsedSeconds = 0f;
        _running = false;
    }

    public static void Stop() => _running = false;

    public static void DrawOverlay()
    {
        if (!CheatToggles.speedrunTimer || (!_running && _elapsedSeconds <= 0f))
            return;

        _overlayStyle ??= new GUIStyle(GUI.skin.box)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 18,
            fontStyle = FontStyle.Bold,
            padding = new RectOffset { left = 12, right = 12, top = 5, bottom = 5 }
        };
        _overlayStyle.normal.textColor = Color.white;

        int totalHundredths = Mathf.FloorToInt(_elapsedSeconds * 100f);
        int minutes = totalHundredths / 6000;
        int seconds = totalHundredths / 100 % 60;
        int hundredths = totalHundredths % 100;
        string text = $"{minutes:00}:{seconds:00}.{hundredths:00}";

        GUI.Box(new Rect(Screen.width * 0.5f - 72f, 12f, 144f, 36f), text, _overlayStyle);
    }
}
