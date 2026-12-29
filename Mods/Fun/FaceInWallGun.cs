// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Libraries;
using Zenith.Stuff;
using UnityEngine;

namespace Zenith.Mods.Rig;

internal sealed class FaceInWallGun : RigBehaviour
{
    private const float MaxDistance = 20f;
    private const float EmbedDepth = .08f;
    private bool applied;
    private GorillaIK? localIK;

    [MenuButton("Face In Wall Gun", ButtonType.Toggle, Category = "Fun", Order = 60, runOption = RunOption.Once, Controls = "(RG)(RT)", Description = "Position your rig against a wall.")]
    public static void Enable() => RigRuntime.Enable<FaceInWallGun>("Face In Wall Gun");

    [MenuDisable("Face In Wall Gun")]
    public static void Disable() => RigRuntime.Disable("Face In Wall Gun");

    protected override void LateUpdate()
    {
        if (!GunLib.UpdateGun(GunLib.AimHand, GunLib.AimPressed, GunLib.SelectPressed, out _, MaxDistance))
        {
            Restore();
            return;
        }

        RaycastHit ray = GunLib.LastHit;
        if (ray.collider == null || Mathf.Abs(ray.normal.y) > .9f || ray.collider.GetComponentInParent<VRRig>() != null)
        {
            Restore();
            return;
        }
        var rig = VRRig.LocalRig;
        if (rig == null || rig.head?.rigTarget == null)
        {
            Restore();
            return;
        }
        if (!applied)
        {
            localIK = rig.GetComponent<GorillaIK>();
            applied = true;
        }
        RigRuntime.ToggleRig(false);
        Quaternion faceRot = Quaternion.LookRotation(ray.normal, Vector3.up);
        Quaternion bodyRot = faceRot * Quaternion.Euler(-16f, 0f, 0f);
        Vector3 headPos = ray.point - ray.normal * EmbedDepth;
        RigRuntime.RigRotation = bodyRot;
        rig.head.rigTarget.rotation = faceRot;
        Vector3 currentHead = rig.headMesh != null? rig.headMesh.transform.position : rig.head.rigTarget.position;
        RigRuntime.RigPosition += headPos - currentHead;
        Vector3 handPos = headPos - ray.normal * .25f - Vector3.up * .5f;
        rig.leftHand?.rigTarget?.SetPositionAndRotation(handPos, bodyRot);
        rig.rightHand?.rigTarget?.SetPositionAndRotation(handPos, bodyRot);
        if (localIK != null)
        {
            localIK.OverrideTargetPos(true, handPos);
            localIK.OverrideTargetPos(false, handPos);
        }
    }

    private void Restore()
    {
        if (!applied) return;
        applied = false;
        if (localIK != null) localIK.ClearOverrides();
        localIK = null;
        RigRuntime.RestorePose();
    }

    protected override void OnDisable()
    {
        Restore();
        GunLib.Hide();
    }
}