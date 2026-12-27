// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using UnityEngine.InputSystem;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;

namespace Zenith.Mods.Utility;

public class PCButtonClick
{
    private static TransformFollow? paused;
    private static readonly DesktopCursor cursor = new();

    [MenuEnable("PC Button Hold")]
    public static void Enable()
    {
        ButtonManager.SetEnabled("PC Button Click", false);
        PortTools.Register(Disable);
    }

    [MenuButton("PC Button Hold", ButtonType.Toggle, Category = "Utility", Order = -1, Notify = false,
        Description = "Hold the left mouse button to keep pressing an in-game button.")]
    public static void Mod()
    {
        var mouse = Mouse.current;
        cursor.Set(mouse != null);
        if (!Application.isFocused || mouse == null || !mouse.leftButton.isPressed || mouse.rightButton.isPressed || GunLib.Enabled)
        {
            Release();
            return;
        }

        Vector2 screen = mouse.position.ReadValue();
        Vector2 gui = new(screen.x, Screen.height - screen.y);
        var camera = DesktopCameraLib.Get();
        var tagger = GorillaTagger.Instance;
        if (camera == null || !camera.pixelRect.Contains(screen) || DesktopPointer.Blocked(-1, gui) || DesktopPanels.Visible("ChudOS") ||
            tagger == null || tagger.rightHandTriggerCollider == null ||
            !tagger.rightHandTriggerCollider.TryGetComponent<GorillaTriggerColliderHandIndicator>(out var hand) ||
            !hand.TryGetComponent<TransformFollow>(out var follow) ||
            !Physics.Raycast(camera.ScreenPointToRay(screen), out var hit, 20f, 1 << 18))
        {
            Release();
            return;
        }

        if (paused != follow)
        {
            Release();
            if (!follow.enabled) return;
            paused = follow;
        }
        follow.enabled = false;
        hand.transform.position = hit.point;
    }

    private static void Release()
    {
        if (paused != null) paused.enabled = true;
        paused = null;
    }

    [MenuDisable("PC Button Hold")]
    public static void Disable()
    {
        Release();
        cursor.Set(false);
    }
}
