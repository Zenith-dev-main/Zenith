// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using GorillaLocomotion;
using UnityEngine;
using Zenith.Libraries;

namespace Zenith.Mods.Movement;

internal sealed class AirSwim : BetaFeature
{
    private GTPlayer? player;
    private Vector3 left, right;
    protected override void Setup()
    {
        player = GTPlayer.Instance;
        Sample();
        player.SetGravityOverride(this, Gravity);
    }
    private void Gravity(GTPlayer current) { }
    private void Sample()
    {
        left = CreativeTools.Left.position - CreativeTools.Position;
        right = CreativeTools.Right.position - CreativeTools.Position;
    }
    protected override void PhysicsTick()
    {
        if (player != GTPlayer.Instance) { Unavailable("the player instance changed."); return; }
        Vector3 nextLeft = CreativeTools.Left.position - CreativeTools.Position;
        Vector3 nextRight = CreativeTools.Right.position - CreativeTools.Position;
        float dt = Mathf.Max(Time.fixedDeltaTime, 0.001f);
        Vector3 stroke = (left - nextLeft + right - nextRight) / (2f * dt);
        left = nextLeft; right = nextRight;
        if (Core.Main.IsMenuOpen || Core.Main.TextInputActive || !CreativeTools.Finite(stroke)) return;
        float scale = CreativeTools.Scale;
        if (stroke.magnitude > 0.25f * scale)
            CreativeTools.Body.AddForce(Vector3.ClampMagnitude(stroke, 5f * scale) * (6f * dt), ForceMode.VelocityChange);
        CreativeTools.Body.AddForce(-CreativeTools.Body.linearVelocity * 0.8f, ForceMode.Acceleration);
    }
    protected override void Cleanup()
    {
        if (player != null) player.UnsetGravityOverride(this);
        player = null;
    }
}
