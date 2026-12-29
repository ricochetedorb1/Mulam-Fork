using HarmonyLib;

namespace MalumMenu;

// Found here: https://github.com/AstralKitsune/AUnlocker/blob/main/src/OptionsPatches.cs

[HarmonyPatch(typeof(NumberOption), nameof(NumberOption.Increase))]
public static class NumberOption_Increase
{
    // Increases the value of a numerical game option without limits
    public static bool Prefix(NumberOption __instance)
    {
        if (!CheatToggles.noOptionsLimits) return true;

        // Avoid bypassing imp amount and player speed restrictions in non-HnS games
        // due to anticheat restrictions
        if (!Utils.isHideNSeek && __instance.Title is StringNames.GameNumImpostors or StringNames.GamePlayerSpeed) return true;

        __instance.Value += __instance.Increment;
        __instance.UpdateValue();
        // Clamp minimum to 0
        if (__instance.Value < 0) __instance.Value = 0;
        __instance.OnValueChanged.Invoke(__instance);
        __instance.AdjustButtonsActiveState();

        return false;
    }
}

[HarmonyPatch(typeof(NumberOption), nameof(NumberOption.Decrease))]
public static class NumberOption_Decrease
{
    // Decreases the value of a numerical game option without limits
    public static bool Prefix(NumberOption __instance)
    {
        if (!CheatToggles.noOptionsLimits) return true;

        // Avoids bypassing imp amount and player speed restrictions in non-HnS games
        // due to anticheat restrictions
        if (!Utils.isHideNSeek && __instance.Title is StringNames.GameNumImpostors or StringNames.GamePlayerSpeed) return true;

        __instance.Value -= __instance.Increment;
        __instance.UpdateValue();
        // Clamp minimum to 0
        if (__instance.Value < 0) __instance.Value = 0;
        __instance.OnValueChanged.Invoke(__instance);
        __instance.AdjustButtonsActiveState();

        return false;
    }
}

[HarmonyPatch(typeof(NumberOption), nameof(NumberOption.Initialize))]
public static class NumberOption_Initialize
{
    // Sets the valid range of a numerical game option to be practically unlimited
    public static void Postfix(NumberOption __instance)
    {
        if (!CheatToggles.noOptionsLimits) return;

        // Avoids bypassing imp amount and player speed restrictions in non-HnS games
        // due to anticheat restrictions
        if (!Utils.isHideNSeek && __instance.Title is StringNames.GameNumImpostors or StringNames.GamePlayerSpeed) return;

        // Minimum value clamped to 0 (cannot go below 0)
        __instance.ValidRange = new FloatRange(0f, 999f);
    }
}
