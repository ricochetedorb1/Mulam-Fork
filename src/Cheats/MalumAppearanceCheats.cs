using UnityEngine;

namespace MalumMenu;

public static class MalumAppearanceCheats
{
    private static bool _colorActive;

    public static int SelectedColor = 0;
    public static byte? SelectedTargetPlayerId;
    public static byte SelectedTargetColor = 0;

    private static byte? _lastTargetId;
    private static byte _lastTargetColor;
    private static int _lastLocalColor;
    private static int _hostForceFrameCooldown;

    public static void HandleColorChange()
    {
        if (!CheatToggles.changeColor)
        {
            _colorActive = false;
            _lastLocalColor = -1;
            return;
        }

        if (!_colorActive || _lastLocalColor != SelectedColor)
        {
            _colorActive = true;
            _lastLocalColor = SelectedColor;
            ApplyLocalColor();
        }
    }

    private static void ApplyLocalColor()
    {
        var localPlayer = PlayerControl.LocalPlayer;
        if (!localPlayer || localPlayer.Data == null)
            return;

        localPlayer.RpcSetColor((byte)SelectedColor);
    }

    public static void HandleHostForceColor()
    {
        if (!CheatToggles.hostForceColor || !Utils.isHost)
        {
            _lastTargetId = null;
            _lastTargetColor = 0;
            _hostForceFrameCooldown = 0;
            return;
        }

        if (_hostForceFrameCooldown > 0)
        {
            _hostForceFrameCooldown--;
            return;
        }

        var targetChanged = _lastTargetId != SelectedTargetPlayerId ||
                            _lastTargetColor != SelectedTargetColor;

        if (targetChanged)
        {
            _lastTargetId = SelectedTargetPlayerId;
            _lastTargetColor = SelectedTargetColor;
            _hostForceFrameCooldown = 30;
            ApplyHostForceColor();
        }
    }

    private static void ApplyHostForceColor()
    {
        var target = GetTargetPlayer();
        if (target == null)
            return;

        target.RpcSetColor(SelectedTargetColor);
    }

    private static PlayerControl GetTargetPlayer()
    {
        if (!SelectedTargetPlayerId.HasValue)
            return null;

        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player && player.PlayerId == SelectedTargetPlayerId.Value)
                return player;
        }

        return null;
    }
}
