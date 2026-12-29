using System;
using Il2CppSystem.Collections.Generic;
using UnityEngine;

namespace MalumMenu;

public class ChatTab : ITab
{
    private NetworkedPlayerInfo _whisperTargetPlayer;

    public string name => "Chat";
    public Texture2D icon => Assets.TabIcons.Chat;

    public void Draw()
    {
        GUILayout.BeginVertical(GUILayout.Width(MenuUI.windowWidth * 0.41f));

        DrawGeneral();

        GUILayout.Space(15);

        DrawTextbox();

        GUILayout.EndVertical();
    }

    private void DrawGeneral()
    {
        CheatToggles.enableChat = GUILayout.Toggle(CheatToggles.enableChat, " Enable Chat");

        CheatToggles.bypassUrlBlock = GUILayout.Toggle(CheatToggles.bypassUrlBlock, " Bypass URL Block");

        CheatToggles.lowerRateLimits = GUILayout.Toggle(CheatToggles.lowerRateLimits, " Lower Rate Limits");

        // Whisper toggle - clicking it opens the player picker once to choose the whisper target
        var whisperEnabled = GUILayout.Toggle(CheatToggles.whisper, " Whisper");
        if (whisperEnabled != CheatToggles.whisper)
        {
            CheatToggles.whisper = whisperEnabled;
            if (CheatToggles.whisper)
            {
                OpenWhisperTargetMenu();
            }
        }

        if (CheatToggles.whisper)
        {
            GUILayout.Label("Target: " + (_whisperTargetPlayer != null
                ? _whisperTargetPlayer.PlayerName
                : "none"));
        }
    }

    private void OpenWhisperTargetMenu()
    {
        var players = new List<NetworkedPlayerInfo>();
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player != null && player.Data != null)
                players.Add(player.Data);
        }

        PlayerPickMenu.OpenPlayerPickMenu(players, (Action)(() =>
        {
            _whisperTargetPlayer = PlayerPickMenu.targetPlayerData;
            CheatToggles.whisperTargetPlayerId = _whisperTargetPlayer?.PlayerId ?? byte.MaxValue;
        }));
    }

    private void DrawTextbox()
    {
        GUILayout.Label("Textbox", GUIStylePreset.TabSubtitle);

        CheatToggles.unlockCharacters = GUILayout.Toggle(CheatToggles.unlockCharacters, " Unlock Extra Characters");

        CheatToggles.longerMessages = GUILayout.Toggle(CheatToggles.longerMessages, " Allow Longer Messages");

        CheatToggles.unlockClipboard = GUILayout.Toggle(CheatToggles.unlockClipboard, " Unlock Clipboard");

        CheatToggles.extendChatHistory = GUILayout.Toggle(CheatToggles.extendChatHistory, " Longer Chat History");

        CheatToggles.darkChatUi = GUILayout.Toggle(CheatToggles.darkChatUi, " Dark Chat Theme");

        CheatToggles.clearerDisconnectReasons = GUILayout.Toggle(
            CheatToggles.clearerDisconnectReasons,
            " Clearer Disconnect Notices");
    }
}
