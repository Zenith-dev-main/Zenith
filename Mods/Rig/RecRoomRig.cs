// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using GorillaLocomotion;
using UnityEngine;

namespace Zenith.Mods.Rig;

internal sealed class RecRoomRig : RigBehaviour
{
    protected override void LateUpdate()
    {
        VRRig rig = VRRig.LocalRig;
        if (GorillaTagger.Instance.mainCamera == null) return;

        Transform cameraTransform = GorillaTagger.Instance.mainCamera.transform;
        Transform leftHand = GTPlayer.Instance.LeftHand.controllerTransform;
        Transform rightHand = GTPlayer.Instance.RightHand.controllerTransform;

        Vector3 headForward = new Vector3(cameraTransform.forward.x, 0, cameraTransform.forward.z).normalized;
        Vector3 handCenter = (leftHand.position + rightHand.position) * 0.5f;
        Vector3 handDirection = new Vector3(handCenter.x - cameraTransform.position.x, 0, handCenter.z - cameraTransform.position.z).normalized;

        bool leftHandBehind = Vector3.Dot(leftHand.position - cameraTransform.position, headForward) < 0f;
        bool rightHandBehind = Vector3.Dot(rightHand.position - cameraTransform.position, headForward) < 0f;

        float reductionFactor = 0.4f;
        if (leftHandBehind || rightHandBehind)
            reductionFactor = 0.2f;

        Vector3 torsoDirection = Vector3.Lerp(headForward, handDirection, reductionFactor);
        if (torsoDirection.sqrMagnitude < 0.0001f) return;

        rig.transform.rotation = Quaternion.Euler(0f, Quaternion.LookRotation(torsoDirection, Vector3.up).eulerAngles.y, 0f);

        rig.head.MapMine(rig.scaleFactor, rig.playerOffsetTransform);
        rig.leftHand.MapMine(rig.scaleFactor, rig.playerOffsetTransform);
        rig.rightHand.MapMine(rig.scaleFactor, rig.playerOffsetTransform);
    }
}
