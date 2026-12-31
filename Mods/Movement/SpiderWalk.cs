// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using GorillaLocomotion;
using UnityEngine;
using Zenith.Libraries;
using Zenith.Stuff;

namespace Zenith.Mods.Movement;

internal sealed class SpiderWalk : BetaFeature
{
    private GTPlayer? player;
    private Vector3 normal = Vector3.up;
    private Quaternion rotation;

    [MenuButton("Spider Walk", ButtonType.Toggle, Category = "Movement", Order = 167, runOption = RunOption.Once, Description = "Walk onto walls and ceilings with body orientation and gravity following the surface.")]
    public static void EnableWalk() => Enable<SpiderWalk>("Spider Walk");
    [MenuDisable("Spider Walk")]
    public static void DisableWalk() => Disable("Spider Walk");

    protected override void Setup()
    {
        player = GTPlayer.Instance;
        rotation = player.transform.rotation;
        normal = rotation * Vector3.up;
        player.SetGravityOverride(this, ApplyGravity);
    }

    private void ApplyGravity(GTPlayer current) => current.AddForce(-normal * Physics.gravity.magnitude, ForceMode.Acceleration);

    protected override void Tick()
    {
        if (GTPlayer.Instance != player || player == null || player.bodyCollider == null) { Unavailable("the player instance changed."); return; }
        float scale = Mathf.Clamp(player.scale, 0.2f, 3f);
        Vector3 origin = player.bodyCollider.bounds.center;
        Vector3 forward = Vector3.ProjectOnPlane(CreativeTools.Head.forward, normal).normalized;
        RaycastHit hit = default;
        bool found = forward.sqrMagnitude > 0.01f && Physics.Raycast(origin, forward, out hit, 0.65f * scale, NoClipState.CollisionLayers, QueryTriggerInteraction.Ignore);
        if (!found) found = Physics.Raycast(origin, -normal, out hit, 1.1f * scale, NoClipState.CollisionLayers, QueryTriggerInteraction.Ignore);
        rotation = player.transform.rotation;
        if (found && hit.collider != null && hit.collider.GetComponentInParent<VRRig>() == null && hit.collider.GetComponentInParent<GTPlayer>() == null && CreativeTools.Finite(hit.normal))
        {
            Vector3 next = Vector3.Slerp(normal, hit.normal, 1f - Mathf.Exp(-12f * Time.deltaTime)).normalized;
            rotation = Quaternion.FromToRotation(normal, next) * rotation;
            normal = next;
        }
        GTPlayerTransform.ApplyRotationOverride(in rotation, Time.frameCount);
    }

    protected override void Cleanup()
    {
        if (player != null) player.UnsetGravityOverride(this);
        player = null;
        normal = Vector3.up;
    }
}
