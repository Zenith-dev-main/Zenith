// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using GorillaLocomotion;
using UnityEngine;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;
using Object = UnityEngine.Object;

namespace Zenith.Mods.Movement;

public static class WebSlingerV2
{
    private static readonly CreativeTools.Session Session = new();
    private static Rigidbody? body;
    private static SpringJoint? joint;
    private static Transform? surface;
    private static LineRenderer? web;
    private static Vector3 anchor;
    private static float length;
    private static bool held;
    private const int Segments = 24;

    [MenuEnable("WebSlingerV2")]
    public static void Enable()
    {
        PortTools.ClaimPointer("WebSlingerV2");
        ButtonManager.SetEnabled("Grappling Hooks", false);
        ButtonManager.SetEnabled("Spider Man", false);
        ButtonManager.SetEnabled("Spider Monke", false);
        PortTools.Register(Stop);
    }

    [MenuButton("WebSlingerV2", ButtonType.Toggle, Category = "Movement", Order = 168, Controls = "(Grip + Trigger / RMB + LMB)", runOption = RunOption.FixedUpdate, Description = "Aim with Gun Hand, hold grip and trigger to shoot a traveling web at a surface and swing. Release to detach.")]
    public static void Tick()
    {
        if (!PortTools.Ready || Core.Main.IsMenuOpen || Core.Main.TextInputActive) { Stop(); return; }
        var current = GorillaTagger.Instance.rigidbody;
        if (Session.Changed() || body != current) Stop();
        body = current;
        Transform hand = GunLib.AimHand;
        bool select = GunLib.AimPressed && GunLib.SelectPressed;
        bool hit = GunLib.UpdateGun(hand, GunLib.AimPressed, GunLib.SelectPressed, out var point, 60f);
        if (!select) { Release(); held = false; return; }
        float scale = Mathf.Clamp(GTPlayer.Instance.scale, 0.2f, 3f);
        if (!held)
        {
            held = true;
            if (!hit || GunLib.LastHit.collider == null || GunLib.LastHit.collider.GetComponentInParent<VRRig>() != null || GunLib.LastHit.collider.GetComponentInParent<GTPlayer>() != null) return;
            surface = GunLib.LastHit.transform;
            anchor = surface.InverseTransformPoint(point);
            length = 0f;
        }
        if (surface == null || hand == null) { Release(); return; }
        Vector3 target = surface.TransformPoint(anchor);
        if (!CreativeTools.Finite(target) || !CreativeTools.Finite(body.linearVelocity)) { Release(); return; }
        Vector3 delta = target - hand.position;
        float distance = delta.magnitude;
        if (distance > 80f * scale) { Release(); return; }
        length = Mathf.MoveTowards(length, distance, 45f * scale * Time.fixedDeltaTime);
        if (joint == null && length >= distance)
        {
            joint = body.gameObject.AddComponent<SpringJoint>();
            joint.autoConfigureConnectedAnchor = false;
            joint.minDistance = 0f;
            joint.maxDistance = Mathf.Max(0.5f * scale, distance * 0.95f);
            joint.spring = body.mass * 45f;
            joint.damper = body.mass * 7f;
            joint.tolerance = 0.025f * scale;
            joint.enableCollision = false;
        }
        if (joint != null)
        {
            joint.anchor = body.transform.InverseTransformPoint(hand.position);
            joint.connectedAnchor = target;
        }
        if (web == null) web = PortTools.Line("Zenith WebSlingerV2", 0.012f * scale, Segments);
        web.enabled = true;
        web.startColor = web.endColor = Color.white;
        Vector3 end = joint != null ? target : hand.position + delta.normalized * length;
        Vector3 side = Vector3.Cross(delta.normalized, Vector3.up);
        if (side.sqrMagnitude < 0.01f) side = Vector3.right;
        side.Normalize();
        for (int i = 0; i < Segments; i++)
        {
            float t = i / (float)(Segments - 1);
            float wave = Mathf.Sin(t * Mathf.PI) * (joint != null ? 0.006f : 0.06f) * scale;
            web.SetPosition(i, Vector3.Lerp(hand.position, end, t) + side * (Mathf.Sin(t * 35f - Time.time * 28f) * wave));
        }
    }

    private static void Release()
    {
        if (joint != null) { joint.spring = joint.damper = 0f; Object.Destroy(joint); }
        joint = null;
        surface = null;
        if (web != null) web.enabled = false;
    }

    [MenuDisable("WebSlingerV2")]
    public static void Stop()
    {
        Release();
        if (web != null) Object.Destroy(web.gameObject);
        web = null;
        body = null;
        held = false;
        GunLib.Hide();
    }
}
