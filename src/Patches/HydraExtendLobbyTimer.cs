using HarmonyLib;
using Hazel;
using InnerNet;
using AmongUs.InnerNet.GameDataMessages;

namespace MalumMenu;

/// <summary>
/// Hydra port: ExtendLobbyTimer.
/// Intercepts the LobbyTimeExpiring RPC (callId 60) sent by the lobby when
/// the 10-minute timer is about to expire, and responds with an ExtendLobbyTimer
/// RPC to add 3 more minutes. Host-only.
/// </summary>
[HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.HandleRpc))]
public static class LobbyBehaviour_HandleRpc_ExtendLobbyTimer
{
    static bool Prefix(byte callId, MessageReader reader)
    {
        if (!CheatToggles.extendLobbyTimer) return true;
        if (!AmongUsClient.Instance.AmHost) return true;
        if (callId != (byte)RpcCalls.LobbyTimeExpiring) return true;

        int oldReadPosition = reader.Position;

        // Read the lobby time expiring data (matching Hydra's parsing)
        int timeRemaining = reader.ReadPackedInt32();
        bool extensionAvailable = reader.ReadBoolean();

        reader.Position = oldReadPosition;

        if (!extensionAvailable) return true;

        // Send ExtendLobbyTimer RPC to add 3 minutes
        var writer = MessageWriter.Get(SendOption.Reliable);
        writer.StartMessage(InnerNet.Tags.GameData);
        writer.Write(AmongUsClient.Instance.GameId);

        writer.StartMessage((byte)GameDataTypes.RpcFlag);
        writer.WritePacked(LobbyBehaviour.Instance.NetId);
        writer.Write((byte)RpcCalls.ExtendLobbyTimer);
        writer.WritePacked(0); // extensionId
        writer.Write(true); // successful
        writer.EndMessage();

        writer.EndMessage();
        AmongUsClient.Instance.connection.Send(writer);
        writer.Recycle();

        return false; // Skip original handling since we've responded
    }
}
