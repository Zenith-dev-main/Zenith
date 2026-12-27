// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using UnityEngine;
using Zenith.Core.Managers;
using Zenith.Mods.Settings;

namespace Zenith.Core.AGUI;

internal static class MenuTiming
{
    private static int Frame = -1, Samples;
    private static long FrameTicks, TotalTicks;
    private static float NextSample;
    internal static double Milliseconds { get; private set; }

    internal static long Begin()
    {
        if (!GUIManager.ArrayListEnabled || !ArraySettings.ShowPerformance) return 0;
        long started = Stopwatch.GetTimestamp();
        int frame = Time.frameCount;
        if (frame == Frame) return started;
        if (Frame >= 0)
        {
            TotalTicks += FrameTicks;
            Samples++;
            if (Time.unscaledTime >= NextSample)
            {
                Milliseconds = TotalTicks * 1000d / Stopwatch.Frequency / Samples;
                TotalTicks = 0; Samples = 0;
                NextSample = Time.unscaledTime + 0.5f;
            }
        }
        Frame = frame; FrameTicks = 0;
        return started;
    }

    internal static void End(long started)
    {
        if (started != 0) FrameTicks += Stopwatch.GetTimestamp() - started;
    }

    internal static void Reset()
    {
        Frame = -1; Samples = 0;
        FrameTicks = TotalTicks = 0;
        NextSample = 0; Milliseconds = 0;
    }
}
