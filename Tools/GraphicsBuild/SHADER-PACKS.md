# Zenith Shader Selector packs

Open **Visual > Shader Selector** or **Home > Shaders** for the menu's native shader pages. Every built-in look has its own button. The pages include preset selection, an imported **Custom Shader Pack** selector, quality/strength controls, **Compare Original**, **Save Shader Preset**, reload and reset. **Shader Selector Window** opens the desktop customization window with sliders and hold-to-compare.

**Shader Effects** enables or disables the selected look. **Original Graphics** and **Reset Graphics** restore the scene. A shader never starts automatically from a saved menu state. Quality and strength are also under **Settings > Rig & Visuals**. Native **Compare Original** is a toggle; turn it OFF to return to the shader. Customized effects can be saved under a new name.

The 18 built-in looks are Zenith Cinematic, Emerald Dreams, Neon Afterdark, Chrome Future, Golden Paradise, Inkstorm, VHS Nightmare, Frostbite, Retro Console, Voidwalker, Obsidian Ember, Ocean Glass, Moonlit Grove, Candy Voltage, Noir, Blueprint, Thermal Vision and Night Vision. Thermal Vision is false-color brightness/depth styling; it does not measure temperature or reveal hidden objects.

Place packs in `<Gorilla Tag>/Zenith/Shaders`, then choose **Reload Shader Packs**. Each pack is one `*.zenithshader.json` manifest, optionally accompanied by a compiled `.bundle`. JSON presets use the built-in effect library; a bundle supplies its own fullscreen composite shader. Raw `.shader` files cannot be compiled by the running game.

Example JSON-only pack:

```json
{
  "FormatVersion": 1,
  "Name": "Mint Eclipse",
  "Author": "Your Name",
  "Description": "Mint highlights, violet shadows and luminous edges.",
  "Atmosphere": 2,
  "Exposure": -0.25,
  "Contrast": 1.2,
  "Saturation": 1.1,
  "Bloom": 0.8,
  "Outlines": 0.4,
  "ShadowTint": [0.7, 0.55, 1.2],
  "LightTint": [0.65, 1.3, 1.1],
  "HazeTint": [0.12, 0.08, 0.25]
}
```

Additional fields: `ContactShadows` (0–2), `Haze` (0–1), `SunRays` (0–2), `CelSteps` (0–16, zero disables), `Metallic` (0–1), `Chromatic` (0–4 pixels), `Grain` (0–0.2), `Scanlines` (0–0.5), `PixelSize` (0–16), `Palette` (0–32, zero disables), `Vignette` (0–0.8), and `Heatmap`, `Blueprint`, `NightVision` (0–1). `Atmosphere` is 0 for golden sunlight, 1 for daylight, and 2 to preserve native lighting. Tints contain exactly three finite RGB values between 0 and 2. Exposure is -2–2; contrast 0.5–2; saturation and bloom 0–2. Missing fields use the model defaults.

The Chrome preset uses a stylized silver/edge treatment, not ray-traced reflections. Shader selection does not provide path tracing or RTX. All previews are live views of the scene.

## Compiled shader contract

Use Unity **6000.2.9f1**, Windows x64, and the included AssetBundle module. `Assets/ZenithPackTemplate.shader` is a working one-pass example. Run `BuildShaderBundle.BuildTemplate` in this Unity project to generate `TemplatePack/zenith-template.bundle` and its manifest. Copy both files to the game's `Zenith/Shaders` folder.

The manifest must contain `Bundle` (relative `.bundle` filename), `ShaderAsset` (the addressable Shader asset path), and `UnityVersion` (exact game Unity version). Keep a Material referencing the Shader in the bundle so its variants and asset container are retained. Build your shader rather than shipping scripts or assemblies. Do not add more than one fullscreen pass. Declare the `_ZenithPackVersion` Float property with a default value of 1.

The selector uses its bundled array-slice/2D copy passes for color/depth extraction and repacking for each VR eye. The RenderGraph path pauses and restores XR single-pass state around each explicit eye-local draw, uses per-pass texture bindings and viewports, and preserves previously written output slices. Your shader receives **2D eye-local textures** and must use a procedural triangle with `SV_VertexID`. Do not add stereo texture-array macros, extra camera motion or custom eye selection. Respect `_BlitScaleBias` and Unity's UV orientation as shown in the template. The output must be fully opaque and initialize every pixel.

| Uniform | Meaning |
|---|---|
| `_BlitTexture` | Original color for this eye, sampler2D |
| `_ZenithBloomTexture` | Blurred bright areas for this eye, sampler2D |
| `_ZenithDepthTexture` | Raw depth for this eye, sampler2D; only sample when `_ZenithUseDepth` is 1 |
| `_ZenithTexelSize` | 1/width, 1/height, width, height |
| `_ZenithPresetTone` | Exposure, contrast, saturation, strength |
| `_ZenithPresetFX` | Outlines, cel steps, metallic amount, vignette |
| `_ZenithPresetRetro` | Chromatic pixels, grain, scanlines, pixel size; zero in VR unless opted in |
| `_ZenithPresetAtmosphere` | Contact shadows, haze, sun rays, palette steps |
| `_ZenithPresetSpecial` | Heatmap, blueprint, night vision, unused |
| `_ZenithShadowTint`, `_ZenithLightTint`, `_ZenithHazeTint` | RGB tints |
| `_ZenithSunPosition` | Eye-specific viewport x/y, forward distance, unused |
| `_ZenithBloom`, `_ZenithStrength` | Bloom amount and overall strength |
| `_ZenithLinearColor` | 1 if the source uses linear color space |

Custom shaders must honor VR effect settings themselves. The template does not distort UVs. Test both eyes and transitions; desktop screenshots alone cannot prove headset comfort or stereo correctness. Unsupported XR layouts skip custom screen effects. Packs are local assets; the selector does not download them or execute managed code from them. Manifests are limited to 64 KiB, bundles to 64 MiB, and the catalog to 64 custom entries. Loading errors appear in the selector.
