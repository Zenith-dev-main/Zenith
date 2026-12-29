// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Libraries;
using Zenith.Stuff;
using UnityEngine;

namespace Zenith.Mods.Fun;

public static class SplashOrbitGun
{
    private static VRRig? target;
    private static float angle;
    private const float Radius = 1.25f;
    private const float Speed = 360f;

    [MenuButton("Splash Orbit Gun", ButtonType.Toggle, Category = "Fun", Order = 468, runOption = RunOption.Once, Controls = "(RG)(RT)", Description = "Create orbiting water splashes around a selected player.")]
    public static void Enable()
    {
        PortTools.ClaimPointer("Splash Orbit Gun");
        PortTools.Register(Disable, Tick);
    }

    [MenuDisable("Splash Orbit Gun")]
    public static void Disable()
    {
        PortTools.RemoveTick(Tick);
        GunLib.Hide();
        target = null;
        angle = 0f;
    }

    private static void Tick()
    {
        if (!PortTools.Ready) return;
        if (!GunLib.UpdateRigGun(GunLib.AimHand, GunLib.AimPressed, GunLib.SelectPressed, ref target) || target == null)
        {
            angle = 0f;
            return;
        }
        angle = Mathf.Repeat(angle + Speed * Time.deltaTime, 360f);
        float rad = angle * Mathf.Deg2Rad;
        Vector3 center = target.transform.position;
        Vector3 offset = new(Mathf.Cos(rad) * Radius, Mathf.Sin(rad * 2f) * .25f, Mathf.Sin(rad) * Radius);
        WaterEffects.Splash(center + offset, Quaternion.identity, Local: false);
    }
}