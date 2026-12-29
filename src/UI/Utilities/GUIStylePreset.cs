using UnityEngine;

namespace MalumMenu;

public static class GUIStylePreset
{
    private static GUIStyle _separator;
    private static GUIStyle _darkSeparator;
    private static GUIStyle _normalButton;
    private static GUIStyle _normalToggle;
    private static GUIStyle _flatButton;
    private static Texture2D _flatButtonTex;
    private static GUIStyle _tabButton;
    private static GUIStyle _tabButtonSelected;
    private static GUIStyle _tabTitle;
    private static GUIStyle _tabSubtitle;

    public static void ApplyScale(float scale)
    {
        NormalButton.fontSize = Mathf.Max(8, Mathf.RoundToInt(13f * scale));
        NormalToggle.fontSize = Mathf.Max(8, Mathf.RoundToInt(13f * scale));
        TabButton.fontSize = Mathf.Max(9, Mathf.RoundToInt(17f * scale));
        TabButtonSelected.fontSize = Mathf.Max(9, Mathf.RoundToInt(17f * scale));
        TabTitle.fontSize = Mathf.Max(10, Mathf.RoundToInt(20f * scale));
        TabSubtitle.fontSize = Mathf.Max(9, Mathf.RoundToInt(16f * scale));
    }

    /// <summary>
    /// Applies the charcoal theme to the shared built-in GUI.skin styles so any
    /// element that draws directly against GUI.skin (windows, boxes, labels,
    /// buttons, toggles) inherits the theme colors without changing layout.
    /// </summary>
    public static void ApplySkinDefaults()
    {
        var window = GUI.skin.window;
        window.normal.background = Theme.BackgroundTex;
        window.active.background = Theme.BackgroundTex;
        window.focused.background = Theme.BackgroundTex;
        window.normal.textColor = Theme.Text;
        window.active.textColor = Theme.Text;
        window.focused.textColor = Theme.Text;

        var box = GUI.skin.box;
        box.normal.background = Theme.PanelTex;
        box.active.background = Theme.PanelTex;
        box.focused.background = Theme.PanelTex;
        box.normal.textColor = Theme.Text;
        box.active.textColor = Theme.Text;
        box.focused.textColor = Theme.Text;

        var label = GUI.skin.label;
        label.normal.textColor = Theme.Text;
        label.active.textColor = Theme.Text;
        label.focused.textColor = Theme.Text;
        label.hover.textColor = Theme.Text;

        var button = GUI.skin.button;
        button.normal.background = Theme.PanelTex;
        button.hover.background = Theme.HoverTex;
        button.active.background = Theme.HoverTex;
        button.focused.background = Theme.HoverTex;
        button.normal.textColor = Theme.Text;
        button.hover.textColor = Theme.Text;
        button.active.textColor = Theme.Text;
        button.focused.textColor = Theme.Text;

        var toggle = GUI.skin.toggle;
        toggle.normal.background = Theme.PanelTex;
        toggle.hover.background = Theme.HoverTex;
        toggle.active.background = Theme.HoverTex;
        toggle.focused.background = Theme.HoverTex;
        toggle.onNormal.background = Theme.AccentTex;
        toggle.onHover.background = Theme.HoverAccentTex;
        toggle.onActive.background = Theme.HoverAccentTex;
        toggle.onFocused.background = Theme.HoverAccentTex;
        toggle.normal.textColor = Theme.Text;
        toggle.hover.textColor = Theme.Text;
        toggle.active.textColor = Theme.Text;
        toggle.focused.textColor = Theme.Text;
        toggle.onNormal.textColor = Theme.Text;
        toggle.onHover.textColor = Theme.Text;
        toggle.onActive.textColor = Theme.Text;
        toggle.onFocused.textColor = Theme.Text;
    }

    public static GUIStyle Separator
    {
        get
        {
            if (_separator == null)
            {
                _separator = new GUIStyle(GUI.skin.box)
                {
                    normal = { background = Theme.BorderTex },
                    margin = new RectOffset { top = 4, bottom = 4 },
                    padding = new RectOffset(),
                    border = new RectOffset()
                };
            }

            return _separator;
        }
    }

    public static GUIStyle DarkSeparator
    {
        get
        {
            if (_darkSeparator == null)
            {
                _darkSeparator = new GUIStyle(GUI.skin.box)
                {
                    normal = { background = Theme.PanelTex },
                    margin = new RectOffset { top = 4, bottom = 4 },
                    padding = new RectOffset(),
                    border = new RectOffset()
                };
            }

            return _darkSeparator;
        }
    }

    public static GUIStyle NormalButton
    {
        get
        {
            if (_normalButton == null)
            {
                _normalButton = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 13,
                    normal = { background = Theme.PanelTex, textColor = Theme.Text },
                    hover = { background = Theme.HoverTex, textColor = Theme.Text },
                    active = { background = Theme.HoverTex, textColor = Theme.Text },
                    focused = { background = Theme.HoverTex, textColor = Theme.Text }
                };
            }

            return _normalButton;
        }
    }

    public static GUIStyle NormalToggle
    {
        get
        {
            if (_normalToggle == null)
            {
                _normalToggle = new GUIStyle(GUI.skin.toggle)
                {
                    fontSize = 13,
                    normal = { background = Theme.PanelTex, textColor = Theme.Text },
                    hover = { background = Theme.HoverTex, textColor = Theme.Text },
                    active = { background = Theme.HoverTex, textColor = Theme.Text },
                    focused = { background = Theme.HoverTex, textColor = Theme.Text },
                    onNormal = { background = Theme.AccentTex, textColor = Theme.Text },
                    onHover = { background = Theme.HoverAccentTex, textColor = Theme.Text },
                    onActive = { background = Theme.HoverAccentTex, textColor = Theme.Text },
                    onFocused = { background = Theme.HoverAccentTex, textColor = Theme.Text }
                };
            }

            return _normalToggle;
        }
    }

    public static GUIStyle FlatButton
    {
        get
        {
            if (_flatButton == null)
            {
                var style = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = Theme.Text },
                    hover = { textColor = Theme.Text, background = Theme.HoverTex },
                    active = { textColor = Theme.Text },
                    focused = { textColor = Theme.Text }
                };

                _flatButtonTex = new Texture2D(1, 1)
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
                _flatButtonTex.SetPixels(new[] { new Color(0.5f, 0.5f, 0.5f, 0.5f) });
                _flatButtonTex.Apply();
                style.hover.background = _flatButtonTex;

                _flatButton = style;
            }

            return _flatButton;
        }
    }

    public static GUIStyle TabButton
    {
        get
        {
            if (_tabButton == null)
            {
                _tabButton = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 17,
                    fontStyle = FontStyle.Bold,
                    normal = { background = Theme.PanelTex, textColor = Theme.MutedText },
                    hover = { background = Theme.HoverTex, textColor = Theme.Text },
                    active = { background = Theme.HoverTex, textColor = Theme.Text },
                    focused = { background = Theme.HoverTex, textColor = Theme.Text }
                };
            }

            return _tabButton;
        }
    }

    /// <summary>
    /// Style used for the currently selected tab. Renders as the violet accent
    /// so the active tab is clearly indicated without changing layout.
    /// </summary>
    public static GUIStyle TabButtonSelected
    {
        get
        {
            if (_tabButtonSelected == null)
            {
                _tabButtonSelected = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 17,
                    fontStyle = FontStyle.Bold,
                    normal = { background = Theme.AccentTex, textColor = Theme.Text },
                    hover = { background = Theme.HoverAccentTex, textColor = Theme.Text },
                    active = { background = Theme.HoverAccentTex, textColor = Theme.Text },
                    focused = { background = Theme.HoverAccentTex, textColor = Theme.Text }
                };
            }

            return _tabButtonSelected;
        }
    }

    public static GUIStyle TabTitle
    {
        get
        {
            if (_tabTitle == null)
            {
                _tabTitle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 20,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft,
                    normal = { textColor = Theme.Text },
                    hover = { textColor = Theme.Text },
                    active = { textColor = Theme.Text },
                    focused = { textColor = Theme.Text }
                };
            }

            return _tabTitle;
        }
    }

    public static GUIStyle TabSubtitle
    {
        get
        {
            if (_tabSubtitle == null)
            {
                _tabSubtitle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 16,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft,
                    normal = { textColor = Theme.MutedText },
                    hover = { textColor = Theme.MutedText },
                    active = { textColor = Theme.MutedText },
                    focused = { textColor = Theme.MutedText }
                };
            }

            return _tabSubtitle;
        }
    }
}
