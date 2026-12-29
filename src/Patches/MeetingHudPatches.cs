using HarmonyLib;
using AmongUs.GameOptions;
using System.Collections.Generic;
using System.Linq;
using Object = UnityEngine.Object;

namespace MalumMenu;

[HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Update))]
public static class MeetingHud_Update
{
    public static List<int> votedPlayers = new List<int>();

    public static void Prefix(MeetingHud __instance)
    {
        if (__instance == null || __instance.state >= MeetingHud.MeetingStates.Results || __instance.playerStates == null)
            return;

        foreach (var voterArea in __instance.playerStates)
        {
            if (!voterArea)
                continue;

            var playerData = GameData.Instance.GetPlayerById(voterArea.PlayerId);
            if (playerData == null || playerData.Disconnected ||
                voterArea.VotedForId == PlayerVoteArea.HasNotVoted ||
                voterArea.VotedForId == PlayerVoteArea.MissedVote ||
                voterArea.VotedForId == PlayerVoteArea.DeadVote ||
                votedPlayers.Contains(voterArea.PlayerId))
                continue;

            votedPlayers.Add(voterArea.PlayerId);

            if (voterArea.VotedForId == PlayerVoteArea.SkippedVote)
            {
                if (__instance.SkippedVoting)
                    __instance.BloopAVoteIcon(playerData, 0, __instance.SkippedVoting.transform);

                continue;
            }

            foreach (var targetArea in __instance.playerStates)
            {
                if (targetArea && targetArea.PlayerId == voterArea.VotedForId)
                {
                    __instance.BloopAVoteIcon(playerData, 0, targetArea.transform);
                    break;
                }
            }
        }

        foreach (var targetArea in __instance.playerStates)
        {
            if (!targetArea)
                continue;

            var voteSpreader = targetArea.transform.GetComponent<VoteSpreader>();
            if (!voteSpreader)
                continue;

            foreach (var voteIcon in voteSpreader.Votes)
            {
                if (voteIcon)
                    voteIcon.gameObject.SetActive(CheatToggles.revealVotes);
            }
        }

        if (__instance.SkippedVoting)
            __instance.SkippedVoting.SetActive(CheatToggles.revealVotes);
    }

    public static void Postfix(MeetingHud __instance)
    {
        if (__instance == null)
            return;

        try
        {
            MalumESP.MeetingNametags(__instance);
        }
        catch
        {
        }

        try
        {
            if (PlayerControl.LocalPlayer)
                PlayerControl.LocalPlayer.onLadder = false;
        }
        catch
        {
        }
    }
}

[HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.PopulateResults))]
public static class MeetingHud_PopulateResults
{
    public static void Prefix(MeetingHud __instance)
    {
        if (__instance == null || __instance.playerStates == null)
            return;

        foreach (var votedForArea in __instance.playerStates)
        {
            if (!votedForArea) continue;

            var voteSpreader =
                votedForArea.transform.GetComponent<VoteSpreader>();

            if (!voteSpreader) continue;

            foreach (var spriteRenderer in voteSpreader.Votes)
            {
                if (spriteRenderer)
                    Object.DestroyImmediate(spriteRenderer);
            }

            voteSpreader.Votes.Clear();
        }

        if (__instance.SkippedVoting)
        {
            var voteSpreader =
                __instance.SkippedVoting.transform.GetComponent<VoteSpreader>();

            if (voteSpreader)
            {
                foreach (var spriteRenderer in voteSpreader.Votes)
                {
                    if (spriteRenderer)
                        Object.DestroyImmediate(spriteRenderer);
                }

                voteSpreader.Votes.Clear();
            }
        }

        MeetingHud_Update.votedPlayers.Clear();
    }
}

[HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.CheckForEndVoting))]
public static class MeetingHud_CheckForEndVoting
{
    public static bool Prefix(MeetingHud __instance)
    {
        if (!CheatToggles.voteImmune)
            return true;

        if (__instance == null || __instance.playerStates == null)
            return true;

        if (!__instance.playerStates.All(ps => ps == null || ps.AmDead || ps.DidVote))
            return true;

        var max = __instance.CalculateVotes().MaxPair(out var tie);

        var exiled =
            GameData.Instance.AllPlayers
                .ToArray()
                .FirstOrDefault(v => !tie && v.PlayerId == max.Key);

        bool wasOverruled = false;
        ushort overruleNonce = 0;

        JudgeOverrule judgeOverrule;
        NetworkedPlayerInfo networkedPlayerInfo;
        NetworkedPlayerInfo networkedPlayerInfo2;

        if (__instance.TryGetWinningOverrule(
                out judgeOverrule,
                out networkedPlayerInfo,
                out networkedPlayerInfo2))
        {
            wasOverruled = true;
            overruleNonce = judgeOverrule.OverruleNonce;

            if (networkedPlayerInfo2 != null && networkedPlayerInfo2.Role != null && networkedPlayerInfo2.Role.TeamType == RoleTeamTypes.Impostor)
            {
                exiled =
                    GameData.Instance.GetPlayerById(
                        judgeOverrule.OverruledPlayerId
                    );
            }
            else
            {
                exiled = networkedPlayerInfo;
            }
        }

        if (exiled != null &&
            PlayerControl.LocalPlayer &&
            exiled == PlayerControl.LocalPlayer.Data)
        {
            exiled = null;
        }

        // When faking Judge role via setFakeRole, we never send a server RPC
        // (that would kick us). Instead we handle the overrule entirely
        // client-side. Non-hosts cannot call RpcVotingComplete, so we skip
        // the original method and let voting proceed normally on the server.
        if (CheatToggles.setFakeRole &&
            PlayerControl.LocalPlayer && PlayerControl.LocalPlayer.Data != null &&
            PlayerControl.LocalPlayer.Data.RoleType == RoleTypes.Judge)
        {
            if (!Utils.isHost)
                return false;

            // Host: call RpcVotingComplete with our fake overrule data.
            // The fake overrule was set by TryGetWinningOverrule prefix.
        }
        else
        {
            // RpcVotingComplete is a server RPC. Only the host may call it;
            // non-hosts calling it directly get kicked.
            if (!Utils.isHost)
                return true;
        }

        var states =
            new MeetingHud.VoterState[__instance.playerStates.Length];

        for (var index = 0;
             index < __instance.playerStates.Length;
             ++index)
        {
            var playerState = __instance.playerStates[index];

            if (playerState == null)
                continue;

            states[index] = new MeetingHud.VoterState
            {
                VoterId = playerState.PlayerId,
                VotedForId = playerState.VotedForId
            };
        }

        __instance.RpcVotingComplete(
            states,
            exiled,
            tie,
            wasOverruled,
            overruleNonce
        );

        return false;
    }
}
