// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;
using ShadowQuality = UnityEngine.ShadowQuality;
using ShadowResolution = UnityEngine.ShadowResolution;

namespace Zenith.Mods.Visuals;

internal sealed class GraphicsModes : BetaFeature
{


    private static readonly System.Reflection.FieldInfo?[] ShadowFields = new[]
    {
        "m_MainLightShadowsSupported", "m_AdditionalLightShadowsSupported", "m_SoftShadowsSupported"
    }.Select(name => typeof(UniversalRenderPipelineAsset).GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)).ToArray();
    private static GraphicsModes? active;
    private static readonly System.Reflection.PropertyInfo? VolumeUpdateProperty = typeof(UniversalAdditionalCameraData).GetProperty("volumeFrameworkUpdateMode",
        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
    private QualitySnapshot? original;
    private RenderPipelineAsset? previousPipeline;
    private UniversalRenderPipelineAsset? pipeline;
    private VolumeProfile? profile;
    private Volume? volume;
    private SceneGraphics? scenery;
    private ShaderAtmosphere? atmosphere;
    private readonly Dictionary<Camera, CameraSnapshot> cameras = new();
    private float nextScan;
    private bool Low => Mode == "Very Low Quality";
    private bool Selector => Mode == "Shader Effects";
    protected override bool RequiresTracking => false;
    private static int Index(string name) => ButtonManager.GetButton(name)?.OptionIndex ?? 0;

    [MenuButton("Shader Effects", ButtonType.Toggle, Category = "Visual", Order = 720, RememberState = false, runOption = RunOption.Once,
        Description = "Apply the selected Shader Selector preset. Starts on Original Graphics.")]
    public static void EnableShader()
    {
        if (ShaderSelector.Current == null) { CreativeTools.Notice("Choose a preset in Shader Selector first."); ButtonManager.SetEnabled("Shader Effects", false); return; }
        Enable<GraphicsModes>("Shader Effects");
    }
    [MenuDisable("Shader Effects")]
    public static void DisableShader() => Disable("Shader Effects");
    internal static void RefreshSelector(bool quality)
    {
        if (active?.Selector != true) return;
        if (quality) active.Apply();
        else if (ShaderSelector.Current != null) active.atmosphere?.ApplyPreset(ShaderSelector.Current, ShaderSelector.Quality, ShaderSelector.Strength);
    }

    [MenuButton("Enhanced Graphics", ButtonType.Toggle, Category = "Visual", Order = 721, RememberState = false, runOption = RunOption.Once,
        Description = "Minecraft shader-inspired contact shadows, soft sunlight, shadow-aware light shafts, distance haze and cinematic grading. Keeps original scenery textures.")]
    public static void EnableEnhanced() => Enable<GraphicsModes>("Enhanced Graphics");
    [MenuDisable("Enhanced Graphics")]
    public static void DisableEnhanced() => Disable("Enhanced Graphics");

    [MenuButton("Very Low Quality", ButtonType.Toggle, Category = "Visual", Order = 722, RememberState = false, runOption = RunOption.Once,
        Description = "Simplify scenery materials, hide scenery particles and terrain foliage, and reduce textures, shadows, model detail and URP resolution. Restores previous settings when disabled.")]
    public static void EnableLow() => Enable<GraphicsModes>("Very Low Quality");
    [MenuDisable("Very Low Quality")]
    public static void DisableLow() => Disable("Very Low Quality");

    [MenuButton("Ultra Low Quality", ButtonType.Toggle, Category = "Visual", Order = 728, RememberState = false, runOption = RunOption.Once,
        Description = "The previous Enhanced Graphics look: simplified lit scenery, warm sunlight and stronger URP grading. Uses solid colors for unsupported texture arrays.")]
    public static void EnableUltraLow() => Enable<GraphicsModes>("Ultra Low Quality");
    [MenuDisable("Ultra Low Quality")]
    public static void DisableUltraLow() => Disable("Ultra Low Quality");

    [MenuButton("Enhanced Graphics Quality", ButtonType.Option, Category = "Settings", ForMods = new[] { "Enhanced Graphics", "Ultra Low Quality" }, Order = 723,
        Options = new[] { "Balanced", "High", "Ultra" }, Notify = false, Description = "Increase shadow distance, texture filtering and URP render scale. Ultra costs the most GPU time.")]
    public static void SetQuality() => active?.Apply();

    [MenuButton("Graphics Bloom", ButtonType.Option, Category = "Settings", ForMods = new[] { "Enhanced Graphics", "Ultra Low Quality" }, Order = 724,
        Options = new[] { "Subtle", "Off", "Soft" }, Notify = false, Description = "Choose bloom strength for Enhanced Graphics and Ultra Low Quality on URP.")]
    public static void SetBloom() => active?.Apply();

    [MenuButton("Low Quality Render Scale", ButtonType.Option, Category = "Settings", ForMods = new[] { "Very Low Quality" }, Order = 725,
        Options = new[] { "75%", "50%", "100%" }, Notify = false, Description = "Internal URP render resolution. Lower values trade sharpness for performance without changing VR tracking or window size.")]
    public static void SetScale() => active?.Apply();

    [MenuButton("Low Quality Style", ButtonType.Option, Category = "Settings", ForMods = new[] { "Very Low Quality" }, Order = 727,
        Options = new[] { "Flat Colors", "Textured" }, Notify = false, Description = "Flat Colors replaces opaque static scenery textures with sampled solid colors. Textured keeps textures with simple unlit shading.")]
    public static void SetStyle() => active?.Apply();

    [MenuButton("Shader Atmosphere", ButtonType.Option, Category = "Settings", ForMods = new[] { "Enhanced Graphics" }, Order = 729,
        Options = new[] { "Golden Hour", "Daylight", "Off" }, Notify = false, Description = "Choose warm sunset lighting or cool daylight. Off disables the added sunlight, haze and shafts while keeping grading and supported contact shadows.")]
    public static void SetAtmosphere() => active?.Apply();

    [MenuButton("Shader Strength", ButtonType.Option, Category = "Settings", ForMods = new[] { "Enhanced Graphics", "Shader Effects" }, Order = 730,
        Options = new[] { "Balanced", "Soft", "Dramatic" }, Notify = false, Description = "Adjust contact-shadow intensity, atmospheric haze and light-shaft strength.")]
    public static void SetShaderStrength() { if (active?.Selector == true) RefreshSelector(false); else active?.Apply(); }

    [MenuButton("Graphics Info", ButtonType.Press, Category = "Visual", Order = 726, Notify = false,
        Description = "Show the current graphics mode, rendering pipeline and frame time.")]
    public static void Info()
    {
        string renderer = GraphicsSettings.currentRenderPipeline?.GetType().Name ?? "Built-in";
        CreativeTools.Notice($"Graphics: {active?.Mode ?? "Original"} | {renderer} | {Time.smoothDeltaTime * 1000f:F1}ms | Screen-effect draws: {active?.atmosphere?.ScreenEffectDraws ?? 0} | Scenery: {active?.scenery?.MeshCount ?? 0} | Light shafts: {active?.atmosphere?.RayCount ?? 0}");
    }

    protected override void Setup()
    {
        original = new QualitySnapshot();
        previousPipeline = QualitySettings.renderPipeline;
        active = this;
        if (Mode == "Enhanced Graphics" || Selector) atmosphere = new ShaderAtmosphere();
        if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset source)
        {

            pipeline = Object.Instantiate(source);
            pipeline.name = "Zenith " + Mode;
            atmosphere?.ConfigureRenderers(pipeline);
            QualitySettings.renderPipeline = pipeline;
            if (!Low)
            {
                var obj = new GameObject("Zenith Graphics Volume");
                obj.transform.SetParent(transform, false);
                Objects.Add(obj);
                volume = obj.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.priority = 10000f;
                volume.weight = 1f;
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                volume.sharedProfile = profile;
                profile.Add<Bloom>();
                profile.Add<ColorAdjustments>();
                profile.Add<Tonemapping>();
                if (Mode == "Enhanced Graphics") profile.Add<SplitToning>();
            }
        }
        Apply();
        ScanCameras();
        Debug.Log($"[Zenith Graphics] Started {Mode}; pipeline={GraphicsSettings.currentRenderPipeline?.GetType().Name ?? "Built-in"}; cameras={cameras.Count}; AO={atmosphere?.AmbientOcclusion == true}");
    }

    private void Apply()
    {
        if (original == null) return;
        int quality = Selector ? ShaderSelector.Quality : Mathf.Clamp(Index("Enhanced Graphics Quality"), 0, 2);
        original.Restore();
        QualitySettings.globalTextureMipmapLimit = Low ? Mathf.Max(original.Textures, 3) : 0;
        QualitySettings.antiAliasing = Low ? 0 : UnityEngine.XR.XRSettings.enabled ? QualitySettings.antiAliasing : 4;
        QualitySettings.pixelLightCount = Low ? 0 : new[] { 2, 4, 8 }[quality];
        QualitySettings.maximumLODLevel = Low ? Mathf.Max(original.MaxLod, 1) : 0;
        QualitySettings.lodBias = Low ? Mathf.Min(original.LodBias, 0.2f) : new[] { 1.5f, 2f, 2.5f }[quality];
        QualitySettings.shadows = Low ? ShadowQuality.Disable : ShadowQuality.All;
        QualitySettings.shadowDistance = Low ? 0f : new[] { 35f, 55f, 75f }[quality];
        QualitySettings.shadowResolution = quality == 2 ? ShadowResolution.VeryHigh : ShadowResolution.High;
        QualitySettings.shadowCascades = Low ? 0 : 2;
        QualitySettings.softParticles = !Low;
        QualitySettings.realtimeReflectionProbes = !Low;
        QualitySettings.anisotropicFiltering = Low ? AnisotropicFiltering.Disable : AnisotropicFiltering.ForceEnable;
        if (pipeline != null)
        {
            if (!UnityEngine.XR.XRSettings.enabled) pipeline.renderScale = Low ? LowScale(Index("Low Quality Render Scale")) : new[] { 1f, 1.1f, 1.2f }[quality];
            if (!UnityEngine.XR.XRSettings.enabled) pipeline.msaaSampleCount = Low ? 1 : 4;
            if (!UnityEngine.XR.XRSettings.enabled) pipeline.supportsHDR = !Low;
            pipeline.shadowDistance = QualitySettings.shadowDistance;
            foreach (var field in ShadowFields) field?.SetValue(pipeline, !Low);
            pipeline.shadowCascadeCount = Low ? 1 : 2;
        }
        if (profile != null)
        {
            int bloom = Index("Graphics Bloom");
            if (profile.TryGet<Bloom>(out var glow))
            {
                glow.active = bloom != 1;
                glow.intensity.Override(Mode == "Enhanced Graphics" ? bloom == 2 ? 0.5f : 0.28f : bloom == 2 ? 0.85f : 0.45f);
                glow.threshold.Override(Mode == "Enhanced Graphics" ? 1.15f : 0.9f);
                glow.scatter.Override(Mode == "Enhanced Graphics" ? 0.6f : 0.55f);
            }
            if (profile.TryGet<ColorAdjustments>(out var color))
            {
                bool enhanced = Mode == "Enhanced Graphics";
                color.contrast.Override(enhanced ? 14f : 18f);
                color.saturation.Override(enhanced ? 10f : 12f);
                color.postExposure.Override(enhanced ? -0.05f : 0.15f);
                if (enhanced) color.colorFilter.Override(new Color(1f, 0.98f, 0.95f));
            }
            if (profile.TryGet<Tonemapping>(out var tone)) tone.mode.Override(Mode == "Enhanced Graphics" ? TonemappingMode.ACES : TonemappingMode.Neutral);
            if (profile.TryGet<SplitToning>(out var split))
            {
                split.shadows.Override(new Color(0.46f, 0.49f, 0.55f));
                split.highlights.Override(new Color(0.55f, 0.51f, 0.46f));
                split.balance.Override(5f);
            }
        }
        if (Selector && ShaderSelector.Current != null) atmosphere?.ApplyPreset(ShaderSelector.Current, quality, ShaderSelector.Strength);
        else atmosphere?.Apply(quality, Index("Shader Atmosphere"), Index("Shader Strength"), Index("Graphics Bloom"));
        if (volume != null) volume.enabled = atmosphere?.ScreenEffects != true;
        scenery?.Restore();
        scenery = new SceneGraphics(Low, Index("Low Quality Style") == 0, pipeline != null, Mode == "Enhanced Graphics" || Selector);
        scenery.Scan();
        if (!scenery.MaterialSupport) CreativeTools.Notice("Surface shader unavailable. Graphics quality settings still apply.");
        foreach (var pair in cameras)
            if (pair.Key != null) ConfigureCamera(pair.Key, pair.Value);
    }

    internal static float LowScale(int index) => index switch { 1 => 0.5f, 2 => 1f, _ => 0.75f };

    protected override void Tick()
    {
        scenery?.Tick();
        atmosphere?.Tick();
        if (Time.unscaledTime < nextScan) return;
        nextScan = Time.unscaledTime + 2f;
        ScanCameras();
        scenery?.Scan();
    }

    private void ScanCameras()
    {
        foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
        {
            if (camera.cameraType != CameraType.Game || !camera.isActiveAndEnabled) continue;
            if (camera.name.StartsWith("Zenith", StringComparison.Ordinal)) continue;
            if (cameras.ContainsKey(camera)) continue;
            camera.TryGetComponent<UniversalAdditionalCameraData>(out var data);

            if (data != null && data.renderType == CameraRenderType.Overlay) continue;
            bool addedData = pipeline != null && data == null;
            if (addedData) data = camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
            var snapshot = new CameraSnapshot(camera, data, addedData);
            cameras.Add(camera, snapshot);
            ConfigureCamera(camera, snapshot);
            Debug.Log($"[Zenith Graphics] Camera={camera.name}; target={camera.targetTexture?.name ?? "screen"}; stereo={camera.stereoEnabled}; post={data?.renderPostProcessing}; mask={camera.cullingMask}");
        }
        foreach (var camera in cameras.Keys.Where(c => c == null).ToArray()) cameras.Remove(camera);
    }

    private void ConfigureCamera(Camera camera, CameraSnapshot snapshot)
    {
        if (!camera.stereoEnabled) { camera.allowHDR = !Low; camera.allowMSAA = !Low; }
        if (pipeline == null || snapshot.Data == null) return;
        snapshot.Data.renderPostProcessing = !Low;
        if (!Low) snapshot.Data.requiresDepthOption = CameraOverrideOption.On;
        if (!Low) VolumeUpdateProperty?.SetValue(snapshot.Data, VolumeFrameworkUpdateMode.EveryFrame);
        if (!Low) snapshot.Data.volumeLayerMask = snapshot.Mask | 1;
    }

    protected override void Cleanup()
    {
        if (active == this) active = null;
        if (volume != null) volume.enabled = false;
        scenery?.Restore();
        scenery = null;
        foreach (var pair in cameras) if (pair.Key != null) pair.Value.Restore(pair.Key);
        cameras.Clear();
        if (pipeline != null && QualitySettings.renderPipeline == pipeline) QualitySettings.renderPipeline = previousPipeline;
        atmosphere?.Restore();
        atmosphere = null;
        original?.Restore();
        original = null;
        if (pipeline != null) Object.Destroy(pipeline);
        if (profile != null)
        {
            foreach (var component in profile.components) if (component != null) Object.Destroy(component);
            Object.Destroy(profile);
        }
    }

    private sealed class CameraSnapshot
    {
        internal readonly UniversalAdditionalCameraData? Data;
        internal readonly LayerMask Mask;
        private readonly bool hdr, msaa, post;
        private readonly bool addedData;
        private readonly CameraOverrideOption depth;
        private readonly VolumeFrameworkUpdateMode volumeUpdate;
        internal CameraSnapshot(Camera camera, UniversalAdditionalCameraData? data, bool addedData)
        {
            hdr = camera.allowHDR; msaa = camera.allowMSAA; Data = data; this.addedData = addedData;
            if (data != null) { post = data.renderPostProcessing; Mask = data.volumeLayerMask; depth = data.requiresDepthOption; volumeUpdate = (VolumeFrameworkUpdateMode)(VolumeUpdateProperty?.GetValue(data) ?? VolumeFrameworkUpdateMode.UsePipelineSettings); }
        }
        internal void Restore(Camera camera)
        {
            camera.allowHDR = hdr; camera.allowMSAA = msaa;
            if (Data != null)
            {
                Data.renderPostProcessing = post; Data.volumeLayerMask = Mask; Data.requiresDepthOption = depth;
                VolumeUpdateProperty?.SetValue(Data, volumeUpdate);
                if (addedData) Object.Destroy(Data);
            }
        }
    }

    private sealed class QualitySnapshot
    {
        internal readonly int Textures = QualitySettings.globalTextureMipmapLimit, MaxLod = QualitySettings.maximumLODLevel;
        internal readonly float LodBias = QualitySettings.lodBias;
        private readonly int aa = QualitySettings.antiAliasing, lights = QualitySettings.pixelLightCount, cascades = QualitySettings.shadowCascades;
        private readonly float distance = QualitySettings.shadowDistance;
        private readonly bool particles = QualitySettings.softParticles, probes = QualitySettings.realtimeReflectionProbes;
        private readonly ShadowQuality shadows = QualitySettings.shadows;
        private readonly ShadowResolution resolution = QualitySettings.shadowResolution;
        private readonly AnisotropicFiltering filtering = QualitySettings.anisotropicFiltering;
        internal void Restore()
        {
            QualitySettings.globalTextureMipmapLimit = Textures; QualitySettings.maximumLODLevel = MaxLod;
            QualitySettings.lodBias = LodBias; QualitySettings.antiAliasing = aa; QualitySettings.pixelLightCount = lights;
            QualitySettings.shadowDistance = distance; QualitySettings.shadowCascades = cascades;
            QualitySettings.shadows = shadows; QualitySettings.shadowResolution = resolution;
            QualitySettings.softParticles = particles; QualitySettings.realtimeReflectionProbes = probes;
            QualitySettings.anisotropicFiltering = filtering;
        }
    }
}
