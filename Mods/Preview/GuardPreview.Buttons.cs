// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Libraries;
using Zenith.Stuff;

namespace Zenith.Mods.Preview;
internal sealed partial class GuardPreview
{
    [MenuButton("Photosensitivity Guard", ButtonType.Toggle, Category = "Safety", Order = 4078, runOption = RunOption.Once, Description = "Reduce the rate and brightness of Zenith's local particle emitters.")]
    public static void Start78() => Enable<GuardPreview>("Photosensitivity Guard");
    [MenuDisable("Photosensitivity Guard")]
    public static void Stop78() => Disable("Photosensitivity Guard");
    [MenuButton("Stuck Input Recovery", ButtonType.Toggle, Category = "Safety", Order = 4079, runOption = RunOption.Once, Description = "Detect and release stale synthetic input states created by Zenith itself.")]
    public static void Start79() => Enable<GuardPreview>("Stuck Input Recovery");
    [MenuDisable("Stuck Input Recovery")]
    public static void Stop79() => Disable("Stuck Input Recovery");
    [MenuButton("Rolling Audio Level Meter", ButtonType.Toggle, Category = "Safety", Order = 4080, runOption = RunOption.Once, Description = "Show rolling peak and average levels in dBFS for supported local sources.")]
    public static void Start80() => Enable<GuardPreview>("Rolling Audio Level Meter");
    [MenuDisable("Rolling Audio Level Meter")]
    public static void Stop80() => Disable("Rolling Audio Level Meter");
    [MenuButton("Frame Spike Capture", ButtonType.Toggle, Category = "Safety", Order = 4081, runOption = RunOption.Once, Description = "Capture a short rolling timing snapshot when an observed frame exceeds a threshold.")]
    public static void Start81() => Enable<GuardPreview>("Frame Spike Capture");
    [MenuDisable("Frame Spike Capture")]
    public static void Stop81() => Disable("Frame Spike Capture");
    [MenuButton("Replica Quarantine", ButtonType.Toggle, Category = "Safety", Order = 4082, runOption = RunOption.Once, Description = "Ignore a selected peer's optional companion effects and clear its existing replicas locally.")]
    public static void Start82() => Enable<GuardPreview>("Replica Quarantine");
    [MenuDisable("Replica Quarantine")]
    public static void Stop82() => Disable("Replica Quarantine");
    [MenuButton("Local Content Import Validator", ButtonType.Toggle, Category = "Safety", Order = 4084, runOption = RunOption.Once, Description = "Validate allowlisted audio, macro and data formats with bounded size before import.")]
    public static void Start84() => Enable<GuardPreview>("Local Content Import Validator");
    [MenuDisable("Local Content Import Validator")]
    public static void Stop84() => Disable("Local Content Import Validator");
    [MenuButton("Render Budget Guard", ButtonType.Toggle, Category = "Safety", Order = 4085, runOption = RunOption.Once, Description = "Adapt local emitter particle counts using a reversible frame-budget controller and hysteresis.")]
    public static void Start85() => Enable<GuardPreview>("Render Budget Guard");
    [MenuDisable("Render Budget Guard")]
    public static void Stop85() => Disable("Render Budget Guard");
}
