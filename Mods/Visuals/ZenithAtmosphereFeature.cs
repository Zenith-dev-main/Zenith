// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;
using UnityEngine.Experimental.Rendering;
using Object = UnityEngine.Object;

namespace Zenith.Mods.Visuals;

internal sealed class ZenithAtmosphereFeature : ScriptableRendererFeature
{
    private AtmospherePass? pass;
    private static Shader? shader;
    internal static int DebugView = 0;
    private int quality, style;
    private float strength = 1f, bloom = 0.55f;
    private ShaderPreset? preset;
    internal bool Ready => pass != null;
    internal int DrawCount => pass?.DrawCount ?? 0;

    public override void Create()
    {
        pass?.Dispose();
        if (shader == null)
        {
            using var stream = typeof(ZenithAtmosphereFeature).Assembly.GetManifestResourceStream("Zenith.Graphics.Atmosphere");
            if (stream == null) throw new InvalidOperationException("The Zenith atmosphere shader bundle is missing.");
            using var memory = new MemoryStream();
            stream.CopyTo(memory);
            var bundle = AssetBundle.LoadFromMemory(memory.ToArray());
            if (bundle == null) throw new InvalidOperationException("The atmosphere shader bundle could not be loaded. Rebuild it with Unity " + Application.unityVersion + ".");
            try { shader = bundle.LoadAsset<Shader>("Assets/ZenithAtmosphere.shader"); }
            finally { bundle.Unload(false); }
            if (shader == null || !shader.isSupported) throw new InvalidOperationException("The atmosphere shader is unsupported by this graphics device.");
        }
        pass = new AtmospherePass(shader);
    }

    internal void Configure(int quality, int style, float strength, float bloom)
    { preset = null; this.quality = quality; this.style = style; this.strength = strength; this.bloom = bloom; }
    internal void ConfigurePreset(ShaderPreset preset, int quality, float strength)
    { this.preset = preset; this.quality = quality; style = preset.Atmosphere; this.strength = strength; bloom = preset.Bloom * strength; }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (pass == null || renderingData.cameraData.cameraType != CameraType.Game || renderingData.cameraData.renderType == CameraRenderType.Overlay) return;
        var camera = renderingData.cameraData.camera;
        if (camera.name.StartsWith("Zenith", StringComparison.Ordinal)) return;
        pass.Configure(quality, style, strength, bloom, camera, preset);
        renderer.EnqueuePass(pass);
    }

    protected override void Dispose(bool disposing)
    { pass?.Dispose(); pass = null; }

    private sealed class AtmospherePass : ScriptableRenderPass
    {
        private readonly Material extract, horizontal, vertical, copy2D, copyArray;
        private readonly Material[] composites;
        private RTHandle? bloomA, bloomB, output;
        private int width, height;
        private bool warnedBackBuffer;
        private bool warnedXrLayout;
        private bool loggedLayout;
        private int compositePass = 2;
        internal int DrawCount { get; private set; }
        private static readonly int BloomTexture = Shader.PropertyToID("_ZenithBloomTexture");
        private static readonly int DepthTexture = Shader.PropertyToID("_ZenithDepthTexture");
        internal static int ViewCount(TextureDimension dimension, int slices) => dimension == TextureDimension.Tex2DArray ? Mathf.Clamp(slices, 1, 4) : 1;

        internal AtmospherePass(Shader shader)
        {
            extract = CoreUtils.CreateEngineMaterial(shader);
            horizontal = CoreUtils.CreateEngineMaterial(shader);
            vertical = CoreUtils.CreateEngineMaterial(shader);
            copy2D = CoreUtils.CreateEngineMaterial(shader);
            copyArray = CoreUtils.CreateEngineMaterial(shader);
            composites = Enumerable.Range(0, 4).Select(_ => CoreUtils.CreateEngineMaterial(shader)).ToArray();
            horizontal.SetVector("_ZenithBlurAxis", new Vector4(1, 0, 0, 0));
            vertical.SetVector("_ZenithBlurAxis", new Vector4(0, 1, 0, 0));
            renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
            ConfigureInput(ScriptableRenderPassInput.Color | ScriptableRenderPassInput.Depth);
        }

        internal void Configure(int quality, int style, float strength, float bloom, Camera camera, ShaderPreset? preset)
        {
            Shader target = preset?.CustomShader != null ? preset.CustomShader : extract.shader;
            compositePass = preset?.CustomShader != null ? 0 : 2;
            if (composites[0].shader != target)
                for (int i = 0; i < composites.Length; i++) { CoreUtils.Destroy(composites[i]); composites[i] = CoreUtils.CreateEngineMaterial(target); }
            Vector3 direction = RenderSettings.sun != null ? -RenderSettings.sun.transform.forward : new Vector3(0.4f, 0.7f, 0.3f).normalized;
            for (int i = 0; i < composites.Length; i++)
            {
                var composite = composites[i];
                composite.SetFloat("_ZenithStrength", strength);
                composite.SetFloat("_ZenithBloom", bloom);
                composite.SetFloat("_ZenithStyle", style);
                composite.SetFloat("_ZenithSamples", quality == 0 ? 8 : quality == 1 ? 12 : 16);
                composite.SetFloat("_ZenithDebug", DebugView);
                composite.SetFloat("_ZenithLinearColor", QualitySettings.activeColorSpace == ColorSpace.Linear ? 1f : 0f);
                composite.SetFloat("_ZenithPresetEnabled", preset != null ? 1 : 0);
                if (preset != null) SetPreset(composite, preset, strength, !camera.stereoEnabled || ShaderSelector.VrEffects);
                var eye = !camera.stereoEnabled ? Camera.MonoOrStereoscopicEye.Mono : i % 2 == 0 ? Camera.MonoOrStereoscopicEye.Left : Camera.MonoOrStereoscopicEye.Right;
                Vector3 sun = camera.WorldToViewportPoint(camera.transform.position + direction * 1000f, eye);
                composite.SetVector("_ZenithSunPosition", new Vector4(sun.x, sun.y, sun.z, 0));
                if (preset?.ArtStyle == 19)
                {
                    Matrix4x4 projection = camera.stereoEnabled ? camera.GetStereoProjectionMatrix((Camera.StereoscopicEye)(i % 2)) : camera.projectionMatrix;
                    Matrix4x4 view = camera.stereoEnabled ? camera.GetStereoViewMatrix((Camera.StereoscopicEye)(i % 2)) : camera.worldToCameraMatrix;
                    composite.SetMatrix("_ZenithInverseViewProjection", (GL.GetGPUProjectionMatrix(projection, true) * view).inverse);
                }
            }
        }

        internal static void SetPreset(Material material, ShaderPreset preset, float strength, bool stylized)
        {
            material.SetVector("_ZenithPresetTone", new Vector4(preset.Exposure, preset.Contrast, preset.Saturation, strength));
            material.SetVector("_ZenithPresetFX", new Vector4(preset.Outlines, preset.CelSteps, preset.Metallic, preset.Vignette));
            material.SetVector("_ZenithPresetRetro", stylized ? new Vector4(preset.Chromatic, preset.Grain, preset.Scanlines, preset.PixelSize) : Vector4.zero);
            material.SetVector("_ZenithPresetAtmosphere", new Vector4(preset.ContactShadows, preset.Haze, preset.SunRays, preset.Palette));
            material.SetVector("_ZenithPresetSpecial", new Vector4(preset.Heatmap, preset.Blueprint, preset.NightVision, 0));
            material.SetVector("_ZenithPresetArt", new Vector4(preset.ArtStyle, preset.ArtStrength, preset.PatternScale, stylized ? 1 : 0));
            material.SetFloat("_ZenithArtMotion", stylized ? preset.AnimationSpeed : 0);
            material.SetVector("_ZenithShadowTint", ShaderPreset.Color(preset.ShadowTint));
            material.SetVector("_ZenithLightTint", ShaderPreset.Color(preset.LightTint));
            material.SetVector("_ZenithHazeTint", ShaderPreset.Color(preset.HazeTint));
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            var resources = frameData.Get<UniversalResourceData>();
            if (resources.isActiveTargetBackBuffer)
            {
                if (!warnedBackBuffer) Debug.LogWarning("[Zenith Graphics] The renderer did not provide an intermediate color texture; the screen effects cannot draw.");
                warnedBackBuffer = true;
                return;
            }
            var source = resources.activeColorTexture;
            var desc = renderGraph.GetTextureDesc(source);
            var cameraData = frameData.Get<UniversalCameraData>();
            if (!loggedLayout)
            {
                Debug.Log($"[Zenith Graphics] Color={desc.dimension} {desc.width}x{desc.height} slices={desc.slices} MSAA={(int)desc.msaaSamples} bindMS={desc.bindTextureMS}; XR={cameraData.xr.enabled} singlePass={cameraData.xr.singlePassEnabled}");
                loggedLayout = true;
            }
            if (cameraData.xr.enabled && cameraData.xr.singlePassEnabled && desc.dimension != TextureDimension.Tex2DArray ||
                desc.dimension == TextureDimension.Tex2DArray && desc.slices > composites.Length ||
                desc.bindTextureMS && (int)desc.msaaSamples > 1)
            {
                if (!warnedXrLayout) Debug.LogWarning("[Zenith Graphics] Unsupported XR texture layout; screen effects skipped to preserve the headset view.");
                warnedXrLayout = true;
                return;
            }
            int views = ViewCount(desc.dimension, desc.slices);
            TextureHandle depth = resources.cameraDepthTexture;
            if (depth.IsValid())
            {
                var depthInfo = renderGraph.GetTextureDesc(depth);
                if (depthInfo.bindTextureMS && (int)depthInfo.msaaSamples > 1 || depthInfo.dimension == TextureDimension.Tex2DArray && depthInfo.slices < views) depth = default;
            }
            if (desc.dimension == TextureDimension.Tex2DArray)
            {
                var packedDesc = desc;
                packedDesc.msaaSamples = MSAASamples.None; packedDesc.depthBufferBits = DepthBits.None;
                packedDesc.bindTextureMS = false; packedDesc.memoryless = RenderTextureMemoryless.None;
                packedDesc.clearBuffer = true; packedDesc.clearColor = Color.clear; packedDesc.name = "Zenith Stereo Output";
                var packed = renderGraph.CreateTexture(packedDesc);
                for (int eye = 0; eye < views; eye++)
                {
                    var eyeDesc = new TextureDesc(desc.width, desc.height)
                    {
                        colorFormat = desc.colorFormat, dimension = TextureDimension.Tex2D, slices = 1,
                        msaaSamples = MSAASamples.None, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
                    };
                    eyeDesc.name = "Zenith Eye Color " + eye;
                    var eyeColor = renderGraph.CreateTexture(eyeDesc);
                    DrawPass(renderGraph, source, eyeColor, copyArray, 4, cameraData.xr, "Zenith Extract Eye " + eye, eye, 0, true);
                    TextureHandle eyeDepth = default;
                    if (depth.IsValid())
                    {
                        var depthDesc = eyeDesc;
                        depthDesc.colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R32_SFloat;
                        depthDesc.name = "Zenith Eye Depth " + eye;
                        eyeDepth = renderGraph.CreateTexture(depthDesc);
                        var originalDepth = renderGraph.GetTextureDesc(depth);
                        int depthSlice = originalDepth.dimension == TextureDimension.Tex2DArray ? eye : 0;
                        bool arrayDepth = originalDepth.dimension == TextureDimension.Tex2DArray;
                        DrawPass(renderGraph, depth, eyeDepth, arrayDepth ? copyArray : copy2D, arrayDepth ? 4 : 3, cameraData.xr, "Zenith Extract Eye Depth " + eye, depthSlice, 0, arrayDepth);
                    }
                    var eyeResult = RenderEye(renderGraph, eyeColor, eyeDepth, eyeDesc, composites[eye], cameraData.xr);
                    DrawPass(renderGraph, eyeResult, packed, copy2D, 3, cameraData.xr, "Zenith Restore Eye " + eye, 0, eye);
                }
                resources.cameraColor = packed;
                return;
            }
            int monoEye = cameraData.xr.enabled && !cameraData.xr.singlePassEnabled ? Mathf.Clamp(cameraData.xr.multipassId, 0, 1) : 0;
            resources.cameraColor = RenderEye(renderGraph, source, depth, desc, composites[monoEye], cameraData.xr);
        }

        private TextureHandle RenderEye(RenderGraph renderGraph, TextureHandle source, TextureHandle depth, TextureDesc desc, Material composite, XRPass xr)
        {
            SetTexelSizes(desc.width, desc.height);
            composite.SetFloat("_ZenithUseDepth", depth.IsValid() ? 1f : 0f);
            desc.msaaSamples = MSAASamples.None;
            desc.bindTextureMS = false; desc.memoryless = RenderTextureMemoryless.None;
            desc.depthBufferBits = DepthBits.None;
            desc.clearBuffer = false;
            desc.name = "Zenith Atmosphere Output";
            var destination = renderGraph.CreateTexture(desc);
            desc.width = Mathf.Max(1, desc.width / 4); desc.height = Mathf.Max(1, desc.height / 4);
            desc.name = "Zenith Bloom A";
            var lowA = renderGraph.CreateTexture(desc);
            desc.name = "Zenith Bloom B";
            var lowB = renderGraph.CreateTexture(desc);
            DrawPass(renderGraph, source, lowA, extract, 0, xr, "Zenith Bloom Extract");
            DrawPass(renderGraph, lowA, lowB, horizontal, 1, xr, "Zenith Bloom Horizontal");
            DrawPass(renderGraph, lowB, lowA, vertical, 1, xr, "Zenith Bloom Vertical");
            DrawPass(renderGraph, source, destination, composite, compositePass, xr, "Zenith Atmosphere Composite", bloom: lowA, depth: depth, count: this);
            return destination;
        }

        private static void DrawPass(RenderGraph graph, TextureHandle source, TextureHandle destination, Material material, int pass, XRPass xr, string name,
            int sourceSlice = 0, int destinationSlice = 0, bool arraySource = false, TextureHandle bloom = default, TextureHandle depth = default, AtmospherePass? count = null)
        {
            var target = graph.GetTextureDesc(destination);
            var input = graph.GetTextureDesc(source);
            using (var builder = graph.AddUnsafePass<DrawData>(name, out var data))
            {
                data.Source = source; data.Destination = destination; data.Bloom = bloom; data.Depth = depth; data.Material = material;
                data.PassIndex = pass; data.Xr = xr; data.ArraySource = arraySource; data.SourceSlice = sourceSlice; data.DestinationSlice = destinationSlice;
                data.Width = target.width; data.Height = target.height; data.SourceWidth = input.width; data.SourceHeight = input.height; data.Counter = count;
                builder.UseTexture(source, AccessFlags.Read);
                builder.UseTexture(destination, target.dimension == TextureDimension.Tex2DArray ? AccessFlags.ReadWrite : AccessFlags.Write);
                if (bloom.IsValid()) builder.UseTexture(bloom, AccessFlags.Read);
                if (depth.IsValid()) builder.UseTexture(depth, AccessFlags.Read);
                builder.AllowGlobalStateModification(true);
                builder.SetRenderFunc((DrawData p, UnsafeGraphContext context) =>
                {
                    var cmd = CommandBufferHelpers.GetNativeCommandBuffer(context.cmd);
                    if (p.Xr.enabled) p.Xr.StopSinglePass(cmd);
                    try
                    {
                        RTHandle texture = p.Source;
                        var block = p.Properties;
                        block.Clear();
                        if (texture.rt != null) block.SetTexture(p.ArraySource ? ArrayTexture : BlitTexture, texture.rt);
                        else cmd.SetGlobalTexture(p.ArraySource ? ArrayTexture : BlitTexture, p.Source);
                        block.SetFloat(EyeSlice, p.SourceSlice);
                        block.SetVector(ScaleBias, texture.useScaling ? new Vector4(texture.rtHandleProperties.rtHandleScale.x, texture.rtHandleProperties.rtHandleScale.y, 0, 0) : new Vector4(1, 1, 0, 0));
                        block.SetVector(TexelSize, new Vector4(1f / Mathf.Max(1,p.SourceWidth), 1f / Mathf.Max(1,p.SourceHeight), p.SourceWidth, p.SourceHeight));
                        block.SetFloat(UseDepth, p.Depth.IsValid() ? 1 : 0);
                        if (p.Bloom.IsValid()) { RTHandle bloomTexture = p.Bloom; block.SetTexture(BloomTexture, bloomTexture.rt); }
                        if (p.Depth.IsValid()) { RTHandle depthTexture = p.Depth; block.SetTexture(DepthTexture, depthTexture.rt); }
                        cmd.SetRenderTarget(p.Destination, 0, CubemapFace.Unknown, p.DestinationSlice);
                        cmd.SetViewport(new Rect(0, 0, p.Width, p.Height));
                        cmd.DrawProcedural(Matrix4x4.identity, p.Material, p.PassIndex, MeshTopology.Triangles, 3, 1, block);
                        if (p.Counter != null) p.Counter.DrawCount++;
                    }
                    finally { if (p.Xr.enabled) p.Xr.StartSinglePass(cmd); }
                });
            }
        }

        [Obsolete("Compatibility rendering path")]
        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            var source = renderingData.cameraData.renderer.cameraColorTargetHandle;
            var desc = renderingData.cameraData.cameraTargetDescriptor;
            if (desc.dimension == TextureDimension.Tex2DArray || renderingData.cameraData.camera.stereoEnabled)
            {
                if (!warnedBackBuffer) Debug.LogWarning("[Zenith Graphics] XR screen effects require RenderGraph. Native graphics quality remains active.");
                warnedBackBuffer = true;
                return;
            }
            var composite = composites[0];
            composite.SetFloat("_ZenithUseDepth", 1f);
            SetTexelSizes(desc.width, desc.height);
            if (output == null || width != desc.width || height != desc.height)
            {
                bloomA?.Release(); bloomB?.Release(); output?.Release();
                width = desc.width; height = desc.height;
                desc.depthBufferBits = 0; desc.msaaSamples = 1;
                output = RTHandles.Alloc(desc, name: "Zenith Atmosphere Output");
                desc.width = Mathf.Max(1, desc.width / 4); desc.height = Mathf.Max(1, desc.height / 4);
                bloomA = RTHandles.Alloc(desc, name: "Zenith Bloom A");
                bloomB = RTHandles.Alloc(desc, name: "Zenith Bloom B");
            }
            var cmd = CommandBufferPool.Get("Zenith Atmosphere");
            try
            {
                Blitter.BlitCameraTexture(cmd, source, bloomA, extract, 0);
                Blitter.BlitCameraTexture(cmd, bloomA, bloomB, horizontal, 1);
                Blitter.BlitCameraTexture(cmd, bloomB, bloomA, vertical, 1);
                cmd.SetGlobalTexture(BloomTexture, bloomA!.nameID);
                cmd.SetGlobalTexture(DepthTexture, new RenderTargetIdentifier("_CameraDepthTexture"));
                Blitter.BlitCameraTexture(cmd, source, output, composite, compositePass);
                Blitter.BlitCameraTexture(cmd, output, source);
                context.ExecuteCommandBuffer(cmd);
                DrawCount++;
            }
            finally { CommandBufferPool.Release(cmd); }
        }

        internal void Dispose()
        {
            bloomA?.Release(); bloomB?.Release(); output?.Release();
            CoreUtils.Destroy(extract); CoreUtils.Destroy(horizontal); CoreUtils.Destroy(vertical);
            CoreUtils.Destroy(copy2D); CoreUtils.Destroy(copyArray);
            foreach (var composite in composites) CoreUtils.Destroy(composite);
        }

        private void SetTexelSizes(int fullWidth, int fullHeight)
        {
            fullWidth = Mathf.Max(1, fullWidth); fullHeight = Mathf.Max(1, fullHeight);
            var full = new Vector4(1f / fullWidth, 1f / fullHeight, fullWidth, fullHeight);
            int lowWidth = Mathf.Max(1, fullWidth / 4), lowHeight = Mathf.Max(1, fullHeight / 4);
            var low = new Vector4(1f / lowWidth, 1f / lowHeight, lowWidth, lowHeight);
            extract.SetVector("_ZenithTexelSize", full);
            foreach (var composite in composites) composite.SetVector("_ZenithTexelSize", full);
            horizontal.SetVector("_ZenithTexelSize", low); vertical.SetVector("_ZenithTexelSize", low);
        }

        private static readonly int BlitTexture = Shader.PropertyToID("_BlitTexture"), ArrayTexture = Shader.PropertyToID("_ZenithArrayTexture"), EyeSlice = Shader.PropertyToID("_ZenithEyeSlice"), ScaleBias = Shader.PropertyToID("_BlitScaleBias"), TexelSize = Shader.PropertyToID("_ZenithTexelSize"), UseDepth = Shader.PropertyToID("_ZenithUseDepth");
        private sealed class DrawData
        {
            internal TextureHandle Source, Destination, Bloom, Depth;
            internal Material Material = null!;
            internal AtmospherePass? Counter;
            internal int PassIndex;
            internal XRPass Xr = null!;
            internal int SourceSlice, DestinationSlice, Width, Height, SourceWidth, SourceHeight;
            internal bool ArraySource;
            internal readonly MaterialPropertyBlock Properties = new();
        }
    }
}
