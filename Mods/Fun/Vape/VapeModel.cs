// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using Object = UnityEngine.Object;

namespace Zenith.Mods.Fun;

internal sealed class VapeModel
{
    private const float TipLocalY = 0.099f;
    private const int Segments = 24;

    private readonly List<Mesh> meshes = new();
    private readonly Color accent, idleColor, activeColor, coolingColor;
    private GameObject? root;
    private Renderer? tankRenderer, ledRenderer;
    private bool stateSet, lastActive, lastCooling;

    internal VapeModel(Transform? parent, Color accent)
    {
        this.accent = accent;
        idleColor = Color.Lerp(accent, new Color(0.25f, 0.85f, 1f), 0.55f);
        activeColor = Color.Lerp(accent, Color.white, 0.65f);
        coolingColor = new Color(1f, 0.32f, 0.12f);

        try
        {
            root = new GameObject("VapeMod Model");
            if (parent != null) root.transform.SetParent(parent, false);
            root.layer = 2;

            Part("Body", new[]
            {
                new Vector2(0.017f, -0.050f), new Vector2(0.020f, -0.048f), new Vector2(0.021f, -0.040f),
                new Vector2(0.021f, 0.010f), new Vector2(0.0205f, 0.030f), new Vector2(0.019f, 0.041f),
                new Vector2(0.015f, 0.045f)
            }, new Color(0.09f, 0.11f, 0.15f));

            Part("Base", new[]
            {
                new Vector2(0.016f, -0.060f), new Vector2(0.020f, -0.059f), new Vector2(0.022f, -0.056f),
                new Vector2(0.022f, -0.052f), new Vector2(0.020f, -0.049f), new Vector2(0.017f, -0.048f)
            }, new Color(0.54f, 0.58f, 0.64f));

            Part("Accent Band", new[]
            {
                new Vector2(0.0205f, 0.033f), new Vector2(0.0214f, 0.035f),
                new Vector2(0.0214f, 0.040f), new Vector2(0.0205f, 0.042f)
            }, Color.Lerp(accent, new Color(0.92f, 0.94f, 0.98f), 0.25f));

            Part("Collar", new[]
            {
                new Vector2(0.018f, 0.041f), new Vector2(0.019f, 0.044f), new Vector2(0.017f, 0.048f),
                new Vector2(0.013f, 0.051f), new Vector2(0.008f, 0.052f)
            }, new Color(0.30f, 0.33f, 0.38f));

            Part("Mouthpiece", new[]
            {
                new Vector2(0.0075f, 0.051f), new Vector2(0.0068f, 0.054f), new Vector2(0.0055f, 0.075f),
                new Vector2(0.0058f, 0.083f), new Vector2(0.0075f, 0.092f), new Vector2(0.0062f, 0.097f),
                new Vector2(0.0042f, 0.099f)
            }, new Color(0.045f, 0.045f, 0.055f), Vector3.zero, Quaternion.identity, new Vector3(1.25f, 1f, 0.72f));

            tankRenderer = Part("Tank", new[]
            {
                new Vector2(0.008f, -0.029f), new Vector2(0.018f, -0.027f), new Vector2(0.023f, -0.020f),
                new Vector2(0.024f, -0.008f), new Vector2(0.024f, 0.008f), new Vector2(0.022f, 0.019f),
                new Vector2(0.016f, 0.026f), new Vector2(0.008f, 0.029f)
            }, idleColor, new Vector3(0f, 0.002f, 0.0155f), Quaternion.identity, new Vector3(0.66f, 1f, 0.36f));

            Part("Button", new[]
            {
                new Vector2(0.0042f, -0.003f), new Vector2(0.0054f, -0.002f), new Vector2(0.0060f, 0f),
                new Vector2(0.0054f, 0.002f), new Vector2(0.0042f, 0.003f)
            }, Color.Lerp(accent, new Color(0.85f, 0.88f, 0.92f), 0.4f),
                new Vector3(0f, -0.036f, 0.0208f), Quaternion.Euler(90f, 0f, 0f), new Vector3(1f, 0.4f, 1f));

            ledRenderer = Part("LED", new[]
            {
                new Vector2(0.0030f, -0.0022f), new Vector2(0.0040f, 0f), new Vector2(0.0030f, 0.0022f)
            }, idleColor, new Vector3(0f, -0.047f, 0.0213f), Quaternion.identity, new Vector3(1f, 1f, 0.5f));

            ApplyState(false, false);
            root.SetActive(false);
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    internal bool Valid => root != null;

    private Renderer? Part(string name, Vector2[] profile, Color color, Vector3? position = null,
        Quaternion? rotation = null, Vector3? scale = null)
    {
        if (root == null) return null;
        Mesh mesh = BuildLathe(name, profile);
        meshes.Add(mesh);
        var obj = new GameObject("VapeMod " + name);
        obj.layer = 2;
        obj.transform.SetParent(root.transform, false);
        obj.transform.localPosition = position ?? Vector3.zero;
        obj.transform.localRotation = rotation ?? Quaternion.identity;
        obj.transform.localScale = scale ?? Vector3.one;
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = obj.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = VapeMaterials.Solid;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        VapeMaterials.Paint(renderer, color);
        return renderer;
    }

    private static Mesh BuildLathe(string name, Vector2[] profile)
    {
        int rings = profile.Length;
        float minY = float.MaxValue, maxY = float.MinValue;
        for (int i = 0; i < rings; i++)
        {
            minY = Mathf.Min(minY, profile[i].y);
            maxY = Mathf.Max(maxY, profile[i].y);
        }
        float height = Mathf.Max(0.0001f, maxY - minY);

        var vertices = new List<Vector3>(rings * Segments + 2);
        var uvs = new List<Vector2>(rings * Segments + 2);
        var triangles = new List<int>((rings - 1) * Segments * 6 + Segments * 6);

        for (int i = 0; i < rings; i++)
        {
            float radius = Mathf.Max(0.0001f, profile[i].x);
            float y = profile[i].y;
            for (int s = 0; s < Segments; s++)
            {
                float angle = s * Mathf.PI * 2f / Segments;
                vertices.Add(new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius));
                uvs.Add(new Vector2(s / (float)Segments, (y - minY) / height));
            }
        }

        for (int i = 0; i < rings - 1; i++)
        {
            int rowA = i * Segments;
            int rowB = (i + 1) * Segments;
            for (int s = 0; s < Segments; s++)
            {
                int next = (s + 1) % Segments;
                int a = rowA + s, b = rowA + next, c = rowB + s, d = rowB + next;
                triangles.Add(a); triangles.Add(c); triangles.Add(b);
                triangles.Add(b); triangles.Add(c); triangles.Add(d);
            }
        }

        int bottomCenter = vertices.Count;
        vertices.Add(new Vector3(0f, profile[0].y, 0f));
        uvs.Add(new Vector2(0.5f, 0f));
        int topCenter = vertices.Count;
        vertices.Add(new Vector3(0f, profile[rings - 1].y, 0f));
        uvs.Add(new Vector2(0.5f, 1f));
        int topRow = (rings - 1) * Segments;
        for (int s = 0; s < Segments; s++)
        {
            int next = (s + 1) % Segments;
            triangles.Add(bottomCenter); triangles.Add(s); triangles.Add(next);
            triangles.Add(topCenter); triangles.Add(topRow + next); triangles.Add(topRow + s);
        }

        var mesh = new Mesh { name = "VapeMod " + name };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    internal void SetVisible(bool visible)
    {
        if (root != null && root.activeSelf != visible) root.SetActive(visible);
    }

    private void ApplyState(bool active, bool cooling)
    {
        if (stateSet && active == lastActive && cooling == lastCooling) return;
        stateSet = true;
        lastActive = active;
        lastCooling = cooling;
        Color glow = active ? activeColor : cooling ? coolingColor : idleColor;
        float glowAmount = active ? 1f : cooling ? 0.65f : 0.45f;
        if (ledRenderer != null) VapeMaterials.Paint(ledRenderer, glow, glowAmount);
        if (tankRenderer != null)
        {
            Color tank = Color.Lerp(glow, Color.white, active ? 0.3f : 0.08f);
            VapeMaterials.Paint(tankRenderer, tank, active ? 0.9f : 0.5f);
        }
    }

    internal void UpdatePose(Transform? hand, Vector3 mouthPoint, Vector3 mouthForward, Vector3 mouthUp,
        float weight, float scale, bool active, bool cooling)
    {
        if (root == null || hand == null) return;
        Vector3 handPos = hand.position + hand.forward * (0.035f * scale) + hand.up * (0.01f * scale);
        Vector3 handUp = hand.up.sqrMagnitude > 0.001f ? hand.up.normalized : Vector3.up;
        Vector3 handForward = hand.forward.sqrMagnitude > 0.001f ? hand.forward.normalized : Vector3.forward;
        if (Mathf.Abs(Vector3.Dot(handUp, handForward)) > 0.98f) handForward = Vector3.Cross(handUp, Vector3.right).normalized;
        Quaternion handRot = Quaternion.LookRotation(handForward, handUp);

        Vector3 faceForward = mouthForward.sqrMagnitude > 0.001f ? mouthForward.normalized : handForward;
        Vector3 faceUp = mouthUp.sqrMagnitude > 0.001f ? mouthUp.normalized : Vector3.up;
        Vector3 mouth = mouthPoint + faceForward * (0.03f * scale);
        Vector3 axis = mouth - hand.position;
        if (axis.sqrMagnitude < 0.0004f) axis = (-faceForward + faceUp * 0.15f).normalized;
        axis.Normalize();
        Quaternion mouthRot = Quaternion.FromToRotation(Vector3.up, axis);
        Vector3 mouthPos = mouth - axis * (TipLocalY * scale);

        weight = Mathf.Clamp01(weight);
        weight = weight * weight * (3f - 2f * weight);
        Vector3 position = Vector3.Lerp(handPos, mouthPos, weight);
        Quaternion rotation = Quaternion.Slerp(handRot, mouthRot, weight);
        if (!VapeUtil.Finite(position) || float.IsNaN(rotation.x) || float.IsNaN(rotation.y) || float.IsNaN(rotation.z) || float.IsNaN(rotation.w)) return;

        root.transform.localScale = Vector3.one * Mathf.Clamp(scale, 0.35f, 2.5f);
        root.transform.position = position;
        root.transform.rotation = rotation;
        ApplyState(active, cooling);
    }

    internal void Dispose()
    {
        if (root != null) Object.Destroy(root);
        for (int i = 0; i < meshes.Count; i++)
            if (meshes[i] != null) Object.Destroy(meshes[i]);
        meshes.Clear();
        root = null;
        tankRenderer = ledRenderer = null;
        stateSet = lastActive = lastCooling = false;
    }
}
