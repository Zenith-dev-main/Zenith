// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using GorillaLocomotion;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;

namespace Zenith.Mods.Movement;

public static class Speedboost
{
    private static GTPlayer? owner;
    private static float originalSpeed, originalMultiplier, appliedSpeed, appliedMultiplier;

    [MenuButton("Speed Boost", ButtonType.Toggle, Category = "Movement", Order = 0, runOption = RunOption.FixedUpdate, Description = "Increase jump speed while enabled")]
    public static void Spedboost()
    {
        float rot = CodeRot.Factor("Rot Speed Boost");
        Apply(SpeedBoostSettings.JumpSpeed * rot, SpeedBoostSettings.Multiplier * (1 + (rot - 1) * .35f));
    }

    [MenuButton("Ultra Speed Boost", ButtonType.Toggle, Category = "Movement", Order = 1, runOption = RunOption.FixedUpdate, Description = "Sets maxJumpSpeed to 999 and jumpMultiplier to 2.2")]
    public static void MosaSpedboost() => Apply(999f, 2.2f);

    public static void MegaSpedboost() => Apply(10f, 1.8f);

    [MenuEnable("Speed Boost")]
    public static void StartNormal() => ButtonManager.SetEnabled("Ultra Speed Boost", false);

    [MenuEnable("Ultra Speed Boost")]
    public static void StartMosa() => ButtonManager.SetEnabled("Speed Boost", false);

    private static void Apply(float speed, float multiplier)
    {
        var player = GTPlayer.Instance;
        if (player == null) { Reset(); return; }
        if (owner != player)
        {
            Reset();
            owner = player;
            originalSpeed = player.maxJumpSpeed;
            originalMultiplier = player.jumpMultiplier;
            PortTools.Register(Reset);
        }
        else
        {
            if (player.maxJumpSpeed != appliedSpeed) originalSpeed = player.maxJumpSpeed;
            if (player.jumpMultiplier != appliedMultiplier) originalMultiplier = player.jumpMultiplier;
        }
        player.maxJumpSpeed = appliedSpeed = speed;
        player.jumpMultiplier = appliedMultiplier = multiplier;
    }

    [MenuDisable("Speed Boost")]
    public static void Reset()
    {
        if (owner != null)
        {
            if (owner.maxJumpSpeed == appliedSpeed) owner.maxJumpSpeed = originalSpeed;
            if (owner.jumpMultiplier == appliedMultiplier) owner.jumpMultiplier = originalMultiplier;
        }
        owner = null;
    }

    [MenuDisable("Mosa Speed Boost")]
    public static void StopMosa() => Reset();
}
