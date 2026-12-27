// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core.AGUI;
using Zenith.Core.Managers;
using Zenith.Stuff;
using UnityEngine;

namespace Zenith.Mods.Settings;

public static class ArraySettings
{
    internal static int Style => ButtonManager.GetButton("Array List Style")?.OptionIndex ?? 0;
    internal static bool Left => ButtonManager.GetButton("Array List Side")?.OptionIndex != 1;
    internal static bool ShowFps => ButtonManager.GetButton("Array List FPS")?.Enabled == true;
    internal static bool ShowPerformance => ButtonManager.GetButton("Array List Performance")?.Enabled == true;
    internal static bool PageButtons => ButtonManager.GetButton("Array List Page Buttons")?.Enabled == true;
    internal static int PageRows => Index("Array List Rows") * 5;
    internal static bool Solid => Index("Flow Fill") == 1;
    internal static bool Rgb => ButtonManager.GetButton("Flow RGB")?.Enabled == true;
    internal static float RgbSpeed => Index("Flow RGB Speed") switch { 1 => 0.2f, 2 => 0.4f, _ => 0.08f };
    internal static int Gradient => Index("Flow Gradient");
    internal static float Strength => (Index("Flow Color Strength") + 1) * 0.25f;
    internal static float Opacity => Index("Flow Opacity") switch { 1 => 0.6f, 2 => 0.4f, 3 => 1f, _ => 0.85f };
    internal static bool Pulse => Index("Flow Animation") == 0;
    internal static Color32 CustomStart = new(165, 83, 255, 255), CustomEnd = new(77, 132, 255, 255);
    internal static Color StartColor => Index("Flow Start Color") == 9 ? CustomStart : ColorValue(Index("Flow Start Color"), Core.Main.MenuOutlineColor);
    internal static Color EndColor => Index("Flow End Color") == 9 ? CustomEnd : ColorValue(Index("Flow End Color"), Core.Main.MenuColor);
    internal static int[] StartRgb => new[] { (int)CustomStart.r, CustomStart.g, CustomStart.b };
    internal static int[] EndRgb => new[] { (int)CustomEnd.r, CustomEnd.g, CustomEnd.b };

    [MenuButton("Array List Style", ButtonType.Option, Category = "Settings", Order = 20, Options = new[] { "Flow", "OG Array", "Array 1", "Array 2", "Glass" }, Notify = false)]
    public static void SetStyle() => ArrayListGUI.Invalidate();

    [MenuButton("Array List Side", ButtonType.Option, Category = "Settings", Order = 21, Options = new[] { "Left", "Right" }, Notify = false)]
    public static void SetSide() => ArrayListGUI.Invalidate();

    [MenuButton("Array List FPS", ButtonType.Toggle, Category = "Settings", Order = 22, runOption = RunOption.Once, Notify = false)]
    public static void FpsOn() => ArrayListGUI.Invalidate();
    [MenuDisable("Array List FPS")]
    public static void FpsOff() => ArrayListGUI.Invalidate();

    [MenuButton("Array List Performance", ButtonType.Toggle, Category = "Settings", Order = 23, runOption = RunOption.Once, Notify = false, Description = "Show array rendering time and Zenith's main Update, FixedUpdate, LateUpdate and GUI CPU time in milliseconds")]
    public static void PerformanceOn() { MenuTiming.Reset(); ArrayListGUI.Invalidate(); }
    [MenuDisable("Array List Performance")]
    public static void PerformanceOff() { MenuTiming.Reset(); ArrayListGUI.Invalidate(); }

    [MenuButton("Array List Page Buttons", ButtonType.Toggle, Category = "Settings", Order = 24, DefaultEnabled = true, runOption = RunOption.Once, Notify = false, Description = "Show page buttons when the active list spans multiple pages. Hold Left Alt to use the cursor. Scroll over the list to change pages.")]
    public static void ButtonsOn() => ArrayListGUI.Invalidate();
    [MenuDisable("Array List Page Buttons")]
    public static void ButtonsOff() => ArrayListGUI.Invalidate();

    [MenuButton("Array List Rows", ButtonType.Option, Category = "Settings", Order = 25, Options = new[] { "Auto", "5", "10", "15", "20" }, Notify = false)]
    public static void SetRows() => ArrayListGUI.Invalidate();

    [MenuButton("Flow Settings", ButtonType.Press, Category = "Settings", Order = 26, Notify = false)]
    public static void OpenFlow() => CategoryManager.Open(SettingsGroups.Flow);

    [MenuButton("Flow Fill", ButtonType.Option, Category = "Settings", Order = 25, Options = new[] { "Gradient", "Solid" }, Notify = false, Description = "Solid uses the start color. Gradient blends the start and end colors.")]
    public static void SetFill() => ArrayListGUI.Invalidate();

    [MenuButton("Flow Gradient", ButtonType.Option, Category = "Settings", Order = 26, Options = new[] { "Edge Fade", "Horizontal", "Reverse", "Center" }, Notify = false)]
    public static void SetGradient() => ArrayListGUI.Invalidate();

    [MenuButton("Flow Start Color", ButtonType.Option, Category = "Settings", Order = 27, Options = new[] { "Theme", "Purple", "Blue", "Cyan", "Green", "Pink", "Orange", "Red", "White", "Custom RGB" }, Notify = false)]
    public static void SetStart() => ArrayListGUI.Invalidate();

    [MenuButton("Flow End Color", ButtonType.Option, Category = "Settings", Order = 28, Options = new[] { "Theme", "Purple", "Blue", "Cyan", "Green", "Pink", "Orange", "Red", "White", "Custom RGB" }, Notify = false)]
    public static void SetEnd() => ArrayListGUI.Invalidate();

    [MenuButton("Flow Color Strength", ButtonType.Option, Category = "Settings", Order = 29, Options = new[] { "25%", "50%", "75%", "100%" }, Notify = false)]
    public static void SetStrength() => ArrayListGUI.Invalidate();

    [MenuButton("Flow Opacity", ButtonType.Option, Category = "Settings", Order = 30, Options = new[] { "85%", "60%", "40%", "100%" }, Notify = false)]
    public static void SetOpacity() => ArrayListGUI.Invalidate();

    [MenuButton("Flow Animation", ButtonType.Option, Category = "Settings", Order = 31, Options = new[] { "Pulse", "Static" }, Notify = false)]
    public static void SetAnimation() => ArrayListGUI.Invalidate();

    [MenuButton("Flow RGB", ButtonType.Toggle, Category = "Settings", Order = 32, runOption = RunOption.Once, Notify = false)]
    public static void RgbOn() => ArrayListGUI.Invalidate();
    [MenuDisable("Flow RGB")]
    public static void RgbOff() => ArrayListGUI.Invalidate();

    [MenuButton("Flow RGB Speed", ButtonType.Option, Category = "Settings", Order = 33, Options = new[] { "Slow", "Normal", "Fast" }, Notify = false)]
    public static void SetRgbSpeed() => ArrayListGUI.Invalidate();

    [MenuButton("Flow RGB Editor", ButtonType.Press, Category = "Settings", Order = 34, Notify = false)]
    public static void EditRgb() => Core.Main.OpenFlowColors();

    internal static void LoadColors(int[]? start, int[]? end)
    {
        if (Valid(start)) CustomStart = new Color32((byte)start![0], (byte)start[1], (byte)start[2], 255);
        if (Valid(end)) CustomEnd = new Color32((byte)end![0], (byte)end[1], (byte)end[2], 255);
    }

    internal static void ChangeChannel(bool end, int channel, int direction, bool fine)
    {
        Color32 color = end ? CustomEnd : CustomStart;
        int value = channel == 0 ? color.r : channel == 1 ? color.g : color.b;
        byte changed = (byte)Mathf.Clamp(value + Math.Sign(direction) * (fine ? 1 : 17), 0, 255);
        if (channel == 0) color.r = changed;
        else if (channel == 1) color.g = changed;
        else color.b = changed;
        if (end) CustomEnd = color; else CustomStart = color;
        ArrayListGUI.Invalidate(); MenuPreferences.Save(); Core.Main.RequestRefresh();
    }

    private static bool Valid(int[]? color) => color is { Length: 3 } && Array.TrueForAll(color, value => value is >= 0 and <= 255);

    private static int Index(string name) => ButtonManager.GetButton(name)?.OptionIndex ?? 0;
    private static Color ColorValue(int value, Color theme) => value switch
    {
        1 => new Color32(165, 83, 255, 255), 2 => new Color32(77, 132, 255, 255),
        3 => new Color32(60, 220, 235, 255), 4 => new Color32(83, 220, 142, 255),
        5 => new Color32(244, 113, 187, 255), 6 => new Color32(255, 158, 75, 255),
        7 => new Color32(244, 87, 98, 255), 8 => Color.white, _ => theme
    };
}
