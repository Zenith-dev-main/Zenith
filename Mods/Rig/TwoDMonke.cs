// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using Zenith.Libraries;
using Zenith.Stuff;

namespace Zenith.Mods.Rig;

internal sealed class TwoDMonke : BetaFeature
{
    private Transform? target;
    private Vector3 original, applied;
    [MenuButton("2D Monke", ButtonType.Toggle, Category = "Rig", Order = 450, runOption = RunOption.Once, Description = "Flatten your local avatar's body mesh into a thin 2D shape.")]
    public static void EnableFlat() => Enable<TwoDMonke>("2D Monke");
    [MenuDisable("2D Monke")]
    public static void DisableFlat() => Disable("2D Monke");
    protected override void Setup()
    {
        var rig = VRRig.LocalRig;
        if (rig == null || rig.bodyRenderer == null) { Unavailable("the local avatar is not ready."); return; }
        target = rig.bodyRenderer.transform;
        original = target.localScale;
        applied = new Vector3(original.x, original.y, original.z * 0.05f);
        target.localScale = applied;
    }
    protected override void Cleanup()
    {
        if (target != null && target.localScale == applied) target.localScale = original;
        target = null;
    }
}
