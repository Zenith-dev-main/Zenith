// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Zenith.Libraries;

internal sealed class RigPlacementPreview
{
    private GameObject? model;
    private Mesh? mesh;
    private Material? material;
    private SkinnedMeshRenderer? source;
    private float nextBake;

    internal void Show(VRRig rig, Vector3 position, Quaternion rotation)
    {
        if (rig == null || rig.mainSkin == null) { Hide(); return; }
        if (source != rig.mainSkin || model == null)
        {
            Clear();
            source = rig.mainSkin;
            Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            if (shader == null) return;
            mesh = new Mesh { name = "Private rig placement preview" };
            material = new Material(shader) { color = new Color(.35f, .8f, 1f, .3f), renderQueue = (int)RenderQueue.Transparent };
            if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1);
            if (material.HasProperty("_SrcBlend")) material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (material.HasProperty("_DstBlend")) material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            model = new GameObject("Private Rig Placement Preview", typeof(MeshFilter), typeof(MeshRenderer)) { layer = 2 };
            model.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = model.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            nextBake = 0;
        }
        if (Time.unscaledTime >= nextBake)
        {
            nextBake = Time.unscaledTime + .1f;
            source.BakeMesh(mesh);
        }
        if (!model.activeSelf) model.SetActive(true);
        Quaternion delta = rotation * Quaternion.Inverse(rig.transform.rotation);
        model.transform.SetPositionAndRotation(position + delta * (source.transform.position - rig.transform.position), delta * source.transform.rotation);
        model.transform.localScale = source.transform.lossyScale;
    }

    internal void Hide() { if (model != null && model.activeSelf) model.SetActive(false); }
    internal void Clear()
    {
        if (model != null) { model.SetActive(false); Object.Destroy(model); }
        if (mesh != null) Object.Destroy(mesh);
        if (material != null) Object.Destroy(material);
        model = null; mesh = null; material = null; source = null;
    }
}
