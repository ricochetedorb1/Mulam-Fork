using HarmonyLib;
using System;
using System.Collections.Generic;
using UnityEngine;
using System.Text.RegularExpressions;
using UnityEngine.UI;

namespace MalumMenu;

[HarmonyPatch(typeof(ChatController), nameof(ChatController.AddChat))]
public static class ChatController_AddChat
{
	// Prefix patch of ChatController.AddChat to receive ghost messages if CheatSettings.seeGhosts is enabled even if LocalPlayer is alive
	// Basically does what the original method did with the required modifications
	public static bool Prefix(PlayerControl sourcePlayer, string chatText, bool censor, ChatController __instance)
    {
		// Simply run original method if seeGhosts is disabled or LocalPlayer already dead
        if (!CheatToggles.seeGhosts || PlayerControl.LocalPlayer.Data.IsDead) return true;

        if (!sourcePlayer || !PlayerControl.LocalPlayer) return true;

		NetworkedPlayerInfo data = PlayerControl.LocalPlayer.Data;
		NetworkedPlayerInfo data2 = sourcePlayer.Data;

		if (data2 == null || data == null) return true; // Remove isDead check for LocalPlayer

		ChatBubble pooledBubble = __instance.GetPooledBubble();

		try
		{
			pooledBubble.transform.SetParent(__instance.scroller.Inner);
			pooledBubble.transform.localScale = Vector3.one;
			bool flag = sourcePlayer == PlayerControl.LocalPlayer;
			if (flag)
			{
				pooledBubble.SetRight();
			}
			else
			{
				pooledBubble.SetLeft();
			}
			bool didVote = MeetingHud.Instance && MeetingHud.Instance.DidVote(sourcePlayer.PlayerId);
			pooledBubble.SetCosmetics(data2);
			__instance.SetChatBubbleName(pooledBubble, data2, data2.IsDead, didVote, PlayerNameColor.Get(data2), null);
			if (censor && AmongUs.Data.DataManager.Settings.Multiplayer.CensorChat)
			{
				chatText = BlockedWords.CensorWords(chatText, false);
			}
			pooledBubble.SetText(chatText);
			pooledBubble.AlignChildren();
			__instance.AlignAllBubbles();
			if (!__instance.IsOpenOrOpening && __instance.notificationRoutine == null)
			{
				__instance.notificationRoutine = __instance.StartCoroutine(__instance.BounceDot());
			}
			if (!flag && !__instance.IsOpenOrOpening)
			{
				SoundManager.Instance.PlaySound(__instance.messageSound, false).pitch = 0.5f + sourcePlayer.PlayerId / 15f;
				__instance.chatNotification.SetUp(sourcePlayer, chatText);
			}
		}
		catch (Exception message)
		{
			ChatController.Logger.Error(message.ToString(), null);
			__instance.chatBubblePool.Reclaim(pooledBubble);
		}

        return false; // Skips the original method completly
    }
}

[HarmonyPatch(typeof(ChatController), nameof(ChatController.Update))]
public static class ChatController_Update
{
    private static readonly Dictionary<int, Color> OriginalUiColors = new();

    // Postfix patch of ChatController.Update to unlock longer message length
    public static void Postfix(ChatController __instance)
    {
        //__instance.freeChatField.textArea.allowAllCharacters = CheatToggles.chatJailbreak; // Not really used by the game's code, but I include it anyway
        //__instance.freeChatField.textArea.AllowSymbols = true; // Allow sending certain symbols
        //__instance.freeChatField.textArea.AllowEmail = CheatToggles.chatJailbreak; // Allow sending email addresses when chatJailbreak is enabled
        //__instance.freeChatField.textArea.AllowPaste = CheatToggles.chatJailbreak; // Allow pasting from clipboard in chat when chatJailbreak is enabled

        if (CheatToggles.longerMessages)
		{
			// Increasing the maximum length by 20 characters still avoids anticheat kicks
            __instance.freeChatField.textArea.characterLimit = 120;
        }
		else
		{
            __instance.freeChatField.textArea.characterLimit = 100;
        }

        ApplyDarkTheme(__instance);
        ChatBubble_DarkTheme.ApplyControllerTheme(__instance);
        ChatController_ExtendHistory.Apply(__instance);
    }

    private static void ApplyDarkTheme(ChatController instance)
    {
        if (instance == null) return;

        Color darkBackground = new Color32(40, 40, 40, 255);

        if (instance.freeChatField != null)
        {
            var freeChat = (AbstractChatInputField)instance.freeChatField;
            if (freeChat.background != null)
            {
                Color originalColor = GetOriginalColor(freeChat.background, freeChat.background.color);
                freeChat.background.color = CheatToggles.darkChatUi
                    ? darkBackground
                    : originalColor;
            }

            if (instance.freeChatField.textArea?.outputText != null)
            {
                var outputText = (Graphic)instance.freeChatField.textArea.outputText;
                Color originalColor = GetOriginalColor(outputText, outputText.color);
                outputText.color = CheatToggles.darkChatUi
                    ? Color.white
                    : originalColor;
            }
        }

        if (instance.quickChatField != null)
        {
            var quickChat = (AbstractChatInputField)instance.quickChatField;
            if (quickChat.background != null)
            {
                Color originalColor = GetOriginalColor(quickChat.background, quickChat.background.color);
                quickChat.background.color = CheatToggles.darkChatUi
                    ? darkBackground
                    : originalColor;
            }

            if (instance.quickChatField.text != null)
            {
                var quickChatText = (Graphic)instance.quickChatField.text;
                Color originalColor = GetOriginalColor(quickChatText, quickChatText.color);
                quickChatText.color = CheatToggles.darkChatUi
                    ? Color.white
                    : originalColor;
            }
        }
    }

    private static Color GetOriginalColor(Component component, Color currentColor)
    {
        int instanceId = component.GetInstanceID();
        if (!OriginalUiColors.TryGetValue(instanceId, out Color originalColor))
            OriginalUiColors[instanceId] = originalColor = currentColor;
        return originalColor;
    }
}

[HarmonyPatch(typeof(ChatController), nameof(ChatController.Awake))]
public static class ChatController_ExtendHistory
{
    private static int _originalPoolSize = -1;

    public static void Postfix(ChatController __instance)
    {
        Apply(__instance);
    }

    public static void Apply(ChatController instance)
    {
        if (instance?.chatBubblePool == null) return;

        if (_originalPoolSize < 0)
            _originalPoolSize = instance.chatBubblePool.poolSize;

        instance.chatBubblePool.poolSize = CheatToggles.extendChatHistory
            ? 50
            : _originalPoolSize;
    }
}

[HarmonyPatch(typeof(ChatBubble), nameof(ChatBubble.SetText))]
public static class ChatBubble_DarkTheme
{
    private readonly record struct OriginalColors(Color Background, Color Text);
    private static readonly Dictionary<int, OriginalColors> VanillaColors = new();
    private static bool? _lastMode;

    public static void Postfix(ChatBubble __instance)
    {
        Apply(__instance);
    }

    public static void ApplyControllerTheme(ChatController controller)
    {
        if (controller?.scroller?.Inner == null || _lastMode == CheatToggles.darkChatUi)
            return;

        foreach (var bubble in controller.scroller.Inner.GetComponentsInChildren<ChatBubble>(true))
            Apply(bubble);

        _lastMode = CheatToggles.darkChatUi;
    }

    private static void Apply(ChatBubble bubble)
    {
        if (bubble == null || bubble.Background == null || bubble.TextArea == null)
            return;

        int instanceId = bubble.GetInstanceID();
        if (!VanillaColors.TryGetValue(instanceId, out OriginalColors original))
        {
            original = new OriginalColors(bubble.Background.color, bubble.TextArea.color);
            VanillaColors[instanceId] = original;
        }

        if (CheatToggles.darkChatUi)
        {
            bubble.Background.color = new Color32(38, 38, 38, 255);
            bubble.TextArea.color = Color.white;
        }
        else
        {
            bubble.Background.color = original.Background;
            bubble.TextArea.color = original.Text;
        }
    }
}

[HarmonyPatch(typeof(ChatController), nameof(ChatController.SendChat))]
public static class ChatController_SendChat
{
    // Postfix patch of ChatController.SendChat to unlock lower chat rate limits
    public static void Postfix(ChatController __instance)
    {
        if (!CheatToggles.lowerRateLimits) return;

		if (__instance.timeSinceLastMessage == 0f)
		{
			// Decreasing rate limit by 1 sec max still avoids anticheat kicks
			__instance.timeSinceLastMessage += 1f;
		}
    }
}

[HarmonyPatch(typeof(ChatController), nameof(ChatController.SendFreeChat))]
public static class ChatController_SendFreeChat
{
    // Prefix patch of ChatController.SendFreeChat to allow sending URLs without being censored
    public static bool Prefix(ChatController __instance)
    {
		// Only works if CheatSettings.bypassUrlBlock is enabled
        if (!CheatToggles.bypassUrlBlock) return true;

        string text = __instance.freeChatField.Text;

        // Replace periods in URLs and email addresses with commas to avoid censorship
        string modifiedText = CensorUrlsAndEmails(text);

        PlayerControl.LocalPlayer.RpcSendChat(modifiedText);

        return false;
    }

    private static string CensorUrlsAndEmails(string text)
    {
        // Regular expression pattern to match URLs and email addresses
        string pattern = @"(http[s]?://)?([a-zA-Z0-9-]+\.)+[a-zA-Z]{2,6}(/[\w-./?%&=]*)?|([a-zA-Z0-9_.+-]+@[a-zA-Z0-9-]+\.[a-zA-Z0-9-.]+)";
        Regex regex = new Regex(pattern);

        // Censor periods in each match
        return regex.Replace(text, match =>
        {
            var censored = match.Value;
            censored = censored.Replace('.', ',');
            return censored;
        });
    }
}
