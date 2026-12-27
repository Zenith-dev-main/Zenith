// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using UnityEngine.UI;
using Zenith.Mods.Settings;

namespace Zenith.Core;

[ExecuteAlways]
internal sealed class MenuSurface : Graphic
{
    private const int Steps = 10;
    private const int Count = 4 * (Steps + 1);
    private float radius, stroke;
    private Color top, bottom, border;

    internal void Style(float corner, Color start, Color end, Color edge, float thickness)
    {
        raycastTarget = false;
        if (!MenuThemes.ShowOutlines) thickness = 0;
        if (corner == radius && start == top && end == bottom && edge == border && thickness == stroke) return;
        radius = corner;
        top = start;
        bottom = end;
        border = edge;
        stroke = thickness;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = rectTransform.rect;
        if (rect.width <= 0 || rect.height <= 0) return;
        float r = Mathf.Min(radius, Mathf.Min(rect.width, rect.height) * 0.5f);
        float line = Mathf.Min(stroke, r);
        int stride = line > 0 ? 4 : 2;
        Color outside = line > 0 ? border : top;
        outside.a = 0;
        for (int corner = 0; corner < 4; corner++)
        {
            float x = corner == 0 || corner == 3 ? rect.xMax - r : rect.xMin + r;
            float y = corner < 2 ? rect.yMax - r : rect.yMin + r;
            for (int step = 0; step <= Steps; step++)
            {
                float angle = (corner + step / (float)Steps) * Mathf.PI * 0.5f;
                Vector2 normal = new(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 center = new(x, y);
                Vector2 inner = center + normal * Mathf.Max(0, r - Mathf.Max(0.5f, line));
                Color fill = Color.Lerp(bottom, top, (inner.y - rect.yMin) / rect.height);
                mesh.AddVert(center + normal * (r + 1), outside, Vector2.zero);
                if (line > 0)
                {
                    mesh.AddVert(center + normal * (r - 0.5f), border, Vector2.zero);
                    mesh.AddVert(center + normal * (r - Mathf.Max(0.5f, line - 1)), border, Vector2.zero);
                }
                mesh.AddVert(inner, fill, Vector2.zero);
            }
        }
        int middle = mesh.currentVertCount;
        mesh.AddVert(rect.center, Color.Lerp(bottom, top, 0.5f), Vector2.zero);
        for (int i = 0; i < Count; i++)
        {
            int a = i * stride, b = (i + 1) % Count * stride;
            for (int j = 0; j < stride - 1; j++)
            {
                mesh.AddTriangle(a + j, b + j + 1, b + j);
                mesh.AddTriangle(a + j, a + j + 1, b + j + 1);
            }
            mesh.AddTriangle(a + stride - 1, middle, b + stride - 1);
        }
    }
}
