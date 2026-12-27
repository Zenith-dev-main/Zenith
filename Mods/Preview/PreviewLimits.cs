// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

namespace Zenith.Mods.Preview;

internal static class PreviewLimits
{
    internal static readonly HashSet<int> Ignored = new();
    internal static float EffectScale = 1f;
    internal static bool FlashGuard = false;
    internal static bool Blocked(int actor) => Ignored.Contains(actor);
}
