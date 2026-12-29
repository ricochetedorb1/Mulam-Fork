using HarmonyLib;
using Hazel;
using InnerNet;
using UnityEngine;
using AmongUs.InnerNet.GameDataMessages;
using AmongUs.QuickChat;

namespace MalumMenu;

/// <summary>
/// Hydra port: Whisper.
/// Routes the local player's chat messages to a single target player only,
/// and renders a local chat bubble so the sender can see their own whisper.
/// Target player ID is set via CheatToggles.whisperTargetPlayerId (via player picker).
/// </summary>
[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.RpcSendChat))]
public static class PlayerControl_RpcSendChat_Whisper
{
    static bool Prefix(PlayerControl __instance, string chatText)
    {
        if (!CheatToggles.whisper) return true;
        if (__instance != PlayerControl.LocalPlayer) return true;
        if (!CheatToggles.whisperTargetPlayerId.HasValue) return true;

        var targetPlayerId = CheatToggles.whisperTargetPlayerId.Value;
        var targetPlayer = GetPlayerById(targetPlayerId);
        if (targetPlayer == null) return true;

        int targetClientId = AmongUsClient.Instance.GetClientIdFromCharacter(targetPlayer);

        // Send chat RPC only to the whisper target (not broadcast to everyone)
        var writer = AmongUsClient.Instance.StartRpcImmediately(
            PlayerControl.LocalPlayer.NetId, (byte)RpcCalls.SendChat,
            SendOption.Reliable, targetClientId);
        writer.Write(chatText);
        AmongUsClient.Instance.FinishRpcImmediately(writer);

        // Render local chat bubble so the sender sees their own whisper
        AddWhisperBubble(PlayerControl.LocalPlayer, targetPlayer, chatText);

        return false; // Skip original RpcSendChat (which would broadcast to everyone)
    }

    private static PlayerControl GetPlayerById(byte playerId)
    {
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player != null && player.PlayerId == playerId) return player;
        }
        return null;
    }

    private static void AddWhisperBubble(PlayerControl sender, PlayerControl target, string text)
    {
        try
        {
            var chatController = DestroyableSingleton<HudManager>.Instance.Chat;
            if (chatController == null) return;

            var bubble = chatController.GetPooledBubble();
            bubble.transform.SetParent(chatController.scroller.Inner);
            bubble.transform.localScale = Vector3.one;
            bubble.SetLeft();
            bubble.SetCosmetics(sender.Data);

            bool didVote = MeetingHud.Instance != null && MeetingHud.Instance.DidVote(sender.PlayerId);
            chatController.SetChatBubbleName(bubble, sender.Data, sender.Data.IsDead, didVote, PlayerNameColor.Get(sender.Data), null);
            bubble.SetText(text);
            bubble.AlignChildren();
            chatController.AlignAllBubbles();
            chatController.chatNotification.SetUp(sender, text);

            if (!chatController.IsOpenOrOpening && chatController.notificationRoutine == null)
            {
                chatController.notificationRoutine = chatController.StartCoroutine(chatController.BounceDot());
            }
        }
        catch
        {
            // If bubble creation fails, swallow the error
        }
    }
}

[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.RpcSendQuickChat))]
public static class PlayerControl_RpcSendQuickChat_Whisper
{
    static bool Prefix(PlayerControl __instance, QuickChatPhraseBuilderResult data)
    {
        if (!CheatToggles.whisper) return true;
        if (__instance != PlayerControl.LocalPlayer) return true;
        if (!CheatToggles.whisperTargetPlayerId.HasValue) return true;

        var targetPlayerId = CheatToggles.whisperTargetPlayerId.Value;
        var targetPlayer = GetPlayerById(targetPlayerId);
        if (targetPlayer == null) return true;

        int targetClientId = AmongUsClient.Instance.GetClientIdFromCharacter(targetPlayer);

        var writer = AmongUsClient.Instance.StartRpcImmediately(
            PlayerControl.LocalPlayer.NetId, (byte)RpcCalls.SendQuickChat,
            SendOption.Reliable, targetClientId);
        QuickChatNetData.Serialize(data, writer);
        AmongUsClient.Instance.FinishRpcImmediately(writer);

        // Render local chat bubble
        AddWhisperQuickChatBubble(PlayerControl.LocalPlayer, targetPlayer, data);

        return false;
    }

    private static PlayerControl GetPlayerById(byte playerId)
    {
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player != null && player.PlayerId == playerId) return player;
        }
        return null;
    }

    private static void AddWhisperQuickChatBubble(PlayerControl sender, PlayerControl target, QuickChatPhraseBuilderResult data)
    {
        try
        {
            var chatController = DestroyableSingleton<HudManager>.Instance.Chat;
            if (chatController == null) return;

            var bubble = chatController.GetPooledBubble();
            bubble.transform.SetParent(chatController.scroller.Inner);
            bubble.transform.localScale = Vector3.one;
            bubble.SetLeft();
            bubble.SetCosmetics(sender.Data);

            bool didVote = MeetingHud.Instance != null && MeetingHud.Instance.DidVote(sender.PlayerId);
            chatController.SetChatBubbleName(bubble, sender.Data, sender.Data.IsDead, didVote, PlayerNameColor.Get(sender.Data), null);
            bubble.SetText(data.ToChatText());
            bubble.AlignChildren();
            chatController.AlignAllBubbles();
            chatController.chatNotification.SetUp(sender, data.ToChatText());

            if (!chatController.IsOpenOrOpening && chatController.notificationRoutine == null)
            {
                chatController.notificationRoutine = chatController.StartCoroutine(chatController.BounceDot());
            }
        }
        catch
        {
        }
    }
}
