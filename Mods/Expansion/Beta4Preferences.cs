// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core.Managers;
using Zenith.Stuff;
namespace Zenith.Mods.Expansion;
internal static class Beta4Preferences
{
    internal static float GadgetPower = 1.25f;
    [MenuButton("Gadget Default Power", ButtonType.Option, Category = "Settings", ForMods = new[] { "Thruster Control", "SuperTag Yo-Yo Control", "Extendo Stilts", "Motorized Stilts", "Tentacle Control", "SuperTag Zipline Control", "AirGrab Control", "AirJuke Control" }, Order = 1900, Options = new[] { "1.25x", "1.5x", "2x" }, Notify = false)]
    public static void Set0() => GadgetPower = new float[] { 1.25f, 1.5f, 2f }[ButtonManager.GetButton("Gadget Default Power")!.OptionIndex];
    internal static float BuilderInterval = 0.25f;
    [MenuButton("Builder Emission Interval", ButtonType.Option, Category = "Settings", ForMods = new[] { "Block Wall Builder", "Block Bridge Builder", "Block Stair Builder", "Builder Blueprint Workshop" }, Order = 1901, Options = new[] { "0.25s", "0.5s", "1s" }, Notify = false)]
    public static void Set1() => BuilderInterval = new float[] { 0.25f, 0.5f, 1f }[ButtonManager.GetButton("Builder Emission Interval")!.OptionIndex];
    internal static float PreviewSpin = 25f;
    [MenuButton("Holdable Preview Spin", ButtonType.Option, Category = "Settings", ForCategory = "Holdables", Order = 1902, Options = new[] { "Normal", "Slow", "Off" }, Notify = false)]
    public static void Set2() => PreviewSpin = new float[] { 25f, 10f, 0f }[ButtonManager.GetButton("Holdable Preview Spin")!.OptionIndex];
    internal static int ObjectBudget = 256;
    [MenuButton("Activity Object Budget", ButtonType.Option, Category = "Settings", ForMods = new[] { "Magic 8-Ball", "Dice Pair", "Planet Builder", "Speed Graph", "Hand Tap Counter", "Lap Timer" }, Order = 1903, Options = new[] { "256", "128", "512" }, Notify = false)]
    public static void Set3() => ObjectBudget = new int[] { 256, 128, 512 }[ButtonManager.GetButton("Activity Object Budget")!.OptionIndex];
    internal static volatile float NormalizationTarget = 0.15f;
    [MenuButton("Sound Normalization Target", ButtonType.Option, Category = "Settings", ForMods = new[] { "Loudness Normalization" }, Order = 1904, Options = new[] { "0.15", "0.10", "0.20" }, Notify = false)]
    public static void Set4() => NormalizationTarget = new float[] { 0.15f, 0.1f, 0.2f }[ButtonManager.GetButton("Sound Normalization Target")!.OptionIndex];
    internal static float MacroCameraInterval = 0.125f;
    [MenuButton("Macro Camera Rate", ButtonType.Option, Category = "Settings", ForMods = new[] { "Macro Route Camera" }, Order = 1905, Options = new[] { "8 FPS", "4 FPS", "2 FPS" }, Notify = false)]
    public static void Set5() => MacroCameraInterval = new float[] { 0.125f, 0.25f, 0.5f }[ButtonManager.GetButton("Macro Camera Rate")!.OptionIndex];
    internal static float PlayerInterval = 0.25f;
    [MenuButton("Player Study Sample Rate", ButtonType.Option, Category = "Settings", ForMods = new[] { "Player Bookmarks", "Player Movement Heatmap", "Player Pose Snapshot", "Player Scale Labels", "Local Player Notes" }, Order = 1906, Options = new[] { "4 Hz", "2 Hz", "10 Hz" }, Notify = false)]
    public static void Set6() => PlayerInterval = new float[] { 0.25f, 0.5f, 0.1f }[ButtonManager.GetButton("Player Study Sample Rate")!.OptionIndex];
    internal static float DiagnosticInterval = 0.5f;
    [MenuButton("Diagnostic Refresh Rate", ButtonType.Option, Category = "Settings", ForMods = new[] { "Ping History Graph", "Dependency Inspector", "Local Mod Activity Log", "Connection Quality Monitor", "Map Loading Monitor" }, Order = 1907, Options = new[] { "2 Hz", "1 Hz", "4 Hz" }, Notify = false)]
    public static void Set7() => DiagnosticInterval = new float[] { 0.5f, 1f, 0.25f }[ButtonManager.GetButton("Diagnostic Refresh Rate")!.OptionIndex];
    internal static int WheelSlots = 8;
    [MenuButton("Quick Wheel Slots", ButtonType.Option, Category = "Settings", ForMods = new[] { "Quick Favorites Wheel" }, Order = 1908, Options = new[] { "8", "6", "4" }, Notify = false)]
    public static void Set8() => WheelSlots = new int[] { 8, 6, 4 }[ButtonManager.GetButton("Quick Wheel Slots")!.OptionIndex];
    internal static int StressLimit = 64;
    [MenuButton("Local Stress Object Limit", ButtonType.Option, Category = "Settings", ForMods = new[] { "Local Stress-Test Lab" }, Order = 1909, Options = new[] { "64", "32", "128" }, Notify = false)]
    public static void Set9() => StressLimit = new int[] { 64, 32, 128 }[ButtonManager.GetButton("Local Stress Object Limit")!.OptionIndex];
}
