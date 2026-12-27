// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;

namespace Zenith.Core.Managers;

internal static class HeadPatRules
{
    internal const float Cooldown = 0.25f;

    internal static bool Contact(ref bool touching, Vector3 previous, Vector3 current, Vector3 head, Vector3 up, float scale, float delta)
    {
        Vector3 top = head + up * (0.14f * scale), movement = current - previous;
        bool held = touching;
        touching = (current - top).sqrMagnitude <= 0.18f * 0.18f * scale * scale;
        if (delta <= 0 || delta > 0.1f || float.IsNaN(delta) || held || !Finite(current) || !Finite(previous) || !Finite(head) ||
            !Finite(up) || float.IsNaN(scale) || float.IsInfinity(scale) || scale <= 0 || Vector3.Dot(previous - head, up) < 0.06f * scale) return false;
        float distance = movement.sqrMagnitude;
        if (distance < 0.15f * 0.15f * scale * scale * delta * delta || distance > 15f * 15f * scale * scale * delta * delta) return false;
        float approach = Vector3.Dot(top - previous, movement);
        if (approach <= 0) return false;
        Vector3 closest = previous + movement * Mathf.Clamp01(approach / distance);
        return (closest - top).sqrMagnitude <= 0.12f * 0.12f * scale * scale && Vector3.Dot(closest - head, up) >= 0.06f * scale;
    }

    internal static bool Packet(object? value, int timestamp, out int sequence, out int target, out int hand)
    {
        sequence = target = hand = 0;
        if (value is not int[] data || data.Length != 5 || data[0] != 1 || data[1] <= 0 || data[2] <= 0 || data[3] is < 0 or > 1) return false;
        int age = unchecked(timestamp - data[4]);
        if (age < -150 || age > 1000) return false;
        sequence = data[1]; target = data[2]; hand = data[3];
        return true;
    }

    internal static bool Receive(int sequence, int sender, int target, float now, ref int seen, ref float next)
    {
        if (sequence <= seen) return false;
        seen = sequence;
        if (sender <= 0 || target <= 0 || sender == target || now < next) return false;
        next = now + Cooldown;
        return true;
    }

    internal static bool Effect(float now, ref float start, ref int count)
    {
        if (now - start >= 1f) { start = now; count = 0; }
        if (count >= 8) return false;
        count++;
        return true;
    }

    internal static bool Finite(Vector3 value) => !float.IsNaN(value.x) && !float.IsInfinity(value.x) &&
        !float.IsNaN(value.y) && !float.IsInfinity(value.y) && !float.IsNaN(value.z) && !float.IsInfinity(value.z);
}
