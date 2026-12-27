// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Mods.Settings;
using Zenith.Stuff;

namespace Zenith.Mods.Holdables;

internal static class HandTools
{
    internal static void UpdateHand(BetaFeature owner, string name, ref int previous)
    {
        int hand = ExpansionPreferences.LeftHand ? 0 : 1;
        if (previous == hand) return;
        SharedHoldables.EquipVisual(owner, hand, name, owner.gameObject);
        previous = hand;
    }

    internal static void Equip<T>(string name) where T : BetaFeature
    {
        foreach (var other in ButtonManager.GetCategory("Holdables"))
            if (other.Name != name && other.Type == ButtonType.Toggle && other.Enabled)
                ButtonManager.SetEnabled(other, false);
        BetaFeature.Enable<T>(name);
    }
}
