// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using System.Reflection;
using Zenith.Libraries;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Zenith.Mods.Visuals;

internal sealed class ShaderAtmosphere
{
    private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private readonly List<ScriptableRendererData> renderers = new();
    private readonly List<ScriptableRendererFeature> features = new();
    private readonly List<object> aoSettings = new();
    private readonly List<ZenithAtmosphereFeature> atmosphereFeatures = new();
    private readonly AmbientMode ambientMode = RenderSettings.ambientMode;
    private readonly Color sky = RenderSettings.ambientSkyColor, equator = RenderSettings.ambientEquatorColor, ground = RenderSettings.ambientGroundColor;
    private readonly float ambientIntensity = RenderSettings.ambientIntensity, reflections = RenderSettings.reflectionIntensity;
    private readonly bool fog = RenderSettings.fog;
    private readonly FogMode fogMode = RenderSettings.fogMode;
    private readonly Color fogColor = RenderSettings.fogColor;
    private readonly float fogDensity = RenderSettings.fogDensity;
    private readonly Light? originalSun = RenderSettings.sun;
    private readonly SunState? sunState;
    private Light? sun;
    private GameObject? sunObject, rayObject;
    private Mesh? rayMesh;
    private Material? rayMaterial;
    private int quality, style;
    private float strength = 1f, nextRays;
    private float rayFactor = 1f;
    private readonly List<Vector3> vertices = new();
    private readonly List<Color> colors = new();
    private readonly List<int> triangles = new();
    internal bool AmbientOcclusion { get; private set; }
    internal bool ScreenEffects => atmosphereFeatures.Count > 0 && atmosphereFeatures.All(feature => feature.Ready);
    internal int ScreenEffectDraws => atmosphereFeatures.Sum(feature => feature.DrawCount);
    internal int RayCount { get; private set; }

    internal ShaderAtmosphere()
    {
        if (originalSun != null) sunState = new SunState(originalSun);
    }

    internal void ConfigureRenderers(UniversalRenderPipelineAsset pipeline)
    {
        var listField = pipeline.GetType().GetField("m_RendererDataList", Fields);
        if (listField?.GetValue(pipeline) is not ScriptableRendererData[] source) return;
        var clones = new ScriptableRendererData[source.Length];
        try
        {
            for (int i = 0; i < source.Length; i++)
            {
                if (source[i] == null) continue;
                var data = Object.Instantiate(source[i]);
                data.name = "Zenith Shader Renderer";
                if (data is UniversalRendererData universal) universal.intermediateTextureMode = IntermediateTextureMode.Always;
                renderers.Add(data); clones[i] = data;
                data.rendererFeatures.Clear();
                ScriptableRendererFeature? ao = null;
                foreach (var feature in source[i].rendererFeatures)
                {
                    if (feature == null) continue;
                    var clone = Object.Instantiate(feature);
                    features.Add(clone);
                    data.rendererFeatures.Add(clone);
                    if (clone.GetType().Name == "ScreenSpaceAmbientOcclusion") ao = clone;
                }
                var aoType = typeof(UniversalRenderPipelineAsset).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion");
                Shader? shader = ao?.GetType().GetField("m_Shader", Fields)?.GetValue(ao) as Shader;
                shader ??= Shader.Find("Hidden/Universal Render Pipeline/ScreenSpaceAmbientOcclusion");
                if (aoType != null && shader != null && shader.isSupported)
                {
                    if (ao == null)
                    {
                        ao = (ScriptableRendererFeature)ScriptableObject.CreateInstance(aoType);
                        features.Add(ao); data.rendererFeatures.Add(ao);
                    }
                    var settingsField = aoType.GetField("m_Settings", Fields);
                    if (settingsField != null)
                    {
                        var settings = Activator.CreateInstance(settingsField.FieldType, true)!;
                        settingsField.SetValue(ao, settings);
                        aoType.GetField("m_Shader", Fields)?.SetValue(ao, shader);
                        aoSettings.Add(settings);
                        ao.SetActive(true);
                        AmbientOcclusion = true;
                    }
                }
                data.SetDirty();
                var screenEffects = ScriptableObject.CreateInstance<ZenithAtmosphereFeature>();
                screenEffects.name = "Zenith Screen Atmosphere";
                screenEffects.Create();
                screenEffects.SetActive(true);
                atmosphereFeatures.Add(screenEffects);
                features.Add(screenEffects);
                data.rendererFeatures.Add(screenEffects);
            }
            listField.SetValue(pipeline, clones);
        }
        catch
        {
            ReleaseRenderers();
            throw;
        }
    }

    internal void Apply(int quality, int style, int strengthIndex, int bloomIndex = 0)
    {
        rayFactor = 1f;
        this.quality = Mathf.Clamp(quality, 0, 2);
        this.style = style;
        strength = Strength(strengthIndex);
        foreach (var feature in atmosphereFeatures) feature.Configure(this.quality, style, strength, bloomIndex == 1 ? 0f : bloomIndex == 2 ? 0.85f : 0.55f);
        foreach (var settings in aoSettings)
        {
            Set(settings, "AOMethod", "InterleavedGradient");
            Set(settings, "Source", "Depth");
            Set(settings, "NormalSamples", quality == 0 ? "Medium" : "High");
            Set(settings, "Samples", quality == 0 ? "Medium" : "High");
            Set(settings, "BlurQuality", "High");
            Set(settings, "Downsample", quality == 0);
            Set(settings, "AfterOpaque", true);
            Set(settings, "Intensity", 1.15f * strength);
            Set(settings, "Radius", 0.65f);
            Set(settings, "DirectLightingStrength", 0.2f);
            Set(settings, "Falloff", 70f);
            Set(settings, "SampleCount", quality == 0 ? 8 : 12);
        }
        RestoreEnvironment();
        if (style == 2)
        {
            if (sunObject != null) sunObject.SetActive(false);
            if (rayObject != null) rayObject.SetActive(false);
            RayCount = 0;
            return;
        }
        bool golden = style == 0;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.36f, 0.46f, 0.64f);
        RenderSettings.ambientEquatorColor = golden ? new Color(0.36f, 0.29f, 0.23f) : new Color(0.31f, 0.35f, 0.4f);
        RenderSettings.ambientGroundColor = new Color(0.12f, 0.15f, 0.21f);
        RenderSettings.ambientIntensity = 0.9f;
        RenderSettings.reflectionIntensity = Mathf.Max(reflections, 0.8f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = golden ? new Color(0.67f, 0.58f, 0.46f) : new Color(0.53f, 0.66f, 0.79f);
        RenderSettings.fogDensity = 0.0045f * strength;
        sun = originalSun != null && originalSun.gameObject.activeInHierarchy ? originalSun : null;
        if (sun == null)
        {
            if (sunObject == null)
            {
                sunObject = new GameObject("Zenith Shader Sun");
                sun = sunObject.AddComponent<Light>();
                sun.type = LightType.Directional;
            }
            else sun = sunObject.GetComponent<Light>();
            sunObject.SetActive(true);
            sun.transform.rotation = Quaternion.Euler(golden ? 28f : 52f, -35f, 0f);
        }
        sun.color = golden ? new Color(1f, 0.83f, 0.61f) : new Color(1f, 0.96f, 0.86f);
        sun.enabled = true;
        sun.intensity = Mathf.Clamp((sunState?.Intensity ?? 0.65f) * (0.85f + strength * 0.15f), 0.3f, 1.1f);
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.8f;
        sun.shadowBias = 0.04f;
        sun.shadowNormalBias = 0.2f;
        RenderSettings.sun = sun;
        BuildRays();
    }

    internal static float Strength(int index) => index switch { 1 => 0.65f, 2 => 1.3f, _ => 1f };

    internal void ApplyPreset(ShaderPreset preset, int quality, float intensity)
    {
        Apply(quality, preset.Atmosphere, 0, 1);
        strength = intensity; rayFactor = preset.SunRays;
        foreach (var feature in atmosphereFeatures) feature.ConfigurePreset(preset, quality, intensity);
        foreach (var settings in aoSettings) Set(settings, "Intensity", preset.ContactShadows * intensity);
        if (preset.Atmosphere != 2)
        {
            RenderSettings.fogColor = new Color(preset.HazeTint[0], preset.HazeTint[1], preset.HazeTint[2]);
            RenderSettings.fogDensity = .012f * preset.Haze * intensity;
            if (sun != null) sun.color = new Color(preset.LightTint[0], preset.LightTint[1], preset.LightTint[2]);
            BuildRays();
        }
    }

    private static void Set(object settings, string name, object value)
    {
        var field = settings.GetType().GetField(name, Fields);
        if (field == null) return;
        field.SetValue(settings, field.FieldType.IsEnum && value is string text ? Enum.Parse(field.FieldType, text) : value);
    }

    internal void Tick()
    {
        if (style == 2 || Time.unscaledTime < nextRays) return;
        nextRays = Time.unscaledTime + 1.5f;
        if (sunObject != null && CreativeTools.Ready)
            sunObject.SetActive(!Physics.Raycast(CreativeTools.Head.position, Vector3.up, 25f,
                GorillaLocomotion.GTPlayer.Instance.locomotionEnabledLayers, QueryTriggerInteraction.Ignore));
        BuildRays();
    }

    private void BuildRays()
    {
        if (rayFactor <= 0f) { if (rayObject != null) rayObject.SetActive(false); RayCount = 0; return; }
        if (!CreativeTools.Ready || sun == null) return;
        if (rayObject == null)
        {
            var shader = new[] { "Sprites/Default", "Legacy Shaders/Particles/Alpha Blended" }
                .Select(Shader.Find).FirstOrDefault(s => s != null && s.isSupported);
            if (shader == null) return;
            rayObject = new GameObject("Zenith Shader Light Shafts");
            rayMesh = new Mesh { name = "Zenith Light Shafts" };
            rayMesh.MarkDynamic();
            rayObject.AddComponent<MeshFilter>().sharedMesh = rayMesh;
            var renderer = rayObject.AddComponent<MeshRenderer>();
            rayMaterial = new Material(shader) { name = "Zenith Atmospheric Light", renderQueue = 3000 };
            renderer.sharedMaterial = rayMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            rayObject.layer = 2;
        }
        rayObject.SetActive(true);
        vertices.Clear(); colors.Clear(); triangles.Clear(); RayCount = 0;
        Vector3 center = CreativeTools.Position;
        center.x = Mathf.Round(center.x / 8f) * 8f;
        center.z = Mathf.Round(center.z / 8f) * 8f;
        Vector3 direction = sun.transform.forward;
        Vector3 right = Vector3.Cross(direction, Vector3.up).normalized;
        if (right.sqrMagnitude < 0.01f) right = Vector3.right;
        Vector3 cross = Vector3.Cross(direction, right).normalized;
        int count = new[] { 10, 16, 24 }[quality];
        for (int i = 0; i < count; i++)
        {
            float angle = i * 2.399963f;
            float radius = 3f + Mathf.Sqrt((i + 1f) / count) * 19f;
            Vector3 target = center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            Vector3 start = target - direction * 28f;
            if (!Physics.Raycast(start, direction, out var hit, 42f,
                GorillaLocomotion.GTPlayer.Instance.locomotionEnabledLayers, QueryTriggerInteraction.Ignore) || hit.distance < 5f) continue;
            Vector3 end = hit.point - direction * 0.08f;
            AddSheet(start, end, right, 0.75f + (i % 3) * 0.25f);
            AddSheet(start, end, cross, 0.75f + (i % 3) * 0.25f);
            RayCount++;
        }
        rayMesh!.Clear(); rayMesh.SetVertices(vertices); rayMesh.SetColors(colors); rayMesh.SetTriangles(triangles, 0);
        rayMesh.RecalculateBounds();
    }

    private void AddSheet(Vector3 start, Vector3 end, Vector3 right, float width)
    {
        int offset = vertices.Count;
        for (int y = 0; y < 4; y++)
        for (int x = 0; x < 3; x++)
        {
            float t = y / 3f;
            vertices.Add(Vector3.Lerp(start, end, t) + right * ((x - 1) * width * Mathf.Lerp(1.3f, 0.65f, t)));
            Color color = style == 0 ? new Color(1f, 0.83f, 0.57f) : new Color(0.89f, 0.94f, 1f);
            color.a = x == 1 && y is 1 or 2 ? Mathf.Min(.1f, 0.04f * strength * rayFactor) : 0f;
            colors.Add(color);
        }
        for (int y = 0; y < 3; y++)
        for (int x = 0; x < 2; x++)
        {
            int a = offset + y * 3 + x;
            triangles.AddRange(new[] { a, a + 3, a + 1, a + 1, a + 3, a + 4 });
        }
    }

    private void RestoreEnvironment()
    {
        sunState?.Restore(originalSun);
        RenderSettings.sun = originalSun;
        RenderSettings.ambientMode = ambientMode;
        RenderSettings.ambientSkyColor = sky; RenderSettings.ambientEquatorColor = equator; RenderSettings.ambientGroundColor = ground;
        RenderSettings.ambientIntensity = ambientIntensity; RenderSettings.reflectionIntensity = reflections;
        RenderSettings.fog = fog; RenderSettings.fogMode = fogMode; RenderSettings.fogColor = fogColor; RenderSettings.fogDensity = fogDensity;
    }

    private void ReleaseRenderers()
    {
        foreach (var feature in features) if (feature != null) Object.Destroy(feature);
        foreach (var renderer in renderers) if (renderer != null) Object.Destroy(renderer);
        features.Clear(); renderers.Clear(); aoSettings.Clear(); AmbientOcclusion = false;
        atmosphereFeatures.Clear();
    }

    internal void Restore()
    {
        RestoreEnvironment();
        if (sunObject != null) { sunObject.SetActive(false); Object.Destroy(sunObject); }
        if (rayObject != null) { rayObject.SetActive(false); Object.Destroy(rayObject); }
        if (rayMesh != null) Object.Destroy(rayMesh);
        if (rayMaterial != null) Object.Destroy(rayMaterial);
        ReleaseRenderers();
    }

    private sealed class SunState
    {
        internal readonly float Intensity;
        private readonly Color color;
        private readonly bool enabled;
        private readonly LightShadows shadows;
        private readonly float strength, bias, normalBias;
        internal SunState(Light light)
        { Intensity = light.intensity; color = light.color; enabled = light.enabled; shadows = light.shadows; strength = light.shadowStrength; bias = light.shadowBias; normalBias = light.shadowNormalBias; }
        internal void Restore(Light? light)
        {
            if (light == null) return;
            light.intensity = Intensity; light.color = color; light.enabled = enabled; light.shadows = shadows;
            light.shadowStrength = strength; light.shadowBias = bias; light.shadowNormalBias = normalBias;
        }
    }
}
