// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using UnityEngine.Rendering;

namespace Zenith.Core;

internal sealed class MenuFacing : MonoBehaviour
{
    private Canvas panel = null!;
    private readonly Stack<bool> visibility = new(2);
    private bool builtIn, visible;

    internal static bool Front(Transform menu, Vector3 position) => Vector3.Dot(menu.forward, position - menu.position) < 0f;
    internal static bool Front(Transform menu, Camera camera) => camera.orthographic
        ? Vector3.Dot(menu.forward, camera.transform.forward) > 0f
        : Front(menu, camera.transform.position);

    private void OnEnable()
    {
        panel = GetComponent<Canvas>();
        builtIn = GraphicsSettings.currentRenderPipeline == null;
        if (builtIn)
        {
            Camera.onPreCull += Before;
            Camera.onPostRender += After;
        }
        else
        {
            RenderPipelineManager.beginCameraRendering += Begin;
            RenderPipelineManager.endCameraRendering += End;
        }
    }

    private void Begin(ScriptableRenderContext context, Camera camera) => Before(camera);
    private void End(ScriptableRenderContext context, Camera camera) => After(camera);

    private void Before(Camera camera)
    {
        if (panel == null) return;
        if (visibility.Count == 0) visible = panel.enabled;
        visibility.Push(panel.enabled);
        bool show = visible && Front(transform, camera);
        if (panel.enabled != show) panel.enabled = show;
    }

    private void After(Camera camera)
    {
        if (visibility.Count == 0) return;
        bool show = visibility.Pop();
        if (panel != null && panel.enabled != show) panel.enabled = show;
    }

    private void OnDisable()
    {
        if (builtIn)
        {
            Camera.onPreCull -= Before;
            Camera.onPostRender -= After;
        }
        else
        {
            RenderPipelineManager.beginCameraRendering -= Begin;
            RenderPipelineManager.endCameraRendering -= End;
        }
        if (visibility.Count > 0 && panel != null) panel.enabled = visible;
        visibility.Clear();
    }
}
