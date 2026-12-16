// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra

using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;
using GorillaLocomotion;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Zenith.Mods.Movement;

public static class Walksimulator
{
    private static readonly float[] Speeds = { 4.5f, 3f, 6f, 8f, 10f };
    private static float speed = 4.5f;
    private const float JumpForce = 5.5f;

    [MenuButton("Walksim", ButtonType.Toggle, Category = "Movement", Controls = "(WASD/LS) (Space/A)", Order = 167, runOption = RunOption.FixedUpdate, Description = "Walk with WASD or the left joystick, jump with Space or A")]
    public static void Tick()
    {
        if (!CreativeTools.Ready || Zenith.Core.Main.IsMenuOpen) return;

        var player = GTPlayer.Instance;
        var body = GorillaTagger.Instance.rigidbody;
        if (player == null || body == null || !CreativeTools.Finite(body.linearVelocity)) return;

        float scale = Mathf.Clamp(player.scale, 0.2f, 3f);
        Vector2 input = ReadMoveInput();

        Transform head = player.headCollider.transform;
        Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(head.right, Vector3.up).normalized;
        Vector3 move = (forward * input.y + right * input.x) * speed * scale;
        if (!CreativeTools.Finite(move)) return;

        Vector3 vel = body.linearVelocity;
        vel.x = move.x;
        vel.z = move.z;
        if (ReadJump() && IsGrounded(player, scale))
            vel.y = JumpForce * scale;
        body.linearVelocity = vel;
    }

    private static Vector2 ReadMoveInput()
    {
        Vector2 stick = ControllerInputPoller.instance.leftControllerPrimary2DAxis;

        Vector2 keys = Vector2.zero;
        var kb = Keyboard.current;
        if (kb != null && Application.isFocused)
        {
            if (kb.wKey.isPressed) keys.y += 1f;
            if (kb.sKey.isPressed) keys.y -= 1f;
            if (kb.dKey.isPressed) keys.x += 1f;
            if (kb.aKey.isPressed) keys.x -= 1f;
        }
        return Vector2.ClampMagnitude(stick + keys, 1f);
    }

    private static bool ReadJump()
    {
        var kb = Keyboard.current;
        return ControllerInputPoller.instance.rightControllerPrimaryButton
            || (kb != null && Application.isFocused && kb.spaceKey.isPressed);
    }

    private static bool IsGrounded(GTPlayer player, float scale)
    {
        CapsuleCollider col = player.bodyCollider;
        return Physics.SphereCast(col.transform.position, col.radius * 0.9f, Vector3.down,
            out _, (col.height * 0.5f + 0.25f) * scale,
            NoClipState.CollisionLayers, QueryTriggerInteraction.Ignore);
    }

    [MenuButton("Walksim Speed", ButtonType.Option, Category = "Settings", ForMods = new[] { "Walksim" }, Order = 266, Options = new[] { "4.5", "3", "6", "8", "10" }, Notify = false)]
    public static void SetSpeed() => speed = Speeds[ButtonManager.GetButton("Walksim Speed")!.OptionIndex];
}