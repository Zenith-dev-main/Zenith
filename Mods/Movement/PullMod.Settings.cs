// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using UnityEngine;
using Zenith.Core.Managers;
using Zenith.Stuff;

namespace Zenith.Mods.Movement;

public static partial class PullMod
{
    private static readonly PullMode[] modes = { PullMode.Classic, PullMode.Stable, PullMode.Dynamic, PullMode.Smooth, PullMode.Elastic, PullMode.Directional, PullMode.Curve };
    private static readonly Dictionary<string, int> defaults = new(StringComparer.Ordinal);

    internal static void Initialize()
    {
        if (defaults.Count != 0) return;
        defaults.Add("Pull Method", 0); defaults.Add("Pull Input", 0); defaults.Add("Pull Hand", 0); defaults.Add("Pull Activation", 0);
        Values("Pull Power", 0.001f, 0.2f, 0.001f, 0.025f, "F3");
        Values("Pull Uphill Power", 0.001f, 0.1f, 0.001f, 0.02f, "F3");
        Values("OG Pull Strength", 0.001f, 5f, 0.001f, 0.025f, "F3");
        Values("Pull Momentum", 0f, 0.05f, 0.0001f, 0.001f, "F4");
        Values("Pull Maximum", 0.01f, 1f, 0.001f, 0.07f, "F3");
        Values("Pull Extra Power", 0.1f, 10f, 0.01f, 1f, "F2");
        Values("Pull Smoothing", 1f, 30f, 0.1f, 12f, "F1");
        Values("Pull Release Window", 0.01f, 0.5f, 0.01f, 0.1f, "F2");
        Values("Pull Touch Linger", 0f, 0.5f, 0.01f, 0.06f, "F2");
        Values("Pull Max Velocity", 1f, 150f, 0.1f, 15f, "F1");
    }

    private static void Values(string name, float min, float max, float step, float value, string format)
    {
        var button = ButtonManager.GetButton(name);
        if (button == null) return;
        int count = Mathf.RoundToInt((max - min) / step) + 1;
        var options = new string[count];
        for (int i = 0; i < count; i++) options[i] = (min + i * step).ToString(format, CultureInfo.InvariantCulture);
        button.Attribute.Options = options;
        button.OptionIndex = Mathf.Clamp(Mathf.RoundToInt((value - min) / step), 0, count - 1);
        defaults.Add(name, button.OptionIndex);
    }

    private static int Index(string name) => ButtonManager.GetButton(name)?.OptionIndex ?? 0;
    private static float Value(string name) => float.Parse(ButtonManager.GetButton(name)!.Option, CultureInfo.InvariantCulture);

    [MenuButton("Pull Method", ButtonType.Option, Category = "Settings", Order = 135, ForMods = new[] { "PullMod" }, Options = new[] { "Classic", "Stable", "Dynamic", "Smooth", "Elastic", "Directional", "Curve" }, Notify = false)]
    public static void SetMethod() { settings.Method = modes[Index("Pull Method")]; Reset(); }

    [MenuButton("Pull Input", ButtonType.Option, Category = "Settings", Order = 136, ForMods = new[] { "PullMod" }, Options = new[] { "Right Grip", "Left Grip", "Right Trigger", "Left Trigger", "Right Joystick", "Left Joystick", "A", "B", "Left Primary", "Left Secondary", "Left Wand", "Right Wand" }, Notify = false)]
    public static void SetInput()
    {
        settings.InputIndex = Index("Pull Input");
        var button = ButtonManager.GetButton("PullMod");
        if (button != null) button.Attribute.Controls = "(" + ButtonManager.GetButton("Pull Input")!.Option + ")";
        Reset();
    }

    [MenuButton("Pull Hand", ButtonType.Option, Category = "Settings", Order = 137, ForMods = new[] { "PullMod" }, Options = new[] { "Both", "Left", "Right" }, Notify = false)]
    public static void SetHand() { settings.Hand = (HandMode)Index("Pull Hand"); Reset(); }

    [MenuButton("Pull Activation", ButtonType.Option, Category = "Settings", Order = 138, ForMods = new[] { "PullMod" }, Options = new[] { "Release", "Touch", "Hold", "Toggle" }, Notify = false, Description = "Classic always uses a single release, as in APMV1.1.")]
    public static void SetActivation() { settings.Activation = (ActivationMode)Index("Pull Activation"); Reset(); }

    [MenuButton("OG PullMod", ButtonType.Toggle, Category = "Settings", Order = 139, ForMods = new[] { "PullMod" }, runOption = RunOption.Once, Description = "Preserves APMV1.1's current OG mode: no movement is applied.")]
    public static void EnableOG() { settings.OGSlider = true; Reset(); }

    [MenuDisable("OG PullMod")]
    public static void DisableOG() { settings.OGSlider = false; Reset(); }

    [MenuButton("Pull Velocity Clamp", ButtonType.Toggle, Category = "Settings", Order = 140, ForMods = new[] { "PullMod" }, runOption = RunOption.Once, DefaultEnabled = true, Notify = false)]
    public static void EnableClamp() => settings.ClampVelocity = true;

    [MenuDisable("Pull Velocity Clamp")]
    public static void DisableClamp() => settings.ClampVelocity = false;

    [MenuButton("Pull Power", ButtonType.Option, Category = "Settings", Order = 141, ForMods = new[] { "PullMod" }, Options = new[] { "0.0250" }, LoopOptions = false, Notify = false)]
    public static void SetPullPower() => settings.PullPower = Value("Pull Power");

    [MenuButton("Pull Uphill Power", ButtonType.Option, Category = "Settings", Order = 142, ForMods = new[] { "PullMod" }, Options = new[] { "0.0200" }, LoopOptions = false, Notify = false)]
    public static void SetUpHillPull() => settings.UpHillPull = Value("Pull Uphill Power");

    [MenuButton("OG Pull Strength", ButtonType.Option, Category = "Settings", Order = 143, ForMods = new[] { "PullMod" }, Options = new[] { "0.0250" }, LoopOptions = false, Notify = false)]
    public static void SetLegacyPower() => settings.LegacyPower = Value("OG Pull Strength");

    [MenuButton("Pull Momentum", ButtonType.Option, Category = "Settings", Order = 144, ForMods = new[] { "PullMod" }, Options = new[] { "0.0010" }, LoopOptions = false, Notify = false)]
    public static void SetMomentum() => settings.Momentum = Value("Pull Momentum");

    [MenuButton("Pull Maximum", ButtonType.Option, Category = "Settings", Order = 145, ForMods = new[] { "PullMod" }, Options = new[] { "0.0700" }, LoopOptions = false, Notify = false)]
    public static void SetMaxPull() => settings.MaxPull = Value("Pull Maximum");

    [MenuButton("Pull Extra Power", ButtonType.Option, Category = "Settings", Order = 146, ForMods = new[] { "PullMod" }, Options = new[] { "1.0000" }, LoopOptions = false, Notify = false)]
    public static void SetExtraPower() => settings.ExtraPower = Value("Pull Extra Power");

    [MenuButton("Pull Smoothing", ButtonType.Option, Category = "Settings", Order = 147, ForMods = new[] { "PullMod" }, Options = new[] { "12.0000" }, LoopOptions = false, Notify = false)]
    public static void SetSmoothing() => settings.Smoothing = Value("Pull Smoothing");

    [MenuButton("Pull Release Window", ButtonType.Option, Category = "Settings", Order = 148, ForMods = new[] { "PullMod" }, Options = new[] { "0.1000" }, LoopOptions = false, Notify = false)]
    public static void SetReleaseWindow() => settings.ReleaseWindow = Value("Pull Release Window");

    [MenuButton("Pull Touch Linger", ButtonType.Option, Category = "Settings", Order = 149, ForMods = new[] { "PullMod" }, Options = new[] { "0.0600" }, LoopOptions = false, Notify = false)]
    public static void SetTouchLinger() => settings.TouchLinger = Value("Pull Touch Linger");

    [MenuButton("Pull Max Velocity", ButtonType.Option, Category = "Settings", Order = 150, ForMods = new[] { "PullMod" }, Options = new[] { "15.0000" }, LoopOptions = false, Notify = false)]
    public static void SetMaxVelocity() => settings.MaxVelocity = Value("Pull Max Velocity");

    [MenuButton("Reset PullMod Settings", ButtonType.Press, Category = "Settings", Order = 151, ForMods = new[] { "PullMod" })]
    public static void ResetSettings()
    {
        ButtonManager.SetEnabled("PullMod", false);
        ButtonManager.SetEnabled("OG PullMod", false);
        ButtonManager.SetEnabled("Pull Velocity Clamp", true);
        foreach (var pair in defaults)
            if (ButtonManager.GetButton(pair.Key) is { } button) ButtonManager.SetOption(button, pair.Value);
        Reset();
    }
}
