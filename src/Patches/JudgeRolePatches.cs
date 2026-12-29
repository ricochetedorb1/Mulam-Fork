using HarmonyLib;
using AmongUs.GameOptions;
using InnerNet;

namespace MalumMenu;

// Stores the fake overrule state so MeetingHud can read it server-side.
public static class FakeJudgeOverrule
{
    public static bool Active;
    public static PlayerId OverruledPlayerId;
    public static ushort OverruleNonce;
}

[HarmonyPatch(typeof(JudgeRole), nameof(JudgeRole.TryOverrule))]
public static class JudgeRole_TryOverrule
{
    // When faking Judge via setFakeRole, calling TryOverrule sends a server RPC
    // that rejects non-Judges and kicks you. Skip the entire method - no RPC is
    // sent, nothing reaches the server, no kick can happen. The overrule is
    // handled entirely client-side via TryGetWinningOverrule.
    public static bool Prefix(JudgeRole __instance, PlayerId overruledPlayerId, ref bool __result)
    {
        if (!CheatToggles.setFakeRole)
            return true;

        var localPlayer = PlayerControl.LocalPlayer;
        if (!localPlayer || localPlayer.Data == null)
            return true;

        if (localPlayer.Data.RoleType != RoleTypes.Judge)
            return true;

        // Store the fake overrule state locally. No server RPC is sent.
        FakeJudgeOverrule.Active = true;
        FakeJudgeOverrule.OverruledPlayerId = overruledPlayerId;
        FakeJudgeOverrule.OverruleNonce = 1;

        // Also set state on the JudgeRole instance so any code reading it directly works.
        __instance._OverruledPlayerId_k__BackingField = overruledPlayerId;
        __instance._HasAlreadyOverruledThisMeeting_k__BackingField = true;
        __instance._HasAnOverruleUse_k__BackingField = true;

        __result = true;
        return false;
    }
}

[HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.TryGetWinningOverrule))]
public static class MeetingHud_TryGetWinningOverrule
{
    // If we're faking Judge and have set a fake overrule, report it as the
    // winning overrule so MeetingHud_CheckForEndVoting accepts it legitimately
    // instead of rejecting a non-Judge's overrule attempt.
    public static bool Prefix(MeetingHud __instance, ref bool __result,
        out JudgeOverrule winningOverrule, out NetworkedPlayerInfo judgePlayerInfo,
        out NetworkedPlayerInfo overruledPlayerInfo)
    {
        winningOverrule = null;
        judgePlayerInfo = null;
        overruledPlayerInfo = null;

        if (!CheatToggles.setFakeRole || !FakeJudgeOverrule.Active)
            return true;

        var localPlayer = PlayerControl.LocalPlayer;
        if (!localPlayer || localPlayer.Data == null ||
            localPlayer.Data.RoleType != RoleTypes.Judge)
            return true;

        // Build a JudgeOverrule from our fake state.
        var overrule = new JudgeOverrule(FakeJudgeOverrule.OverruledPlayerId,
            localPlayer.Data.PlayerId, FakeJudgeOverrule.OverruleNonce);

        winningOverrule = overrule;
        judgePlayerInfo = localPlayer.Data;
        overruledPlayerInfo = GameData.Instance.GetPlayerById(FakeJudgeOverrule.OverruledPlayerId);

        __result = true;
        return false;
    }
}
