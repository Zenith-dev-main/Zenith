// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Libraries;
using Zenith.Stuff;

namespace Zenith.Mods.Spammers;

public static class SharedEffectButtons
{
    [MenuButton("Block Shared Effects", ButtonType.Toggle, Category = "Spammers", Order = 735, runOption = RunOption.Once, Description = "Hide other participants' shared cosmetic effects on this client.")]
    public static void BlockSharedEffects() => SharedEffects.SetReceiving(false);
    [MenuDisable("Block Shared Effects")]
    public static void ReceiveSharedEffects() => SharedEffects.SetReceiving(true);

    [MenuButton("Shared Celebration", ButtonType.Toggle, Category = "Spammers", Order = 736, runOption = RunOption.Once, Description = "Cosmetic effect visible to nearby participating Zenith clients.")]
    public static void EnableSharedCelebration() => BetaFeature.Enable<SharedEffects>("Shared Celebration");
    [MenuDisable("Shared Celebration")]
    public static void DisableSharedCelebration() => BetaFeature.Disable("Shared Celebration");

    [MenuButton("Shared Fireflies", ButtonType.Toggle, Category = "Spammers", Order = 737, runOption = RunOption.Once, Description = "Cosmetic effect visible to nearby participating Zenith clients.")]
    public static void EnableSharedFireflies() => BetaFeature.Enable<SharedEffects>("Shared Fireflies");
    [MenuDisable("Shared Fireflies")]
    public static void DisableSharedFireflies() => BetaFeature.Disable("Shared Fireflies");

    [MenuButton("Shared Aura", ButtonType.Toggle, Category = "Spammers", Order = 738, runOption = RunOption.Once, Description = "Cosmetic effect visible to nearby participating Zenith clients.")]
    public static void EnableSharedAura() => BetaFeature.Enable<SharedEffects>("Shared Aura");
    [MenuDisable("Shared Aura")]
    public static void DisableSharedAura() => BetaFeature.Disable("Shared Aura");

    [MenuButton("Shared Trails", ButtonType.Toggle, Category = "Spammers", Order = 739, runOption = RunOption.Once, Description = "Cosmetic effect visible to nearby participating Zenith clients.")]
    public static void EnableSharedTrails() => BetaFeature.Enable<SharedEffects>("Shared Trails");
    [MenuDisable("Shared Trails")]
    public static void DisableSharedTrails() => BetaFeature.Disable("Shared Trails");

    [MenuButton("Shared Emotes", ButtonType.Toggle, Category = "Spammers", Order = 740, runOption = RunOption.Once, Description = "Cosmetic effect visible to nearby participating Zenith clients.")]
    public static void EnableSharedEmotes() => BetaFeature.Enable<SharedEffects>("Shared Emotes");
    [MenuDisable("Shared Emotes")]
    public static void DisableSharedEmotes() => BetaFeature.Disable("Shared Emotes");

    [MenuButton("Shared Snowfall", ButtonType.Toggle, Category = "Spammers", Order = 741, runOption = RunOption.Once, Description = "Cosmetic effect visible to nearby participating Zenith clients.")]
    public static void EnableSharedSnowfall() => BetaFeature.Enable<SharedEffects>("Shared Snowfall");
    [MenuDisable("Shared Snowfall")]
    public static void DisableSharedSnowfall() => BetaFeature.Disable("Shared Snowfall");

    [MenuButton("Shared Drawing", ButtonType.Toggle, Category = "Spammers", Order = 742, runOption = RunOption.Once, Description = "Cosmetic effect visible to nearby participating Zenith clients.")]
    public static void EnableSharedDrawing() => BetaFeature.Enable<SharedEffects>("Shared Drawing");
    [MenuDisable("Shared Drawing")]
    public static void DisableSharedDrawing() => BetaFeature.Disable("Shared Drawing");

    [MenuButton("Shared Props", ButtonType.Toggle, Category = "Spammers", Order = 743, runOption = RunOption.Once, Description = "Cosmetic effect visible to nearby participating Zenith clients.")]
    public static void EnableSharedProps() => BetaFeature.Enable<SharedEffects>("Shared Props");
    [MenuDisable("Shared Props")]
    public static void DisableSharedProps() => BetaFeature.Disable("Shared Props");

    [MenuButton("Shared Waypoints", ButtonType.Toggle, Category = "Spammers", Order = 744, runOption = RunOption.Once, Description = "Cosmetic effect visible to nearby participating Zenith clients.")]
    public static void EnableSharedWaypoints() => BetaFeature.Enable<SharedEffects>("Shared Waypoints");
    [MenuDisable("Shared Waypoints")]
    public static void DisableSharedWaypoints() => BetaFeature.Disable("Shared Waypoints");

    [MenuButton("Shared Rhythm", ButtonType.Toggle, Category = "Spammers", Order = 745, runOption = RunOption.Once, Description = "Cosmetic effect visible to nearby participating Zenith clients.")]
    public static void EnableSharedRhythm() => BetaFeature.Enable<SharedEffects>("Shared Rhythm");
    [MenuDisable("Shared Rhythm")]
    public static void DisableSharedRhythm() => BetaFeature.Disable("Shared Rhythm");

}
