// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

namespace Zenith.Core;

public enum PalmAxis { Side, Height, Distance, Pitch, Yaw, Roll, Size }

[Serializable]
public sealed class PalmSettings
{
    private static readonly PalmSettings LeftPreset = new()
    {
        Side = -0.04f, Height = -0.01f, Distance = 0.02f, Pitch = 10f,
        BaseRotation = new[] { 0.1755118f, -0.443538636f, -0.433058739f, 0.764806867f }
    };

    private static readonly PalmSettings RightPreset = new()
    {
        Side = 0.08999999f, Height = -0.02f, Distance = -0.049999997f, Yaw = 50f,
        BaseRotation = new[] { 0.4220568f, 0.236148447f, 0.290484935f, 0.825663745f }
    };

    internal static PalmSettings Preset(bool right) => right ? RightPreset : LeftPreset;

    public const float Maximum = int.MaxValue;
    public float Side, Height, Distance, Pitch, Yaw, Roll;
    public float Size = 1;
    public float[]? BaseRotation;
    public void Normalize()
    {
        if (!PalmPose.ValidRotation(BaseRotation)) BaseRotation = null;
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

internal sealed class PalmPose
{
    public float X, Y, Z;
    public float[] Rotation = Array.Empty<float>();
    public float Scale, SizeFactor;

    internal static bool ValidRotation(float[]? q)
    {
        if (q == null || q.Length != 4) return false;
        float length = q[0] * q[0] + q[1] * q[1] + q[2] * q[2] + q[3] * q[3];
        return Math.Abs(length - 1f) < 0.001f;
    }

    internal bool Valid() => ValidRotation(Rotation) && Math.Abs(X) <= 2 && Math.Abs(Y) <= 2 && Math.Abs(Z) <= 2
        && Scale is > 0 and <= 0.01f && SizeFactor is >= 0.5f and <= 2f;
}
