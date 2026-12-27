// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Zenith.Stuff;
using Zenith.Mods.Settings;
using Object = UnityEngine.Object;

namespace Zenith.Core;

internal sealed class MenuBody : MonoBehaviour
{
    internal const float FrontDepth = 8;
    internal static float BackDepth => DesignStore.Active is {} doc ? doc.BackingDepth : 31;
    private const int Steps = 10, Ring = 4 * (Steps + 1);
    private readonly List<Vector3> vertices = new(2048);
    private readonly List<int> triangles = new(4096);
    private Mesh? mesh;
    private Material? material;
    private Canvas front = null!, rear = null!;
    private GameObject? back, shell;
    private RawImage logo = null!;
    private Text version = null!, branding = null!;
    private int studioRevision = -1;
    private int design = -1;
    private bool keyboard, split;
    private Rect keyboardBounds;
    private Color color;
    private bool subscribed, builtIn;

    internal void Initialize(Canvas canvas)
    {
        front = canvas;
        Shader? shader = null;
        string[] shaders = GraphicsSettings.currentRenderPipeline != null
            ? new[] { "Universal Render Pipeline/Unlit", "Universal Render Pipeline/Simple Lit", "Universal Render Pipeline/Lit", "GorillaTag/UberShader", "Unlit/Color" }
            : new[] { "Unlit/Color", "Standard", "GorillaTag/UberShader" };
        foreach (string name in shaders)
        {
            var candidate = Shader.Find(name);
            if (candidate != null && candidate.isSupported) { shader = candidate; break; }
        }
        if (shader == null)
        {
            Debug.LogWarning("[Zenith] No compatible opaque shader for the menu backing.");
            return;
        }
        material = new Material(shader) { name = "Zenith Menu Body", renderQueue = (int)RenderQueue.Geometry };
        if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 0);
        if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 1);
        if (material.HasProperty("_Cull")) material.SetInt("_Cull", (int)CullMode.Back);
        material.SetOverrideTag("RenderType", "Opaque");
        shell = new GameObject("Menu Body", typeof(MeshFilter), typeof(MeshRenderer));
        shell.layer = gameObject.layer;
        shell.transform.SetParent(transform, false);
        mesh = new Mesh { name = "Zenith Solid Menu" };
        shell.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = shell.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        back = new GameObject("Zenith Menu Back", typeof(RectTransform), typeof(Canvas));
        back.layer = gameObject.layer;
        Object.DontDestroyOnLoad(back);
        rear = back.GetComponent<Canvas>();
        rear.renderMode = RenderMode.WorldSpace;
        ((RectTransform)back.transform).sizeDelta = new Vector2(MenuLayout.Width, MenuLayout.Height);
        Subscribe();
        back.AddComponent<MenuFacing>();
        logo = MenuWidgets.Child(back.transform, "Zenith Z").gameObject.AddComponent<RawImage>();
        logo.texture = MenuWidgets.Icon("ZenithBack");
        logo.raycastTarget = false;
        version = MenuWidgets.Label(back.transform, "Version");
        version.alignment = TextAnchor.MiddleLeft;
        branding = MenuWidgets.Label(back.transform, "Custom Branding");
        Sync();
    }

    internal void Refresh(bool showKeyboard, bool splitFooter)
    {
        if (mesh == null || back == null) return;
        bool solid = DesignStore.Active is {} backingDoc ? backingDoc.Text("backing.mode") == "solid" : MenuDesignSettings.SolidBacking;
        if (shell != null && shell.activeSelf != solid) shell.SetActive(solid);
        if (back.activeSelf != solid) back.SetActive(solid);
        if (!solid) return;
        var profile = MenuDesigns.Current;
        Color shade = Main.MenuColor;
        shade.a = 1;
        if (material != null && shade != color)
        {
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", shade);
            if (material.HasProperty("_Color")) material.SetColor("_Color", shade);
            color = shade;
        }
        if (studioRevision != DesignStore.Revision || design != MenuDesigns.Selected || keyboard != showKeyboard || split != splitFooter || showKeyboard && keyboardBounds != MenuLayout.Keyboard)
        {
            design = MenuDesigns.Selected;
            studioRevision = DesignStore.Revision;
            keyboard = showKeyboard;
            split = splitFooter;
            keyboardBounds = MenuLayout.Keyboard;
            vertices.Clear();
            triangles.Clear();
            Add(profile.Panel, profile.PanelRadius);
            AddControl(profile.Leave);
            AddControl(profile.Discord);
            AddControl(profile.Search);
            AddControl(profile.Previous);
            AddControl(profile.Next);
            if (splitFooter)
            {
                AddControl(MenuLayout.Settings);
                AddControl(MenuLayout.SmallHome);
            }
            else AddControl(profile.Home);
            foreach (Rect rect in profile.Decorations) Add(rect, 4);
            if (showKeyboard) Add(keyboardBounds, 36);
            mesh!.Clear();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Rect panel = profile.Panel;
            MenuWidgets.Place(logo.rectTransform, new Rect(panel.center.x - 260, panel.center.y - 260, 520, 520));
            MenuWidgets.Place(version.rectTransform, new Rect(panel.x + 32, panel.yMax - 62, panel.width - 64, 34));
        }
        var custom = DesignStore.Active;
        if (custom != null)
        {
            MenuWidgets.Place(logo.rectTransform,custom.Rect("back.logoRect"));
            MenuWidgets.Place(version.rectTransform,custom.Rect("back.versionRect"));
            MenuWidgets.Place(branding.rectTransform,custom.Rect("back.textRect"));
        }
        logo.enabled = custom?.Text("back.logo") != "none";
        version.enabled = custom?.Flag("back.showVersion") ?? true;
        branding.enabled = custom != null;
        if (custom != null) MenuWidgets.SetLabel(branding,custom.Text("back.text"),28,true,Main.TextColor);
        logo.color = Main.TextColor;
        MenuWidgets.SetLabel(version, "v" + Constantss.Version, 25, false, Main.MutedTextColor);
        Sync();
    }

    private void AddControl(Rect rect)
    {
        Rect panel = MenuDesigns.Current.Panel;
        if (rect.xMin >= panel.xMin && rect.xMax <= panel.xMax && rect.yMin >= panel.yMin && rect.yMax <= panel.yMax) return;
        Add(rect, MenuLayout.ButtonRadius(rect, 30));
    }

    private void Add(Rect rect, float radius)
    {
        int start = vertices.Count;
        float r = Mathf.Min(radius, rect.width * 0.5f, rect.height * 0.5f);
        for (int face = 0; face < 2; face++)
        {
            float z = face == 0 ? FrontDepth : BackDepth;
            for (int corner = 0; corner < 4; corner++)
            {
                float cx = corner == 0 || corner == 3 ? rect.xMax - r : rect.xMin + r;
                float cy = corner < 2 ? MenuLayout.Height - rect.yMin - r : MenuLayout.Height - rect.yMax + r;
                for (int step = 0; step <= Steps; step++)
                {
                    float angle = (corner + step / (float)Steps) * Mathf.PI * 0.5f;
                    vertices.Add(new Vector3(cx + Mathf.Cos(angle) * r - MenuLayout.Width / 2,
                        cy + Mathf.Sin(angle) * r - MenuLayout.Height / 2, z));
                }
            }
        }
        int center = vertices.Count;
        vertices.Add(new Vector3(rect.center.x - MenuLayout.Width / 2, MenuLayout.Height / 2 - rect.center.y, FrontDepth));
        vertices.Add(new Vector3(rect.center.x - MenuLayout.Width / 2, MenuLayout.Height / 2 - rect.center.y, BackDepth));
        for (int i = 0; i < Ring; i++)
        {
            int a = start + i, b = start + (i + 1) % Ring;
            Triangle(center, b, a);
            Triangle(center + 1, a + Ring, b + Ring);
            Triangle(a, b, b + Ring);
            Triangle(a, b + Ring, a + Ring);
        }
    }

    private void Triangle(int a, int b, int c)
    {
        triangles.Add(a);
        triangles.Add(b);
        triangles.Add(c);
    }

    private void LateUpdate() => Sync();
    private void Before(Camera camera) => Sync();
    private void Begin(ScriptableRenderContext context, Camera camera) => Sync();

    private void Subscribe()
    {
        if (subscribed) return;
        builtIn = GraphicsSettings.currentRenderPipeline == null;
        if (builtIn) Camera.onPreCull += Before;
        else RenderPipelineManager.beginCameraRendering += Begin;
        subscribed = true;
    }

    private void Unsubscribe()
    {
        if (!subscribed) return;
        if (builtIn) Camera.onPreCull -= Before;
        else RenderPipelineManager.beginCameraRendering -= Begin;
        subscribed = false;
    }

    private void Sync()
    {
        if (back == null || !MenuDesignSettings.SolidBacking) return;
        Vector3 position = transform.TransformPoint(new Vector3(0, 0, BackDepth + 2));
        Quaternion rotation = transform.rotation * Quaternion.Euler(0, 180, 0);
        if (back.transform.position != position || back.transform.rotation != rotation) back.transform.SetPositionAndRotation(position, rotation);
        Vector3 scale = transform.lossyScale;
        if (back.transform.localScale != scale) back.transform.localScale = scale;
        rear.worldCamera = front.worldCamera;
    }

    private void OnEnable() { if (back != null) { Subscribe(); back.SetActive(MenuDesignSettings.SolidBacking); } }
    private void OnDisable() { Unsubscribe(); if (back != null) back.SetActive(false); }

    private void OnDestroy()
    {
        Unsubscribe();
        if (back != null) Object.Destroy(back);
        if (mesh != null) Object.Destroy(mesh);
        if (material != null) Object.Destroy(material);
    }
}
