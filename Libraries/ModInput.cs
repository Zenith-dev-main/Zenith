// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using Zenith.Core.Managers;

namespace Zenith.Libraries;

internal static class ModInput
{
    internal static bool DesktopAllowed => Application.isFocused && !Core.Main.IsMenuOpen && !Core.Main.TextInputActive && !GUIManager.HasVisibleWindows;

    internal static bool Held(int input)
    {
        if (ControllerInputPoller.instance == null) return false;
        return input switch
        {
            0 => InputLib.RightTrigger,
            1 => InputLib.LeftTrigger,
            2 => InputLib.RightGrab,
            3 => InputLib.LeftGrab,
            4 => InputLib.RightControllerAButton,
            5 => InputLib.RightControllerBButton,
            6 => InputLib.LeftControllerXButton,
            7 => InputLib.LeftControllerYButton,
            8 => InputLib.RightJoystickClick,
            9 => InputLib.LeftJoystickClick,
            _ => false
        };
    }
}
