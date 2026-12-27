// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core.Managers;
using Zenith.Stuff;

namespace Zenith.Mods.Fun;

public static class Vape
{
    internal const string Name = "Vape";
    internal static bool Equipped { get; private set; }
    internal static bool Sharing => ButtonManager.GetButton("Vape Sharing")?.Enabled ?? false;
    internal static bool Experimental => ButtonManager.GetButton("Vape Experimental Effects")?.Enabled ?? true;
    internal static int Hand => ButtonManager.GetButton("Vape Hand")?.OptionIndex == 1 ? 1 : 0;
    internal static float Duration => (ButtonManager.GetButton("Vape Effect Duration")?.OptionIndex ?? 0) switch { 1 => 6f, 2 => 15f, 3 => 20f, 4 => 30f, _ => 10f };
    internal static float Cooldown => (ButtonManager.GetButton("Vape Cooldown")?.OptionIndex ?? 0) switch { 1 => 8f, 2 => 18f, 3 => 25f, 4 => 35f, _ => 12f };
    internal static float Intensity => (ButtonManager.GetButton("Vape Smoke Intensity")?.OptionIndex ?? 0) switch { 1 => 0.6f, 2 => 1.5f, 3 => 2f, _ => 1f };
    internal static float Strength => (ButtonManager.GetButton("Vape Effect Strength")?.OptionIndex ?? 0) switch { 1 => 0.7f, 2 => 1.35f, _ => 1f };

    [MenuButton(Name, ButtonType.Toggle, Category = "Fun", Order = 726, runOption = RunOption.Once, Controls = "(A / Space)", Description = "Equip a code-built vape. Press A or Space for a puff; temporary effects are local. Settings > Fun.")]
    public static void Enable() => Equipped = true;

    [MenuDisable(Name)]
    public static void Disable() => Equipped = false;

    [MenuButton("Vape Hand", ButtonType.Option, Category = "Settings", Order = 1980, ForMods = new[] { Name }, Notify = false, Options = new[] { "Right", "Left" })]
    public static void SetHand() { }

    [MenuButton("Vape Effect Duration", ButtonType.Option, Category = "Settings", Order = 1981, ForMods = new[] { Name }, Notify = false, Options = new[] { "10s", "6s", "15s", "20s", "30s" })]
    public static void SetDuration() { }

    [MenuButton("Vape Cooldown", ButtonType.Option, Category = "Settings", Order = 1982, ForMods = new[] { Name }, Notify = false, Options = new[] { "12s", "8s", "18s", "25s", "35s" })]
    public static void SetCooldown() { }

    [MenuButton("Vape Smoke Intensity", ButtonType.Option, Category = "Settings", Order = 1983, ForMods = new[] { Name }, Notify = false, Options = new[] { "Normal", "Light", "Dense", "Extra Dense" })]
    public static void SetIntensity() { }

    [MenuButton("Vape Effect Strength", ButtonType.Option, Category = "Settings", Order = 1984, ForMods = new[] { Name }, Notify = false, Options = new[] { "Normal", "Gentle", "Strong" })]
    public static void SetStrength() { }

    [MenuButton("Vape Experimental Effects", ButtonType.Toggle, Category = "Settings", Order = 1985, ForMods = new[] { Name }, DefaultEnabled = true, runOption = RunOption.Once, Notify = false, Description = "Add one random experimental effect to each puff.")]
    public static void EnableExperimental() { }

    [MenuDisable("Vape Experimental Effects")]
    public static void DisableExperimental() { }

    [MenuButton("Vape Sharing", ButtonType.Toggle, Category = "Settings", Order = 1986, ForMods = new[] { Name }, runOption = RunOption.Once, Description = "Opt in to sharing the equipped model and short puff visuals with participating Zenith clients.")]
    public static void EnableSharing() { }

    [MenuDisable("Vape Sharing")]
    public static void DisableSharing() { }

    internal static void Status(float cooldown, float active)
    {
        var button = ButtonManager.GetButton(Name);
        if (button == null) return;
        string cooldownText = cooldown.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "s";
        string activeText = active.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "s";
        string text = !Equipped ? "Unequipped" :
            cooldown > 0.05f && active > 0.05f ? "(A / Space) Active " + activeText + " | Cooldown " + cooldownText :
            cooldown > 0.05f ? "(A / Space) Cooldown " + cooldownText :
            active > 0.05f ? "(A / Space) Ready | Active " + activeText :
            "(A / Space) Ready";
        if (button.Attribute.Controls == text) return;
        button.Attribute.Controls = text;
        if (Core.Main.IsMenuOpen) Core.Main.RequestRefresh();
    }
}
