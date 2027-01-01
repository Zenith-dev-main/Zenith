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
    private readonly RigPlacementPreview preview = new();
    private readonly CreativeTools.Session session = new();

    protected override void OnEnable() => session.Changed();

    protected override void LateUpdate()
    {
        if (session.Changed()) { ButtonManager.SetEnabled("Rig Gun", false); return; }
        if (Core.Main.IsMenuOpen || Core.Main.TextInputActive) { preview.Hide(); Restore(); return; }
        bool selected = GunLib.UpdateGun(GunLib.AimHand, GunLib.AimPressed, GunLib.SelectPressed, out Vector3 point);
        if (!GunLib.Enabled || !GunLib.HasHit) { preview.Hide(); Restore(); return; }
        Vector3 target = point + GunLib.LastHit.normal * (.2f * GTPlayer.Instance.scale);
        if (!selected)
        {
            Restore();
            preview.Show(VRRig.LocalRig, target, VRRig.LocalRig.transform.rotation);
            return;
        }
        preview.Hide();
        RigRuntime.ToggleRig(false);
        posed = true;
        VRRig.LocalRig.transform.position = target;
    }
    private void Restore()
    {
        if (!posed) return;
        RigRuntime.RestorePose();
        posed = false;
    }
    protected override void OnDisable() { preview.Clear(); Restore(); GunLib.Hide(); }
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
