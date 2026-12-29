using HarmonyLib;
using InnerNet;

namespace MalumMenu;

[HarmonyPatch(typeof(GameData), nameof(GameData.ShowNotification))]
public static class GameData_ShowNotification_ClearerReasons
{
    public static bool Prefix(string playerName, DisconnectReasons reason)
    {
        if (!CheatToggles.clearerDisconnectReasons)
            return true;

        int code = (int)reason;
        string message = code switch
        {
            1 => $"{playerName} could not join because the lobby is full.",
            5 or 21 => $"{playerName} disconnected because of a version mismatch.",
            10 => $"{playerName} was removed after a cheating detection.",
            11 => $"{playerName} could not join because they were not authorized.",
            17 => $"{playerName} disconnected because of an error.",
            103 or 114 => $"{playerName} was disconnected because of platform restrictions.",
            104 => $"{playerName} was removed after the lobby was inactive.",
            110 => $"{playerName} disconnected because of a chat mode mismatch.",
            112 => $"{playerName} was removed because of account sanctions.",
            115 => $"{playerName} was removed for joining from multiple devices.",
            208 => $"{playerName} left intentionally and received a penalty.",
            215 => $"{playerName} lost connection to the server.",
            _ => $"{playerName} disconnected. Reason: {reason} (code {code})."
        };

        // Disconnect notifications can arrive before the HUD has been created or
        // after it has been torn down during a scene transition. In that case,
        // let the game's original method handle the notification.
        var hud = DestroyableSingleton<HudManager>.Instance;
        if (hud == null || hud.Notifier == null)
            return true;

        hud.Notifier.AddDisconnectMessage(message);
        return false;
    }
}
