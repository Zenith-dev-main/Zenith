// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core.Managers;
using UnityEngine;
using UnityEngine.XR;

namespace Zenith.Libraries;

internal static class PortBindings
{
    internal static bool DesktopBlocked => !XRSettings.isDeviceActive && (!Application.isFocused || Zenith.Core.Main.IsMenuOpen);
    internal static void Refresh()
    {
        bool left = ButtonManager.GetButton("Gun Hand")?.OptionIndex == 1;
        string gun = left ? "(LG / RMB) (LT / LMB)" : "(RG / RMB) (RT / LMB)";
        Set("Pose Sequencer", Core.Main.OpenButton switch
        {
            Core.Main.FaceButton.X => "(RT)(A)(B)",
            Core.Main.FaceButton.A => "(X)(RT)(B)",
            Core.Main.FaceButton.B => "(X)(A)(RT)",
            _ => "(X)(A)(B)"
        });
        Set("Portal Gun", gun + " (A / Q)");
        Set("C4", "(RG / G) (A / Space)");
        Set("Ghost Monke", Mods.Settings.ControllerSettings.WandMode ? "(Right Face)" : "(A)");
        Set("Invis Monke", Mods.Settings.ControllerSettings.WandMode ? "(Right Face)" : "(B)");
        Set("PC Walking", "(WASD)(Space)(Shift)(Ctrl)(RMB)");
    }
    private static void Set(string name, string controls)
    {
        var button = ButtonManager.GetButton(name);
        if (button != null) button.Attribute.Controls = controls;
    }
}
