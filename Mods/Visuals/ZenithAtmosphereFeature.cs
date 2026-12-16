// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Zenith.Mods.Visuals;

internal sealed class ZenithAtmosphereFeature : ScriptableRendererFeature
{
    private AtmospherePass? pass;
    private static Shader? shader;
    internal static int DebugView = 0;
    private int quality, style;
    private float strength = 1f, bloom = 0.55f;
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
    { this.quality = quality; this.style = style; this.strength = strength; this.bloom = bloom; }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (pass == null || renderingData.cameraData.cameraType != CameraType.Game || renderingData.cameraData.renderType == CameraRenderType.Overlay) return;
        var camera = renderingData.cameraData.camera;
        if (camera.name.StartsWith("Zenith", StringComparison.Ordinal)) return;
        pass.Configure(quality, style, strength, bloom, camera);
        renderer.EnqueuePass(pass);
    }

    protected override void Dispose(bool disposing)
    { pass?.Dispose(); pass = null; }

    private sealed class AtmospherePass : ScriptableRenderPass
    {
        private readonly Material extract, horizontal, vertical;
        private readonly Material[] composites;
        private RTHandle? bloomA, bloomB, output;
        private int width, height;
        private bool warnedBackBuffer;
        private bool warnedXrLayout;
        internal int DrawCount { get; private set; }
        private static readonly int BloomTexture = Shader.PropertyToID("_ZenithBloomTexture");
        private static readonly int DepthTexture = Shader.PropertyToID("_ZenithDepthTexture");
        internal static int ViewCount(TextureDimension dimension, int slices) => dimension == TextureDimension.Tex2DArray ? Mathf.Clamp(slices, 1, 4) : 1;

        internal AtmospherePass(Shader shader)
        {
            extract = CoreUtils.CreateEngineMaterial(shader);
            horizontal = CoreUtils.CreateEngineMaterial(shader);
            vertical = CoreUtils.CreateEngineMaterial(shader);
            composites = Enumerable.Range(0, 4).Select(_ => CoreUtils.CreateEngineMaterial(shader)).ToArray();
            horizontal.SetVector("_ZenithBlurAxis", new Vector4(1, 0, 0, 0));
            vertical.SetVector("_ZenithBlurAxis", new Vector4(0, 1, 0, 0));
            renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
            ConfigureInput(ScriptableRenderPassInput.Color | ScriptableRenderPassInput.Depth);
        }

        internal void Configure(int quality, int style, float strength, float bloom, Camera camera)
        {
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
                var eye = !camera.stereoEnabled ? Camera.MonoOrStereoscopicEye.Mono : i % 2 == 0 ? Camera.MonoOrStereoscopicEye.Left : Camera.MonoOrStereoscopicEye.Right;
                Vector3 sun = camera.WorldToViewportPoint(camera.transform.position + direction * 1000f, eye);
                composite.SetVector("_ZenithSunPosition", new Vector4(sun.x, sun.y, sun.z, 0));
            }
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
            if (cameraData.xr.enabled && cameraData.xr.singlePassEnabled && desc.dimension != TextureDimension.Tex2DArray ||
                desc.dimension == TextureDimension.Tex2DArray && desc.slices > composites.Length)
            {
                if (!warnedXrLayout) Debug.LogWarning("[Zenith Graphics] Unsupported XR texture layout; screen effects skipped to preserve the headset view.");
                warnedXrLayout = true;
                return;
            }
            int views = ViewCount(desc.dimension, desc.slices);
            if (desc.dimension == TextureDimension.Tex2DArray)
            {
                var packedDesc = desc;
                packedDesc.msaaSamples = MSAASamples.None; packedDesc.depthBufferBits = DepthBits.None;
                packedDesc.clearBuffer = false; packedDesc.name = "Zenith Stereo Output";
                var packed = renderGraph.CreateTexture(packedDesc);
                for (int eye = 0; eye < views; eye++)
                {
                    var eyeDesc = packedDesc;
                    eyeDesc.dimension = TextureDimension.Tex2D; eyeDesc.slices = 1;
                    eyeDesc.name = "Zenith Eye Color " + eye;
                    var eyeColor = renderGraph.CreateTexture(eyeDesc);
                    renderGraph.AddBlitPass(source, eyeColor, Vector2.one, Vector2.zero, sourceSlice: eye, destinationSlice: 0, numSlices: 1, passName: "Zenith Extract Eye " + eye);
                    TextureHandle eyeDepth = default;
                    if (resources.cameraDepthTexture.IsValid())
                    {
                        var depthDesc = eyeDesc;
                        depthDesc.colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R32_SFloat;
                        depthDesc.name = "Zenith Eye Depth " + eye;
                        eyeDepth = renderGraph.CreateTexture(depthDesc);
                        var originalDepth = renderGraph.GetTextureDesc(resources.cameraDepthTexture);
                        int depthSlice = originalDepth.dimension == TextureDimension.Tex2DArray ? eye : 0;
                        renderGraph.AddBlitPass(resources.cameraDepthTexture, eyeDepth, Vector2.one, Vector2.zero, sourceSlice: depthSlice, destinationSlice: 0, numSlices: 1,
                            filterMode: RenderGraphUtils.BlitFilterMode.ClampNearest, passName: "Zenith Extract Eye Depth " + eye);
                    }
                    var eyeResult = RenderEye(renderGraph, eyeColor, eyeDepth, eyeDesc, composites[eye]);
                    renderGraph.AddBlitPass(eyeResult, packed, Vector2.one, Vector2.zero, sourceSlice: 0, destinationSlice: eye, numSlices: 1, passName: "Zenith Restore Eye " + eye);
                }
                resources.cameraColor = packed;
                return;
            }
            int monoEye = cameraData.xr.enabled && !cameraData.xr.singlePassEnabled ? Mathf.Clamp(cameraData.xr.multipassId, 0, 1) : 0;
            resources.cameraColor = RenderEye(renderGraph, source, resources.cameraDepthTexture, desc, composites[monoEye]);
        }

        private TextureHandle RenderEye(RenderGraph renderGraph, TextureHandle source, TextureHandle depth, TextureDesc desc, Material composite)
        {
            SetTexelSizes(desc.width, desc.height);
            composite.SetFloat("_ZenithUseDepth", depth.IsValid() ? 1f : 0f);
            desc.msaaSamples = MSAASamples.None;
            desc.depthBufferBits = DepthBits.None;
            desc.clearBuffer = false;
            desc.name = "Zenith Atmosphere Output";
            var destination = renderGraph.CreateTexture(desc);
            desc.width = Mathf.Max(1, desc.width / 4); desc.height = Mathf.Max(1, desc.height / 4);
            desc.name = "Zenith Bloom A";
            var lowA = renderGraph.CreateTexture(desc);
            desc.name = "Zenith Bloom B";
            var lowB = renderGraph.CreateTexture(desc);
            renderGraph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(source, lowA, extract, 0, null, RenderGraphUtils.FullScreenGeometryType.ProceduralTriangle), "Zenith Bloom Extract");
            renderGraph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(lowA, lowB, horizontal, 1, null, RenderGraphUtils.FullScreenGeometryType.ProceduralTriangle), "Zenith Bloom Horizontal");
            renderGraph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(lowB, lowA, vertical, 1, null, RenderGraphUtils.FullScreenGeometryType.ProceduralTriangle), "Zenith Bloom Vertical");
            using (var builder = renderGraph.AddRasterRenderPass<CompositeData>("Zenith Atmosphere Composite", out var data))
            {
                data.Source = source; data.Bloom = lowA; data.Depth = depth; data.Material = composite; data.Pass = this;
                builder.UseTexture(source, AccessFlags.Read);
                builder.UseTexture(lowA, AccessFlags.Read);
                if (depth.IsValid()) builder.UseTexture(depth, AccessFlags.Read);
                builder.SetRenderAttachment(destination, 0, AccessFlags.Write);
                builder.AllowGlobalStateModification(true);
                builder.SetRenderFunc((CompositeData passData, RasterGraphContext context) =>
                {
                    context.cmd.SetGlobalTexture(BloomTexture, passData.Bloom);
                    if (passData.Depth.IsValid()) context.cmd.SetGlobalTexture(DepthTexture, passData.Depth);
                    Blitter.BlitTexture(context.cmd, passData.Source, new Vector4(1, 1, 0, 0), passData.Material, 2);
                    passData.Pass.DrawCount++;
                });
            }
            return destination;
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
                Blitter.BlitCameraTexture(cmd, source, output, composite, 2);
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

        private sealed class CompositeData
        {
            internal TextureHandle Source, Bloom, Depth;
            internal Material Material = null!;
            internal AtmospherePass Pass = null!;
        }
    }
}
