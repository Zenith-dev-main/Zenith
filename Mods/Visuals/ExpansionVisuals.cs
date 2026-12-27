// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using GorillaLocomotion.Swimming;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Zenith.Core.AGUI.GUIHelpers;
using Zenith.Libraries;
using Object = UnityEngine.Object;

namespace Zenith.Mods.Visuals;

internal sealed class ExpansionVisuals : ExpansionWindowFeature
{
    private Camera? viewCamera;
    private RenderTexture? texture;
    private Material? sky, oldSky, screenMaterial;
    private readonly List<(Behaviour Item, bool Enabled)> effects = new();
    private TextMesh? label;
    private Vector3 mirrorPoint, tint, appliedTint = new(-1f, -1f, -1f);
    private float nextScan;

    protected override void Setup()
    {
        switch (Mode)
        {
            case "Underwater Vision":
                foreach (var effect in Object.FindObjectsByType<UnderwaterCameraEffect>(FindObjectsSortMode.None))
                    Hide(effect);
                foreach (var effect in Object.FindObjectsByType<UnderwaterParticleEffects>(FindObjectsSortMode.None))
                    Hide(effect);
                if (effects.Count == 0) Unavailable("load a map with underwater effects first.");
                break;
            case "Skybox Editor":
                oldSky = RenderSettings.skybox;
                Shader shader = oldSky != null ? oldSky.shader : Shader.Find("Skybox/Procedural");
                if (shader == null) { Unavailable("no supported skybox shader is loaded."); return; }
                sky = oldSky != null ? new Material(oldSky) : new Material(shader);
                if (!sky.HasProperty("_Tint") && !sky.HasProperty("_SkyTint"))
                {
                    Unavailable("this skybox has no adjustable tint.");
                    return;
                }
                Color color = CreativeTools.Theme;
                tint = new Vector3(color.r, color.g, color.b);
                RenderSettings.skybox = sky;
                OpenWindow(850704, Mode);
                break;
            case "Minimap":
            case "World Mirror":
                SetupCamera();
                break;
            case "Surface Inspector":
                label = Label("Aim at a surface", CreativeTools.Right.position);
                break;
        }
    }

    private void Hide(Behaviour effect)
    {
        effects.Add((effect, effect.enabled));
        effect.enabled = false;
    }

    private void SetupCamera()
    {
        var obj = new GameObject("Zenith " + Mode + " Camera");
        obj.transform.SetParent(transform, false);
        viewCamera = obj.AddComponent<Camera>();
        viewCamera.enabled = false;
        viewCamera.cullingMask = ~(1 << 2);
        viewCamera.nearClipPlane = 0.05f;
        viewCamera.farClipPlane = 160f;
        if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset)
        {
            var data = viewCamera.GetUniversalAdditionalCameraData();
            data.allowXRRendering = false;
            data.renderShadows = false;
        }
        else if (GraphicsSettings.currentRenderPipeline == null) viewCamera.stereoTargetEye = StereoTargetEyeMask.None;

        bool minimap = Mode == "Minimap";
        texture = new RenderTexture(256, minimap ? 256 : 192, 16);
        if (!texture.Create()) { Unavailable("the camera texture could not be created."); return; }
        viewCamera.targetTexture = texture;
        if (minimap)
        {
            viewCamera.orthographic = true;
            viewCamera.orthographicSize = 22f;
            OpenWindow(850700, Mode);
        }
        else
        {
            Shader shader = Shader.Find("Unlit/Texture") ?? Shader.Find("Sprites/Default");
            if (shader == null) { Unavailable("no compatible mirror shader was found."); return; }
            mirrorPoint = CreativeTools.Head.position + Forward * 2f;
            var screen = Shape("Mirror Screen", PrimitiveType.Quad, mirrorPoint, new Vector3(1.6f, 1.2f, 1f));
            screen.transform.rotation = Quaternion.LookRotation(Forward);
            screenMaterial = new Material(shader) { mainTexture = texture, mainTextureScale = new Vector2(-1f, 1f), mainTextureOffset = Vector2.right };
            Renderer renderer = screen.GetComponent<Renderer>();
            renderer.SetPropertyBlock(null);
            renderer.sharedMaterial = screenMaterial;
        }
        viewCamera.enabled = true;
    }

    protected override void Tick()
    {
        switch (Mode)
        {
            case "Minimap":
                if (viewCamera != null) viewCamera.transform.SetPositionAndRotation(CreativeTools.Position + Vector3.up * 35f, Quaternion.Euler(90f, CreativeTools.Head.eulerAngles.y, 0f));
                break;
            case "World Mirror":
                if (viewCamera == null) return;
                Vector3 toward = (CreativeTools.Head.position - mirrorPoint).normalized;
                if (toward.sqrMagnitude > 0.001f)
                    viewCamera.transform.SetPositionAndRotation(mirrorPoint - toward * 0.1f, Quaternion.LookRotation(toward));
                break;
            case "Skybox Editor":
                if (sky == null || tint == appliedTint) return;
                appliedTint = tint;
                Color color = new(tint.x, tint.y, tint.z);
                if (sky.HasProperty("_Tint")) sky.SetColor("_Tint", color);
                if (sky.HasProperty("_SkyTint")) sky.SetColor("_SkyTint", color);
                break;
            case "Surface Inspector":
                Inspect();
                break;
        }
    }

    private void Inspect()
    {
        if (label == null) return;
        GunLib.UpdateGun(GunLib.AimHand, GunLib.AimPressed, GunLib.SelectPressed, out var point);
        label.gameObject.SetActive(GunLib.HasHit);
        if (!GunLib.HasHit) return;
        label.transform.position = point + Vector3.up * 0.15f;
        Vector3 direction = label.transform.position - CreativeTools.Head.position;
        if (direction.sqrMagnitude > 0.001f) label.transform.rotation = Quaternion.LookRotation(direction);
        if (Time.unscaledTime < nextScan) return;
        nextScan = Time.unscaledTime + 0.2f;
        var hit = GunLib.LastHit;
        label.text = hit.collider.name + "\nLayer " + hit.collider.gameObject.layer + " | " + hit.collider.GetType().Name + "\nNormal " + hit.normal.ToString("F2");
    }

    protected override void Window(int id)
    {
        if (Mode == "Minimap" && texture != null) GUILayout.Label(texture, GUILayout.Width(256), GUILayout.Height(256));
        if (Mode == "Skybox Editor")
        {
            MenuHelper.Label("Sky tint");
            tint.x = MenuHelper.Slider(tint.x, 0f, 1f);
            tint.y = MenuHelper.Slider(tint.y, 0f, 1f);
            tint.z = MenuHelper.Slider(tint.z, 0f, 1f);
        }
        GUI.DragWindow();
    }

    protected override void Cleanup()
    {
        base.Cleanup();
        if (Mode == "Surface Inspector") GunLib.Hide();
        if (sky != null)
        {
            if (RenderSettings.skybox == sky) RenderSettings.skybox = oldSky;
            Object.Destroy(sky);
        }
        foreach (var effect in effects) if (effect.Item != null) effect.Item.enabled = effect.Enabled;
        if (viewCamera != null) { viewCamera.enabled = false; viewCamera.targetTexture = null; }
        if (texture != null) { texture.Release(); Object.Destroy(texture); }
        if (screenMaterial != null) Object.Destroy(screenMaterial);
    }
}
