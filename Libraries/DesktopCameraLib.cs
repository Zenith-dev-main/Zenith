// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;

namespace Zenith.Libraries;

internal static class DesktopCameraLib
{
    private static Camera? cached;
    private static float nextScan;

    internal static Camera? Get()
    {
        if (Time.unscaledTime < nextScan && cached != null && cached.isActiveAndEnabled) return cached;
        nextScan = Time.unscaledTime + 1f;
        var shoulder = GameObject.Find("Player Objects/Third Person Camera/Shoulder Camera");
        cached = shoulder != null ? shoulder.GetComponent<Camera>() : null;
        if (cached == null || !cached.isActiveAndEnabled) cached = Camera.main;
        return cached != null && cached.isActiveAndEnabled ? cached : null;
    }

    internal static void Clear()
    {
        cached = null;
        nextScan = 0;
    }
}
