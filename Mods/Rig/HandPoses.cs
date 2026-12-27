// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Libraries;
using GorillaLocomotion;
using UnityEngine;

namespace Zenith.Mods.Rig;

internal sealed class SpazzRig : RigBehaviour
{
    private VRRig rig = null!;
    private Vector3 left, right, head;

    protected override void OnEnable()
    {
        rig = VRRig.LocalRig;
        left = rig.leftHand.trackingPositionOffset;
        right = rig.rightHand.trackingPositionOffset;
        head = rig.head.trackingPositionOffset;
    }
    protected override void Update()
    {
        if (!InputLib.RightControllerAButton) { Restore(); return; }
        rig.leftHand.trackingPositionOffset = left + Offset(0f);
        rig.rightHand.trackingPositionOffset = right + Offset(2f);
        rig.head.trackingPositionOffset = head + Offset(4f);
    }
    private static Vector3 Offset(float phase) => new Vector3(Mathf.Sin(Time.unscaledTime * 24f + phase), Mathf.Sin(Time.unscaledTime * 29f + phase), Mathf.Cos(Time.unscaledTime * 21f + phase)) * 0.08f;
    private void Restore()
    {
        if (rig == null) return;
        if (rig.leftHand != null) rig.leftHand.trackingPositionOffset = left;
        if (rig.rightHand != null) rig.rightHand.trackingPositionOffset = right;
        if (rig.head != null) rig.head.trackingPositionOffset = head;
    }
    protected override void OnDisable() => Restore();
}

internal sealed class SpazzHands : RigBehaviour
{
    private bool posed;

    protected override void LateUpdate()
    {
        if (!InputLib.RightControllerAButton)
        {
            if (posed) RigRuntime.RestorePose();
            posed = false;
            return;
        }
        var tagger = GorillaTagger.Instance;
        var rig = VRRig.LocalRig;
        RigRuntime.ToggleRig(false);
        posed = true;
        rig.transform.SetPositionAndRotation(tagger.bodyCollider.transform.position + Vector3.up * 0.15f, tagger.bodyCollider.transform.rotation);
        rig.head.rigTarget.rotation = tagger.headCollider.transform.rotation;
        float phase = Time.unscaledTime * 18f;
        rig.leftHand.rigTarget.rotation = tagger.leftHandTransform.rotation * Quaternion.Euler(Mathf.Sin(phase) * 45f, 0f, Mathf.Cos(phase) * 45f);
        rig.rightHand.rigTarget.rotation = tagger.rightHandTransform.rotation * Quaternion.Euler(Mathf.Cos(phase) * 45f, 0f, Mathf.Sin(phase) * 45f);
        rig.leftHand.rigTarget.position = GTPlayer.Instance.LeftHand.controllerTransform.position + rig.leftHand.rigTarget.forward * (0.08f * GTPlayer.Instance.scale);
        rig.rightHand.rigTarget.position = GTPlayer.Instance.RightHand.controllerTransform.position + rig.rightHand.rigTarget.forward * (0.08f * GTPlayer.Instance.scale);
    }
    protected override void OnDisable()
    {
        if (posed) RigRuntime.RestorePose();
        posed = false;
    }
}

internal sealed class GrabRig : RigBehaviour
{
    private bool posed;

    protected override void LateUpdate()
    {
        if (!InputLib.RightGrab)
        {
            if (posed) RigRuntime.RestorePose();
            posed = false;
            return;
        }
        Transform hand = GTPlayer.Instance.RightHand.controllerTransform;
        RigRuntime.ToggleRig(false);
        posed = true;
        VRRig.LocalRig.transform.SetPositionAndRotation(hand.position, hand.rotation);
    }
    protected override void OnDisable()
    {
        if (posed) RigRuntime.RestorePose();
        posed = false;
    }
}
