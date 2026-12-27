// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Libraries;
using Zenith.Stuff;

namespace Zenith.Mods.Visuals;

public static class VisualExpansionButtons
{
    [MenuButton("Minimap", ButtonType.Toggle, Category = "Visual", Order = 700, runOption = RunOption.Once, Controls = "", Description = "Live overhead desktop view of the loaded scene.")]
    public static void EnableMinimap() => BetaFeature.Enable<ExpansionVisuals>("Minimap");
    [MenuDisable("Minimap")]
    public static void DisableMinimap() => BetaFeature.Disable("Minimap");

    [MenuButton("World Mirror", ButtonType.Toggle, Category = "Visual", Order = 701, runOption = RunOption.Once, Controls = "", Description = "Place a local live camera mirror in front of you.")]
    public static void EnableWorldMirror() => BetaFeature.Enable<ExpansionVisuals>("World Mirror");
    [MenuDisable("World Mirror")]
    public static void DisableWorldMirror() => BetaFeature.Disable("World Mirror");

    [MenuButton("Underwater Vision", ButtonType.Toggle, Category = "Visual", Order = 703, runOption = RunOption.Once, Controls = "", Description = "Disables loaded native underwater camera/particle effects and restores them on disable.")]
    public static void EnableUnderwaterVision() => BetaFeature.Enable<ExpansionVisuals>("Underwater Vision");
    [MenuDisable("Underwater Vision")]
    public static void DisableUnderwaterVision() => BetaFeature.Disable("Underwater Vision");

    [MenuButton("Skybox Editor", ButtonType.Toggle, Category = "Visual", Order = 704, runOption = RunOption.Once, Controls = "", Description = "Edit a private copy of the current skybox tint.")]
    public static void EnableSkyboxEditor() => BetaFeature.Enable<ExpansionVisuals>("Skybox Editor");
    [MenuDisable("Skybox Editor")]
    public static void DisableSkyboxEditor() => BetaFeature.Disable("Skybox Editor");

    [MenuButton("Surface Inspector", ButtonType.Toggle, Category = "Visual", Order = 705, runOption = RunOption.Once, Controls = "(RG)(RT)", Description = "Aim at a collider to see its name, layer, type and surface normal.")]
    public static void EnableSurfaceInspector() => BetaFeature.Enable<ExpansionVisuals>("Surface Inspector");
    [MenuDisable("Surface Inspector")]
    public static void DisableSurfaceInspector() => BetaFeature.Disable("Surface Inspector");
}
