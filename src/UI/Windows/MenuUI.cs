using UnityEngine;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

namespace MalumMenu;

public class MenuUI : MonoBehaviour
{
    // Experimental window resizing state.
    // Existing GUI.DragWindow() movement remains unchanged.

    private bool _resizing;
    private Vector2 _resizeStartMouse;
    private float _resizeStartWidth;
    private float _resizeStartX;
    private float _resizeStartY;

    private const float MinWindowWidth = 500f;
    private const float MinWindowHeight = 393f;
    private const float WindowAspectRatio = 700f / 550f;
    private const float ResizeHandleSize = 22f;
    public static int windowHeight = 550;
    public static int windowWidth = 700;
    public static Rect windowRect;
    public static float contentScale = 1f;

    public static bool isGUIActive = false;
    private List<ITab> _tabs = new();
    private int _selectedTab;
    public static float hue; // For RGB mode

    // Custom themed window style, independent of GUI.skin.window global state.
    // GUI.skin.window can be replaced or polluted by external IMGUI code, which
    // would make the menu background fall back to a default (opaque black) look.
    private GUIStyle _menuWindowStyle;

    private void Start()
    {
        // Add all tabs on start
        _tabs.Add(new MovementTab());
        _tabs.Add(new ESPTab());
        _tabs.Add(new RolesTab());
        _tabs.Add(new ShipTab());
        _tabs.Add(new ChatTab());
        _tabs.Add(new AnimationsTab());
        _tabs.Add(new ConsoleTab());
        _tabs.Add(new HostOnlyTab());
        _tabs.Add(new RoleSwapTab());
        _tabs.Add(new PassiveTab());
        _tabs.Add(new ModesTab());
        _tabs.Add(new ConfigTab());
        // _tabs.Add(new OverloadTab());

        // Instantiate 2D area of MenuUI
        windowRect = new(
            Screen.width / 2f - windowWidth / 2f,
            Screen.height / 2f - windowHeight / 2f,
            windowWidth,
            windowHeight
        );
    }

    public void InitStyles()
    {
        int fontSize = Mathf.Max(9, Mathf.RoundToInt(15f * contentScale));
        GUI.skin.toggle.fontSize = GUI.skin.button.fontSize = GUI.skin.label.fontSize = fontSize;
        GUIStylePreset.ApplyScale(contentScale);
        
        // Theme the shared GUI.skin styles and build a custom window style so the
        // menu background does not depend on GUI.skin.window, which external IMGUI
        // code can replace or pollute.
        GUIStylePreset.ApplySkinDefaults();

        // Build a custom themed window style with solid charcoal background textures,
        // independent of GUI.skin.window global state. Rebuilt every frame to stay
        // in sync with the theme.
        _menuWindowStyle = new GUIStyle(GUI.skin.window);
        _menuWindowStyle.normal.background = Theme.BackgroundTex;
        _menuWindowStyle.normal.textColor = Theme.Text;
        _menuWindowStyle.onNormal.background = Theme.BackgroundTex;
        _menuWindowStyle.onNormal.textColor = Theme.Text;
        _menuWindowStyle.hover.background = Theme.PanelTex;
        _menuWindowStyle.hover.textColor = Theme.Text;
        _menuWindowStyle.active.background = Theme.BackgroundTex;
        _menuWindowStyle.active.textColor = Theme.Text;
        _menuWindowStyle.focused.background = Theme.BackgroundTex;
        _menuWindowStyle.focused.textColor = Theme.Text;
        _menuWindowStyle.border = new RectOffset { left = 4, right = 4, top = 16, bottom = 4 };
        _menuWindowStyle.padding = new RectOffset { left = 10, right = 10, top = 10, bottom = 10 };
        _menuWindowStyle.margin = new RectOffset { left = 4, right = 4, top = 4, bottom = 4 };
        _menuWindowStyle.overflow = new RectOffset { left = 0, right = 0, top = 0, bottom = 0 };
        _menuWindowStyle.fixedHeight = 0;
        _menuWindowStyle.fixedWidth = 0;
        _menuWindowStyle.stretchWidth = true;
        _menuWindowStyle.stretchHeight = true;
    }

    private void Update()
    {
        if (Input.GetKeyDown(Utils.StringToKeycode(MalumMenu.menuKeybind.Value)))
        {
            // Enable or disable GUI with DELETE key
            isGUIActive = !isGUIActive;

            if (MalumMenu.menuOpenOnMouse.Value)
            {
                // Teleport the window to the mouse for immediate use
                Vector2 mousePosition = Input.mousePosition;
                windowRect.position = new Vector2(mousePosition.x, Screen.height - mousePosition.y);
            }
        }

        if (CheatToggles.rgbMode)
        {
            hue += Time.deltaTime * 0.3f; // Adjust speed of color change, higher multiplier = faster
            if (hue > 1f) hue -= 1f; // Loop hue back to 0 when it exceeds 1
        }

        if (CheatToggles.stealthMode != MalumMenu.inStealthMode)
        {
            MalumMenu.inStealthMode = CheatToggles.stealthMode;

            Scene scene = SceneManager.GetActiveScene();

            if (scene.name == "MainMenu" || scene.name == "MatchMaking")
            {
                SceneManager.LoadScene(scene.name);
            }
        }

        if (CheatToggles.panicMode) Utils.Panic();

        var stamp = ModManager.Instance.ModStamp;
        if (stamp) stamp.enabled = !(MalumMenu.inStealthMode || MalumMenu.isPanicked);

        if (CheatToggles.openConfig)
        {
            Utils.OpenConfigFile();
            CheatToggles.openConfig = false;
        }

        if (CheatToggles.reloadConfig)
        {
            MalumMenu.Plugin.Config.Reload();
            CheatToggles.reloadConfig = false;
        }

        MalumCheats.OpenCustomizationMenuCheat();
        MalumCheats.MaintainRuntimeCustomizationMenu();

        if (CheatToggles.saveProfile)
        {
            CheatToggles.saveProfile = false; // Disable first to avoid saving it to profile
            CheatToggles.SaveTogglesToProfile();
        }

        if (CheatToggles.loadProfile)
        {
            CheatToggles.LoadTogglesFromProfile();
            CheatToggles.loadProfile = false;
        }

        // Some cheats only work if the LocalPlayer exists, so they are turned off if it does not
        if(!Utils.isPlayer)
        {
            CheatToggles.setFakeRole = false;
            CheatToggles.setFakeAlive = false;
            CheatToggles.killAll = false;
            CheatToggles.telekillPlayer = false;
            CheatToggles.killAllCrew = false;
            CheatToggles.killAllImps = false;
            CheatToggles.teleportPlayer = false;
            CheatToggles.spectate = false;
            CheatToggles.freecam = false;
            CheatToggles.killPlayer = false;
            CheatToggles.callMeeting = false;

            if (CheatToggles.runOverload)
            {
                OverloadUI.StopOverload();
            }
        }

        // Some cheats only work if the ship exists, so they are turned off if it does not
        if(!Utils.isShip)
        {
            CheatToggles.sabotageMap = false;
            CheatToggles.unfixableLights = false;
            CheatToggles.completeMyTasks = false;
            CheatToggles.kickVents = false;
            CheatToggles.reportBody = false;
            CheatToggles.closeMeeting = false;
            CheatToggles.reactorSab = false;
            CheatToggles.oxygenSab = false;
            CheatToggles.commsSab = false;
            CheatToggles.elecSab = false;
            CheatToggles.mushSab = false;
            CheatToggles.closeAllDoors = false;
            CheatToggles.openAllDoors = false;
            CheatToggles.spamCloseAllDoors = false;
            CheatToggles.spamOpenAllDoors = false;
            CheatToggles.mushSpore = false;

            MalumCheats.StopShipAnimCheats();
        }

        if(!Utils.isHost && !Utils.isFreePlay)
        {
            CheatToggles.killAll = false;
            CheatToggles.telekillPlayer = false;
            CheatToggles.killAllCrew = false;
            CheatToggles.killAllImps = false;
            CheatToggles.killPlayer = false;
            CheatToggles.ejectPlayer = false;
            CheatToggles.noKillCd = false;
            CheatToggles.killAnyone = false;
            CheatToggles.killVanished = false;
            CheatToggles.forceStartGame = false;
            CheatToggles.skipMeeting = false;
            CheatToggles.voteImmune = false;
            CheatToggles.noGameEnd = false;
            CheatToggles.showProtectMenu = false;
            CheatToggles.noOptionsLimits = false;
        }

        // Some cheats only work if in a meeting, so they are turned off if it does not
        if (!Utils.isMeeting)
        {
            CheatToggles.skipMeeting = false;
            CheatToggles.ejectPlayer = false;
        }
    }

    public void OnGUI()
    {
        if (MalumMenu.isPanicked) return;

        SpeedrunTimer.DrawOverlay();
        ViperBodyTimerOverlay.DrawOverlay();
        DeathLocationMarkers.DrawOverlay();
        if (!isGUIActive) return;

        InitStyles();

        UIHelpers.ApplyUIColor();

        windowRect = GUI.Window((int)WindowId.MenuUI, windowRect, (GUI.WindowFunction)WindowFunction, "Mulam Fork v" + MalumMenu.malumVersion, _menuWindowStyle);

        // Keep the legacy layout dimensions synchronized with the actual
        // resized window so existing tabs using MenuUI.windowWidth/
        // MenuUI.windowHeight automatically follow the resize.
        windowHeight = Mathf.RoundToInt(windowRect.height);
    }

    public void WindowFunction(int windowID)
    {
        const float LogicalWindowWidth = 700f;
        const float LogicalWindowHeight = 550f;
        RectOffset windowPadding = _menuWindowStyle.padding;
        float usableWindowWidth = windowRect.width - windowPadding.left - windowPadding.right - ResizeHandleSize;
        float usableWindowHeight = windowRect.height - windowPadding.top - windowPadding.bottom - ResizeHandleSize;
        contentScale = Mathf.Max(0.5f, Mathf.Min(usableWindowWidth / LogicalWindowWidth, usableWindowHeight / LogicalWindowHeight));
        windowWidth = Mathf.RoundToInt(LogicalWindowWidth * contentScale);
        windowHeight = Mathf.RoundToInt(LogicalWindowHeight * contentScale);

        // Save the opacity-tinted background color so that tab content or other
        // drawing within this window doesn't leak a fully-opaque value into the
        // rest of the UI. GUI.backgroundColor is global IMGUI state and persists
        // across frames; without restoring it, external code can observe an opaque
        // value and the menu can appear opaque black on subsequent redraws.
        Color standardBackgroundColor = GUI.backgroundColor;

    /*
     * ===============================================================
     * RESIZE
     * ===============================================================
     *
     * Bottom-right grip.
     *
     * Global Input.mousePosition is deliberately retained here.
     * This is the part that fixed the cursor-leaving-window problem.
     */

    Rect resizeHandle = new Rect(
        Mathf.Max(0f, windowRect.width - ResizeHandleSize),
        Mathf.Max(0f, windowRect.height - ResizeHandleSize),
        ResizeHandleSize,
        ResizeHandleSize
    );

    if (!_resizing &&
        Event.current.type == EventType.MouseDown &&
        Event.current.button == 0 &&
        resizeHandle.Contains(Event.current.mousePosition))
    {
        _resizing = true;

        _resizeStartMouse = new Vector2(
            Input.mousePosition.x,
            Screen.height - Input.mousePosition.y
        );

        _resizeStartWidth = windowRect.width;
        _resizeStartX = windowRect.x;
        _resizeStartY = windowRect.y;

        GUIUtility.hotControl = GUIUtility.GetControlID(
            FocusType.Passive
        );

        Event.current.Use();
    }

    if (_resizing)
    {
        if (Input.GetMouseButtonUp(0))
        {
            _resizing = false;
            GUIUtility.hotControl = 0;
        }
        else if (Input.GetMouseButton(0))
        {
            Vector2 mouse = new Vector2(
                Input.mousePosition.x,
                Screen.height - Input.mousePosition.y
            );

            float deltaX = mouse.x - _resizeStartMouse.x;

            float minimumWidth = Mathf.Max(
                MinWindowWidth,
                MinWindowHeight * WindowAspectRatio
            );

            float availableWidth = Mathf.Max(minimumWidth, Screen.width - _resizeStartX);
            float availableHeight = Mathf.Max(minimumWidth / WindowAspectRatio, Screen.height - _resizeStartY);
            float maximumWidth = Mathf.Max(minimumWidth, Mathf.Min(availableWidth, availableHeight * WindowAspectRatio));
            float newWidth = Mathf.Clamp(
                _resizeStartWidth + deltaX,
                minimumWidth,
                maximumWidth
            );

            float newHeight = newWidth / WindowAspectRatio;

            /*
             * Bottom-right resize:
             * top-left corner remains fixed.
             */
            windowRect = new Rect(
                _resizeStartX,
                _resizeStartY,
                newWidth,
                newHeight
            );
        }
    }

    /*
     * Safety release.
     */
    // Layout dimensions are calculated from the current responsive scale.
    float leftColumnWidth = windowWidth * 0.15f;
    float dividerWidth = contentScale;
    float columnGap = 10f * contentScale;
    float rightColumnWidth = windowWidth - leftColumnWidth - dividerWidth - columnGap;
    GUILayout.BeginHorizontal();

    // Left tab selector (15% width)
    GUILayout.BeginVertical(
        GUILayout.Width(leftColumnWidth)
    );

    if (_selectedTab < 0 || _selectedTab >= _tabs.Count || !IsTabAvailable(_tabs[_selectedTab]))
        _selectedTab = 0;

    for (var i = 0; i < _tabs.Count; i++)
    {
        if (!IsTabAvailable(_tabs[i]))
            continue;

        Color standardColor = GUI.backgroundColor;

        if (_selectedTab == i)
        {
            GUI.backgroundColor = new Color(
                0.2f,
                0.2f,
                0.2f
            );
        }

        bool tabClicked = GUILayout.Button(
            new GUIContent($" {_tabs[i].name}", _tabs[i].icon, null),
            GUIStylePreset.TabButton,
            GUILayout.Height(35f * contentScale)
        );

        if (tabClicked)
        {
            _selectedTab = i;
        }

        GUI.backgroundColor = standardColor;
    }

    GUILayout.EndVertical();

    // Vertical separator line + invisible space to create gap between the tab selector and the content
    GUILayout.Box(
        "",
        GUIStylePreset.Separator,
        GUILayout.Width(dividerWidth),
        GUILayout.ExpandHeight(true)
    );

    GUILayout.Space(columnGap);

    // Right tab content and controls (85% width)
    GUILayout.BeginVertical(
        GUILayout.Width(rightColumnWidth)
    );

    if (_selectedTab >= 0 &&
        _selectedTab < _tabs.Count &&
        IsTabAvailable(_tabs[_selectedTab]))
    {
        GUILayout.Label(
            _tabs[_selectedTab].name,
            GUIStylePreset.TabTitle
        );

        _tabs[_selectedTab].Draw();
    }

    GUILayout.EndVertical();

    GUILayout.EndHorizontal();

    GUILayout.BeginHorizontal();
    GUILayout.Label("Forked from MalumMenu v3.4.0 by RicochetedOrb");
    GUILayout.FlexibleSpace();
    if (GUILayout.Button("Discord", GUILayout.Width(80f)))
        Application.OpenURL("https://discord.gg/R4P8F5KVfu");
    GUILayout.Space(36f);
    GUILayout.EndHorizontal();

    bool IsTabAvailable(ITab tab) => tab is not RoleSwapTab || Utils.isHost;



    /*
     * ===============================================================
     * RESIZE GRIP
     * ===============================================================
     *
     * Draw the grip using the ACTUAL resized window dimensions.
     *
     * Because the original matrix has been restored, the grip cannot
     * inherit the problematic content scaling transform.
     *
     * It is placed at the actual bottom-right corner of the window.
     */

    Rect gripRect = new Rect(
        windowRect.width - 24f,
        windowRect.height - 24f,
        24f,
        24f
    );

    /*
     * Use a simple visible box rather than a font glyph.
     *
     * Font glyphs can disappear depending on the active Unity font,
     * whereas GUI.Box gives us a deterministic visual indicator.
     */
    GUI.Box(
        gripRect,
        "",
        GUI.skin.box
    );

    /*
     * Draw three small diagonal lines inside the grip.
     */
    GUI.color = Color.gray;

    GUI.color = Color.white;

    // Restore the opacity-tinted background color so that any drawing done
    // inside this window (tab content, grip, etc.) does not leave a fully
    // opaque GUI.backgroundColor behind for the rest of the UI or the next
    // frame to observe.
    GUI.backgroundColor = standardBackgroundColor;

    /*
     * ===============================================================
     * NORMAL WINDOW MOVEMENT
     * ===============================================================
     *
     * Completely unchanged.
     */
    if (!_resizing)
    {
        GUI.DragWindow();
    }
}
}
