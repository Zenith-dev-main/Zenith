// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using Zenith.Libraries;
using Object = UnityEngine.Object;

namespace Zenith.Mods.Fun;

internal sealed class FogModel
{
    private GameObject? root;
    private Renderer? light;
    private readonly Color accent;
    private bool glowing;
    internal bool Valid => root != null;
    internal Vector3 Tip => root != null ? root.transform.TransformPoint(new Vector3(0, 0.13f, 0)) : Vector3.zero;
    internal Vector3 Direction => root != null ? root.transform.up : Vector3.up;

    internal FogModel(Transform parent, Color color)
    {
        accent = Color.Lerp(color, Color.white, 0.45f);
        root = new GameObject("Zenith Fog Wand");
        root.transform.SetParent(parent, false);
        try
        {
            Color shell = new(0.10f, 0.11f, 0.15f);
            Part("Grip", PrimitiveType.Cylinder, new(0, -0.035f, 0), new(0.036f, 0.055f, 0.036f), shell);
            Part("Base", PrimitiveType.Cylinder, new(0, -0.093f, 0), new(0.046f, 0.006f, 0.046f), accent);
            Part("Emitter", PrimitiveType.Sphere, new(0, 0.057f, 0), new(0.075f, 0.075f, 0.075f), shell);
            Part("Collar", PrimitiveType.Cylinder, new(0, 0.019f, 0), new(0.052f, 0.006f, 0.052f), accent);
            Part("Nozzle", PrimitiveType.Cylinder, new(0, 0.103f, 0), new(0.053f, 0.022f, 0.053f), new(0.26f, 0.28f, 0.32f));
            Part("Outlet", PrimitiveType.Cylinder, new(0, 0.127f, 0), new(0.031f, 0.003f, 0.031f), Color.black);
            light = Part("Indicator", PrimitiveType.Sphere, new(0, 0.059f, 0.036f), new(0.023f, 0.023f, 0.01f), accent * 0.4f);
            root.SetActive(false);
        }
        catch { Dispose(); throw; }
    }

    private Renderer Part(string name, PrimitiveType shape, Vector3 position, Vector3 scale, Color color)
    {
        GameObject part = GameObject.CreatePrimitive(shape);
        part.name = "Fog Wand " + name;
        part.transform.SetParent(root!.transform, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.layer = 2;
        Collider collider = part.GetComponent<Collider>();
        collider.enabled = false;
        Object.Destroy(collider);
        Renderer renderer = part.GetComponent<Renderer>();
        renderer.sharedMaterial = CreativeTools.SolidMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        CreativeTools.Paint(renderer, color);
        return renderer;
    }

    internal void Pose(Transform hand, float scale, bool active)
    {
        if (root == null || !CreativeTools.Finite(hand.position)) return;
        root.transform.SetPositionAndRotation(hand.position + hand.forward * (0.045f * scale), hand.rotation);
        root.transform.localScale = Vector3.one * Mathf.Clamp(scale, 0.35f, 2.5f);
        if (!root.activeSelf) root.SetActive(true);
        if (glowing == active) return;
        glowing = active;
        if (light != null) CreativeTools.Paint(light, active ? accent : accent * 0.4f);
    }

    internal void Show(bool visible)
    {
        if (root != null && root.activeSelf != visible) root.SetActive(visible);
    }

    internal void Dispose()
    {
        if (root != null) Object.Destroy(root);
        root = null;
        light = null;
    }
}
