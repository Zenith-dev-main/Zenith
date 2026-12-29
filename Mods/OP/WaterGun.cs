// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;
using UnityEngine;

namespace Zenith.Mods.OP;

internal sealed class WaterGun : BetaFeature
{
    private static bool Local = true;

    [MenuButton("Water Gun", ButtonType.Toggle, Category = "OP", Order = 310, runOption = RunOption.Once, Controls = "(RG)(RT)", Description = "Aim and fire native water splash effects.")]
    public static void EnableWater() => Enable<WaterGun>("Water Gun");

    [MenuButton("Water Gun Mode", ButtonType.Option, Category = "Settings", Order = 467, Options = new[] { "Local", "Networked" }, ForMods = new[] { "Water Gun" }, Notify = false)]
    public static void SetMode()
    {
        Local = ButtonManager.GetButton("Water Gun Mode")?.OptionIndex != 1;
    }

    [MenuDisable("Water Gun")]
    public static void DisableWater() => Disable("Water Gun");
    protected override void Setup() { }
    protected override void Tick()
    {
        if (!Place(out Vector3 point, out Vector3 normal)) return;
        WaterEffects.Splash(point,Quaternion.FromToRotation(Vector3.up, normal), Local: Local);
    }
    protected override void Cleanup() => GunLib.Hide();
}