using HarmonyLib;

namespace MalumMenu;

[HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start))]
public static class MainMenuManager_Start_CacheCustomizationPrefab
{
    public static void Postfix(MainMenuManager __instance)
    {
        MalumCheats.CacheCustomizationMenuPrefab(__instance);
    }
}
