// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Mods.Settings;
using Zenith.Core.Managers;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace Zenith.Mods.Holdables;

internal static class HoldableFeedback
{
    internal static bool AllowInput
    {
        get
        {
            if (Zenith.Core.Main.IsMenuOpen || Zenith.Core.Main.TextInputActive) return false;
            if (XRSettings.isDeviceActive) return true;
            if (!Application.isFocused || GUIManager.HasVisibleWindows) return false;
            var mouse = Mouse.current;
            if (mouse == null) return true;
            Vector2 point = mouse.position.ReadValue();
            return !Zenith.Libraries.DesktopPointer.Blocked(-1, new Vector2(point.x, Screen.height - point.y));
        }
    }
    internal static void Pulse(bool left)
    {
        if (ExpansionPreferences.Vibrations && XRSettings.isDeviceActive && GorillaTagger.Instance != null) GorillaTagger.Instance.StartVibration(left, 0.15f, 0.05f);
    }
}
