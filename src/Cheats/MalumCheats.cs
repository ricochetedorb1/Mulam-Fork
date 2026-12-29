using System.Runtime.CompilerServices;
using System.Collections.Generic;
using AmongUs.GameOptions;
using AmongUs.InnerNet.GameDataMessages;
using Hazel;
using Il2CppInterop.Runtime;
using InnerNet;
using UnityEngine;
using UnityEngine.SceneManagement;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace MalumMenu;
public static class MalumCheats
{
    private static bool _isScanAnimActive;
    private static bool _isCamsAnimActive;
    private static PlayerCustomizationMenu _customizationMenuPrefab;
    private static PlayerCustomizationMenu _runtimeCustomizationMenu;
    private static PlayerCustomizationMenu _pendingCustomizationMenu;
    private static Scene _runtimeCustomizationTargetScene;
    private static bool _runtimeCustomizationMenuShouldRemainOpen;
    private static bool _runtimeCustomizationRestoreLogged;
    private static bool _runtimeCustomizationToggleRequestLogged;
    private static bool _runtimeCustomizationIntroGateLogged;
    private static bool _localCustomizationToggle;

    internal static PlayerCustomizationMenu GetRuntimeCustomizationMenu() => _runtimeCustomizationMenu;

    internal static bool LocalCustomizationToggle => _localCustomizationToggle;

    internal static void OpenLocalCustomizationMenu()
    {
        _localCustomizationToggle = true;
        CheatToggles.openCustomization = true;
        MalumMenu.Log?.LogInfo("[CustomizationMenu] Local customization requested");
    }

    internal static void SetLocalCustomizationToggle(bool enabled)
    {
        if (enabled)
        {
            if (_localCustomizationToggle) return;
            OpenLocalCustomizationMenu();
            return;
        }

        // Keep the control synchronized with the modal menu. Its own close/back
        // control is the supported way to dismiss it while it is active.
        if (IsCustomizationMenuActive())
        {
            _localCustomizationToggle = true;
            return;
        }

        _localCustomizationToggle = false;
        CheatToggles.openCustomization = false;
    }

    public static void CloseMeetingCheat()
    {
        if (!CheatToggles.closeMeeting) return;

        if (Utils.isMeeting) // Closes MeetingHud window if it's open
        {
            MeetingHud.Instance.DespawnOnDestroy = false;
            Object.Destroy(MeetingHud.Instance.gameObject);
            DestroyableSingleton<HudManager>.Instance.StartCoroutine(DestroyableSingleton<HudManager>.Instance.CoFadeFullScreen(Color.black, Color.clear, 0.2f, false));
            PlayerControl.LocalPlayer.SetKillTimer(GameManager.Instance.LogicOptions.GetKillCooldown());
            ShipStatus.Instance.EmergencyCooldown = GameManager.Instance.LogicOptions.GetEmergencyCooldown();
            Camera.main.GetComponent<FollowerCamera>().Locked = false;
            DestroyableSingleton<HudManager>.Instance.SetMapAndInfoButtonsEnabled(true);
            DestroyableSingleton<HudManager>.Instance.SetHudActive(true);
            ControllerManager.Instance.CloseAndResetAll();
        }
        else if (ExileController.Instance) // Ends exile cutscene if it's playing
        {
            ExileController.Instance.ReEnableGameplay();
            ExileController.Instance.WrapUp();
        }

        CheatToggles.closeMeeting = false;
    }

    public static void SkipMeetingCheat()
    {
        if (!CheatToggles.skipMeeting) return;

        if (Utils.isMeeting)
        {
            MeetingHud.Instance.RpcVotingComplete(new Il2CppStructArray<MeetingHud.VoterState>(0L), null, true, false, ushort.MinValue);
        }

        CheatToggles.skipMeeting = false;
    }

    public static void CallMeetingCheat()
    {
        if (!CheatToggles.callMeeting) return;

        if (Utils.isHost)
        {
            // Same as PlayerControl.ReportDeadBody but without additional checks
            MeetingRoomManager.Instance.AssignSelf(PlayerControl.LocalPlayer, null);
            DestroyableSingleton<HudManager>.Instance.OpenMeetingRoom(PlayerControl.LocalPlayer);
            PlayerControl.LocalPlayer.RpcStartMeeting(null);
        }
        else
        {
            PlayerControl.LocalPlayer.CmdReportDeadBody(null);
        }

        CheatToggles.callMeeting = false;
    }

    public static void ForceStartGameCheat()
    {
        if (!CheatToggles.forceStartGame) return;

        if (Utils.isHost && Utils.isLobby)
        {
            AmongUsClient.Instance.SendStartGame();
        }

        CheatToggles.forceStartGame = false;
    }

    public static void CompleteMyTasksCheat()
    {
        if (CheatToggles.completeMyTasks)
        {
            foreach (var task in PlayerControl.LocalPlayer.myTasks)
            {
                Utils.CompleteTask(task);
            }

            CheatToggles.completeMyTasks = false;
        }
    }

    public static void OpenSabotageMapCheat()
    {
        if (!CheatToggles.sabotageMap) return;

        DestroyableSingleton<HudManager>.Instance.ToggleMapVisible(new MapOptions
        {
            Mode = MapOptions.Modes.Sabotage
        });

        CheatToggles.sabotageMap = false;
    }

    public static void HandleEngineerCheats(EngineerRole engineerRole)
    {
        if (CheatToggles.endlessVentTime)
        {
            // Makes vent time incredibly long (float.MaxValue) so that it never ends
            engineerRole.inVentTimeRemaining = float.MaxValue;
        }
        else if (engineerRole.inVentTimeRemaining > engineerRole.GetCooldown())
        {
            // Vent time is reset to normal value after the cheat is disabled
            engineerRole.inVentTimeRemaining = engineerRole.GetCooldown();
        }

        if (CheatToggles.noVentCooldown)
        {
            if (engineerRole.cooldownSecondsRemaining > 0f)
            {
                engineerRole.cooldownSecondsRemaining = 0f;

                DestroyableSingleton<HudManager>.Instance.AbilityButton.ResetCoolDown();
                DestroyableSingleton<HudManager>.Instance.AbilityButton.SetCooldownFill(0f);
            }
        }
    }

    public static void HandleShapeshifterCheats(ShapeshifterRole shapeshifterRole)
    {
        if (CheatToggles.endlessSsDuration)
        {
            // Makes shapeshift duration so incredibly long (float.MaxValue) so that it never ends
            shapeshifterRole.durationSecondsRemaining = float.MaxValue;
        }
        else if (shapeshifterRole.durationSecondsRemaining > GameManager.Instance.LogicOptions.GetRoleFloat(FloatOptionNames.ShapeshifterDuration))
        {
            // Shapeshift duration is reset to normal value after the cheat is disabled
            shapeshifterRole.durationSecondsRemaining = GameManager.Instance.LogicOptions.GetRoleFloat(FloatOptionNames.ShapeshifterDuration);

        }
    }

    public static void HandleScientistCheats(ScientistRole scientistRole)
    {
        if (CheatToggles.noVitalsCooldown)
        {
            scientistRole.currentCooldown = 0f;
        }

        if (CheatToggles.endlessBattery)
        {
            // Makes vitals battery so incredibly long (float.MaxValue) so that it never ends
            scientistRole.currentCharge = float.MaxValue;
        }
        else if (scientistRole.currentCharge > scientistRole.RoleCooldownValue)
        {
            // Battery charge is reset to normal value after the cheat is disabled
            scientistRole.currentCharge = scientistRole.RoleCooldownValue;
        }
    }

    public static void HandleTrackerCheats(TrackerRole trackerRole)
    {
        if (CheatToggles.noTrackingCooldown)
        {
            trackerRole.cooldownSecondsRemaining = 0f;
            trackerRole.delaySecondsRemaining = 0f;

            DestroyableSingleton<HudManager>.Instance.AbilityButton.ResetCoolDown();
            DestroyableSingleton<HudManager>.Instance.AbilityButton.SetCooldownFill(0f);
        }

        if (CheatToggles.noTrackingDelay && MapBehaviour.Instance != null)
        {
            MapBehaviour.Instance.trackedPointDelayTime = GameManager.Instance.LogicOptions.GetRoleFloat(FloatOptionNames.TrackerDelay);
        }

        if (CheatToggles.endlessTracking)
        {
            // Makes vitals battery so incredibly long (float.MaxValue) so that it never ends
            trackerRole.durationSecondsRemaining = float.MaxValue;
        }
        else if (trackerRole.durationSecondsRemaining > GameManager.Instance.LogicOptions.GetRoleFloat(FloatOptionNames.TrackerDuration))
        {
            // Battery charge is reset to normal value after the cheat is disabled
            trackerRole.durationSecondsRemaining = GameManager.Instance.LogicOptions.GetRoleFloat(FloatOptionNames.TrackerDuration);
        }
    }

    public static void UseVentCheat(HudManager hudManager)
    {
        // try-catch to prevent errors when role is null
        try
        {

			// Engineers & Impostors don't need this cheat so it is disabled for them
			// Ghost venting causes issues so it is also disabled

			if (!PlayerControl.LocalPlayer.Data.Role.CanVent && !PlayerControl.LocalPlayer.Data.IsDead)
            {
				hudManager.ImpostorVentButton.gameObject.SetActive(CheatToggles.unlockVents);
			}

        } catch { }
    }

    public static void WalkInVentCheat()
    {
        try
        {
            if (!CheatToggles.walkInVents) return;

            PlayerControl.LocalPlayer.inVent = false;
            PlayerControl.LocalPlayer.moveable = true;

        } catch { }
    }

    public static void KickVentsCheat()
    {
        if (!CheatToggles.kickVents) return;

        foreach(var vent in ShipStatus.Instance.AllVents)
        {
            VentilationSystem.Update(VentilationSystem.Operation.BootImpostors, vent.Id);
        }

        CheatToggles.kickVents = false;
    }

    public static void KillAllCheat()
    {
        if (!CheatToggles.killAll) return;

        if (Utils.isLobby)
        {
            HudManager.Instance.Notifier.AddDisconnectMessage("Killing in lobby disabled for being too buggy");
        }
        else
        {
            // Kill all players by sending a successful MurderPlayer RPC call
            foreach (var player in PlayerControl.AllPlayerControls)
            {
                Utils.MurderPlayer(player, MurderResultFlags.Succeeded);
            }
        }

        CheatToggles.killAll = false;
    }

    public static void KillAllCrewCheat()
    {
        if (!CheatToggles.killAllCrew) return;

        if (Utils.isLobby)
        {
            HudManager.Instance.Notifier.AddDisconnectMessage("Killing in lobby disabled for being too buggy");
        }
        else
        {
            // Kill all players by sending a successful MurderPlayer RPC call
            foreach (var player in PlayerControl.AllPlayerControls)
            {
                if (player.Data.Role.TeamType == RoleTeamTypes.Crewmate)
                {
                    Utils.MurderPlayer(player, MurderResultFlags.Succeeded);
                }
            }
        }

        CheatToggles.killAllCrew = false;
    }

    public static void KillAllImpsCheat()
    {
        if (!CheatToggles.killAllImps) return;

        if (Utils.isLobby)
        {
            HudManager.Instance.Notifier.AddDisconnectMessage("Killing in lobby disabled for being too buggy");
        }
        else
        {
            // Kill all players by sending a successful MurderPlayer RPC call
            foreach (var player in PlayerControl.AllPlayerControls)
            {
                if (player.Data.Role.TeamType == RoleTeamTypes.Impostor)
                {
                    Utils.MurderPlayer(player, MurderResultFlags.Succeeded);
                }
            }
        }

        CheatToggles.killAllImps = false;
    }

    public static void ProtectCheat()
    {
        if (!Utils.isHost || Utils.isLobby) return;

        foreach (var player in ProtectUI.playersToProtect)
        {
            if (player.protectedByGuardianId == -1) // -1 means no protection is currently active
            {
                //PlayerControl.LocalPlayer.TurnOnProtection(true, PlayerControl.LocalPlayer.cosmetics.ColorId, PlayerControl.LocalPlayer.PlayerId);
                PlayerControl.LocalPlayer.RpcProtectPlayer(player, PlayerControl.LocalPlayer.cosmetics.ColorId);
            }
        }
    }

    public static void TeleportCursorCheat()
    {
        if (PlayerControl.LocalPlayer?.NetTransform == null || Camera.main == null) return;
        if (!CheatToggles.teleportCursor) return;

        // Teleport player to cursor's in-world position on right-click
        if (Input.GetMouseButtonDown(1))
        {
            PlayerControl.LocalPlayer.NetTransform.RpcSnapTo(Camera.main.ScreenToWorldPoint(Input.mousePosition));
        }
    }

    public static void NoClipCheat()
    {
        try
        {

            PlayerControl.LocalPlayer.Collider.enabled = !(CheatToggles.noClip || PlayerControl.LocalPlayer.onLadder);

        } catch { }
    }

    public static void PlayScannerCheat()
    {
        if (CheatToggles.animMedScan && !_isScanAnimActive)
        {
            Utils.ForceSetScanner(PlayerControl.LocalPlayer, true);
            _isScanAnimActive = true;
        }
        else if (!CheatToggles.animMedScan && _isScanAnimActive)
        {
            Utils.ForceSetScanner(PlayerControl.LocalPlayer, false);
            _isScanAnimActive = false;
        }
    }

    public static void PlayAnimationCheat()
    {
        if (CheatToggles.animPet && Utils.isPlayer && PlayerControl.LocalPlayer.cosmetics != null && PlayerControl.LocalPlayer.cosmetics.CurrentPet != null)
        {
            // Don't move LocalPlayer, just send the RPC so others see the petting animation
            RpcPetMessage rpcMessage = new(PlayerControl.LocalPlayer.MyPhysics.NetId,
                PlayerControl.LocalPlayer.cosmetics.CurrentPet.PettingPlayerPosition,
                PlayerControl.LocalPlayer.cosmetics.CurrentPet.transform.position);
            AmongUsClient.Instance.LateBroadcastReliableMessage(Unsafe.As<IGameDataMessage>(rpcMessage));
        }

        byte mapId = Utils.GetCurrentMapID();

        if (mapId == byte.MaxValue) return;

        var map = (MapNames)mapId;

        if (CheatToggles.animShields)
        {
            if (map is MapNames.Skeld or MapNames.Dleks)
            {
                Utils.ForcePlayAnimation((byte)TaskTypes.PrimeShields);
            }
            CheatToggles.animShields = false;
        }

        if (CheatToggles.animAsteroids)
        {
            if (map is MapNames.Skeld or MapNames.Dleks or MapNames.Polus)
            {
                Utils.ForcePlayAnimation((byte)TaskTypes.ClearAsteroids);
            }
            else
            {
                CheatToggles.animAsteroids = false;
            }
        }

        if (CheatToggles.animEmptyGarbage)
        {
            if (map is MapNames.Skeld or MapNames.Dleks)
            {
                Utils.ForcePlayAnimation((byte)TaskTypes.EmptyGarbage);
            }

            CheatToggles.animEmptyGarbage = false;
        }

        if (map is not (MapNames.MiraHQ or MapNames.Fungle))
        {
            if (CheatToggles.animCamsInUse && !_isCamsAnimActive)
            {
                // ShipStatus.Instance.UpdateSystem(SystemTypes.Security, PlayerControl.LocalPlayer, (byte)(CheatToggles.animCamsInUse ? 1 : 0));
                ShipStatus.Instance.RpcUpdateSystem(SystemTypes.Security, 1);
                _isCamsAnimActive = true;
            }
            else if (!CheatToggles.animCamsInUse && _isCamsAnimActive)
            {
                // Turn off cams if the cheat was used before and is now disabled
                ShipStatus.Instance.RpcUpdateSystem(SystemTypes.Security, 0);
                _isCamsAnimActive = false;
            }
        }
        else
        {
            CheatToggles.animCamsInUse = false;
        }
    }

    public static void StopShipAnimCheats()
    {
        CheatToggles.animShields = false;
        CheatToggles.animAsteroids = false;
        CheatToggles.animEmptyGarbage = false;
        CheatToggles.animMedScan = false;
        CheatToggles.animCamsInUse = false;

        // This ensures cams and scan animations don't remain marked as active if the player
        // disconnects while the toggles are on (as this may cause unusual RPCs in lobbies)

        _isCamsAnimActive = false;
        _isScanAnimActive = false;
    }
    public static void UseUnlockedVentKeybind()
    {
        // Method stub - prevents build error from KeybindListener.cs reference
    }

    public static void CacheCustomizationMenuPrefab(MainMenuManager mainMenuManager)
    {
        if (mainMenuManager == null || _customizationMenuPrefab != null) return;

        PlayerCustomizationMenu template = null;
        PlayerCustomizationMenu currentInstance = null;
        try
        {
            currentInstance = PlayerCustomizationMenu.Instance;
        }
        catch { }

        try
        {
            var source = mainMenuManager.playerCustomizationPrefab;
            if (source == null)
            {
                LogCustomizationMenuError("MainMenuManager has no customization prefab");
            }
            else
            {
                // Keep a private template alive after the main-menu scene unloads.
                template = Object.Instantiate(source);
                if (template == null)
                {
                    LogCustomizationMenuError("Could not clone the customization prefab");
                }
                else
                {
                    template.gameObject.SetActive(false);
                    template.transform.SetParent(null, true);
                    Object.DontDestroyOnLoad(template.gameObject);
                    _customizationMenuPrefab = template;
                }
            }
        }
        catch (System.Exception exception)
        {
            LogCustomizationMenuError("Failed to prepare persistent prefab template", exception);
            try { if (template != null) Object.Destroy(template.gameObject); } catch { }
        }

        // Instantiating an active source can run Awake immediately; don't let the hidden
        // template replace the game's live singleton.
        try { PlayerCustomizationMenu.Instance = currentInstance; } catch { }
    }

    private static void LogCustomizationMenuError(string message, System.Exception exception = null)
    {
        try
        {
            MalumMenu.Log?.LogError(exception == null
                ? $"[CustomizationMenu] {message}"
                : $"[CustomizationMenu] {message}: {exception}");
        }
        catch { }
    }

    private static int CountCustomizationRenderersOnCameraLayer(Camera camera, PlayerCustomizationMenu menu)
    {
        if (camera == null || menu == null) return 0;

        int count = 0;
        var renderers = menu.GetComponentsInChildren<Renderer>(true);
        for (int rendererIndex = 0; rendererIndex < renderers.Length; rendererIndex++)
        {
            var renderer = renderers[rendererIndex];
            if (renderer == null) continue;

            int layerMask = 1 << renderer.gameObject.layer;
            if ((camera.cullingMask & layerMask) != 0) count++;
        }

        return count;
    }

    private static int GetCustomizationMenuCameraLayer(Camera camera)
    {
        if (camera == null) return -1;

        int uiLayer = LayerMask.NameToLayer("UI");
        if (uiLayer >= 0 && (camera.cullingMask & (1 << uiLayer)) != 0)
        {
            return uiLayer;
        }

        for (int layer = 0; layer < 32; layer++)
        {
            if ((camera.cullingMask & (1 << layer)) != 0) return layer;
        }

        return -1;
    }

    private static int PutCustomizationMenuOnCameraLayer(
        PlayerCustomizationMenu menu,
        Camera camera)
    {
        if (menu == null || camera == null) return -1;

        var renderers = menu.GetComponentsInChildren<Renderer>(true);
        int currentlyVisible = CountCustomizationRenderersOnCameraLayer(camera, menu);
        if (renderers.Length == 0 || currentlyVisible == renderers.Length) return -1;

        int targetLayer = GetCustomizationMenuCameraLayer(camera);
        if (targetLayer < 0) return -1;

        // This is a private runtime clone. Keep its renderers and hit targets on a layer
        // the HUD camera actually draws, without changing the lobby prefab or game objects.
        var transforms = menu.GetComponentsInChildren<Transform>(true);
        for (int transformIndex = 0; transformIndex < transforms.Length; transformIndex++)
        {
            var childTransform = transforms[transformIndex];
            if (childTransform != null) childTransform.gameObject.layer = targetLayer;
        }

        return targetLayer;
    }

    private static Camera GetCustomizationMenuCamera(
        PlayerCustomizationMenu menu,
        out int mainCameraRendererCount,
        out int uiCameraRendererCount,
        out int gameplayMenuLayer)
    {
        var mainCamera = Camera.main;
        Camera uiCamera = null;
        try
        {
            var hudManager = DestroyableSingleton<HudManager>.Instance;
            if (hudManager != null) uiCamera = hudManager.UICamera;
        }
        catch { }

        gameplayMenuLayer = -1;
        // The gameplay HUD camera is the screen-space view used for in-game overlays.
        // The customization prefab can carry main-menu layers, so remap only this
        // disposable clone when needed to ensure every renderer is visible to that camera.
        if (Utils.isInGame && uiCamera != null)
        {
            gameplayMenuLayer = PutCustomizationMenuOnCameraLayer(menu, uiCamera);
        }

        mainCameraRendererCount = CountCustomizationRenderersOnCameraLayer(mainCamera, menu);
        uiCameraRendererCount = CountCustomizationRenderersOnCameraLayer(uiCamera, menu);

        if (Utils.isInGame && uiCamera != null && uiCameraRendererCount > 0)
        {
            return uiCamera;
        }

        if (mainCamera != null) return mainCamera;
        return uiCamera;
    }

    private static void RebindCustomizationMenuAspectPositions(
        PlayerCustomizationMenu menu,
        Camera camera)
    {
        var aspectPositions = menu.GetComponentsInChildren<AspectPosition>(true);
        for (int aspectIndex = 0; aspectIndex < aspectPositions.Length; aspectIndex++)
        {
            var aspectPosition = aspectPositions[aspectIndex];
            if (aspectPosition == null) continue;

            // The prefab's anchors define its responsive 16:9 layout. Bind them only
            // after the clone is parented to its destination camera, then let the
            // game's own layout code recompute positions for this camera's viewport.
            aspectPosition.parentCam = camera;
            aspectPosition.AdjustPosition();
        }
    }

    private static bool PlaceCustomizationMenuInScene(PlayerCustomizationMenu menu, Scene targetScene)
    {
        if (menu == null) return false;

        var camera = GetCustomizationMenuCamera(
            menu,
            out int mainCameraRendererCount,
            out int uiCameraRendererCount,
            out int gameplayMenuLayer);
        if (camera == null)
        {
            LogCustomizationMenuError($"Could not find a camera for scene '{targetScene.name}'");
            return false;
        }

        if (menu.gameObject.scene != targetScene && menu.transform.parent == null)
        {
            SceneManager.MoveGameObjectToScene(menu.gameObject, targetScene);
        }

        // This menu is built from SpriteRenderers and world-space TextMeshPro. Parenting
        // it under a ScreenSpaceOverlay Canvas makes none of those renderers part of the
        // Canvas, leaving them at unrelated world coordinates. Keep it in camera space,
        // like the game's other in-game overlay menus.
        if (menu.transform.parent != camera.transform)
        {
            menu.transform.SetParent(camera.transform, false);
        }

        // Keep the prefab's authored size and responsive anchor layout. Fitting to the
        // union of renderer bounds incorrectly includes 3D preview depth and shrinks the
        // 16:9 menu into a small, nearly square panel.
        menu.transform.localPosition = new Vector3(0f, 0f, -50f);
        menu.transform.localRotation = Quaternion.identity;
        menu.transform.localScale = Vector3.one;
        try
        {
            RebindCustomizationMenuAspectPositions(menu, camera);
        }
        catch (System.Exception exception)
        {
            LogCustomizationMenuError("Could not rebind menu AspectPosition components", exception);
        }

        menu.transform.SetAsLastSibling();

        var cameraPositionText = camera.transform.position.ToString();
        var cameraForwardText = camera.transform.forward.ToString();
        var menuWorldPositionText = menu.transform.position.ToString();
        _runtimeCustomizationTargetScene = targetScene;
        var positionText = menu.transform.localPosition.ToString();
        var screenSizeText = Screen.width.ToString() + "x" + Screen.height.ToString();
        var cameraAspectText = camera.aspect.ToString("0.###");
        var viewportRectText = camera.rect.ToString();
        var pixelRectText = camera.pixelRect.ToString();
        MalumMenu.Log?.LogInfo(
            "[CustomizationMenu] Camera placement scene='" + targetScene.name
            + "', camera='" + camera.name
            + "', gameplay=" + Utils.isInGame.ToString()
            + ", mainLayerRenderers=" + mainCameraRendererCount.ToString()
            + ", uiLayerRenderers=" + uiCameraRendererCount.ToString()
            + ", cameraPosition=" + cameraPositionText
            + ", cameraForward=" + cameraForwardText
            + ", menuWorldPosition=" + menuWorldPositionText
            + ", cullingMask=" + camera.cullingMask.ToString()
            + ", gameplayMenuLayer=" + gameplayMenuLayer.ToString()
            + ", orthographicSize=" + camera.orthographicSize.ToString("0.###")
            + ", screen=" + screenSizeText
            + ", cameraAspect=" + cameraAspectText
            + ", viewportRect=" + viewportRectText
            + ", pixelRect=" + pixelRectText
            + ", localPosition=" + positionText
            + ", scale=1");
        return true;
    }

    internal static bool IsCustomizationMenuActive()
    {
        try
        {
            var runtimeMenu = _runtimeCustomizationMenu;
            if (runtimeMenu != null && runtimeMenu.gameObject.activeInHierarchy) return true;

            var instance = PlayerCustomizationMenu.Instance;
            return instance != null && instance.gameObject.activeInHierarchy;
        }
        catch
        {
            return false;
        }
    }

    internal static void PrepareRuntimeCustomizationMenuOpen(PlayerCustomizationMenu menu)
    {
        if (menu != _runtimeCustomizationMenu) return;

        _runtimeCustomizationMenuShouldRemainOpen = true;
        _runtimeCustomizationRestoreLogged = false;
    }

    internal static void CaptureRuntimeCustomizationNullReference(
        string condition,
        string stackTrace,
        LogType type)
    {
        if (!_runtimeCustomizationMenuShouldRemainOpen
            || _runtimeCustomizationMenu == null
            || (type != LogType.Exception && type != LogType.Error)
            || string.IsNullOrEmpty(condition)
            || !condition.Contains("NullReferenceException"))
        {
            return;
        }

        MalumMenu.Log?.LogError(
            "[CustomizationMenu] Unity NullReference at frame=" + Time.frameCount.ToString()
            + ": " + condition
            + "\nStack trace:\n" + (stackTrace ?? "<no stack trace provided by Unity>"));
    }

    internal static void PrepareRuntimeCustomizationMenuNativeOpen(PlayerCustomizationMenu menu)
    {
        if (menu == null || menu != _runtimeCustomizationMenu) return;

        // Start/Open can run as soon as the inactive clone is activated. Populate the
        // selected tab and controller navigation before vanilla OpenOverlayMenu captures
        // its default selection and selectable list.
        ActivateRuntimeCustomizationMenuTab(menu);
        EnsureCustomizationMenuNavigation(menu);

        var selectableCount = menu.ControllerSelectable != null
            ? menu.ControllerSelectable.Count
            : 0;
        var defaultSelectionName = menu.DefaultButtonSelected != null
            ? menu.DefaultButtonSelected.name
            : "null";
        MalumMenu.Log?.LogInfo(
            "[CustomizationMenu] Prepared native Open: default='"
            + defaultSelectionName
            + "', selectableElements=" + selectableCount.ToString());
    }

    private static bool IsRuntimeCustomizationOpenAllowedNow()
    {
        if (!Utils.isInGame) return true;

        try
        {
            var intro = IntroCutscene.Instance;
            // The intro clears overlay controller state. Opening while its cutscene is
            // active races that cleanup and strands focus; wait until the cutscene ends.
            return intro == null || !intro.gameObject.activeInHierarchy;
        }
        catch
        {
            return false;
        }
    }

    internal static void MaintainRuntimeCustomizationMenu()
    {
        var menu = _runtimeCustomizationMenu;
        if (menu == null || menu == _pendingCustomizationMenu) return;

        // Detect user-initiated close (Escape/backspace/B-button). When the user
        // explicitly closes the menu, clear the remain-open latch so we don't reopen.
        try
        {
            if (Input.GetKeyDown(KeyCode.Escape)
                || Input.GetKeyDown(KeyCode.Backspace)
                || Input.GetKeyDown(KeyCode.JoystickButton1))
            {
                NoteRuntimeCustomizationClose(menu);
                MalumMenu.Log?.LogInfo("[CustomizationMenu] User closed runtime menu");
                return;
            }
        }
        catch { }

        if (_runtimeCustomizationMenuShouldRemainOpen)
        {
            RestoreRuntimeCustomizationMenuState(menu);
        }
    }

    internal static bool IsRuntimeCustomizationMenu(PlayerCustomizationMenu menu)
    {
        return menu != null && menu == _runtimeCustomizationMenu;
    }

    internal static bool ShouldKeepRuntimeCustomizationMenuOpen(PlayerCustomizationMenu menu)
    {
        return IsRuntimeCustomizationMenu(menu) && _runtimeCustomizationMenuShouldRemainOpen;
    }

    internal static bool IsRuntimeCustomizationCloseInputDown()
    {
        try
        {
            return Input.GetKeyDown(KeyCode.Escape)
                || Input.GetKeyDown(KeyCode.Backspace)
                || Input.GetKeyDown(KeyCode.JoystickButton1);
        }
        catch
        {
            return false;
        }
    }

    private static void RestoreRuntimeCustomizationMenuState(
        PlayerCustomizationMenu menu,
        bool forceControllerRefresh = false)
    {
        if (menu == null || !_runtimeCustomizationMenuShouldRemainOpen) return;
        if (!IsRuntimeCustomizationOpenAllowedNow()) return;

        try
        {
            bool wasActive = menu.gameObject.activeInHierarchy;
            if (!menu.gameObject.activeSelf)
            {
                menu.gameObject.SetActive(true);
            }

            if (!menu.gameObject.activeInHierarchy) return;

            var controllerManager = ControllerManager.Instance;
            if (controllerManager == null) return;

            bool controllerStateMissing = controllerManager.GetMenu(menu.name) == null;
            if (controllerStateMissing || forceControllerRefresh)
            {
                ActivateRuntimeCustomizationMenuTab(menu);
                EnsureCustomizationMenuNavigation(menu, restoreMissingRuntimeState: controllerStateMissing);
                if ((!menu.gameObject.activeInHierarchy || controllerStateMissing)
                    && _runtimeCustomizationTargetScene == SceneManager.GetActiveScene())
                {
                    PlaceCustomizationMenuInScene(menu, _runtimeCustomizationTargetScene);
                }
            }

            if ((controllerStateMissing || !wasActive) && !_runtimeCustomizationRestoreLogged)
            {
                MalumMenu.Log?.LogInfo(
                    "[CustomizationMenu] Restored runtime menu after lifecycle change; "
                    + "controllerStateMissing=" + controllerStateMissing.ToString());
                _runtimeCustomizationRestoreLogged = true;
            }
        }
        catch (System.Exception exception)
        {
            LogCustomizationMenuError("Could not restore runtime menu after an automatic close", exception);
        }
    }

    private static void LogRuntimeCustomizationLifecycleEvent(string source, PlayerCustomizationMenu menu)
    {
        try
        {
            var controllerManager = ControllerManager.Instance;
            bool controllerStatePresent = controllerManager != null
                && menu != null
                && controllerManager.GetMenu(menu.name) != null;
            string currentStateName = controllerManager?.CurrentUiState != null
                ? controllerManager.CurrentUiState.MenuName
                : "null";
            int stateStackCount = controllerManager?.CurrentUiStateStack != null
                ? controllerManager.CurrentUiStateStack.Count
                : -1;
            int selectedTab = menu != null ? menu.selectedTab : -1;
            int activeUiElements = -1;
            string sceneName = menu != null ? menu.gameObject.scene.name : "<destroyed>";
            string parentName = menu != null && menu.transform.parent != null
                ? menu.transform.parent.name
                : "<root-or-destroyed>";
            bool parentActive = menu != null && menu.transform.parent != null
                && menu.transform.parent.gameObject.activeInHierarchy;
            if (menu != null)
            {
                activeUiElements = 0;
                var elements = menu.GetComponentsInChildren<UiElement>(true);
                for (int elementIndex = 0; elementIndex < elements.Length; elementIndex++)
                {
                    var element = elements[elementIndex];
                    if (element != null && element.enabled && element.gameObject.activeInHierarchy)
                    {
                        activeUiElements++;
                    }
                }
            }
            MalumMenu.Log?.LogInfo(
                "[CustomizationMenu] Lifecycle event='" + source
                + "', frame=" + Time.frameCount.ToString()
                + ", remainOpen=" + _runtimeCustomizationMenuShouldRemainOpen.ToString()
                + ", active=" + (menu != null && menu.gameObject.activeInHierarchy).ToString()
                + ", controllerState=" + controllerStatePresent.ToString()
                + ", currentState='" + currentStateName
                + "', stateStackCount=" + stateStackCount.ToString()
                + ", selectedTab=" + selectedTab.ToString()
                + ", activeUiElements=" + activeUiElements.ToString()
                + ", scene='" + sceneName
                + "', parent='" + parentName
                + "', parentActive=" + parentActive.ToString());
        }
        catch (System.Exception exception)
        {
            LogCustomizationMenuError("Could not log runtime close state", exception);
        }
    }

    internal static void NoteRuntimeCustomizationCloseCompleted(
        PlayerCustomizationMenu menu,
        bool canMove)
    {
        if (!IsRuntimeCustomizationMenu(menu)) return;

        LogRuntimeCustomizationLifecycleEvent("PlayerCustomizationMenu.Close(canMove="
            + canMove.ToString() + ")", menu);

        if (!_runtimeCustomizationMenuShouldRemainOpen) return;
        if (IsRuntimeCustomizationCloseInputDown())
        {
            NoteRuntimeCustomizationClose(menu);
            return;
        }

        // Let the game's caller finish its own UI cleanup. MaintainRuntimeCustomizationMenu
        // restores the scene-owned menu and navigation on the next UI update.
    }

    internal static void NoteRuntimeCustomizationOverlayClosed(string menuName)
    {
        var menu = _runtimeCustomizationMenu;
        if (menu == null || menuName != menu.name) return;

        LogRuntimeCustomizationLifecycleEvent("ControllerManager.CloseOverlayMenu", menu);

        if (!_runtimeCustomizationMenuShouldRemainOpen) return;
        if (IsRuntimeCustomizationCloseInputDown())
        {
            NoteRuntimeCustomizationControllerClose(menuName);
            return;
        }

        // This is a Postfix: native overlay cleanup and any nested ResetAll call have
        // completed. Restore the menu state here so it does not disappear for a frame.
        RestoreRuntimeCustomizationMenuState(menu, forceControllerRefresh: true);
        LogRuntimeCustomizationLifecycleEvent("ControllerManager.CloseOverlayMenu recovery", menu);
    }

    internal static bool AllowRuntimeCustomizationOverlayClose(string menuName)
    {
        var menu = _runtimeCustomizationMenu;
        if (menu == null || menuName != menu.name) return true;

        LogRuntimeCustomizationLifecycleEvent(
            "ControllerManager.CloseOverlayMenu requested before native close",
            menu);
        MalumMenu.Log?.LogInfo(
            "[CustomizationMenu] CloseOverlayMenu caller stack (frame="
            + Time.frameCount.ToString() + "):\n" + System.Environment.StackTrace);

        if (!_runtimeCustomizationMenuShouldRemainOpen) return true;
        if (IsRuntimeCustomizationCloseInputDown())
        {
            NoteRuntimeCustomizationControllerClose(menuName);
            MalumMenu.Log?.LogInfo(
                "[CustomizationMenu] Allowed explicit user close through ControllerManager");
            return true;
        }

        // Allow the game to remove the old controller entry. The postfix re-registers
        // this runtime menu after native cleanup; the destroy guard keeps the runtime
        // clone alive while its remain-open latch is set.
        LogRuntimeCustomizationLifecycleEvent(
            "ControllerManager.CloseOverlayMenu allowed for native cleanup",
            menu);
        return true;
    }

    internal static bool AllowRuntimeCustomizationObjectDestroy(
        UnityEngine.Object target,
        string operation)
    {
        var menu = _runtimeCustomizationMenu;
        if (target == null
            || menu == null
            || !_runtimeCustomizationMenuShouldRemainOpen
            || !Utils.isInGame
            || SceneManager.GetActiveScene().name != "OnlineGame")
        {
            return true;
        }

        try
        {
            bool destroysMenu = target == menu || target == menu.gameObject;
            Transform targetTransform = null;
            if (target is GameObject targetGameObject)
            {
                targetTransform = targetGameObject.transform;
            }
            else if (target is Component targetComponent)
            {
                targetTransform = targetComponent.transform;
            }

            bool destroysAncestor = targetTransform != null
                && targetTransform != menu.transform
                && menu.transform.IsChildOf(targetTransform);
            if (!destroysMenu && !destroysAncestor) return true;

            // Escape/back can cause the game's Update() path to destroy the menu
            // before OnDisable asks ControllerManager to close its overlay entry.
            // Treat that input as an explicit user close even though the overlay
            // callback has not run yet.
            if (destroysMenu && IsRuntimeCustomizationCloseInputDown())
            {
                NoteRuntimeCustomizationClose(menu);
                MalumMenu.Log?.LogInfo(
                    "[CustomizationMenu] Allowed runtime menu destroy after explicit close input; "
                    + "operation=" + operation + ", frame=" + Time.frameCount.ToString());
                return true;
            }

            // Keep the runtime clone alive. Allow ancestor objects (including the
            // gameplay UI camera) to follow their normal lifecycle.
            return !destroysMenu;
        }
        catch (System.Exception exception)
        {
            LogCustomizationMenuError("Could not inspect a runtime menu destroy request", exception);
            return true;
        }
    }

    internal static bool TryRecoverRuntimeCustomizationMenuFromSpecificMenu(
        ControllerManager controllerManager,
        string requestedMenuName)
    {
        var menu = _runtimeCustomizationMenu;
        if (menu == null || !_runtimeCustomizationMenuShouldRemainOpen) return false;

        bool isRuntimeMenuRequest = requestedMenuName == menu.name;
        LogRuntimeCustomizationLifecycleEvent(
            "ControllerManager.OpenSpecificMenu request='" + requestedMenuName
            + "', matchesRuntime=" + isRuntimeMenuRequest.ToString(),
            menu);

        if (!isRuntimeMenuRequest || controllerManager == null) return false;
        if (!IsRuntimeCustomizationOpenAllowedNow()) return false;
        if (controllerManager.GetMenu(menu.name) != null) return false;

        try
        {
            if (!menu.gameObject.activeSelf) menu.gameObject.SetActive(true);
            if (!menu.gameObject.activeInHierarchy) return false;

            ActivateRuntimeCustomizationMenuTab(menu);
            EnsureCustomizationMenuNavigation(menu, restoreMissingRuntimeState: true);
            bool restored = controllerManager.GetMenu(menu.name) != null;
            LogRuntimeCustomizationLifecycleEvent(
                "ControllerManager.OpenSpecificMenu recoveredRuntime=" + restored.ToString(),
                menu);
            return restored;
        }
        catch (System.Exception exception)
        {
            LogCustomizationMenuError("Could not recover runtime menu from OpenSpecificMenu", exception);
            return false;
        }
    }

    internal static bool AllowRuntimeCustomizationDestroy(PlayerCustomizationMenu menu)
    {
        bool shouldKeep = ShouldKeepRuntimeCustomizationMenuOpen(menu);
        if (shouldKeep && IsRuntimeCustomizationCloseInputDown())
        {
            NoteRuntimeCustomizationClose(menu);
            MalumMenu.Log?.LogInfo(
                "[CustomizationMenu] Allowed DestroyObj after explicit close input; frame="
                + Time.frameCount.ToString());
            return true;
        }

        if (shouldKeep)
        {
            LogRuntimeCustomizationLifecycleEvent(
                "PlayerCustomizationMenu.DestroyObj requested (blocked)",
                menu);
        }
        return !shouldKeep;
    }

    internal static void NoteRuntimeCustomizationMenuLifecycle(
        PlayerCustomizationMenu menu,
        string callback)
    {
        if (!ShouldKeepRuntimeCustomizationMenuOpen(menu)) return;
        LogRuntimeCustomizationLifecycleEvent("PlayerCustomizationMenu." + callback, menu);
        if (callback == "OnDisable" || callback == "OnDestroy")
        {
            MalumMenu.Log?.LogWarning(
                "[CustomizationMenu] PlayerCustomizationMenu." + callback
                + " caller stack (frame=" + Time.frameCount.ToString()
                + "):\n" + System.Environment.StackTrace);
        }
    }

    internal static void NoteRuntimeCustomizationControllerReset(string phase)
    {
        var menu = _runtimeCustomizationMenu;
        if (menu == null || !_runtimeCustomizationMenuShouldRemainOpen) return;

        LogRuntimeCustomizationLifecycleEvent("ControllerManager reset " + phase, menu);
        if (!phase.EndsWith("postfix")) return;

        if (IsRuntimeCustomizationCloseInputDown())
        {
            NoteRuntimeCustomizationClose(menu);
            MalumMenu.Log?.LogInfo("[CustomizationMenu] User closed runtime menu");
            return;
        }

        RestoreRuntimeCustomizationMenuState(menu, forceControllerRefresh: true);
        LogRuntimeCustomizationLifecycleEvent("ControllerManager reset recovery", menu);
    }

    internal static void NoteRuntimeCustomizationBackButtonClick(PassiveButton button)
    {
        try
        {
            var menu = _runtimeCustomizationMenu;
            if (menu != null && button != null && menu.BackButton == button)
            {
                _runtimeCustomizationMenuShouldRemainOpen = false;
                _localCustomizationToggle = false;
                MalumMenu.Log?.LogInfo("[CustomizationMenu] User closed runtime menu via Back button");
            }
        }
        catch { }
    }

    internal static void NoteRuntimeCustomizationClose(PlayerCustomizationMenu menu)
    {
        var runtimeMenu = _runtimeCustomizationMenu;
        if (runtimeMenu == null || menu != runtimeMenu) return;
        _runtimeCustomizationMenuShouldRemainOpen = false;
        _runtimeCustomizationRestoreLogged = false;
        _localCustomizationToggle = false;
    }

    internal static void NoteRuntimeCustomizationControllerClose(string menuName)
    {
        var menu = _runtimeCustomizationMenu;
        if (menu == null || menuName != menu.name) return;
        _runtimeCustomizationMenuShouldRemainOpen = false;
        _runtimeCustomizationRestoreLogged = false;
        _localCustomizationToggle = false;
    }

    private static void OpenCustomizationMenu(PlayerCustomizationMenu menu)
    {
        if (menu == null) return;

        if (menu != _runtimeCustomizationMenu)
        {
            menu.Open();
            return;
        }

        // Activating the scene-owned clone can run the game's own open lifecycle
        // before this update reaches us. The existing controller state is then the
        // live menu, not stale state: closing it resets the menu's active tab and
        // leaves the clone invisible. Preserve that open state after the tab and
        // navigation have been initialized above.
        try
        {
            var controllerManager = ControllerManager.Instance;
            var existingMenuState = controllerManager != null
                ? controllerManager.GetMenu(menu.name)
                : null;
            var defaultSelection = menu.DefaultButtonSelected;
            bool hasActiveDefaultSelection = defaultSelection != null
                && defaultSelection.enabled
                && defaultSelection.gameObject.activeInHierarchy;

            if (existingMenuState != null
                && menu.gameObject.activeInHierarchy)
            {
                // Menu is already registered with ControllerManager. Do NOT call
                // menu.Open() here: vanilla Open() calls OpenOverlayMenu with
                // whatever DefaultButtonSelected/ControllerSelectable it currently
                // sees, which may be null/0 if the game's own Start()/OnEnable()
                // opened the menu before our prefix populated those fields.
                // Navigation is maintained by EnsureCustomizationMenuNavigation
                // (SetUpSelectables) instead.
                MalumMenu.Log?.LogInfo(
                    "[CustomizationMenu] Preserved the already-open runtime menu; active selection='"
                    + (defaultSelection != null ? defaultSelection.name : "null") + "'");
                return;
            }

            if (hasActiveDefaultSelection)
            {
                MalumMenu.Log?.LogInfo(
                    "[CustomizationMenu] Preserved the already-open runtime menu; active selection='"
                    + defaultSelection.name + "'");
                return;
            }
        }
        catch (System.Exception exception)
        {
            LogCustomizationMenuError("Could not inspect runtime menu controller state", exception);
        }

        // Bypass vanilla PlayerCustomizationMenu.Open() for the runtime clone. Vanilla Open()
        // calls ControllerManager.OpenOverlayMenu with defaultSelection=null and an empty
        // selectable list, which loses our tab/navigation setup. Register directly with our
        // prepared values instead.
        try
        {
            var controllerManager = ControllerManager.Instance;
            if (controllerManager != null)
            {
                var selectableElements = menu.ControllerSelectable;
                controllerManager.OpenOverlayMenu(
                    menu.name,
                    menu.BackButton,
                    menu.DefaultButtonSelected ?? menu.BackButton,
                    selectableElements,
                    false);
                return;
            }
        }
        catch (System.Exception exception)
        {
            LogCustomizationMenuError("Could not directly open runtime menu", exception);
        }

        menu.Open();
    }

    internal static void ActivateRuntimeCustomizationMenuTab(PlayerCustomizationMenu menu)
    {
        if (menu == null) return;

        try
        {
            var tabs = menu.Tabs;
            var selectedTabIndex = menu.selectedTab;
            if (tabs == null || selectedTabIndex < 0 || selectedTabIndex >= tabs.Length)
            {
                LogCustomizationMenuError(
                    "Cannot activate the runtime menu tab: selected tab index is out of range");
                return;
            }

            var tabButton = tabs[selectedTabIndex];
            var selectedTab = tabButton != null ? tabButton.Tab : null;
            if (selectedTab == null)
            {
                LogCustomizationMenuError(
                    "Cannot activate the runtime menu tab: selected tab has no InventoryTab");
                return;
            }

            menu.OpenTab(selectedTab);
            MalumMenu.Log?.LogInfo(
                "[CustomizationMenu] Activated selected runtime tab before Open: '"
                + selectedTab.name + "'");
        }
        catch (System.Exception exception)
        {
            LogCustomizationMenuError("Could not activate the runtime menu tab before Open", exception);
        }
    }

    internal static void EnsureCustomizationMenuNavigation(PlayerCustomizationMenu menu, bool restoreMissingRuntimeState = false)
    {
        if (menu == null) return;

        try
        {
            var selectableElements = menu.ControllerSelectable;
            if (selectableElements == null)
            {
                selectableElements = new Il2CppSystem.Collections.Generic.List<UiElement>();
                menu.ControllerSelectable = selectableElements;
            }
            else
            {
                // Keep the same list object: Open() may already have passed it to the
                // controller manager before the selected tab activates its buttons.
                selectableElements.Clear();
            }

            var childElements = menu.GetComponentsInChildren<UiElement>(true);
            UiElement firstSelectable = null;
            for (int elementIndex = 0; elementIndex < childElements.Length; elementIndex++)
            {
                var element = childElements[elementIndex];
                if (element == null || !element.enabled || !element.gameObject.activeInHierarchy) continue;

                selectableElements.Add(element);
                if (firstSelectable == null) firstSelectable = element;
            }

            if (selectableElements.Count == 0)
            {
                LogCustomizationMenuError("Opened menu has no active UiElement children for controller navigation");
                return;
            }

            if (menu.DefaultButtonSelected == null
                || !menu.DefaultButtonSelected.enabled
                || !menu.DefaultButtonSelected.gameObject.activeInHierarchy)
            {
                menu.DefaultButtonSelected = firstSelectable;
            }

            // The native menu lifecycle may create controller state before the
            // selected tab's controls become active. Refresh that state now.
            bool controllerStateUpdated = false;
            var controllerManager = ControllerManager.Instance;
            if (controllerManager != null)
            {
                var menuState = controllerManager.GetMenu(menu.name);
                if (menuState == null && restoreMissingRuntimeState && menu == _runtimeCustomizationMenu)
                {
                    controllerManager.OpenOverlayMenu(
                        menu.name,
                        menu.BackButton,
                        menu.DefaultButtonSelected,
                        selectableElements);
                    menuState = controllerManager.GetMenu(menu.name);
                    MalumMenu.Log?.LogInfo(
                        "[CustomizationMenu] Restored runtime controller state with "
                        + selectableElements.Count.ToString() + " active elements");
                }

                if (menuState != null)
                {
                    controllerManager.SetUpSelectables(
                        menuState,
                        menu.DefaultButtonSelected,
                        selectableElements);
                    controllerStateUpdated = true;
                }
            }

            var defaultName = menu.DefaultButtonSelected != null
                ? menu.DefaultButtonSelected.name
                : "null";
            MalumMenu.Log?.LogInfo(
                "[CustomizationMenu] Rebuilt controller navigation with "
                + selectableElements.Count.ToString()
                + " active elements; default='" + defaultName
                + "', controllerStateUpdated=" + controllerStateUpdated.ToString());
        }
        catch (System.Exception exception)
        {
            LogCustomizationMenuError("Could not initialize menu controller navigation", exception);
        }
    }

    public static void OpenCustomizationMenuCheat()
    {
        bool toggleRequested = CheatToggles.openCustomization;
        bool hasPendingMenu = _pendingCustomizationMenu != null;
        if (!toggleRequested && !hasPendingMenu)
        {
            _runtimeCustomizationToggleRequestLogged = false;
            _runtimeCustomizationIntroGateLogged = false;
            return;
        }

        if (toggleRequested && !_runtimeCustomizationToggleRequestLogged)
        {
            _runtimeCustomizationToggleRequestLogged = true;
            MalumMenu.Log?.LogInfo(
                "[CustomizationMenu] Toggle request received; frame=" + Time.frameCount.ToString()
                + ", scene='" + SceneManager.GetActiveScene().name
                + "', gameplay=" + Utils.isInGame.ToString());
        }

        if (!IsRuntimeCustomizationOpenAllowedNow())
        {
            if (!_runtimeCustomizationIntroGateLogged)
            {
                _runtimeCustomizationIntroGateLogged = true;
                MalumMenu.Log?.LogInfo(
                    "[CustomizationMenu] Toggle deferred: gameplay intro/cutscene is still active; frame="
                    + Time.frameCount.ToString());
            }
            return;
        }

        if (_runtimeCustomizationIntroGateLogged)
        {
            _runtimeCustomizationIntroGateLogged = false;
            MalumMenu.Log?.LogInfo(
                "[CustomizationMenu] Intro gate cleared; continuing the pending toggle; frame="
                + Time.frameCount.ToString());
        }

        // The menu is instantiated during Update, so wait for Unity to run its Start setup.
        if (_pendingCustomizationMenu != null)
        {
            var menuToOpen = _pendingCustomizationMenu;
            _pendingCustomizationMenu = null;
            CheatToggles.openCustomization = false;
            PrepareRuntimeCustomizationMenuOpen(menuToOpen);

            try
            {
                // Start may adjust the cloned hierarchy, so restore its screen placement
                // after initialization and before Open takes input focus.
                if (menuToOpen == _runtimeCustomizationMenu
                    && _runtimeCustomizationTargetScene == SceneManager.GetActiveScene()
                    && !PlaceCustomizationMenuInScene(menuToOpen, _runtimeCustomizationTargetScene))
                {
                    menuToOpen.gameObject.SetActive(false);
                    try
                    {
                        if (PlayerCustomizationMenu.Instance == menuToOpen)
                        {
                            PlayerCustomizationMenu.Instance = null;
                        }
                    }
                    catch { }
                    Object.Destroy(menuToOpen.gameObject);
                    _runtimeCustomizationMenu = null;
                    _runtimeCustomizationTargetScene = default;
                    return;
                }

                if (menuToOpen == _runtimeCustomizationMenu)
                {
                    ActivateRuntimeCustomizationMenuTab(menuToOpen);
                }

                EnsureCustomizationMenuNavigation(menuToOpen);
                OpenCustomizationMenu(menuToOpen);
                EnsureCustomizationMenuNavigation(menuToOpen, restoreMissingRuntimeState: true);
                if (menuToOpen == _runtimeCustomizationMenu)
                {
                    PlaceCustomizationMenuInScene(menuToOpen, _runtimeCustomizationTargetScene);
                }
            }
            catch (System.Exception exception)
            {
                LogCustomizationMenuError("Deferred Open() failed", exception);
            }
            return;
        }

        if (!CheatToggles.openCustomization) return;

        // Cache the game's prefab while its owning main-menu scene is available.
        try
        {
            var mainMenuManager = Object.FindObjectOfType<MainMenuManager>();
            if (mainMenuManager != null)
            {
                CacheCustomizationMenuPrefab(mainMenuManager);
            }
        }
        catch (System.Exception exception)
        {
            LogCustomizationMenuError("Could not find MainMenuManager", exception);
        }

        var activeScene = SceneManager.GetActiveScene();
        bool isMainMenu = activeScene.name == "MainMenu";
        PlayerCustomizationMenu menu = null;
        bool needsInitializationFrame = false;

        // Only reuse a menu instance that belongs to the currently loaded scene.
        try
        {
            var instance = PlayerCustomizationMenu.Instance;
            if (instance != null && (instance.gameObject.scene == activeScene
                || (_runtimeCustomizationMenu == instance && _runtimeCustomizationTargetScene == activeScene)))
            {
                menu = instance;
            }
        }
        catch (System.Exception exception)
        {
            LogCustomizationMenuError("Could not inspect the existing menu instance", exception);
        }

        if (menu == null)
        {
            try
            {
                var sceneMenu = Object.FindObjectOfType<PlayerCustomizationMenu>();
                if (sceneMenu != null && (sceneMenu.gameObject.scene == activeScene
                    || (_runtimeCustomizationMenu == sceneMenu && _runtimeCustomizationTargetScene == activeScene)))
                {
                    menu = sceneMenu;
                }
            }
            catch (System.Exception exception)
            {
                LogCustomizationMenuError("Could not search the active scene for a menu", exception);
            }
        }

        if (!isMainMenu && menu == null && _runtimeCustomizationMenu != null)
        {
            try
            {
                if (_runtimeCustomizationTargetScene == activeScene)
                {
                    menu = _runtimeCustomizationMenu;
                }
            }
            catch (System.Exception exception)
            {
                LogCustomizationMenuError("Could not reuse the scene-owned menu", exception);
            }
        }

        // Outside the main menu, create a scene-owned menu from the persistent template.
        if (menu == null && _customizationMenuPrefab != null)
        {
            try
            {
                menu = Object.Instantiate(_customizationMenuPrefab);
                if (!isMainMenu)
                {
                    if (PlaceCustomizationMenuInScene(menu, activeScene))
                    {
                        _runtimeCustomizationMenu = menu;
                    }
                    else
                    {
                        Object.Destroy(menu.gameObject);
                        menu = null;
                    }
                }
                // Let Unity run Awake/Start before Open touches the menu's serialized controls.
                needsInitializationFrame = menu != null;
            }
            catch (System.Exception exception)
            {
                LogCustomizationMenuError("Could not instantiate the scene-owned menu", exception);
            }
        }

        if (menu == null && _customizationMenuPrefab == null)
        {
            LogCustomizationMenuError($"No cached prefab is available in scene '{activeScene.name}'");
        }

        if (menu != null)
        {
            try
            {
                PrepareRuntimeCustomizationMenuOpen(menu);
                if (!menu.gameObject.activeInHierarchy)
                {
                    menu.gameObject.SetActive(true);
                    needsInitializationFrame = true;
                }

                if (needsInitializationFrame)
                {
                    _pendingCustomizationMenu = menu;
                }
                else
                {
                    if (menu == _runtimeCustomizationMenu)
                    {
                        ActivateRuntimeCustomizationMenuTab(menu);
                    }

                    EnsureCustomizationMenuNavigation(menu);
                    OpenCustomizationMenu(menu);
                    EnsureCustomizationMenuNavigation(menu, restoreMissingRuntimeState: true);
                    if (menu == _runtimeCustomizationMenu)
                    {
                        PlaceCustomizationMenuInScene(menu, _runtimeCustomizationTargetScene);
                    }
                }
            }
            catch (System.Exception exception)
            {
                LogCustomizationMenuError("Could not activate or open the menu", exception);
            }
        }

        CheatToggles.openCustomization = false;
    }
}
