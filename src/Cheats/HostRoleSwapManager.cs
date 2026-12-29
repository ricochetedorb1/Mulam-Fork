using HarmonyLib;
using AmongUs.GameOptions;
using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;

namespace MalumMenu;

public readonly record struct RoleSwapRequest(byte TargetPlayerId, RoleTypes DesiredRole);

/// <summary>
/// Buffers the host's initial role assignments, then applies configured requests
/// using the legacy role-swap fallbacks while keeping configured targets and
/// exchange partners disjoint.
/// </summary>
[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.RpcSetRole))]
public static class HostRoleSwapManager
{
    private static readonly ManualLogSource Log = BepInEx.Logging.Logger.CreateLogSource("HostRoleSwap");

    private enum SwapState
    {
        Inactive,
        Buffering,
        Releasing,
        Done
    }

    private static SwapState _state = SwapState.Inactive;
    private static readonly Dictionary<byte, RoleTypes> _bufferedAssignments = new();
    private static readonly Dictionary<byte, bool> _bufferedOverrideFlags = new();
    private static readonly HashSet<byte> _seenPlayers = new();
    private static readonly List<RoleSwapRequest> _configuredRequests = new();

    private static float _bufferStartTime;
    private const float BUFFER_TIMEOUT_SEC = 3f;
    private static bool _roleRpcHookObserved;

    public static IReadOnlyList<RoleSwapRequest> ConfiguredRequests => _configuredRequests;

    public static bool TryAddRequest(byte targetPlayerId, RoleTypes desiredRole)
    {
        if (_configuredRequests.Any(request => request.TargetPlayerId == targetPlayerId))
            return false;

        _configuredRequests.Add(new RoleSwapRequest(targetPlayerId, desiredRole));
        Log.LogInfo($"[HostRoleSwap] Queued request | target={targetPlayerId} | desiredRole={desiredRole} | total={_configuredRequests.Count}");
        return true;
    }

    public static void RemoveRequestAt(int index)
    {
        if (index >= 0 && index < _configuredRequests.Count)
            _configuredRequests.RemoveAt(index);
    }

    public static void ClearConfiguredRequests() => _configuredRequests.Clear();

    public static bool Prefix(PlayerControl __instance, ref RoleTypes roleType, bool canOverrideRole)
    {
        if (Utils.isHost && !_roleRpcHookObserved)
        {
            _roleRpcHookObserved = true;
            Log.LogInfo($"[HostRoleSwap] RpcSetRole hook observed | enabled={CheatToggles.roleSwap} | requests={_configuredRequests.Count}");
        }

        if (!Utils.isHost || !CheatToggles.roleSwap)
            return true;

        if (_state == SwapState.Done || _state == SwapState.Releasing)
            return true;

        var localPlayer = PlayerControl.LocalPlayer;
        if (localPlayer == null)
            return true;

        if (_state == SwapState.Inactive)
        {
            _state = SwapState.Buffering;
            _bufferStartTime = Time.time;
            Log.LogInfo($"[HostRoleSwap] Buffering started | host={Utils.isHost} | enabled={CheatToggles.roleSwap} | requests={_configuredRequests.Count} | players={PlayerControl.AllPlayerControls.Count}");
        }

        BufferAssignment(__instance, roleType, canOverrideRole);

        if (ShouldReleaseBatch(localPlayer))
            FlushBuffer(applyRequests: true);

        return false;
    }

    /// <summary>Timeout fallback so a disconnect cannot leave role RPCs buffered forever.</summary>
    public static void Tick()
    {
        if (_state != SwapState.Buffering)
            return;

        if (!Utils.isHost || !CheatToggles.roleSwap)
        {
            Log.LogWarning("[HostRoleSwap] Feature disabled while buffering; releasing assignments unchanged");
            FlushBuffer(applyRequests: false);
            return;
        }

        if (PlayerControl.LocalPlayer == null || Time.time - _bufferStartTime <= BUFFER_TIMEOUT_SEC)
            return;

        Log.LogWarning($"[HostRoleSwap] Buffer timeout | buffered={_bufferedAssignments.Count} | seen={_seenPlayers.Count}/{PlayerControl.AllPlayerControls.Count}");
        FlushBuffer(applyRequests: true);
    }

    public static void OnPlayerDisconnected(PlayerControl player)
    {
        if (_state != SwapState.Buffering || player == null)
            return;

        byte playerId = player.PlayerId;
        _seenPlayers.Remove(playerId);
        _bufferedAssignments.Remove(playerId);
        _bufferedOverrideFlags.Remove(playerId);

        var localPlayer = PlayerControl.LocalPlayer;
        if (localPlayer != null && ShouldReleaseBatch(localPlayer))
            FlushBuffer(applyRequests: true);
    }

    /// <summary>Call when leaving a game. Any in-flight batch is released unchanged before clearing.</summary>
    public static void ResetState()
    {
        if (_state == SwapState.Buffering || _state == SwapState.Releasing)
        {
            FlushBuffer(applyRequests: false);
            return;
        }

        ClearBatch(SwapState.Inactive);
    }

    /// <summary>Call on game start without interrupting an in-flight assignment batch.</summary>
    public static void ResetStateForNewGame()
    {
        _roleRpcHookObserved = false;

        if (_state == SwapState.Buffering || _state == SwapState.Releasing)
            return;

        ClearBatch(SwapState.Inactive);
    }

    private static void BufferAssignment(PlayerControl player, RoleTypes roleType, bool canOverrideRole)
    {
        if (player == null)
            return;

        byte playerId = player.PlayerId;
        _seenPlayers.Add(playerId);
        _bufferedAssignments[playerId] = roleType;
        _bufferedOverrideFlags[playerId] = canOverrideRole;
        Log.LogInfo($"[HostRoleSwap] Buffered initial role | player={playerId} | name={player.Data?.PlayerName ?? "?"} | role={roleType} | total={_bufferedAssignments.Count}");
    }

    private static bool ShouldReleaseBatch(PlayerControl localPlayer)
    {
        int activeCount = PlayerControl.AllPlayerControls.Count;
        bool allPlayersSeen = activeCount > 0 && _seenPlayers.Count >= activeCount;
        bool hasLocalPlayer = _bufferedAssignments.ContainsKey(localPlayer.PlayerId);
        bool timedOut = Time.time - _bufferStartTime > BUFFER_TIMEOUT_SEC;

        return (allPlayersSeen && hasLocalPlayer) || (timedOut && _bufferedAssignments.Count > 0);
    }

    private static void FlushBuffer(bool applyRequests)
    {
        if (_state != SwapState.Buffering)
            return;

        if (_bufferedAssignments.Count == 0)
        {
            ClearBatch(SwapState.Inactive);
            return;
        }

        if (PlayerControl.LocalPlayer == null)
        {
            Log.LogWarning("[HostRoleSwap] Local player unavailable; releasing assignments unchanged");
            ReleaseAssignments();
            return;
        }

        int appliedRequests = 0;
        if (applyRequests && CheatToggles.roleSwap)
            appliedRequests = ApplyConfiguredRequests();

        Log.LogInfo($"[HostRoleSwap] Releasing batch | buffered={_bufferedAssignments.Count} | requestsApplied={appliedRequests}/{_configuredRequests.Count}");
        ReleaseAssignments();
    }

    private static int ApplyConfiguredRequests()
    {
        // Reserve every selected recipient first. Donors must be separate,
        // unassigned participants and cannot also receive another requested role.
        var usedPlayerIds = _configuredRequests.Select(request => request.TargetPlayerId).ToHashSet();
        int applied = 0;

        foreach (var request in _configuredRequests)
        {
            if (FindPlayerById(request.TargetPlayerId) == null ||
                !_bufferedAssignments.TryGetValue(request.TargetPlayerId, out var originalRole))
            {
                Log.LogWarning($"[HostRoleSwap] Target {request.TargetPlayerId} missing from batch; request skipped");
                continue;
            }

            if (originalRole == request.DesiredRole)
            {
                Log.LogInfo($"[HostRoleSwap] Target {request.TargetPlayerId} already has {request.DesiredRole}; no exchange needed");
                continue;
            }

            byte? exactDonorId = FindDonor(request.DesiredRole, usedPlayerIds, exactRoleOnly: true);
            if (exactDonorId.HasValue)
            {
                byte donorId = exactDonorId.Value;
                if (!_bufferedAssignments.TryGetValue(donorId, out var donorRole))
                    continue;

                usedPlayerIds.Add(donorId);
                _bufferedAssignments[request.TargetPlayerId] = request.DesiredRole;
                _bufferedAssignments[donorId] = originalRole;
                applied++;
                Log.LogInfo($"[HostRoleSwap] Exact exchange | target={request.TargetPlayerId} ({originalRole}→{request.DesiredRole}) | partner={donorId} ({donorRole}→{originalRole})");
                continue;
            }

            byte? teamPartnerId = FindDonor(request.DesiredRole, usedPlayerIds, exactRoleOnly: false);
            if (CheatToggles.roleSwapLegit && teamPartnerId.HasValue)
            {
                byte partnerId = teamPartnerId.Value;
                if (!_bufferedAssignments.TryGetValue(partnerId, out var partnerRole))
                    continue;

                usedPlayerIds.Add(partnerId);
                _bufferedAssignments[request.TargetPlayerId] = partnerRole;
                _bufferedAssignments[partnerId] = originalRole;
                applied++;
                Log.LogInfo($"[HostRoleSwap] Legit exchange | target={request.TargetPlayerId} ({originalRole}→{partnerRole}) | partner={partnerId} ({partnerRole}→{originalRole}) | requested={request.DesiredRole}");
                continue;
            }

            if (teamPartnerId.HasValue)
            {
                byte partnerId = teamPartnerId.Value;
                usedPlayerIds.Add(partnerId);
                _bufferedAssignments[partnerId] = originalRole;
            }

            // This is the old normal-mode fallback: force the requested role
            // even when there is no same-faction partner (including solo play).
            _bufferedAssignments[request.TargetPlayerId] = request.DesiredRole;
            applied++;
            Log.LogInfo(teamPartnerId.HasValue
                ? $"[HostRoleSwap] Force role | target={request.TargetPlayerId} ({originalRole}→{request.DesiredRole}) | partner={teamPartnerId.Value}→{originalRole}"
                : $"[HostRoleSwap] Force role without partner | target={request.TargetPlayerId} ({originalRole}→{request.DesiredRole})");
        }

        return applied;
    }

    private static byte? FindDonor(RoleTypes desiredRole, HashSet<byte> usedPlayerIds, bool exactRoleOnly)
    {
        foreach (var assignment in _bufferedAssignments)
        {
            if (usedPlayerIds.Contains(assignment.Key) || FindPlayerById(assignment.Key) == null)
                continue;

            bool eligible = exactRoleOnly
                ? assignment.Value == desiredRole
                : IsSameFaction(assignment.Value, desiredRole);

            if (eligible)
                return assignment.Key;
        }

        return null;
    }

    private static bool IsSameFaction(RoleTypes firstRole, RoleTypes secondRole) =>
        IsImpostorRole(firstRole) == IsImpostorRole(secondRole);

    private static bool IsImpostorRole(RoleTypes role) =>
        role == RoleTypes.Impostor
        || role == RoleTypes.Shapeshifter
        || role == RoleTypes.Phantom
        || role == RoleTypes.Viper;

    private static void ReleaseAssignments()
    {
        _state = SwapState.Releasing;

        foreach (var assignment in _bufferedAssignments.ToList())
        {
            var player = FindPlayerById(assignment.Key);
            if (player == null)
                continue;

            try
            {
                _bufferedOverrideFlags.TryGetValue(assignment.Key, out bool canOverrideRole);
                player.RpcSetRole(assignment.Value, canOverrideRole);
            }
            catch (Exception ex)
            {
                Log.LogError($"[HostRoleSwap] Failed to release role for player {assignment.Key}: {ex}");
            }
        }

        ClearBatch(SwapState.Done);
    }

    private static PlayerControl FindPlayerById(byte playerId)
    {
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player != null && player.PlayerId == playerId)
                return player;
        }

        return null;
    }

    private static void ClearBatch(SwapState nextState)
    {
        _bufferedAssignments.Clear();
        _bufferedOverrideFlags.Clear();
        _seenPlayers.Clear();
        _state = nextState;
        _bufferStartTime = 0f;
    }
}
