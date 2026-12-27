// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Libraries;
using GorillaLocomotion;
using UnityEngine;

namespace Zenith.Mods.Rig;

internal sealed class JumpscareGun : PlayerPoseGun
{
    protected override void Pose(VRRig person)
    {
        Transform head = person.head.rigTarget;
        float scale = Mathf.Clamp(person.scaleFactor, 0.2f, 3f);
        Vector3 forward = Forward(person);
        Vector3 facePosition = head.position + forward * (0.4f * scale);
        Vector3 bodyPosition = facePosition - Vector3.up * (0.35f * scale);
        Body(person, bodyPosition, -forward);
        VRRig rig = VRRig.LocalRig;
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        Vector3 hands = head.position + forward * (0.2f * scale);
        Quaternion rotation = Quaternion.LookRotation(-forward, Vector3.up);
        rig.head.rigTarget.SetPositionAndRotation(facePosition, rotation);
        rig.leftHand.rigTarget.SetPositionAndRotation(hands + right * (0.25f * scale), rotation);
        rig.rightHand.rigTarget.SetPositionAndRotation(hands - right * (0.25f * scale), rotation);
    }
}
