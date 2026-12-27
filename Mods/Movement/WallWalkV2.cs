// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;
using GorillaLocomotion;

namespace Zenith.Mods.Movement;

public static class WallWalkV2
{
    private static float strength = 0.76f;
    private static int input;

    internal static void Tick()
    {
        var player = GTPlayer.Instance;
        var controls = ControllerInputPoller.instance;
        if (player == null || controls == null || Zenith.Core.Main.IsMenuOpen || strength <= 0f) return;
        var body = player.playerRigidBody;
        if (body == null) return;

        var right = player.RightHand;
        var left = player.LeftHand;
        bool rightHeld = input == 0 ? controls.rightGrab : MovementInput.Right(input);
        bool leftHeld = input == 0 ? controls.leftGrab : MovementInput.Left(input >= 3 ? input + 2 : input);
        if (rightHeld && right.wasColliding && right.controllerTransform != null)
            body.linearVelocity -= right.controllerTransform.up * strength;
        if (leftHeld && left.wasColliding && left.controllerTransform != null)
            body.linearVelocity -= left.controllerTransform.up * strength;
    }

    [MenuButton("Wall Walk Strength", ButtonType.Option, Category = "Settings", ForMods = new[] { "Wall Walk" }, Order = 100, Options = new[] { "0.76", "0.5", "0.25", "0.1", "0" }, Notify = false)]
    public static void SetStrength() => strength = new[] { 0.76f, 0.5f, 0.25f, 0.1f, 0f }[ButtonManager.GetButton("Wall Walk Strength")?.OptionIndex ?? 0];

    [MenuButton("Wall Walk Input", ButtonType.Option, Category = "Settings", ForMods = new[] { "Wall Walk" }, Order = 101, Options = new[] { "Grip", "Trigger", "Joystick Click", "Primary Button", "Secondary Button" }, Notify = false)]
    public static void SetInput() => input = ButtonManager.GetButton("Wall Walk Input")?.OptionIndex ?? 0;
}
