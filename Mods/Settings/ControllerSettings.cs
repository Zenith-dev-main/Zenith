// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Mods.Rig;
using Zenith.Stuff;

namespace Zenith.Mods.Settings;

public static class ControllerSettings
{
    internal static bool WandMode { get; private set; }

    [MenuButton("HTC Wand Mode", ButtonType.Toggle, Category = "Settings", Order = 239, runOption = RunOption.Once, Notify = false, Description = "Use either face input on Vive wands. Ghost and Invis share the right face button and cannot be enabled together. Saves automatically.")]
    public static void Enable() => Set(true);

    [MenuDisable("HTC Wand Mode")]
    public static void Disable() => Set(false);

    private static void Set(bool enabled)
    {
        WandMode = enabled;
        WandButtons.Set("Zenith", enabled);
        RigRuntime.RefreshWandMode();
        PortBindings.Refresh();
        Core.Main.RequestRefresh();
        if (ButtonManager.Initialized) MenuPreferences.Save();
    }
}
