// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using GorillaLocomotion;
using UnityEngine;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;

namespace Zenith.Mods.Fun;

public static class SplashHands
{
    private static float Cooldown;

    [MenuButton("Splash Hands", ButtonType.Toggle, Category = "Fun", Order = 451, runOption = RunOption.Once, Description = "Create water splashes when touching surfaces.")]
    public static void Enable()
    {
        Cooldown = 0f;
        PortTools.Register(Disable, Tick);
    }

    [MenuDisable("Splash Hands")]
    public static void Disable()
    {
        PortTools.RemoveTick(Tick);
        Cooldown = 0f;
    }

    private static void Tick()
    {
        if (!PortTools.Ready || Time.time < Cooldown) return;
        var player = GTPlayer.Instance;
        if (player.IsHandTouching(true))
        {
            PlayEffect(player.RightHand.controllerTransform.position);
        }
        else if (player.IsHandTouching(false))
        {
            PlayEffect(player.LeftHand.controllerTransform.position);
        }
        else return;
        Cooldown = Time.time + .1f;
    }

    private static void PlayEffect(Vector3 position)
    {
        var water = GTPlayer.Instance.waterParams;
        var effect = ObjectPools.instance.Instantiate(water.splashEffect, position, Quaternion.identity, 4f).GetComponent<WaterSplashEffect>();
        if (effect != null) effect.PlayEffect(true, false, 4f, null);
    }
}
