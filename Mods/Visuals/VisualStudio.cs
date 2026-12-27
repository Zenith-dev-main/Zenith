// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using GorillaLocomotion;
using UnityEngine;
using Zenith.Core.AGUI.GUIHelpers;
using Zenith.Libraries;
using Zenith.Stuff;
using Object = UnityEngine.Object;

namespace Zenith.Mods.Visuals;

internal sealed class VisualStudio : ExpansionWindowFeature
{
    private readonly List<LineRenderer> lines = new();
    private readonly List<Renderer> markers = new();
    private readonly Dictionary<Vector3Int, (Renderer Marker, int Visits)> heat = new();
    private readonly Queue<Vector3Int> cells = new();
    private Light[] lights = Array.Empty<Light>();
    private float next;

    protected override void Setup()
    {
        int count = Mode switch { "Photo Composition Grid" => 4, "Surface Grid Overlay" or "Light Source Viewer" => 18, _ => 0 };
        for (int i = 0; i < count; i++)
        {
            var line = Line("Visual Overlay Line");
            line.enabled = false;
            if (Mode == "Photo Composition Grid") line.startWidth = line.endWidth = 0.0015f;
            lines.Add(line);
        }
        if (Mode == "Depth Slice Viewer")
            for (int i = 0; i < 24; i++) Marker("Depth Sample", 0.04f);
        if (Mode == "Movement Heatmap") OpenWindow(873703, Mode);
    }

    private Renderer Marker(string name, float size)
    {
        var marker = CreativeTools.Marker(name, size);
        marker.SetParent(transform, true);
        var renderer = marker.GetComponent<Renderer>();
        markers.Add(renderer);
        Objects.Add(marker.gameObject);
        return renderer;
    }

    protected override void Tick()
    {
        switch (Mode)
        {
            case "Photo Composition Grid": Composition(); break;
            case "Surface Grid Overlay": SurfaceGrid(); break;
            case "Light Source Viewer": Lights(); break;
            case "Movement Heatmap": Heatmap(); break;
            case "Depth Slice Viewer": DepthSlice(); break;
        }
    }

    private void Composition()
    {
        Transform head = CreativeTools.Head;
        Vector3 center = head.position + head.forward * 0.55f;
        for (int i = 0; i < 2; i++)
        {
            float offset = i == 0 ? -0.1f : 0.1f;
            Segment(i, center + head.right * offset, head.up * 0.2f);
            Segment(i + 2, center + head.up * (offset * 2 / 3), head.right * 0.3f);
        }
    }

    private void Segment(int i, Vector3 center, Vector3 half)
    {
        var line = lines[i];
        line.enabled = true;
        line.SetPosition(0, center - half);
        line.SetPosition(1, center + half);
    }

    private void SurfaceGrid()
    {
        if (!Physics.Raycast(CreativeTools.Right.position, CreativeTools.Right.forward, out var surface, 20f, GTPlayer.Instance.locomotionEnabledLayers, QueryTriggerInteraction.Ignore))
        {
            foreach (var line in lines) line.enabled = false;
            return;
        }
        var rotation = Quaternion.FromToRotation(Vector3.up, surface.normal);
        Vector3 center = surface.point + surface.normal * 0.01f;
        Vector3 right = rotation * Vector3.right;
        Vector3 forward = rotation * Vector3.forward;
        for (int i = 0; i < 9; i++)
        {
            float d = (i - 4) * 0.1f;
            Segment(i, center + right * d, forward * 0.4f);
            Segment(i + 9, center + forward * d, right * 0.4f);
        }
    }

    private void Lights()
    {
        if (Time.unscaledTime >= next)
        {
            next = Time.unscaledTime + 1f;
            lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            Vector3 origin = CreativeTools.Position;
            Array.Sort(lights, (a, b) => (a.transform.position - origin).sqrMagnitude.CompareTo((b.transform.position - origin).sqrMagnitude));
        }
        int i = 0;
        foreach (var light in lights)
        {
            if (i == lines.Count) break;
            if (light == null || !light.isActiveAndEnabled) continue;
            var line = lines[i++];
            line.enabled = true;
            line.SetPosition(0, CreativeTools.Left.position);
            line.SetPosition(1, light.transform.position);
            line.startColor = line.endColor = light.color;
        }
        for (; i < lines.Count; i++) lines[i].enabled = false;
    }

    private void Heatmap()
    {
        if (Time.unscaledTime < next) return;
        next = Time.unscaledTime + 0.5f;
        Vector3Int cell = Vector3Int.RoundToInt(CreativeTools.Position * 2f);
        if (!heat.TryGetValue(cell, out var entry))
        {
            if (cells.Count == 128)
            {
                var oldest = cells.Dequeue();
                entry.Marker = heat[oldest].Marker;
                heat.Remove(oldest);
            }
            else entry.Marker = Marker("Heat Cell", 0.15f);
            entry.Marker.transform.position = (Vector3)cell * 0.5f;
            cells.Enqueue(cell);
        }
        entry.Visits++;
        heat[cell] = entry;
        CreativeTools.Paint(entry.Marker, Color.Lerp(Color.blue, Color.red, Mathf.Clamp01(entry.Visits / 20f)));
    }

    private void DepthSlice()
    {
        if (Time.unscaledTime < next) return;
        next = Time.unscaledTime + 0.1f;
        Transform head = CreativeTools.Head;
        for (int i = 0; i < markers.Count; i++)
        {
            Vector3 direction = (head.forward + head.right * ((i % 6 - 2.5f) * 0.12f) + head.up * ((i / 6 - 1.5f) * 0.12f)).normalized;
            var marker = markers[i];
            marker.enabled = Physics.Raycast(head.position, direction, out var sample, 20f, GTPlayer.Instance.locomotionEnabledLayers, QueryTriggerInteraction.Ignore);
            if (!marker.enabled) continue;
            marker.transform.position = sample.point - direction * 0.03f;
            CreativeTools.Paint(marker, Color.HSVToRGB(sample.distance / 30f, 0.8f, 1f));
        }
    }

    protected override void Window(int id)
    {
        MenuHelper.Label("Sampled cells: " + heat.Count + " / 128");
        if (MenuHelper.Button("Clear Heatmap"))
        {
            foreach (var marker in markers)
                if (marker != null) Destroy(marker.gameObject);
            Objects.Clear();
            markers.Clear();
            heat.Clear();
            cells.Clear();
        }
        GUI.DragWindow();
    }

    [MenuButton("Surface Grid Overlay", ButtonType.Toggle, Category = "Visual", Order = 2200, runOption = RunOption.Once, Description = "Point your right hand at a surface to place a local grid.")]
    public static void EnableSurfaceGrid() => Enable<VisualStudio>("Surface Grid Overlay");
    [MenuDisable("Surface Grid Overlay")]
    public static void DisableSurfaceGrid() => Disable("Surface Grid Overlay");
    [MenuButton("Light Source Viewer", ButtonType.Toggle, Category = "Visual", Order = 2201, runOption = RunOption.Once, Description = "Show the positions and colors of nearby lights.")]
    public static void EnableLights() => Enable<VisualStudio>("Light Source Viewer");
    [MenuDisable("Light Source Viewer")]
    public static void DisableLights() => Disable("Light Source Viewer");
    [MenuButton("Photo Composition Grid", ButtonType.Toggle, Category = "Visual", Order = 2202, runOption = RunOption.Once, Description = "Frame shots with a local composition grid.")]
    public static void EnableComposition() => Enable<VisualStudio>("Photo Composition Grid");
    [MenuDisable("Photo Composition Grid")]
    public static void DisableComposition() => Disable("Photo Composition Grid");
    [MenuButton("Movement Heatmap", ButtonType.Toggle, Category = "Visual", Order = 2203, runOption = RunOption.Once, Description = "Color visited areas by time spent there.")]
    public static void EnableHeatmap() => Enable<VisualStudio>("Movement Heatmap");
    [MenuDisable("Movement Heatmap")]
    public static void DisableHeatmap() => Disable("Movement Heatmap");
    [MenuButton("Depth Slice Viewer", ButtonType.Toggle, Category = "Visual", Order = 2204, runOption = RunOption.Once, Description = "Sample how far away nearby surfaces are.")]
    public static void EnableDepth() => Enable<VisualStudio>("Depth Slice Viewer");
    [MenuDisable("Depth Slice Viewer")]
    public static void DisableDepth() => Disable("Depth Slice Viewer");
}
