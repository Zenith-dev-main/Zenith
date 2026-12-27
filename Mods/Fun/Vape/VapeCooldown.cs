// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;

namespace Zenith.Mods.Fun;

internal static class VapeCooldown
{
    private const float MaxSeconds = 300f;
    private static float until;

    internal static bool Active => Time.unscaledTime < until;
    internal static float Remaining => Mathf.Max(0f, until - Time.unscaledTime);

    internal static void Begin(float seconds)
    {
        if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds <= 0f) return;
        until = Time.unscaledTime + Mathf.Clamp(seconds, 0f, MaxSeconds);
    }

    internal static void Extend(float seconds)
    {
        if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds <= 0f) return;
        until = Mathf.Max(until, Time.unscaledTime) + Mathf.Clamp(seconds, 0f, MaxSeconds);
        until = Mathf.Min(until, Time.unscaledTime + MaxSeconds);
    }

    internal static void Reset() => until = 0f;
}
