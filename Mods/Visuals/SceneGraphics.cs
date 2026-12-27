// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Zenith.Mods.Visuals;


internal sealed class SceneGraphics
{
    private readonly bool low, flat, preserveMaterials;
    private readonly Shader? shader;
    private readonly Dictionary<Material, Material> materials = new();
    private readonly Dictionary<MeshRenderer, MeshState> meshes = new();
    private readonly Dictionary<Renderer, bool> particles = new();
    private readonly Dictionary<Light, bool> lights = new();
    private readonly Dictionary<Terrain, TerrainState> terrains = new();
    private readonly Queue<MeshRenderer> pending = new();
    private Light? keyLight;
    private GameObject? keyObject;

    internal int MeshCount => meshes.Count;
    internal bool MaterialSupport => preserveMaterials || shader != null;

    internal SceneGraphics(bool low, bool flat, bool urp, bool preserveMaterials = false)
    {
        this.low = low; this.flat = flat; this.preserveMaterials = preserveMaterials;
        string[] candidates = low
            ? urp ? new[] { "Universal Render Pipeline/Unlit" } : flat ? new[] { "Unlit/Color", "Unlit/Texture" } : new[] { "Unlit/Texture" }
            : urp ? new[] { "Universal Render Pipeline/Lit", "Universal Render Pipeline/Simple Lit" } : new[] { "Standard", "Legacy Shaders/Diffuse" };
        shader = candidates.Select(Shader.Find).FirstOrDefault(candidate => candidate != null && candidate.isSupported);
    }

    internal void Scan()
    {
        foreach (var renderer in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (meshes.ContainsKey(renderer) || !renderer.enabled || !Scenery(renderer) ||
                renderer.GetComponentInParent<Animator>() != null || renderer.GetComponent<MeshFilter>() == null) continue;

            var source = renderer.sharedMaterials;
            if (source.Length == 0 || source.Any(m => m == null || m.shader == null || m.renderQueue >= 2450 ||
                SpecialShader(m.shader.name) || m.IsKeywordEnabled("_ALPHATEST_ON") ||
                (m.HasProperty("_Surface") && m.GetFloat("_Surface") > 0f) ||
                (m.HasProperty("_Mode") && m.GetFloat("_Mode") > 0f))) continue;
            meshes.Add(renderer, new MeshState(renderer, source));
            pending.Enqueue(renderer);
        }
        if (low)
        {
            foreach (var renderer in Object.FindObjectsByType<ParticleSystemRenderer>(FindObjectsSortMode.None))
                if (!particles.ContainsKey(renderer) && Scenery(renderer))
                { particles.Add(renderer, renderer.enabled); renderer.enabled = false; }
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (!lights.ContainsKey(light) && Scenery(light))
                { lights.Add(light, light.enabled); light.enabled = false; }
            foreach (var terrain in Terrain.activeTerrains)
                if (!terrains.ContainsKey(terrain))
                {
                    terrains.Add(terrain, new TerrainState(terrain));
                    terrain.drawTreesAndFoliage = false;
                    terrain.detailObjectDensity = 0f;
                    terrain.heightmapPixelError = 200f;
                }
        }
    }

    internal void Tick()
    {

        for (int i = 0; i < 12 && pending.Count > 0; i++)
        {
            var renderer = pending.Dequeue();
            if (renderer == null) continue;
            var state = meshes[renderer];
            if (!preserveMaterials && shader != null) renderer.sharedMaterials = state.Materials.Select(Convert).ToArray();
            renderer.shadowCastingMode = low ? ShadowCastingMode.Off : ShadowCastingMode.On;
            renderer.receiveShadows = !low;
            if (keyLight != null) keyLight.cullingMask |= 1 << renderer.gameObject.layer;
        }
        if (!low && !preserveMaterials && shader != null && keyLight == null)
        {
            keyObject = new GameObject("Zenith Enhanced Sunlight");
            keyObject.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            keyLight = keyObject.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = new Color(1f, 0.94f, 0.84f);
            keyLight.intensity = 0.65f;
            keyLight.shadows = LightShadows.Soft;
            keyLight.shadowStrength = 0.65f;

            keyLight.cullingMask = 0;
            foreach (var renderer in meshes.Keys)
                if (renderer != null) keyLight.cullingMask |= 1 << renderer.gameObject.layer;
        }
    }

    private Material Convert(Material source)
    {
        if (materials.TryGetValue(source, out var existing)) return existing;
        var material = new Material(shader!) { name = "Zenith Graphics " + source.name };
        materials.Add(source, material);
        Color tint = source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") :
            source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white;
        string textureName = new[] { "_BaseMap", "_MainTex", "_BaseTexture", "_AlbedoTexture" }
            .FirstOrDefault(name => source.HasProperty(name) && source.GetTexture(name) != null)
            ?? source.GetTexturePropertyNames().FirstOrDefault(name =>
                new[] { "base", "main", "albedo", "diffuse" }.Any(word => name.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0)
                && source.GetTexture(name) != null) ?? "_MainTex";
        Texture? texture = source.HasProperty(textureName) ? source.GetTexture(textureName) : null;
        if (low && flat && texture != null) tint *= SampleColor(texture);
        foreach (string property in new[] { "_Color", "_BaseColor" })
            if (material.HasProperty(property)) material.SetColor(property, tint);
        if (!low || !flat)
            foreach (string property in new[] { "_MainTex", "_BaseMap" })
                if (material.HasProperty(property))
                {
                    if (!TryAssignTexture(material, property, texture)) continue;
                    if (source.HasProperty(textureName))
                    {
                        material.SetTextureScale(property, source.GetTextureScale(textureName));
                        material.SetTextureOffset(property, source.GetTextureOffset(textureName));
                    }
                }
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.22f);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.22f);
        if (!low && source.HasProperty("_BumpMap") && source.GetTexture("_BumpMap") != null && material.HasProperty("_BumpMap"))
        {
            if (TryAssignTexture(material, "_BumpMap", source.GetTexture("_BumpMap"))) material.EnableKeyword("_NORMALMAP");
        }
        return material;
    }

    private static Color SampleColor(Texture texture)
    {
        if (texture.dimension != TextureDimension.Tex2D) return Color.white;
        var previous = RenderTexture.active;
        var target = RenderTexture.GetTemporary(4, 4, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Texture2D? sample = null;
        try
        {
            Graphics.Blit(texture, target);
            RenderTexture.active = target;
            sample = new Texture2D(4, 4, TextureFormat.RGB24, false, false);
            sample.ReadPixels(new Rect(0, 0, 4, 4), 0, 0);
            Color sum = Color.black;
            foreach (var pixel in sample.GetPixels()) sum += pixel;
            sum /= 16f; sum.a = 1f;
            return sum;
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            if (sample != null) Object.Destroy(sample);
        }
    }

    internal static bool TextureFits(TextureDimension source, TextureDimension target) =>
        source == target && source is TextureDimension.Tex2D or TextureDimension.Tex2DArray or TextureDimension.Tex3D or TextureDimension.Cube or TextureDimension.CubeArray;

    private static bool TryAssignTexture(Material material, string property, Texture? texture)
    {
        if (texture == null) return true;
        int index = material.shader.FindPropertyIndex(property);
        if (index < 0 || material.shader.GetPropertyType(index) != ShaderPropertyType.Texture ||
            !TextureFits(texture.dimension, material.shader.GetPropertyTextureDimension(index))) return false;
        material.SetTexture(property, texture);
        return true;
    }

    private static bool SpecialShader(string name) => new[] { "Skybox", "UI/", "Text", "Particle", "Water", "Terrain", "Wind" }
        .Any(word => name.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0);

    private static bool Scenery(Component component)
    {
        if (component.gameObject.layer == 5 || component.GetComponentInParent<VRRig>() != null ||
            component.GetComponentInParent<Canvas>() != null || component.GetComponentInParent<Rigidbody>() != null) return false;
        for (var parent = component.transform; parent != null; parent = parent.parent)
            if (parent.name.StartsWith("Zenith", StringComparison.OrdinalIgnoreCase)) return false;
        return true;
    }

    internal void Restore()
    {
        if (keyLight != null) keyLight.enabled = false;
        if (keyObject != null) Object.Destroy(keyObject);
        foreach (var pair in meshes)
            if (pair.Key != null)
            {
                pair.Key.sharedMaterials = pair.Value.Materials;
                pair.Key.shadowCastingMode = pair.Value.Shadows;
                pair.Key.receiveShadows = pair.Value.Receive;
            }
        foreach (var pair in particles) if (pair.Key != null) pair.Key.enabled = pair.Value;
        foreach (var pair in lights) if (pair.Key != null) pair.Key.enabled = pair.Value;
        foreach (var pair in terrains) if (pair.Key != null) pair.Value.Restore(pair.Key);
        foreach (var material in materials.Values) if (material != null) Object.Destroy(material);
        meshes.Clear(); particles.Clear(); lights.Clear(); terrains.Clear(); materials.Clear(); pending.Clear();
    }

    private sealed class MeshState
    {
        internal readonly Material[] Materials;
        internal readonly ShadowCastingMode Shadows;
        internal readonly bool Receive;
        internal MeshState(MeshRenderer renderer, Material[] materials)
        { Materials = materials; Shadows = renderer.shadowCastingMode; Receive = renderer.receiveShadows; }
    }

    private sealed class TerrainState
    {
        private readonly bool trees;
        private readonly float density, error;
        internal TerrainState(Terrain terrain)
        { trees = terrain.drawTreesAndFoliage; density = terrain.detailObjectDensity; error = terrain.heightmapPixelError; }
        internal void Restore(Terrain terrain)
        { terrain.drawTreesAndFoliage = trees; terrain.detailObjectDensity = density; terrain.heightmapPixelError = error; }
    }
}
