// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Libraries;
using Zenith.Stuff;

namespace Zenith.Mods.Spammers;

public static class PatternEffectButtons
{
    [MenuButton("Snow Fountain", ButtonType.Toggle, Category = "Spammers", Order = 720, runOption = RunOption.Once, Description = "Local visual effect; visible on this client only.")]
    public static void EnableSnowFountain() => BetaFeature.Enable<PatternEffects>("Snow Fountain");
    [MenuDisable("Snow Fountain")]
    public static void DisableSnowFountain() => BetaFeature.Disable("Snow Fountain");

    [MenuButton("Snowfall Emitter", ButtonType.Toggle, Category = "Spammers", Order = 721, runOption = RunOption.Once, Description = "Local visual effect; visible on this client only.")]
    public static void EnableSnowfallEmitter() => BetaFeature.Enable<PatternEffects>("Snowfall Emitter");
    [MenuDisable("Snowfall Emitter")]
    public static void DisableSnowfallEmitter() => BetaFeature.Disable("Snowfall Emitter");

    [MenuButton("Snowball Trail", ButtonType.Toggle, Category = "Spammers", Order = 722, runOption = RunOption.Once, Description = "Local visual effect; visible on this client only.")]
    public static void EnableSnowballTrail() => BetaFeature.Enable<PatternEffects>("Snowball Trail");
    [MenuDisable("Snowball Trail")]
    public static void DisableSnowballTrail() => BetaFeature.Disable("Snowball Trail");

    [MenuButton("Balloon Fountain", ButtonType.Toggle, Category = "Spammers", Order = 723, runOption = RunOption.Once, Description = "Local visual effect; visible on this client only.")]
    public static void EnableBalloonFountain() => BetaFeature.Enable<PatternEffects>("Balloon Fountain");
    [MenuDisable("Balloon Fountain")]
    public static void DisableBalloonFountain() => BetaFeature.Disable("Balloon Fountain");

    [MenuButton("Bubble Storm", ButtonType.Toggle, Category = "Spammers", Order = 724, runOption = RunOption.Once, Description = "Local visual effect; visible on this client only.")]
    public static void EnableBubbleStorm() => BetaFeature.Enable<PatternEffects>("Bubble Storm");
    [MenuDisable("Bubble Storm")]
    public static void DisableBubbleStorm() => BetaFeature.Disable("Bubble Storm");

    [MenuButton("Rainbow Emitter", ButtonType.Toggle, Category = "Spammers", Order = 725, runOption = RunOption.Once, Description = "Local visual effect; visible on this client only.")]
    public static void EnableRainbowEmitter() => BetaFeature.Enable<PatternEffects>("Rainbow Emitter");
    [MenuDisable("Rainbow Emitter")]
    public static void DisableRainbowEmitter() => BetaFeature.Disable("Rainbow Emitter");

    [MenuButton("Meteor Shower FX", ButtonType.Toggle, Category = "Spammers", Order = 726, runOption = RunOption.Once, Description = "Local visual effect; visible on this client only.")]
    public static void EnableMeteorShowerFX() => BetaFeature.Enable<PatternEffects>("Meteor Shower FX");
    [MenuDisable("Meteor Shower FX")]
    public static void DisableMeteorShowerFX() => BetaFeature.Disable("Meteor Shower FX");

    [MenuButton("Star Emitter", ButtonType.Toggle, Category = "Spammers", Order = 727, runOption = RunOption.Once, Description = "Local visual effect; visible on this client only.")]
    public static void EnableStarEmitter() => BetaFeature.Enable<PatternEffects>("Star Emitter");
    [MenuDisable("Star Emitter")]
    public static void DisableStarEmitter() => BetaFeature.Disable("Star Emitter");

    [MenuButton("Leaf Storm", ButtonType.Toggle, Category = "Spammers", Order = 728, runOption = RunOption.Once, Description = "Local visual effect; visible on this client only.")]
    public static void EnableLeafStorm() => BetaFeature.Enable<PatternEffects>("Leaf Storm");
    [MenuDisable("Leaf Storm")]
    public static void DisableLeafStorm() => BetaFeature.Disable("Leaf Storm");

    [MenuButton("Firefly Emitter", ButtonType.Toggle, Category = "Spammers", Order = 729, runOption = RunOption.Once, Description = "Local visual effect; visible on this client only.")]
    public static void EnableFireflyEmitter() => BetaFeature.Enable<PatternEffects>("Firefly Emitter");
    [MenuDisable("Firefly Emitter")]
    public static void DisableFireflyEmitter() => BetaFeature.Disable("Firefly Emitter");

    [MenuButton("Pixel Burst", ButtonType.Toggle, Category = "Spammers", Order = 730, runOption = RunOption.Once, Description = "Local visual effect; visible on this client only.")]
    public static void EnablePixelBurst() => BetaFeature.Enable<PatternEffects>("Pixel Burst");
    [MenuDisable("Pixel Burst")]
    public static void DisablePixelBurst() => BetaFeature.Disable("Pixel Burst");

    [MenuButton("Heart Fountain", ButtonType.Toggle, Category = "Spammers", Order = 731, runOption = RunOption.Once, Description = "Local visual effect; visible on this client only.")]
    public static void EnableHeartFountain() => BetaFeature.Enable<PatternEffects>("Heart Fountain");
    [MenuDisable("Heart Fountain")]
    public static void DisableHeartFountain() => BetaFeature.Disable("Heart Fountain");

    [MenuButton("Flower Emitter", ButtonType.Toggle, Category = "Spammers", Order = 732, runOption = RunOption.Once, Description = "Local visual effect; visible on this client only.")]
    public static void EnableFlowerEmitter() => BetaFeature.Enable<PatternEffects>("Flower Emitter");
    [MenuDisable("Flower Emitter")]
    public static void DisableFlowerEmitter() => BetaFeature.Disable("Flower Emitter");

    [MenuButton("Smoke Emitter", ButtonType.Toggle, Category = "Spammers", Order = 733, runOption = RunOption.Once, Description = "Local visual effect; visible on this client only.")]
    public static void EnableSmokeEmitter() => BetaFeature.Enable<PatternEffects>("Smoke Emitter");
    [MenuDisable("Smoke Emitter")]
    public static void DisableSmokeEmitter() => BetaFeature.Disable("Smoke Emitter");

    [MenuButton("Particle Vortex", ButtonType.Toggle, Category = "Spammers", Order = 734, runOption = RunOption.Once, Description = "Local visual effect; visible on this client only.")]
    public static void EnableParticleVortex() => BetaFeature.Enable<PatternEffects>("Particle Vortex");
    [MenuDisable("Particle Vortex")]
    public static void DisableParticleVortex() => BetaFeature.Disable("Particle Vortex");

}
