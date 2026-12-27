// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core.Managers;
using Zenith.Stuff;

namespace Zenith.Mods.Fun;

public static class FogWand
{
    internal const string Name = "Fog Wand";
    internal static bool Equipped { get; private set; }
    internal static bool Networked => ButtonManager.GetButton("Fog Wand Sharing")?.Enabled ?? false;
    internal static int Hand => ButtonManager.GetButton("Fog Wand Hand")?.OptionIndex == 1 ? 1 : 0;
    internal static float Duration => (ButtonManager.GetButton("Fog Wand Duration")?.OptionIndex ?? 0) switch { 1 => 1f, 2 => 4f, 3 => 6f, _ => 2.4f };
    internal static float Cooldown => (ButtonManager.GetButton("Fog Wand Cooldown")?.OptionIndex ?? 0) switch { 1 => 6f, 2 => 18f, _ => 12f };
    internal static float Intensity => (ButtonManager.GetButton("Fog Wand Density")?.OptionIndex ?? 0) switch { 1 => 0.6f, 2 => 1.5f, _ => 1f };

    [MenuButton(Name, ButtonType.Toggle, Category = "Fun", Order = 725, runOption = RunOption.Once, Controls = "(A / Space)", Description = "Equip a handheld fog gadget. Press A or Space to release mist from its nozzle. Settings > Fun.")]
    public static void Enable() => Equipped = true;

    [MenuDisable(Name)]
    public static void Disable() => Equipped = false;

    [MenuButton("Fog Wand Hand", ButtonType.Option, Category = "Settings", Order = 1975, ForMods = new[] { Name }, Notify = false, Options = new[] { "Right", "Left" })]
    public static void SetHand() { }

    [MenuButton("Fog Wand Duration", ButtonType.Option, Category = "Settings", Order = 1976, ForMods = new[] { Name }, Notify = false, Options = new[] { "2.4s", "1s", "4s", "6s" })]
    public static void SetDuration() { }

    [MenuButton("Fog Wand Cooldown", ButtonType.Option, Category = "Settings", Order = 1977, ForMods = new[] { Name }, Notify = false, Options = new[] { "12s", "6s", "18s" })]
    public static void SetCooldown() { }

    [MenuButton("Fog Wand Density", ButtonType.Option, Category = "Settings", Order = 1978, ForMods = new[] { Name }, Notify = false, Options = new[] { "Normal", "Light", "Dense" })]
    public static void SetDensity() { }

    [MenuButton("Fog Wand Sharing", ButtonType.Toggle, Category = "Settings", Order = 1979, ForMods = new[] { Name }, runOption = RunOption.Once, Description = "Opt in to sharing the wand and seeing other participating Zenith clients. Uses the existing room restrictions.")]
    public static void EnableSharing() { }

    [MenuDisable("Fog Wand Sharing")]
    public static void DisableSharing() { }

    internal static void Status(int seconds)
    {
        var button = ButtonManager.GetButton(Name);
        if (button == null) return;
        string text = seconds < 0 ? "Unequipped" : seconds > 0 ? "Cooldown: " + seconds + "s" : "(A / Space) Ready";
        if (button.Attribute.Controls == text) return;
        button.Attribute.Controls = text;
        if (Core.Main.IsMenuOpen) Core.Main.RequestRefresh();
    }
}
