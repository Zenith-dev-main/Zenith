// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
namespace Zenith.Core;

public enum PalmAxis { Side, Height, Distance, Pitch, Yaw, Roll, Size }

[Serializable]
public sealed class PalmSettings
{
    public const float Maximum = int.MaxValue;
    public float Side, Height, Distance, Pitch, Yaw, Roll;
    public float Size = 1;
    public void Normalize()
    {
        Side = Limit(Side, -Maximum, Maximum); Height = Limit(Height, -Maximum, Maximum); Distance = Limit(Distance, -Maximum, Maximum);
        Pitch = Limit(Pitch, -Maximum, Maximum); Yaw = Limit(Yaw, -Maximum, Maximum); Roll = Limit(Roll, -Maximum, Maximum); Size = Limit(Size, .01f, Maximum, 1);
    }
    public static float Angle(float value) => float.IsNaN(value) || float.IsInfinity(value) ? 0 : value % 360f;
    public float Value(PalmAxis axis) => axis switch { PalmAxis.Side => Side, PalmAxis.Height => Height, PalmAxis.Distance => Distance, PalmAxis.Pitch => Pitch, PalmAxis.Yaw => Yaw, PalmAxis.Roll => Roll, _ => Size };
    public static float Step(PalmAxis axis, bool fine) => axis == PalmAxis.Size ? fine ? .01f : .05f : axis >= PalmAxis.Pitch ? fine ? 1 : 5 : fine ? .0025f : .01f;
    public void Adjust(PalmAxis axis, int direction, bool fine)
    {
        float step = Step(axis, fine);
        float value = Value(axis) + Math.Sign(direction) * step;
        switch (axis)
        {
            case PalmAxis.Side: Side = value; break;
            case PalmAxis.Height: Height = value; break;
            case PalmAxis.Distance: Distance = value; break;
            case PalmAxis.Pitch: Pitch = value; break;
            case PalmAxis.Yaw: Yaw = value; break;
            case PalmAxis.Roll: Roll = value; break;
            case PalmAxis.Size: Size = value; break;
        }
        Normalize();
    }
    private static float Limit(float value, float min, float max, float fallback = 0) => float.IsNaN(value) || float.IsInfinity(value) ? fallback : Math.Max(min, Math.Min(max, value));
}
