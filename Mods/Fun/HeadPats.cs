// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core.Managers;
using Zenith.Stuff;

namespace Zenith.Mods.Fun;

public static class HeadPats
{
    internal static bool Active { get; private set; }
    internal static bool Receiving => ButtonManager.GetButton("Receive Head Pats")?.OptionIndex != 1;

    [MenuButton("Head Pats", ButtonType.Toggle, Category = "Fun", Order = 450, runOption = RunOption.Once, Description = "Pat another participating player's head to play a spatial sound and falling sparks.")]
    public static void Enable() => Active = true;

    [MenuDisable("Head Pats")]
    public static void Disable() => Active = false;

    [MenuButton("Receive Head Pats", ButtonType.Option, Category = "Settings", Order = 451, Options = new[] { "On", "Off" }, ForMods = new[] { "Head Pats" }, Notify = false, Description = "Allow incoming head pats and their sound and particles while Head Pats is enabled.")]
    public static void SetReceiving() { }
}
