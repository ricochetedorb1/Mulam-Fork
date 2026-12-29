using HarmonyLib;
using AmongUs.Data;
using AmongUs.Data.Player;
using UnityEngine;
using System;
using System.Security.Cryptography;
using InnerNet;
using System.Collections.Generic;
using System.Reflection;

namespace MalumMenu;

[HarmonyPatch(typeof(Constants), nameof(Constants.GetPlatformData))]
public static class Constants_GetPlatformData
{
    public static void Postfix(ref PlatformSpecificData __result)
    {
        if (Utils.StringToPlatformType(MalumMenu.spoofPlatform.Value, out Platforms? platformType))
        {
            __result = new PlatformSpecificData
            {
                Platform = (Platforms)platformType,
                PlatformName = Constants.GetPlatformName()
            };
        }
    }
}

[HarmonyPatch(typeof(GameData), nameof(GameData.HandleDisconnect), new[] { typeof(PlayerControl), typeof(DisconnectReasons) })]
public static class GameData_HandleDisconnect
{
    public static HashSet<int> disconnectQueue = new();

    public static void Prefix(PlayerControl player)
    {
        HostRoleSwapManager.OnPlayerDisconnected(player);

        if (!CheatToggles.runOverload) return;

        NetworkedPlayerInfo playerData = player?.Data;
        if (playerData == null) return;

        bool isTarget = OverloadUI.currentTargets.Contains(playerData);

        if (isTarget) disconnectQueue.Add(playerData.ClientId);
    }

    public static void Postfix(PlayerControl player)
    {
        if (!CheatToggles.runOverload) return;

        NetworkedPlayerInfo playerData = player?.Data;
        if (playerData == null) return;

        int clientId = player.Data.ClientId;

        if (disconnectQueue.Contains(clientId))
        {
            OverloadUI.numSuccesses++;

            if (CheatToggles.olLogDisconnect)
            {
                int total = OverloadUI.currentTargets.Count
                            + OverloadUI.numSuccesses
                            - disconnectQueue.Count;

                string colorStr = ColorUtility.ToHtmlStringRGB(Color.green);

                OverloadUI.LogConsole($"> <b><color=#{colorStr}>!! {playerData.DefaultOutfit.PlayerName} (ID : {playerData.ClientId}) Disconnected !! - [{OverloadUI.numSuccesses}/{total}]</color></b>");
            }

            disconnectQueue.Remove(clientId);
        }
    }
}

[HarmonyPatch(typeof(FreeChatInputField), nameof(FreeChatInputField.UpdateCharCount))]
public static class FreeChatInputField_UpdateCharCount
{
    public static void Postfix(FreeChatInputField __instance)
    {
        if (!CheatToggles.longerMessages) return;

        int length = __instance.textArea.text.Length;
        __instance.charCountText.SetText($"{length}/{__instance.textArea.characterLimit}");

        if (length < 90)
        {
            __instance.charCountText.color = Color.black;
        }
        else if (length < 120)
        {
            __instance.charCountText.color = new Color(1f, 1f, 0f, 1f);
        }
        else
        {
            __instance.charCountText.color = Color.red;
        }
    }
}

[HarmonyPatch(typeof(ChatBubble), nameof(ChatBubble.SetName))]
public static class ChatBubble_SetName
{
    public static void Postfix(ChatBubble __instance, string playerName)
    {
        // Only affect normal chat messages, not "player has voted" chat notes.
        if (playerName == __instance.playerInfo.PlayerName)
        {
            MalumESP.ChatNametags(__instance);
        }
    }
}

[HarmonyPatch(typeof(SystemInfo), nameof(SystemInfo.deviceUniqueIdentifier), MethodType.Getter)]
public static class SystemInfo_deviceUniqueIdentifier_Getter
{
    public static void Postfix(ref string __result)
    {
        if (!MalumMenu.spoofDeviceId.Value) return;

        var bytes = new byte[16];
        using (var rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(bytes);
        }

        __result = BitConverter.ToString(bytes).Replace("-", "").ToLower();
    }
}

// [HarmonyPatch(typeof(VersionShower), nameof(VersionShower.Start))]
public static class VersionShower_Start
{
    public static void Postfix(VersionShower __instance)
    {
        if (MalumMenu.inStealthMode || MalumMenu.isPanicked) return;

        if (MalumMenu.supportedAU.Contains(Application.version))
        {
            __instance.text.text = $"MalumMenu v{MalumMenu.malumVersion} (v{Application.version})";
        }
        else
        {
            __instance.text.text = $"MalumMenu v{MalumMenu.malumVersion} (<color=red>v{Application.version}</color>)";
        }
    }
}

[HarmonyPatch(typeof(PingTracker), nameof(PingTracker.Update))]
public static class PingTracker_Update
{
    public static void Postfix(PingTracker __instance)
    {
        if (MalumMenu.inStealthMode)
        {
            __instance.text.alignment = TMPro.TextAlignmentOptions.TopLeft;
            return;
        }

        __instance.text.alignment = TMPro.TextAlignmentOptions.Center;

        int ping = Utils.GetPing();
        string pingText = Utils.GetColoredPingText($"PING: {ping} ms", ping);

        if (AmongUsClient.Instance.IsGameStarted)
        {
            __instance.aspectPosition.DistanceFromEdge = new Vector3(-0.21f, 0.50f, 0f);
            __instance.text.text = $"Forked by RicochetedOrb ~ {pingText}";
            return;
        }

        __instance.text.text = $"Forked by RicochetedOrb\n{pingText}";
    }
}

[HarmonyPatch(typeof(DisconnectPopup), nameof(DisconnectPopup.DoShow))]
public static class DisconnectPopup_DoShow
{
    public static void Postfix(DisconnectPopup __instance)
    {
        if (!CheatToggles.copyLobbyCodeOnDisconnect) return;

        GUIUtility.systemCopyBuffer = AmongUsClient_OnGameJoined.lastGameIdString;

        __instance.SetText(__instance._textArea.text + "\n\n<size=60%>Lobby code has been copied to the clipboard</size>");
    }
}

[HarmonyPatch(typeof(PlayerBanData), nameof(PlayerBanData.BanMinutesLeft), MethodType.Getter)]
public static class PlayerBanData_BanMinutesLeft_Getter
{
    public static void Postfix(PlayerBanData __instance, ref int __result)
    {
        if (!CheatToggles.avoidPenalties) return;

        __instance.BanPoints = 0f;
        __result = 0;
    }
}

[HarmonyPatch(typeof(FullAccount), nameof(FullAccount.CanSetCustomName))]
public static class FullAccount_CanSetCustomName
{
    public static void Prefix(ref bool canSetName)
    {
        if (CheatToggles.unlockFeatures)
        {
            canSetName = true;
        }
    }
}

[HarmonyPatch(typeof(AccountManager), nameof(AccountManager.CanPlayOnline))]
public static class AccountManager_CanPlayOnline
{
    public static void Postfix(ref bool __result)
    {
        if (CheatToggles.unlockFeatures)
        {
            __result = true;
        }
    }
}

[HarmonyPatch(typeof(InnerNetClient), nameof(InnerNetClient.JoinGame))]
public static class InnerNetClient_JoinGame
{
    public static void Prefix()
    {
        if (CheatToggles.unlockFeatures)
        {
            DataManager.Player.Account.LoginStatus = EOSManager.AccountLoginStatus.LoggedIn;
        }
    }
}

[HarmonyPatch(typeof(GameManager), nameof(GameManager.CheckTaskCompletion))]
public static class GameManager_CheckTaskCompletion
{
    public static bool Prefix(ref bool __result)
    {
        if (!CheatToggles.noGameEnd) return true;

        __result = false;
        return false;
    }
}

[HarmonyPatch(typeof(Mushroom), nameof(Mushroom.FixedUpdate))]
public static class Mushroom_FixedUpdate
{
    public static void Postfix(Mushroom __instance)
    {
        MalumESP.SporeCloudVision(__instance);
    }
}

// Found here: https://github.com/g0aty/SickoMenu/blob/main/hooks/PlainDoor.cpp
[HarmonyPatch(typeof(DoorBreakerGame), nameof(DoorBreakerGame.Start))]
public static class DoorBreakerGame_Start
{
    public static bool Prefix(DoorBreakerGame __instance)
    {
        if (!CheatToggles.autoOpenDoorsOnUse) return true;

        DoorsHandler.OpenDoor(__instance.MyDoor);
        __instance.MyDoor.SetDoorway(true);
        __instance.Close();

        return false;
    }
}

// Found here: https://github.com/g0aty/SickoMenu/blob/main/hooks/PlainDoor.cpp
[HarmonyPatch(typeof(DoorCardSwipeGame), nameof(DoorCardSwipeGame.Begin))]
public static class DoorCardSwipeGame_Begin
{
    public static bool Prefix(DoorCardSwipeGame __instance)
    {
        if (!CheatToggles.autoOpenDoorsOnUse) return true;

        DoorsHandler.OpenDoor(__instance.MyDoor);
        __instance.MyDoor.SetDoorway(true);
        __instance.Close();

        return false;
    }
}

// Found here: https://github.com/g0aty/SickoMenu/blob/main/hooks/PlainDoor.cpp
[HarmonyPatch(typeof(MushroomDoorSabotageMinigame), nameof(MushroomDoorSabotageMinigame.Begin))]
public static class MushroomDoorSabotageMinigame_Begin
{
    public static bool Prefix(MushroomDoorSabotageMinigame __instance)
    {
        if (!CheatToggles.autoOpenDoorsOnUse) return true;

        __instance.FixDoorAndCloseMinigame();

        return false;
    }
}

// NEEDS FIX : Blocks usage of consoles to which impostor
// has access to (like those to fix sabotages) when cheat is disabled

// [HarmonyPatch(typeof(Console), nameof(Console.CanUse))]
// public static class Console_CanUse
// {
//     public static void Prefix(Console __instance)
//     {
//         __instance.AllowImpostor = CheatToggles.impostorTasks;
//     }
// }

[HarmonyPatch(typeof(IntroCutscene), "CoBegin")]
public static class IntroCutscene_CoBegin
{
    public static void Prefix()
    {
        if (!Utils.isHost || !CheatToggles.forcedRole.HasValue) return;

        var forcedRole = CheatToggles.forcedRole.Value;

        if (PlayerControl.LocalPlayer.Data.RoleType == forcedRole)
        {
            return;
        }

        PlayerControl roleSwapTarget = null;
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player.Data.RoleType != forcedRole) continue;
            roleSwapTarget = player;
            break;
        }

        DestroyableSingleton<RoleManager>.Instance.SetRole(PlayerControl.LocalPlayer, forcedRole);

        if (roleSwapTarget != null)
        {
            DestroyableSingleton<RoleManager>.Instance.SetRole(roleSwapTarget, PlayerControl.LocalPlayer.Data.RoleType);
        }
    }
}

// Found here: https://github.com/g0aty/SickoMenu/blob/main/hooks/LobbyBehaviour.cpp
[HarmonyPatch(typeof(GameContainer), nameof(GameContainer.SetupGameInfo))]
public static class GameContainer_SetupGameInfo
{
    public static void Postfix(GameContainer __instance)
    {
        if (!CheatToggles.seeLobbyInfo) return;

        const string separator = "<#0000>000000000000000</color>";

        var trueHostName = __instance.gameListing.TrueHostName;
        var age = __instance.gameListing.Age;
        var lobbyTime = $"Age: {age / 60}:{(age % 60 < 10 ? "0" : "")}{age % 60}";
        var platform = Utils.PlatformTypeToString(__instance.gameListing.Platform);

        __instance.capacity.text = $"<size=40%>{separator}\n{trueHostName}\n{__instance.capacity.text}\n" +
                                   $"<#fb0>{GameCode.IntToGameName(__instance.gameListing.GameId)}</color>\n" +
                                   $"<#b0f>{platform}</color>\n{lobbyTime}\n{separator}</size>";
    }
}

[HarmonyPatch(typeof(BanMenu), nameof(BanMenu.SetVisible))]
public static class BanMenu_SetVisible
{
    public static bool Prefix(BanMenu __instance, bool show)
    {
        if (!Utils.isHost) return true;

        show &= PlayerControl.LocalPlayer && PlayerControl.LocalPlayer.Data != null;

        __instance.BanButton.gameObject.SetActive(true);
        __instance.KickButton.gameObject.SetActive(true);
        __instance.MenuButton.gameObject.SetActive(show);

        return false;
    }
}

[HarmonyPatch(typeof(IGameOptionsExtensions), nameof(IGameOptionsExtensions.GetAdjustedNumImpostors))]
public static class IGameOptionsExtensions_GetAdjustedNumImpostors
{
    public static bool Prefix(ref int __result)
    {
        if (!CheatToggles.noOptionsLimits) return true;

        __result = GameOptionsManager.Instance.CurrentGameOptions.NumImpostors;

        return false;
    }
}

[HarmonyPatch(typeof(MatchInfoHudButton), nameof(MatchInfoHudButton.Update))]
public static class MatchInfoHudButton_Update
{
    public static bool Prefix(MatchInfoHudButton __instance)
    {
        if (CheatToggles.enableChat)
        {
            __instance.aspectPosition.DistanceFromEdge = MatchInfoHudButton.adjustedDistanceFromEdge;
            return false;
        }

        return true;
    }
}

[HarmonyPatch(typeof(PlayerPurchasesData), nameof(PlayerPurchasesData.GetPurchase))]
public static class PlayerPurchasesData_GetPurchase
{
    public static void Postfix(ref bool __result)
    {
        if (!CheatToggles.freeCosmetics) return;

        __result = true;
    }
}

[HarmonyPatch]
public static class PassiveUiElement_Patches
{
    [HarmonyPrefix]
    [HarmonyPatch(typeof(PassiveButton), nameof(PassiveButton.ReceiveClickDown))]
    [HarmonyPatch(typeof(PassiveButton), nameof(PassiveButton.ReceiveClickUp))]
    [HarmonyPatch(typeof(PassiveButton), nameof(PassiveButton.ReceiveMouseOver))]
    [HarmonyPatch(typeof(GameOptionButton), nameof(GameOptionButton.ReceiveClickDown))]
    [HarmonyPatch(typeof(GameOptionButton), nameof(GameOptionButton.ReceiveClickUp))]
    [HarmonyPatch(typeof(GameOptionButton), nameof(GameOptionButton.ReceiveMouseOver))]
    [HarmonyPatch(typeof(SlideBar), nameof(SlideBar.ReceiveClickDrag))]
    [HarmonyPatch(typeof(Scrollbar), nameof(Scrollbar.ReceiveClickDrag))]
    [HarmonyPatch(typeof(Scroller), nameof(Scroller.UpdateScrollBars))]

    public static bool Prefix()
    {
        if (MalumMenu.menuAllowClickThrough.Value) return true;

        Vector2 mousePosition = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);

        return !((MenuUI.isGUIActive && MenuUI.windowRect.Contains(mousePosition)) ||
                 (CheatToggles.showConsole && ConsoleUI.windowRect.Contains(mousePosition)) ||
                 (CheatToggles.showDoorsMenu && DoorsUI.windowRect.Contains(mousePosition)) ||
                 (CheatToggles.showOverload && OverloadUI.windowRect.Contains(mousePosition)) ||
                 (CheatToggles.showProtectMenu && ProtectUI.windowRect.Contains(mousePosition)) ||
                 (CheatToggles.showTasksMenu && TasksUI.windowRect.Contains(mousePosition)));
    }
}

[HarmonyPatch(typeof(PlayerCustomizationMenu), nameof(PlayerCustomizationMenu.Open))]
public static class PlayerCustomizationMenu_Open_RuntimeCustomizationPrepare
{
    // Return false to skip vanilla Open() for our runtime clone. Vanilla Open() calls
    // ControllerManager.OpenOverlayMenu with defaultSelection=null and an empty
    // selectable list, which loses our tab/navigation setup. We register directly with
    // prepared values in OpenCustomizationMenu() instead.
    public static bool Prefix(PlayerCustomizationMenu __instance)
    {
        var runtimeMenu = MalumCheats.GetRuntimeCustomizationMenu();
        if (runtimeMenu != null && __instance != null && __instance.name == runtimeMenu.name)
        {
            MalumCheats.PrepareRuntimeCustomizationMenuNativeOpen(__instance);
            return false;
        }
        return true;
    }
}

[HarmonyPatch(typeof(PlayerCustomizationMenu), nameof(PlayerCustomizationMenu.Close))]
public static class PlayerCustomizationMenu_Close_RuntimeCustomizationKeepOpen
{
    public static void Postfix(PlayerCustomizationMenu __instance, bool canMove)
    {
        MalumCheats.NoteRuntimeCustomizationCloseCompleted(__instance, canMove);
    }
}

[HarmonyPatch(typeof(PlayerCustomizationMenu), nameof(PlayerCustomizationMenu.OnDisable))]
public static class PlayerCustomizationMenu_OnDisable_RuntimeCustomizationTrace
{
    public static void Postfix(PlayerCustomizationMenu __instance)
    {
        MalumCheats.NoteRuntimeCustomizationMenuLifecycle(__instance, "OnDisable");
    }
}

[HarmonyPatch(typeof(PlayerCustomizationMenu), nameof(PlayerCustomizationMenu.OnDestroy))]
public static class PlayerCustomizationMenu_OnDestroy_RuntimeCustomizationTrace
{
    public static void Postfix(PlayerCustomizationMenu __instance)
    {
        MalumCheats.NoteRuntimeCustomizationMenuLifecycle(__instance, "OnDestroy");
    }
}

[HarmonyPatch(typeof(PlayerCustomizationMenu), nameof(PlayerCustomizationMenu.DestroyObj))]
public static class PlayerCustomizationMenu_DestroyObj_RuntimeCustomizationKeepOpen
{
    public static bool Prefix(PlayerCustomizationMenu __instance)
    {
        return MalumCheats.AllowRuntimeCustomizationDestroy(__instance);
    }
}

[HarmonyPatch]
public static class UnityEngine_Object_Destroy_RuntimeCustomizationGuard
{
    [HarmonyPrefix]
    [HarmonyPatch(typeof(UnityEngine.Object), nameof(UnityEngine.Object.Destroy), new[] { typeof(UnityEngine.Object) })]
    [HarmonyPatch(typeof(UnityEngine.Object), nameof(UnityEngine.Object.Destroy), new[] { typeof(UnityEngine.Object), typeof(float) })]
    public static bool DestroyPrefix(UnityEngine.Object __0)
    {
        return MalumCheats.AllowRuntimeCustomizationObjectDestroy(__0, "Object.Destroy");
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(UnityEngine.Object), nameof(UnityEngine.Object.DestroyImmediate), new[] { typeof(UnityEngine.Object) })]
    [HarmonyPatch(typeof(UnityEngine.Object), nameof(UnityEngine.Object.DestroyImmediate), new[] { typeof(UnityEngine.Object), typeof(bool) })]
    public static bool DestroyImmediatePrefix(UnityEngine.Object __0)
    {
        return MalumCheats.AllowRuntimeCustomizationObjectDestroy(__0, "Object.DestroyImmediate");
    }
}

[HarmonyPatch(typeof(PassiveButton), nameof(PassiveButton.ReceiveClickUp))]
public static class PassiveButton_RuntimeCustomizationBackButtonClose
{
    public static void Prefix(PassiveButton __instance)
    {
        MalumCheats.NoteRuntimeCustomizationBackButtonClick(__instance);
    }
}

[HarmonyPatch(typeof(ControllerManager), nameof(ControllerManager.CloseOverlayMenu))]
public static class ControllerManager_CloseOverlayMenu_RuntimeCustomizationKeepOpen
{
    public static bool Prefix(string menuName, out bool __state)
    {
        bool allowNativeClose = MalumCheats.AllowRuntimeCustomizationOverlayClose(menuName);
        __state = !allowNativeClose;
        return allowNativeClose;
    }

    public static void Postfix(string menuName, bool __state)
    {
        if (__state) return;
        MalumCheats.NoteRuntimeCustomizationOverlayClosed(menuName);
    }
}

[HarmonyPatch(typeof(ControllerManager), nameof(ControllerManager.OpenSpecificMenu), new[] { typeof(string) })]
public static class ControllerManager_OpenSpecificMenu_RuntimeCustomizationRecovery
{
    public static bool Prefix(ControllerManager __instance, string menuNameToOpen)
    {
        return !MalumCheats.TryRecoverRuntimeCustomizationMenuFromSpecificMenu(
            __instance,
            menuNameToOpen);
    }
}

[HarmonyPatch(
    typeof(Innersloth.DebugTool.DebugTool),
    nameof(Innersloth.DebugTool.DebugTool.LogMessageReceived),
    new[] { typeof(string), typeof(string), typeof(UnityEngine.LogType) })]
public static class DebugTool_RuntimeCustomizationNullReferenceTrace
{
    public static void Postfix(string log, string stacktrace, UnityEngine.LogType type)
    {
        MalumCheats.CaptureRuntimeCustomizationNullReference(log, stacktrace, type);
    }
}

// ---------------------------------------------------------------------------
// Patch ALL OpenOverlayMenu overloads so the runtime menu is always registered
// with our prepared navigation values instead of null/zero.
// ---------------------------------------------------------------------------

[HarmonyPatch(typeof(ControllerManager), nameof(ControllerManager.OpenOverlayMenu), new[] { typeof(string), typeof(UiElement) })]
public static class ControllerManager_OpenOverlayMenu_2Param_RuntimeCustomization
{
    public static bool Prefix(string menuName, UiElement backButton)
    {
        var runtimeMenu = MalumCheats.GetRuntimeCustomizationMenu();
        if (runtimeMenu != null && menuName == runtimeMenu.name)
        {
            var controllerManager = ControllerManager.Instance;
            if (controllerManager != null && controllerManager.GetMenu(runtimeMenu.name) != null)
            {
                return false;
            }

            // Build the selectable list from active children, not from ControllerSelectable
            // (which may be empty if the tab wasn't activated yet).
            var selectableList = ControllerManager_CloseAndResetAll_RuntimeCustomizationFixup.BuildRuntimeSelectableList(runtimeMenu);
            controllerManager.OpenOverlayMenu(
                runtimeMenu.name,
                runtimeMenu.BackButton,
                runtimeMenu.DefaultButtonSelected ?? runtimeMenu.BackButton,
                selectableList,
                false);
            return false;
        }
        return true;
    }
}

[HarmonyPatch(typeof(ControllerManager), nameof(ControllerManager.OpenOverlayMenu), new[] { typeof(string), typeof(UiElement), typeof(UiElement) })]
public static class ControllerManager_OpenOverlayMenu_3Param_RuntimeCustomization
{
    public static bool Prefix(string menuName, UiElement backButton, UiElement defaultSelection)
    {
        var runtimeMenu = MalumCheats.GetRuntimeCustomizationMenu();
        if (runtimeMenu != null && menuName == runtimeMenu.name)
        {
            var controllerManager = ControllerManager.Instance;
            if (controllerManager != null && controllerManager.GetMenu(runtimeMenu.name) != null)
            {
                return false;
            }

            var selectableList = ControllerManager_CloseAndResetAll_RuntimeCustomizationFixup.BuildRuntimeSelectableList(runtimeMenu);
            controllerManager.OpenOverlayMenu(
                runtimeMenu.name,
                runtimeMenu.BackButton,
                runtimeMenu.DefaultButtonSelected ?? runtimeMenu.BackButton,
                selectableList,
                false);
            return false;
        }
        return true;
    }
}

[HarmonyPatch(typeof(ControllerManager), nameof(ControllerManager.OpenOverlayMenu), new[] { typeof(string), typeof(UiElement), typeof(UiElement), typeof(Il2CppSystem.Collections.Generic.List<UiElement>), typeof(bool) })]
public static class ControllerManager_OpenOverlayMenu_5Param_RuntimeCustomization
{
    public static bool Prefix(string menuName, UiElement backButton, ref UiElement defaultSelection, ref Il2CppSystem.Collections.Generic.List<UiElement> selectableElements, bool gridNav)
    {
        var runtimeMenu = MalumCheats.GetRuntimeCustomizationMenu();
        if (runtimeMenu != null && menuName == runtimeMenu.name)
        {
            var controllerManager = ControllerManager.Instance;
            if (controllerManager != null && controllerManager.GetMenu(runtimeMenu.name) != null)
            {
                return false;
            }

            // Always substitute our prepared values, built from active children.
            defaultSelection = runtimeMenu.DefaultButtonSelected ?? runtimeMenu.BackButton;
            selectableElements = ControllerManager_CloseAndResetAll_RuntimeCustomizationFixup.BuildRuntimeSelectableList(runtimeMenu);
        }
        return true;
    }
}

[HarmonyPatch(typeof(ControllerManager), nameof(ControllerManager.ResetAll))]
public static class ControllerManager_ResetAll_RuntimeCustomizationFixup
{
    public static void Prefix()
    {
        MalumCheats.NoteRuntimeCustomizationControllerReset("prefix");
    }

    public static void Postfix()
    {
        MalumCheats.NoteRuntimeCustomizationControllerReset("ResetAll postfix");
    }
}

[HarmonyPatch(typeof(ControllerManager), nameof(ControllerManager.CloseAndResetAll))]
public static class ControllerManager_CloseAndResetAll_RuntimeCustomizationFixup
{
    public static void Prefix()
    {
        MalumCheats.NoteRuntimeCustomizationControllerReset("CloseAndResetAll prefix");
    }

    public static void Postfix()
    {
        MalumCheats.NoteRuntimeCustomizationControllerReset("CloseAndResetAll postfix");
    }

    // Builds the active selectable element list from the runtime menu's children.
    // This is more reliable than ControllerSelectable which may be empty if the tab
    // wasn't activated yet when OpenOverlayMenu is called.
    internal static Il2CppSystem.Collections.Generic.List<UiElement> BuildRuntimeSelectableList(PlayerCustomizationMenu menu)
    {
        var list = new Il2CppSystem.Collections.Generic.List<UiElement>();
        if (menu == null) return list;

        try
        {
            // Activate the selected tab first so its children are active and findable.
            MalumCheats.ActivateRuntimeCustomizationMenuTab(menu);

            var children = menu.GetComponentsInChildren<UiElement>(true);
            for (int i = 0; i < children.Length; i++)
            {
                var child = children[i];
                if (child != null && child.enabled && child.gameObject.activeInHierarchy)
                {
                    list.Add(child);
                }
            }
        }
        catch { }

        return list;
    }
}
