using HarmonyLib;

namespace MalumMenu;

[HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
public static class HudManager_Update_ZoomOut
{
    public static void Postfix(HudManager __instance)
    {
        if (__instance == null) return;

        __instance.ShadowQuad.gameObject.SetActive(!MalumESP.IsFullbrightActive());

        if (CheatToggles.enableChat)
        {
            __instance.Chat.gameObject.SetActive(true);
        }
        else if (Utils.IsChatUiActive())
        {
            __instance.Chat.gameObject.SetActive(true);
        }
        else
        {
            Utils.CloseChat();
            __instance.Chat.gameObject.SetActive(false);
        }

        MalumCheats.UseVentCheat(__instance);
        MalumESP.ZoomOut(__instance);
        MalumESP.FreecamCheat();
    }
}
