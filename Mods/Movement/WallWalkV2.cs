// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra

using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;
using GorillaLocomotion;
using UnityEngine;

namespace Zenith.Mods.Movement;

public static class WallWalkV2
{
    private static float strength = 15f;
    private static int input;

    internal static void Tick()
    {
        if (!CreativeTools.Ready || Zenith.Core.Main.IsMenuOpen || !MovementInput.Both(input)) return;
        var body = GTPlayer.Instance.bodyCollider;
        if (body == null || body.attachedRigidbody == null) return;
        body.attachedRigidbody.AddForce(body.transform.forward * strength, ForceMode.Acceleration);
    }

    [MenuButton("Wall Walk Strength", ButtonType.Option, Category = "Settings", ForMods = new[] { "Wall Walk" }, Order = 100, Options = new[] { "15", "55", "1", "5", "10", "25", "40", "75", "100", "0" }, Notify = false)]
    public static void SetStrength() => strength = new[] { 15f, 55f, 1f, 5f, 10f, 25f, 40f, 75f, 100f, 0f }[ButtonManager.GetButton("Wall Walk Strength")?.OptionIndex ?? 0];

    [MenuButton("Wall Walk Input", ButtonType.Option, Category = "Settings", ForMods = new[] { "Wall Walk" }, Order = 101, Options = new[] { "Both Triggers", "Both Grips", "Both Joystick Clicks", "A + X", "B + Y" }, Notify = false)]
    public static void SetInput() => input = ButtonManager.GetButton("Wall Walk Input")?.OptionIndex ?? 0;
}
