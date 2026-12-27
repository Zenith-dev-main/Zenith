// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using Object = UnityEngine.Object;

namespace Zenith.Mods.Fun;

internal static class VapeMaterials
{
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
    private static readonly MaterialPropertyBlock Colors = new();
    private static Material? solid, line, particle;

    internal static Material Solid => solid ??= new Material(Supported(
        "GorillaTag/UberShader", "Universal Render Pipeline/Simple Lit", "Universal Render Pipeline/Lit",
        "Standard", "Sprites/Default", "Unlit/Color")) { name = "VapeMod Solid" };

    internal static Material Line => line ??= new Material(Supported(
        "Sprites/Default", "Unlit/Color", "Universal Render Pipeline/Unlit")) { name = "VapeMod Lines" };

    internal static Material Particle => particle ??= new Material(Supported(
        "Sprites/Default", "Universal Render Pipeline/Particles/Unlit", "Unlit/Color")) { name = "VapeMod Particles" };

    internal static void Paint(Renderer renderer, Color color, float glow = 0f)
    {
        if (renderer == null) return;
        Colors.Clear();
        Colors.SetColor(ColorId, color);
        Colors.SetColor(BaseColorId, color);
        Colors.SetColor(EmissionId, glow > 0f ? color * Mathf.Lerp(1f, 2.4f, Mathf.Clamp01(glow)) : Color.black);
        renderer.SetPropertyBlock(Colors);
    }

    internal static void ReleaseShared()
    {
        VapeSmoke.ReleaseShared();
        if (solid != null) Object.Destroy(solid);
        if (line != null) Object.Destroy(line);
        if (particle != null) Object.Destroy(particle);
        solid = line = particle = null;
    }

    private static Shader Supported(params string[] names)
    {
        foreach (string name in names)
        {
            Shader shader = Shader.Find(name);
            if (shader != null && shader.isSupported) return shader;
        }
        throw new InvalidOperationException("VapeMod could not find a supported shader for its generated model.");
    }
}
