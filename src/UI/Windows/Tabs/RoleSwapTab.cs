using AmongUs.GameOptions;
using Il2CppSystem;
using InnerNet;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MalumMenu;

public class RoleSwapTab : ITab
{
    private static readonly RoleTypes[] AvailableRoles =
    {
        RoleTypes.Impostor,
        RoleTypes.Shapeshifter,
        RoleTypes.Phantom,
        RoleTypes.Viper,
        RoleTypes.Judge,
        RoleTypes.Crewmate,
        RoleTypes.Engineer,
        RoleTypes.Scientist,
        RoleTypes.Tracker,
        RoleTypes.Noisemaker,
        RoleTypes.Detective
    };

    private Vector2 _scrollPosition;
    private string _status = "";
    private bool _pickingRole;
    private NetworkedPlayerInfo _roleSwapTargetPlayer;

    public string name => "Role Swap";
    public Texture2D icon => Assets.TabIcons.Roles;

    public void Draw()
    {
        if (!Utils.isHost)
            return;

        GUILayout.BeginVertical();
        _scrollPosition = GUILayout.BeginScrollView(_scrollPosition, false, true, GUILayout.ExpandHeight(true));

        DrawToggles();

        GUILayout.Space(12f);

        DrawRequestSection();

        GUILayout.Space(12f);

        DrawRequestsSection();

        GUILayout.EndScrollView();
        GUILayout.EndVertical();
    }

    private void DrawToggles()
    {
        GUILayout.BeginVertical(GUI.skin.box);
        CheatToggles.roleSwap = GUILayout.Toggle(CheatToggles.roleSwap, " Enable role swaps", GUILayout.Height(32f));
        GUILayout.Label("Normal mode assigns the selected role, exchanging with an unused same-faction player when available.");
        if (CheatToggles.roleSwap)
        {
            CheatToggles.roleSwapLegit = GUILayout.Toggle(
                CheatToggles.roleSwapLegit,
                " Legit Swap (uses partner's role when exact role is unavailable)",
                GUILayout.Height(32f));
        }
        GUILayout.Label("Targets are unique. Exchange partners are not reused or selected as targets.");
        GUILayout.EndVertical();

        if (CheatToggles.roleSwap && CheatToggles.roleSwapLegit)
        {
            GUILayout.Label("Tip: Save your profile and enable Auto-Load Profile in the Config tab so your role swaps persist across matches.");
            GUILayout.Space(6f);
        }
    }

    private void DrawRequestSection()
    {
        GUILayout.BeginVertical(GUI.skin.box);
        GUILayout.Label("New role swap request");

        var players = GetPlayers();
        var targetChoices = players
            .Where(player => !HostRoleSwapManager.ConfiguredRequests.Any(request => request.TargetPlayerId == player.PlayerId))
            .ToList();

        if (targetChoices.Count == 0)
        {
            GUILayout.Label(players.Count == 0 ? "Join a lobby to choose a target." : "Every player is already assigned a request.");
        }
        else if (!_pickingRole)
        {
            if (_status != "")
                GUILayout.Label(_status);

            GUILayout.Space(4f);

            if (GUILayout.Button("Open Player Menu", GUILayout.Height(46f)))
            {
                if (PlayerPickMenu.playerpickMenu == null)
                    OpenPlayerMenu(targetChoices);
            }
        }
        else
        {
            if (PlayerPickMenu.playerpickMenu == null)
                OpenRoleMenu();
        }

        GUILayout.EndVertical();
    }

    private void OpenRoleMenu()
    {
        var roleList = new Il2CppSystem.Collections.Generic.List<NetworkedPlayerInfo>();
        foreach (var role in AvailableRoles)
        {
            var outfit = RoleToOutfit(role);
            roleList.Add(PlayerPickMenu.CustomPPMChoice(role.ToString(), outfit, Utils.GetBehaviourByRoleType(role)));
        }

        PlayerPickMenu.OpenPlayerPickMenu(roleList, (Action)(() =>
        {
            var selectedRole = PlayerPickMenu.targetPlayerData.Role.Role;
            QueueRoleSwapRequest(selectedRole);
            _pickingRole = false;
            _roleSwapTargetPlayer = null;
            _status = $"Role swap queued for {_roleSwapTargetPlayer.PlayerName} → {selectedRole}";
        }));
    }

    private static NetworkedPlayerInfo.PlayerOutfit RoleToOutfit(RoleTypes role)
    {
        return role switch
        {
            RoleTypes.Impostor => OutfitPreset.Impostor,
            RoleTypes.Shapeshifter => OutfitPreset.Shapeshifter,
            RoleTypes.Phantom => OutfitPreset.Phantom,
            RoleTypes.Viper => OutfitPreset.Viper,
            RoleTypes.Judge => OutfitPreset.Judge,
            RoleTypes.Crewmate => OutfitPreset.Crewmate,
            RoleTypes.Engineer => OutfitPreset.Engineer,
            RoleTypes.Scientist => OutfitPreset.Scientist,
            RoleTypes.Tracker => OutfitPreset.Tracker,
            RoleTypes.Noisemaker => OutfitPreset.Noisemaker,
            RoleTypes.Detective => OutfitPreset.Detective,
            _ => OutfitPreset.Crewmate,
        };
    }

    private void OpenPlayerMenu(List<PlayerControl> targetChoices)
    {
        var playerList = new Il2CppSystem.Collections.Generic.List<NetworkedPlayerInfo>();
        foreach (var p in targetChoices)
            playerList.Add(p.Data);

        PlayerPickMenu.OpenPlayerPickMenu(playerList, (Action)(() =>
        {
            _roleSwapTargetPlayer = PlayerPickMenu.targetPlayerData;
            _pickingRole = true;
            // Open the role menu directly so it doesn't depend on Draw() running
            // between the two pickers (e.g. if the mod menu was closed in between).
            OpenRoleMenu();
        }));
    }

    private void QueueRoleSwapRequest(RoleTypes role)
    {
        if (_roleSwapTargetPlayer.PlayerId == PlayerId.Invalid)
            return;

        HostRoleSwapManager.TryAddRequest(_roleSwapTargetPlayer.PlayerId, role);
    }

    private void DrawRequestsSection()
    {
        GUILayout.BeginVertical(GUI.skin.box);
        var requests = HostRoleSwapManager.ConfiguredRequests;
        GUILayout.Label($"Queued requests ({requests.Count})");

        if (requests.Count == 0)
        {
            GUILayout.Label("No requests yet.");
        }
        else
        {
            var players = GetPlayers();
            int removeIndex = -1;
            for (int i = 0; i < requests.Count; i++)
            {
                var request = requests[i];
                GUILayout.BeginHorizontal(GUI.skin.box);
                GUILayout.Label($"{GetPlayerName(players, request.TargetPlayerId)} → {request.DesiredRole}");
                if (GUILayout.Button("Remove", GUILayout.Width(72f), GUILayout.Height(28f)))
                    removeIndex = i;
                GUILayout.EndHorizontal();
            }

            if (removeIndex >= 0)
                HostRoleSwapManager.RemoveRequestAt(removeIndex);

            GUILayout.Space(4f);
            if (requests.Count > 0 && GUILayout.Button("Clear requests", GUILayout.ExpandWidth(true), GUILayout.Height(34f)))
                HostRoleSwapManager.ClearConfiguredRequests();
        }

        GUILayout.EndVertical();
    }

    private static List<PlayerControl> GetPlayers()
    {
        var players = new List<PlayerControl>();
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player && player.Data != null)
                players.Add(player);
        }
        return players;
    }

    private static string GetPlayerName(List<PlayerControl> players, byte playerId)
    {
        var player = players.Find(candidate => candidate.PlayerId == playerId);
        return player == null ? $"Player {playerId} (unavailable)" : player.Data.PlayerName;
    }
}
