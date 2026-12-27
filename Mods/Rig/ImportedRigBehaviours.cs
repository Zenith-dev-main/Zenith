// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core.Managers;
using Zenith.Libraries;
using GorillaLocomotion;
using UnityEngine;

namespace Zenith.Mods.Rig;

internal sealed class RigGun : RigBehaviour
{
    private bool posed;

    protected override void LateUpdate()
    {
        if (!GunLib.UpdateGun(GunLib.AimHand, GunLib.AimPressed, GunLib.SelectPressed, out Vector3 point)) { Restore(); return; }
        RigRuntime.ToggleRig(false);
        posed = true;
        VRRig.LocalRig.transform.position = point + GunLib.LastHit.normal * (0.2f * GTPlayer.Instance.scale);
    }
    private void Restore()
    {
        if (!posed) return;
        RigRuntime.RestorePose();
        posed = false;
    }
    protected override void OnDisable() { Restore(); GunLib.Hide(); }
}

internal sealed class FixedLongArms : RigBehaviour
{
    private Transform? player;
    private Vector3 original;

    protected override void OnEnable()
    {
        ButtonManager.SetEnabled("Long Arms", false);
        ButtonManager.SetEnabled("Size Changer", false);
        player = GTPlayer.Instance.transform;
        original = player.localScale;
    }
    protected override void LateUpdate()
    {
        if (player == null || GTPlayer.Instance == null || player != GTPlayer.Instance.transform)
        {
            ButtonManager.SetEnabled("Fixed LongArms", false);
            return;
        }
        player.localScale = new Vector3(1.5f, 1.5f, 1.5f);
    }
    protected override void OnDisable()
    {
        if (player != null) player.localScale = original;
        player = null;
    }
}

internal sealed class FakeLag : RigBehaviour
{
    private float nextUpdate;

    protected override void OnEnable() => nextUpdate = 0f;
    protected override void LateUpdate()
    {
        RigRuntime.ToggleRig(false);
        if (Time.unscaledTime < nextUpdate) return;
        nextUpdate = Time.unscaledTime + 0.5f;
        VRRig rig = VRRig.LocalRig;
        rig.enabled = true;
        try { rig.PostTick(); }
        finally { if (rig != null) rig.enabled = false; }
    }
}
