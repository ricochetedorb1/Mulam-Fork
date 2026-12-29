using System.Collections.Generic;
using UnityEngine;

namespace MalumMenu;

public static class DeathLocationMarkers
{
    // Target sizes in physical screen pixels. They are converted to GUI points
    // at draw time using Unity's pixels-per-point scale.
    private const float MarkerSize = 12f;
    private const float LabelWidth = 96f;
    private const float LabelHeight = 20f;
    private const float LabelGap = 0f;
    private const float VanillaCameraSize = 3f;
    private const float VanillaMarkerScale = 3f;
    private const float VanillaLabelScale = 2f;
    private const float TextHideZoomThreshold = 9f;
    private static readonly List<Marker> Markers = new();
    private static readonly Dictionary<byte, int> MarkerIndices = new();
    private static GUIStyle _markerStyle;
    private static GUIStyle _markerOutlineStyle;
    private static GUIStyle _labelStyle;
    private static GUIStyle _labelOutlineStyle;
    private static string _lastDrawStatus;

    private readonly struct Marker
    {
        public readonly byte PlayerId;
        public readonly Vector3 Position;
        public readonly Color Color;
        public readonly string ColorName;
        public readonly Bounds RenderBounds;
        public readonly bool HasRenderBounds;

        public Marker(byte playerId, Vector3 position, Color color, string colorName, Bounds renderBounds, bool hasRenderBounds)
        {
            PlayerId = playerId;
            Position = position;
            Color = color;
            ColorName = colorName;
            RenderBounds = renderBounds;
            HasRenderBounds = hasRenderBounds;
        }
    }

    public static void TrackDeath(PlayerControl victim)
    {
        if (!victim || victim.Data == null)
            return;

        TrackPlayer(victim.Data, victim.transform.position, default, false);
    }

    public static void TrackBody(DeadBody deadBody)
    {
        if (!deadBody || !GameData.Instance)
            return;

        NetworkedPlayerInfo playerData = GameData.Instance.GetPlayerById(deadBody.ParentId);
        if (playerData == null)
            return;

        Renderer[] renderers = deadBody.GetComponentsInChildren<Renderer>();
        Bounds renderBounds = default;
        bool hasRenderBounds = false;
        foreach (Renderer renderer in renderers)
        {
            if (!renderer || !renderer.enabled)
                continue;

            if (hasRenderBounds)
                renderBounds.Encapsulate(renderer.bounds);
            else
            {
                renderBounds = renderer.bounds;
                hasRenderBounds = true;
            }
        }

        TrackPlayer(playerData, deadBody.transform.position, renderBounds, hasRenderBounds);
    }

    private static void TrackPlayer(NetworkedPlayerInfo playerData, Vector3 position, Bounds renderBounds, bool hasRenderBounds)
    {
        byte playerId = playerData.PlayerId;
        string colorName = Palette.GetColorName(playerData.DefaultOutfit.ColorId);
        Marker marker = new Marker(playerId, position, playerData.Color, colorName, renderBounds, hasRenderBounds);
        if (MarkerIndices.TryGetValue(playerId, out int index))
            Markers[index] = marker;
        else
        {
            MarkerIndices.Add(playerId, Markers.Count);
            Markers.Add(marker);
        }
    }

    public static void TrackBodies()
    {
        if (!Utils.isShip || !GameData.Instance)
            return;

        foreach (GameObject bodyObject in GameObject.FindGameObjectsWithTag("DeadBody"))
        {
            DeadBody deadBody = bodyObject.GetComponent<DeadBody>();
            if (deadBody)
                TrackBody(deadBody);
        }
    }

    public static bool TryGetDeathMarker(byte playerId, out Vector3 position, out Bounds renderBounds, out bool hasRenderBounds)
    {
        foreach (Marker marker in Markers)
        {
            if (marker.PlayerId == playerId)
            {
                position = marker.Position;
                renderBounds = marker.RenderBounds;
                hasRenderBounds = marker.HasRenderBounds;
                return true;
            }
        }

        position = Vector3.zero;
        renderBounds = default;
        hasRenderBounds = false;
        return false;
    }

    public static bool TryGetOnScreenPosition(Camera camera, Vector3 worldPosition, Bounds renderBounds, bool hasRenderBounds, out Vector3 screenPosition)
    {
        screenPosition = camera.WorldToScreenPoint(worldPosition);
        Rect viewport = camera.pixelRect;
        if (screenPosition.z > 0f && viewport.Contains(new Vector2(screenPosition.x, screenPosition.y)))
            return true;

        screenPosition = Vector3.zero;
        return false;
    }

    public static void DrawOverlay()
    {
        if (!CheatToggles.deathLocationMarkers)
            return;

        if (!Utils.isShip)
        {
            LogDrawStatus("enabled; no active ship scene");
            return;
        }

        if (Utils.isMeeting)
        {
            LogDrawStatus("paused during meeting; markers retained");
            return;
        }

        if (Markers.Count == 0)
        {
            LogDrawStatus("enabled; no bodies have been captured yet");
            return;
        }

        if (!Camera.main)
        {
            LogDrawStatus("enabled; main camera unavailable");
            return;
        }

        _markerStyle ??= new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 18,
            fontStyle = FontStyle.Bold,
            wordWrap = false,
            clipping = TextClipping.Clip
        };
        _labelStyle ??= new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            wordWrap = false,
            clipping = TextClipping.Clip
        };
        _markerOutlineStyle ??= new GUIStyle(_markerStyle);
        _labelOutlineStyle ??= new GUIStyle(_labelStyle);

        Color originalGuiColor = GUI.color;
        Color originalBackgroundColor = GUI.backgroundColor;
        Matrix4x4 originalGuiMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.identity;
        float pixelsPerPoint = Mathf.Max(0.01f, GUIUtility.pixelsPerPoint);
        float cameraSize = Mathf.Max(VanillaCameraSize, Camera.main.orthographicSize);
        float markerScale = Mathf.Max(1f, VanillaMarkerScale * VanillaCameraSize / cameraSize);
        float labelScale = Mathf.Max(1f, VanillaLabelScale * VanillaCameraSize / cameraSize);
        float markerSize = MarkerSize * markerScale / pixelsPerPoint;
        float labelWidth = LabelWidth * labelScale / pixelsPerPoint;
        float labelHeight = LabelHeight * labelScale / pixelsPerPoint;
        float labelGap = LabelGap * labelScale / pixelsPerPoint;
        bool showColorText = cameraSize < TextHideZoomThreshold;
        _markerStyle.fontSize = Mathf.Max(1, Mathf.RoundToInt(18f * markerScale / pixelsPerPoint));
        _labelStyle.fontSize = Mathf.Max(1, Mathf.RoundToInt(14f * labelScale / pixelsPerPoint));
        _markerOutlineStyle.fontSize = _markerStyle.fontSize;
        _labelOutlineStyle.fontSize = _labelStyle.fontSize;
        int drawn = 0;
        int offScreen = 0;
        foreach (Marker marker in Markers)
        {
            if (!TryGetOnScreenPosition(Camera.main, marker.Position, marker.RenderBounds, marker.HasRenderBounds, out Vector3 screenPosition))
            {
                offScreen++;
                continue;
            }

            GUI.color = Color.white;
            GUI.backgroundColor = Color.white;
            Vector2 guiPosition = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
            Rect markerRect = new Rect(guiPosition.x - markerSize / 2f, guiPosition.y - markerSize / 2f, markerSize, markerSize);
            _markerStyle.normal.textColor = marker.Color;
            _markerOutlineStyle.normal.textColor = Color.black;
            DrawOutlinedLabel(markerRect, "●", _markerStyle, _markerOutlineStyle);
            if (showColorText)
            {
                Rect labelRect = new Rect(
                    guiPosition.x - labelWidth / 2f,
                    guiPosition.y + markerSize / 2f + labelGap,
                    labelWidth,
                    labelHeight);
                _labelStyle.normal.textColor = marker.Color;
                _labelOutlineStyle.normal.textColor = Color.black;
                DrawOutlinedLabel(labelRect, marker.ColorName, _labelStyle, _labelOutlineStyle);
            }
            drawn++;
        }

        GUI.color = originalGuiColor;
        GUI.backgroundColor = originalBackgroundColor;
        GUI.matrix = originalGuiMatrix;
        LogDrawStatus($"tracked={Markers.Count}; drawn={drawn}; off-screen={offScreen}");
    }

    private static void DrawOutlinedLabel(Rect rect, string text, GUIStyle textStyle, GUIStyle outlineStyle)
    {
        const float outline = 2f;
        GUI.Label(new Rect(rect.x - outline, rect.y, rect.width, rect.height), text, outlineStyle);
        GUI.Label(new Rect(rect.x + outline, rect.y, rect.width, rect.height), text, outlineStyle);
        GUI.Label(new Rect(rect.x, rect.y - outline, rect.width, rect.height), text, outlineStyle);
        GUI.Label(new Rect(rect.x, rect.y + outline, rect.width, rect.height), text, outlineStyle);
        GUI.Label(new Rect(rect.x - outline, rect.y - outline, rect.width, rect.height), text, outlineStyle);
        GUI.Label(new Rect(rect.x + outline, rect.y - outline, rect.width, rect.height), text, outlineStyle);
        GUI.Label(new Rect(rect.x - outline, rect.y + outline, rect.width, rect.height), text, outlineStyle);
        GUI.Label(new Rect(rect.x + outline, rect.y + outline, rect.width, rect.height), text, outlineStyle);
        GUI.Label(rect, text, textStyle);
    }

    public static void Clear()
    {
        Markers.Clear();
        MarkerIndices.Clear();
        _lastDrawStatus = null;
    }

    private static void LogDrawStatus(string status)
    {
        if (_lastDrawStatus == status)
            return;

        _lastDrawStatus = status;
        MalumMenu.Log?.LogInfo($"[DeathMarkers] {status}");
    }

}
