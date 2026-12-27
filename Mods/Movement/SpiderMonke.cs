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

public static class SpiderMonke
{
    private static readonly CreativeTools.Session Session = new();
    private static readonly SpringJoint?[] joints = new SpringJoint?[2];
    private static readonly Transform?[] surfaces = new Transform?[2];
    private static readonly Vector3[] anchors = new Vector3[2];
    private static readonly LineRenderer?[] webs = new LineRenderer?[2];
    private static Rigidbody? body;

    [MenuButton("Spider Monke", ButtonType.Toggle, Category = "Movement", Order = 166, Controls = "(LG / RG)", runOption = RunOption.FixedUpdate, Description = "Aim at a map surface and hold either grip to swing on a rope. Release to keep your momentum.")]
    public static void Tick()
    {
        if (!PortTools.Ready || GTPlayer.Instance.bodyCollider == null) { Stop(); return; }
        var currentBody = GorillaTagger.Instance.rigidbody;
        if (Session.Changed() || body != currentBody) Stop();
        body = currentBody;
        if (!CreativeTools.Finite(body.linearVelocity) || !CreativeTools.Finite(GTPlayer.Instance.scale) || GTPlayer.Instance.scale <= 0f) { Stop(); return; }
        bool input = !Core.Main.IsMenuOpen && !Core.Main.TextInputActive;
        Swing(0, GorillaTagger.Instance.leftHandTransform, input && InputLib.LeftGrab);
        Swing(1, GorillaTagger.Instance.rightHandTransform, input && InputLib.RightGrab);
    }

    [MenuEnable("Spider Monke")]
    public static void Enable()
    {
        ButtonManager.SetEnabled("Grappling Hooks", false);
        ButtonManager.SetEnabled("Spider Man", false);
        PortTools.Register(Stop);
    }

    private static void Swing(int index, Transform hand, bool held)
    {
        if (!held || hand == null || !CreativeTools.Finite(hand.position) || !CreativeTools.Finite(hand.forward)) { Release(index); return; }
        float scale = Mathf.Clamp(GTPlayer.Instance.scale, 0.2f, 3f);
        if (joints[index] == null || surfaces[index] == null)
        {
            Release(index);
            if (!Physics.Raycast(hand.position, hand.forward, out var hit, 45f * scale, NoClipState.CollisionLayers, QueryTriggerInteraction.Ignore)) return;
            if (hit.collider == null || hit.transform == null || hit.collider.GetComponentInParent<VRRig>() != null || hit.collider.GetComponentInParent<GTPlayer>() != null || !CreativeTools.Finite(hit.point)) return;
            surfaces[index] = hit.transform;
            anchors[index] = hit.transform.InverseTransformPoint(hit.point);
            var joint = body!.gameObject.AddComponent<SpringJoint>();
            joints[index] = joint;
            joint.autoConfigureConnectedAnchor = false;
            joint.connectedAnchor = hit.point;
            joint.anchor = body.transform.InverseTransformPoint(hand.position);
            joint.minDistance = 0f;
            joint.maxDistance = Mathf.Max(0.5f * scale, Vector3.Distance(hand.position, hit.point) * 0.95f);
            joint.spring = body.mass * 45f;
            joint.damper = body.mass * 7f;
            joint.tolerance = 0.025f * scale;
            joint.enableCollision = false;
        }
        Vector3 anchor = surfaces[index]!.TransformPoint(anchors[index]);
        if (!CreativeTools.Finite(anchor)) { Release(index); return; }
        joints[index]!.anchor = body!.transform.InverseTransformPoint(hand.position);
        joints[index]!.connectedAnchor = anchor;
        var line = webs[index];
        if (line == null) webs[index] = line = PortTools.Line("Zenith Spider Monke Web", 0.012f * scale);
        line.enabled = true;
        line.startColor = line.endColor = Color.white;
        line.SetPosition(0, hand.position);
        line.SetPosition(1, anchor);
    }

    private static void Release(int index)
    {
        var joint = joints[index];
        if (joint != null)
        {
            joint.spring = joint.damper = 0f;
            Object.Destroy(joint);
        }
        joints[index] = null;
        surfaces[index] = null;
        anchors[index] = Vector3.zero;
        if (webs[index] != null) webs[index]!.enabled = false;
    }

    [MenuDisable("Spider Monke")]
    public static void Stop()
    {
        for (int i = 0; i < 2; i++)
        {
            Release(i);
            if (webs[i] != null) Object.Destroy(webs[i]!.gameObject);
            webs[i] = null;
        }
        body = null;
    }
}
