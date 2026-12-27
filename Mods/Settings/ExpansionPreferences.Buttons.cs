// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Stuff;

namespace Zenith.Mods.Settings;

public static partial class ExpansionPreferences
{
    [MenuButton("Menu Font", ButtonType.Option, Category = "Settings", Order = 808, ForMods = new[] { "Cosmetic Inspector", "Player Audio Panel", "FOV Cone Viewer" }, Options = new[] { "Original", "Segoe UI", "Verdana", "Consolas" }, Notify = false)]
    public static void SetMenuFont() => Changed();

    [MenuButton("Holdable Hand", ButtonType.Option, Category = "Settings", Order = 820, ForCategory = "Holdables", Options = new[] { "Right", "Left" }, Notify = false)]
    public static void SetHoldableHand() => HoldableChanged();

    [MenuButton("Holdable Size", ButtonType.Option, Category = "Settings", Order = 821, ForCategory = "Holdables", Options = new[] { "1", "0.5", "0.75", "1.25", "1.5", "2" }, Notify = false)]
    public static void SetHoldableSize() => HoldableChanged();

    [MenuButton("Holdable Color", ButtonType.Option, Category = "Settings", Order = 822, ForCategory = "Holdables", Options = new[] { "Original", "Theme", "Player", "Purple", "Blue", "Mint", "Cyan", "Pink", "Orange", "Red", "White" }, Notify = false)]
    public static void SetHoldableColor() => HoldableChanged();

    [MenuButton("Holdable Offset X", ButtonType.Option, Category = "Settings", Order = 823, ForCategory = "Holdables", Options = new[] { "0", "-0.1", "-0.05", "0.05", "0.1" }, Notify = false)]
    public static void SetHoldableX() => HoldableChanged();

    [MenuButton("Holdable Offset Y", ButtonType.Option, Category = "Settings", Order = 824, ForCategory = "Holdables", Options = new[] { "0", "-0.1", "-0.05", "0.05", "0.1" }, Notify = false)]
    public static void SetHoldableY() => HoldableChanged();

    [MenuButton("Holdable Offset Z", ButtonType.Option, Category = "Settings", Order = 825, ForCategory = "Holdables", Options = new[] { "0", "-0.1", "-0.05", "0.05", "0.1" }, Notify = false)]
    public static void SetHoldableZ() => HoldableChanged();

    [MenuButton("Holdable Pitch", ButtonType.Option, Category = "Settings", Order = 826, ForCategory = "Holdables", Options = new[] { "0", "-90", "-45", "45", "90", "180" }, Notify = false)]
    public static void SetHoldablePitch() => HoldableChanged();

    [MenuButton("Holdable Yaw", ButtonType.Option, Category = "Settings", Order = 827, ForCategory = "Holdables", Options = new[] { "0", "-90", "-45", "45", "90", "180" }, Notify = false)]
    public static void SetHoldableYaw() => HoldableChanged();

    [MenuButton("Holdable Roll", ButtonType.Option, Category = "Settings", Order = 828, ForCategory = "Holdables", Options = new[] { "0", "-90", "-45", "45", "90", "180" }, Notify = false)]
    public static void SetHoldableRoll() => HoldableChanged();

    [MenuButton("Holdable Throw Strength", ButtonType.Option, Category = "Settings", Order = 829, ForCategory = "Holdables", Options = new[] { "1", "0.5", "1.5", "2" }, Notify = false)]
    public static void SetThrowPower() => HoldableChanged();

    [MenuButton("Holdable Vibrations", ButtonType.Option, Category = "Settings", Order = 830, ForCategory = "Holdables", Options = new[] { "On", "Off" }, Notify = false)]
    public static void SetHoldableVibrations() => HoldableChanged();

    [MenuButton("Flashlight Range", ButtonType.Option, Category = "Settings", Order = 832, ForCategory = "Holdables", Options = new[] { "12", "6", "20", "30" }, Notify = false)]
    public static void SetLightRange() => HoldableChanged();

    [MenuButton("Flashlight Brightness", ButtonType.Option, Category = "Settings", Order = 833, ForCategory = "Holdables", Options = new[] { "1", "0.5", "2", "3" }, Notify = false)]
    public static void SetLightBrightness() => HoldableChanged();

    [MenuButton("Lucy Physics Bounce", ButtonType.Option, Category = "Settings", Order = 834, ForMods = new[] { "Lucy Physics" }, Options = new[] { "Off", "On" }, Notify = false)]
    public static void SetLucyBounce() => HoldableChanged();

    [MenuButton("Nearby Alert Targets", ButtonType.Option, Category = "Settings", Order = 835, ForMods = new[] { "Nearby Player Alert" }, Options = new[] { "Everyone", "Infected Only" }, Notify = false)]
    public static void SetAlertTargets() => HoldableChanged();

    [MenuButton("Tracer Filter", ButtonType.Option, Category = "Settings", Order = 836, ForMods = new[] { "Body Tracers" }, Options = new[] { "Everyone", "Equipped Cosmetics" }, Notify = false)]
    public static void SetTracerFilter() => HoldableChanged();

    [MenuButton("Draw Output", ButtonType.Option, Category = "Settings", Order = 837, ForMods = new[] { "Draw Gun" }, Options = new[] { "Original", "Ghost Reactor Local" }, Notify = false)]
    public static void SetDrawOutput() => HoldableChanged();

}
