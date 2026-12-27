// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Stuff;

namespace Zenith.Mods.Holdables;

internal sealed partial class HandProps
{
    [MenuButton("Drawing Tablet", ButtonType.Toggle, Category = "Holdables", Order = 4058, runOption = RunOption.Once, Description = "Paint with the opposite grip or mouse. Right-click to erase. Export PNG saves your image locally.")]
    public static void StartTablet() => HandTools.Equip<HandProps>("Drawing Tablet");
    [MenuDisable("Drawing Tablet")]
    public static void StopTablet() => Disable("Drawing Tablet");
    [MenuButton("Pocket Abacus", ButtonType.Toggle, Category = "Holdables", Order = 4059, runOption = RunOption.Once, Description = "Choose a column, then press A or Space to advance the beads.")]
    public static void StartAbacus() => HandTools.Equip<HandProps>("Pocket Abacus");
    [MenuDisable("Pocket Abacus")]
    public static void StopAbacus() => Disable("Pocket Abacus");
    [MenuButton("Pocket Calculator", ButtonType.Toggle, Category = "Holdables", Order = 4060, runOption = RunOption.Once, Description = "Use the keypad or type an expression to calculate it.")]
    public static void StartCalculator() => HandTools.Equip<HandProps>("Pocket Calculator");
    [MenuDisable("Pocket Calculator")]
    public static void StopCalculator() => Disable("Pocket Calculator");
    [MenuButton("Signal Lantern", ButtonType.Toggle, Category = "Holdables", Order = 4061, runOption = RunOption.Once, Description = "Flash a message as Morse code or decode dots and dashes.")]
    public static void StartLantern() => HandTools.Equip<HandProps>("Signal Lantern");
    [MenuDisable("Signal Lantern")]
    public static void StopLantern() => Disable("Signal Lantern");
    [MenuButton("Pocket Gyroscope", ButtonType.Toggle, Category = "Holdables", Order = 4062, runOption = RunOption.Once, Description = "Press A or Space to reset your gyro reference.")]
    public static void StartGyroscope() => HandTools.Equip<HandProps>("Pocket Gyroscope");
    [MenuDisable("Pocket Gyroscope")]
    public static void StopGyroscope() => Disable("Pocket Gyroscope");
    [MenuButton("Kaleidoscope", ButtonType.Toggle, Category = "Holdables", Order = 4063, runOption = RunOption.Once, Description = "Rotate a mirrored rainbow pattern.")]
    public static void StartKaleidoscope() => HandTools.Equip<HandProps>("Kaleidoscope");
    [MenuDisable("Kaleidoscope")]
    public static void StopKaleidoscope() => Disable("Kaleidoscope");
    [MenuButton("Optical Prism", ButtonType.Toggle, Category = "Holdables", Order = 4064, runOption = RunOption.Once, Description = "Aim your other hand through the prism to see the light split.")]
    public static void StartPrism() => HandTools.Equip<HandProps>("Optical Prism");
    [MenuDisable("Optical Prism")]
    public static void StopPrism() => Disable("Optical Prism");
    [MenuButton("Origami Workbench", ButtonType.Toggle, Category = "Holdables", Order = 4066, runOption = RunOption.Once, Description = "Press A or Space to cycle through four paper folds.")]
    public static void StartOrigami() => HandTools.Equip<HandProps>("Origami Workbench");
    [MenuDisable("Origami Workbench")]
    public static void StopOrigami() => Disable("Origami Workbench");
    [MenuButton("Puzzle Cube", ButtonType.Toggle, Category = "Holdables", Order = 4067, runOption = RunOption.Once, Description = "Turn a face, scramble the cube or solve it.")]
    public static void StartCube() => HandTools.Equip<HandProps>("Puzzle Cube");
    [MenuDisable("Puzzle Cube")]
    public static void StopCube() => Disable("Puzzle Cube");
}
