// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;
using GorillaLocomotion;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Zenith.Mods.Movement;

public static class NoClipMods
{
    private static int input;
    private static Rigidbody? flyBody;
    private static bool originalGravity;

    [MenuButton("NoClip", ButtonType.Toggle, Category = "Movement", Order = 152, Controls = "(RT / N)", runOption = RunOption.FixedUpdate, Description = "Use the configured input to pass through surfaces; PC: hold N")]
    public static void NoClip()
    {
        if (!PortTools.Ready) { StopNoClip(); return; }
        PortTools.Register(Clear);
        bool pressed = input switch { 1 => InputLib.RightGrab, 2 => true, _ => InputLib.RightTrigger };
        if (!Core.Main.IsMenuOpen && !GUIManager.HasVisibleWindows && Application.isFocused && Keyboard.current?.nKey.isPressed == true) pressed = true;
        NoClipState.Set(NoClipState.Owner.NoClip, pressed);
    }
    [MenuDisable("NoClip")]
    public static void StopNoClip() => NoClipState.Set(NoClipState.Owner.NoClip, false);

    [MenuButton("NoClip Fly", ButtonType.Toggle, Category = "Movement", Order = 153, Controls = "(X / F)", runOption = RunOption.FixedUpdate, Description = "Hold X to fly through surfaces; PC: hold F")]
    public static void NoClipFly()
    {
        if (!PortTools.Ready || GTPlayer.Instance.headCollider == null) { StopFly(); return; }
        PortTools.Register(Clear);
        bool pressed = InputLib.LeftControllerXButton || !Core.Main.IsMenuOpen && !GUIManager.HasVisibleWindows && Application.isFocused && Keyboard.current?.fKey.isPressed == true;
        if (!pressed) { StopFly(); return; }
        var body = GorillaTagger.Instance.rigidbody;
        if (flyBody != body)
        {
            RestoreFlyBody();
            flyBody = body;
            originalGravity = body.useGravity;
        }
        NoClipState.Set(NoClipState.Owner.Fly, true);
        body.useGravity = false;
        body.linearVelocity = GTPlayer.Instance.headCollider.transform.forward.normalized * MovementMods.FlySpeed;
    }
    [MenuDisable("NoClip Fly")]
    public static void StopFly() { RestoreFlyBody(); NoClipState.Set(NoClipState.Owner.Fly, false); }
    private static void RestoreFlyBody()
    {
        if (flyBody != null) { flyBody.useGravity = originalGravity; flyBody.linearVelocity = Vector3.zero; }
        flyBody = null;
    }

    [MenuButton("NoClip Input", ButtonType.Option, Category = "Settings", ForMods = new[] { "NoClip" }, Order = 182, Options = new[] { "Right Trigger", "Right Grip", "Always On" }, Description = "Activation input for NoClip")]
    public static void SetInput()
    {
        input = Mathf.Clamp(ButtonManager.GetButton("NoClip Input")?.OptionIndex ?? 0, 0, 2);
        var button = ButtonManager.GetButton("NoClip");
        if (button != null) button.Attribute.Controls = input switch { 1 => "(RG / N)", 2 => "", _ => "(RT / N)" };
    }

    public static void Clear()
    {
        ButtonManager.SetEnabled("NoClip", false);
        ButtonManager.SetEnabled("NoClip Fly", false);
        RestoreFlyBody();
        NoClipState.Clear();
    }
}
