// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;

namespace Zenith.Core.AGUI.GUIHelpers;

public static class GlobalTex
{
    public static Texture2D MakeTex(int W, int H, Color C)
    {
        Texture2D T = new(W, H);
        T.SetPixel(0, 0, C);
        T.Apply();
        return T;
    }
}
