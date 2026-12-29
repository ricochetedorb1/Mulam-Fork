using System;
using System.Globalization;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace MalumMenu;

public static class ViperBodyTimerOverlay
{
    private static GUIStyle _timerStyle;
    private static GUIStyle _timerOutlineStyle;
    private static bool _timerFieldsResolved;
    private static IntPtr _maxDissolveTimeField;
    private static IntPtr _dissolveCurrentTimeField;
    private static IntPtr _victimDissolvingField;

    public static void DrawOverlay()
    {
        if (!CheatToggles.viperBodyTimer || !Utils.isShip || Utils.isMeeting || !Camera.main)
            return;

        _timerStyle ??= new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 16,
            fontStyle = FontStyle.Bold
        };
        _timerStyle.normal.textColor = new Color(1f, 0.15f, 0.15f, 1f);
        _timerOutlineStyle ??= new GUIStyle(_timerStyle);
        _timerOutlineStyle.normal.textColor = Color.black;

        Camera camera = Camera.main;
        Matrix4x4 originalGuiMatrix = GUI.matrix;
        Color originalGuiColor = GUI.color;
        GUI.matrix = Matrix4x4.identity;
        foreach (GameObject bodyObject in GameObject.FindGameObjectsWithTag("DeadBody"))
        {
            ViperDeadBody viperBody = bodyObject.GetComponent<ViperDeadBody>();
            if (!viperBody)
                continue;

            if (!TryReadDissolveTimes(viperBody, out float maxDissolveTime, out float currentDissolveTime, out bool victimDissolving)
                || !victimDissolving)
                continue;

            // dissolveCurrentTime is the game's live remaining-time value.
            float secondsRemaining = Mathf.Clamp(currentDissolveTime, 0f, maxDissolveTime);
            if (secondsRemaining <= 0f)
                continue;

            Vector3 timerPosition = bodyObject.transform.position;
            Bounds bodyBounds = default;
            bool hasBodyBounds = false;
            if (DeathLocationMarkers.TryGetDeathMarker(viperBody.ParentId, out Vector3 recordedDeathPosition, out Bounds recordedBounds, out bool hasRecordedBounds))
            {
                timerPosition = recordedDeathPosition;
                bodyBounds = recordedBounds;
                hasBodyBounds = hasRecordedBounds;
            }
            if (!DeathLocationMarkers.TryGetOnScreenPosition(camera, timerPosition, bodyBounds, hasBodyBounds, out Vector3 screenPosition))
                continue;

            string timerText = secondsRemaining.ToString("0.00", CultureInfo.InvariantCulture) + "s";
            // Keep a fixed-width box wide enough for 10.00s so digit changes do not clip or shift the label.
            Rect labelRect = new Rect(screenPosition.x - 40f, Screen.height - screenPosition.y - 36f, 80f, 24f);
            const float outline = 2f;
            GUI.Label(new Rect(labelRect.x - outline, labelRect.y, labelRect.width, labelRect.height), timerText, _timerOutlineStyle);
            GUI.Label(new Rect(labelRect.x + outline, labelRect.y, labelRect.width, labelRect.height), timerText, _timerOutlineStyle);
            GUI.Label(new Rect(labelRect.x, labelRect.y - outline, labelRect.width, labelRect.height), timerText, _timerOutlineStyle);
            GUI.Label(new Rect(labelRect.x, labelRect.y + outline, labelRect.width, labelRect.height), timerText, _timerOutlineStyle);
            GUI.Label(new Rect(labelRect.x - outline, labelRect.y - outline, labelRect.width, labelRect.height), timerText, _timerOutlineStyle);
            GUI.Label(new Rect(labelRect.x + outline, labelRect.y - outline, labelRect.width, labelRect.height), timerText, _timerOutlineStyle);
            GUI.Label(new Rect(labelRect.x - outline, labelRect.y + outline, labelRect.width, labelRect.height), timerText, _timerOutlineStyle);
            GUI.Label(new Rect(labelRect.x + outline, labelRect.y + outline, labelRect.width, labelRect.height), timerText, _timerOutlineStyle);
            GUI.Label(labelRect, timerText, _timerStyle);
        }
        GUI.color = originalGuiColor;
        GUI.matrix = originalGuiMatrix;
    }

    private static bool TryReadDissolveTimes(
        ViperDeadBody viperBody,
        out float maxDissolveTime,
        out float currentDissolveTime,
        out bool victimDissolving)
    {
        maxDissolveTime = 0f;
        currentDissolveTime = 0f;
        victimDissolving = false;

        if (!_timerFieldsResolved)
        {
            IntPtr nativeClass = Il2CppClassPointerStore<ViperDeadBody>.NativeClassPtr;
            _maxDissolveTimeField = IL2CPP.GetIl2CppField(nativeClass, "maxDissolveTime");
            _dissolveCurrentTimeField = IL2CPP.GetIl2CppField(nativeClass, "dissolveCurrentTime");
            _victimDissolvingField = IL2CPP.GetIl2CppField(nativeClass, "victimDissolving");
            _timerFieldsResolved = true;
        }

        if (_maxDissolveTimeField == IntPtr.Zero || _dissolveCurrentTimeField == IntPtr.Zero || _victimDissolvingField == IntPtr.Zero)
            return false;

        return TryReadFloatField(viperBody.Pointer, _maxDissolveTimeField, out maxDissolveTime)
            && TryReadFloatField(viperBody.Pointer, _dissolveCurrentTimeField, out currentDissolveTime)
            && TryReadBoolField(viperBody.Pointer, _victimDissolvingField, out victimDissolving);
    }

    private static bool TryReadFloatField(IntPtr instance, IntPtr field, out float value)
    {
        value = 0f;
        IntPtr boxedValue = IL2CPP.il2cpp_field_get_value_object(field, instance);
        if (boxedValue == IntPtr.Zero)
            return false;

        IntPtr unboxedValue = IL2CPP.il2cpp_object_unbox(boxedValue);
        if (unboxedValue == IntPtr.Zero)
            return false;

        value = Marshal.PtrToStructure<float>(unboxedValue);
        return true;
    }

    private static bool TryReadBoolField(IntPtr instance, IntPtr field, out bool value)
    {
        value = false;
        IntPtr boxedValue = IL2CPP.il2cpp_field_get_value_object(field, instance);
        if (boxedValue == IntPtr.Zero)
            return false;

        IntPtr unboxedValue = IL2CPP.il2cpp_object_unbox(boxedValue);
        if (unboxedValue == IntPtr.Zero)
            return false;

        value = Marshal.PtrToStructure<bool>(unboxedValue);
        return true;
    }
}
