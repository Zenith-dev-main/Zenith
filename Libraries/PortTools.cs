// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core.Managers;
using GorillaLocomotion;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Zenith.Libraries;

internal static class PortTools
{
    private static Material? lineMaterial;
    private static readonly HashSet<Action> Cleanups = new();
    private static readonly HashSet<Action> Ticks = new();
    private static Action[] Active = Array.Empty<Action>();

    internal static bool Ready => GTPlayer.Instance != null && GorillaTagger.Instance != null && GorillaTagger.Instance.rigidbody != null && ControllerInputPoller.instance != null;
    internal static void Register(Action cleanup, Action? tick = null)
    {
        Cleanups.Add(cleanup);
        if (tick != null && Ticks.Add(tick)) Active = Ticks.ToArray();
    }

    internal static void RemoveTick(Action tick)
    {
        if (Ticks.Remove(tick)) Active = Ticks.ToArray();
    }

    internal static void LateUpdate()
    {
        foreach (Action tick in Active)
        {
            if (!Ticks.Contains(tick)) continue;
            try { tick(); }
            catch (Exception ex)
            {
                RemoveTick(tick);
                Debug.LogException(ex);
            }
        }
    }

    internal static void ClaimPointer(string selected)
    {
        foreach (string name in PointerButtons)
            if (name != selected) ButtonManager.SetEnabled(name, false);
    }
    internal static readonly string[] PointerButtons = { "Splash Spiral Gun", "Splash Orbit Gun", "Face In Wall Gun", "Teleport Gun", "Draw Gun", "Tag Gun", "Platform Gun", "Fly Towards Gun", "Rig Gun", "Portal Gun", "Report Gun", "Mute Gun", "Cosmetic Inspector", "Copy Movement Gun", "Look At Gun", "Shadow Clone Gun", "Hug Gun", "Follow Player Gun", "Orbit Player Gun", "Jumpscare Gun", "Magnetic Rail Grind", "Projectile Target Painter", "Projectile Ring Gate Course", "Projectile Ricochet Course", "Projectile Intercept Trainer", "Mini Tower Defense", "Co-op Route Relay", "Macro Route Gate Validator", "Rope Tension Overlay", "Rope Path Prediction" };

    internal static void Teleport(Vector3 bodyPosition)
    {
        if (!Ready || GTPlayer.Instance.bodyCollider == null || !CreativeTools.Finite(bodyPosition)) return;
        GTPlayer player = GTPlayer.Instance;
        player.TeleportTo(player.transform.position + bodyPosition - player.bodyCollider.transform.position, player.transform.rotation, false);
        GorillaTagger.Instance.rigidbody.linearVelocity = Vector3.zero;
    }

    internal static LineRenderer Line(string name, float width, int count = 2)
    {
        if (lineMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
            if (shader == null) throw new InvalidOperationException("No line shader is available.");
            lineMaterial = new Material(shader) { name = "Zenith Port Lines" };
        }
        GameObject obj = new(name);
        LineRenderer line = obj.AddComponent<LineRenderer>();
        line.sharedMaterial = lineMaterial;
        line.useWorldSpace = true;
        line.positionCount = count;
        line.startWidth = line.endWidth = width;
        line.numCapVertices = line.numCornerVertices = 3;
        line.startColor = line.endColor = Core.Main.PrimaryColorValue;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        return line;
    }

    internal static void Release()
    {
        var pending = Cleanups.ToArray();
        Cleanups.Clear();
        Ticks.Clear();
        Active = Array.Empty<Action>();
        foreach (Action cleanup in pending)
        {
            try { cleanup(); }
            catch (Exception ex) { Debug.LogException(ex); }
        }
        if (lineMaterial != null) Object.Destroy(lineMaterial);
        lineMaterial = null;
    }
}
