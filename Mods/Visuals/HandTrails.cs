// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using Zenith.Libraries;
using Zenith.Stuff;

namespace Zenith.Mods.Visuals;

internal sealed class HandTrails : BetaFeature
{
    private readonly TrailRenderer?[] trails = new TrailRenderer?[2];
    [MenuButton("Hand Trails", ButtonType.Toggle, Category = "Visual", Order = 405, runOption = RunOption.Once, Description = "Fading local trails follow both hands using the menu accent color.")]
    public static void EnableTrails() => Enable<HandTrails>("Hand Trails");
    [MenuDisable("Hand Trails")]
    public static void DisableTrails() => Disable("Hand Trails");
    protected override void Setup()
    {
        for (int i = 0; i < 2; i++)
        {
            var obj = new GameObject(i == 0 ? "Zenith Left Hand Trail" : "Zenith Right Hand Trail");
            obj.transform.SetParent(transform, false);
            obj.transform.position = i == 0 ? CreativeTools.Left.position : CreativeTools.Right.position;
            var trail = obj.AddComponent<TrailRenderer>();
            trails[i] = trail;
            trail.sharedMaterial = CreativeTools.Material;
            trail.time = 0.65f;
            trail.minVertexDistance = 0.025f;
            trail.numCapVertices = 3;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.Clear();
        }
    }
    private void LateUpdate()
    {
        if (!CreativeTools.Ready) { foreach (var trail in trails) if (trail != null) { trail.emitting = false; trail.Clear(); } return; }
        for (int i = 0; i < 2; i++)
        {
            var trail = trails[i];
            if (trail == null) continue;
            Vector3 position = i == 0 ? CreativeTools.Left.position : CreativeTools.Right.position;
            if ((position - trail.transform.position).sqrMagnitude > 4f * CreativeTools.Scale * CreativeTools.Scale) trail.Clear();
            trail.transform.position = position;
            trail.startWidth = 0.035f * CreativeTools.Scale;
            trail.endWidth = 0f;
            Color color = CreativeTools.Theme;
            trail.startColor = color;
            trail.endColor = new Color(color.r, color.g, color.b, 0f);
            trail.emitting = true;
        }
    }
}
