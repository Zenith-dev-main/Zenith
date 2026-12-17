// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra

using Newtonsoft.Json;
using UnityEngine;

namespace Zenith.Mods.Visuals;

internal sealed class ShaderPreset
{
    public int FormatVersion = 1;
    public string Name = "Custom Shader", Author = "Local", Description = "";
    public string Bundle = "", ShaderAsset = "", UnityVersion = "";
    public int Atmosphere = 2;
    public float Exposure = 0f, Contrast = 1.06f, Saturation = 1.08f, Bloom = 0.5f;
    public float ContactShadows = 0.6f, Haze = 0.15f, SunRays = 0.3f;
    public float Outlines, CelSteps, Metallic, Chromatic, Grain, Scanlines, PixelSize, Palette, Vignette;
    public float Heatmap, Blueprint, NightVision;
    public float[] ShadowTint = { 0.92f, 0.97f, 1.08f }, LightTint = { 1.10f, 1.025f, 0.91f }, HazeTint = { 0.62f, 0.49f, 0.32f };
    [JsonIgnore] internal string Directory = "";
    [JsonIgnore] internal Shader? CustomShader;
    internal ShaderPreset Copy() => new()
    {
        FormatVersion = FormatVersion, Name = Name, Author = Author, Description = Description,
        Bundle = Bundle, ShaderAsset = ShaderAsset, UnityVersion = UnityVersion, Atmosphere = Atmosphere,
        Exposure = Exposure, Contrast = Contrast, Saturation = Saturation, Bloom = Bloom,
        ContactShadows = ContactShadows, Haze = Haze, SunRays = SunRays, Outlines = Outlines,
        CelSteps = CelSteps, Metallic = Metallic, Chromatic = Chromatic, Grain = Grain, Scanlines = Scanlines,
        PixelSize = PixelSize, Palette = Palette, Vignette = Vignette, Heatmap = Heatmap, Blueprint = Blueprint, NightVision = NightVision, ShadowTint = (float[])ShadowTint.Clone(),
        LightTint = (float[])LightTint.Clone(), HazeTint = (float[])HazeTint.Clone(), Directory = Directory, CustomShader = CustomShader
    };
    internal void Validate()
    {
        if (FormatVersion != 1) throw new InvalidDataException("Unsupported shader pack format.");
        if (string.IsNullOrWhiteSpace(Name) || Name.Length > 64 || Name.Any(char.IsControl)) throw new InvalidDataException("Pack name must contain 1-64 printable characters.");
        if (Author == null || Author.Length > 96 || Description == null || Description.Length > 512) throw new InvalidDataException("Pack description or author is too long.");
        if (Atmosphere < 0 || Atmosphere > 2) throw new InvalidDataException("Atmosphere must be 0, 1 or 2.");
        Range(Exposure, -2, 2); Range(Contrast, 0.5f, 2); Range(Saturation, 0, 2); Range(Bloom, 0, 2);
        Range(ContactShadows, 0, 2); Range(Haze, 0, 1); Range(SunRays, 0, 2); Range(Outlines, 0, 2);
        Range(CelSteps, 0, 16); Range(Metallic, 0, 1); Range(Chromatic, 0, 4); Range(Grain, 0, 0.2f);
        Range(Scanlines, 0, 0.5f); Range(PixelSize, 0, 16); Range(Palette, 0, 32); Range(Vignette, 0, 0.8f);
        Range(Heatmap, 0, 1); Range(Blueprint, 0, 1); Range(NightVision, 0, 1);
        Tint(ShadowTint); Tint(LightTint); Tint(HazeTint);
        if (Bundle == null || ShaderAsset == null || UnityVersion == null) throw new InvalidDataException("Invalid shader bundle fields.");
        if (Bundle.Length > 0 && (Path.IsPathRooted(Bundle) || Bundle.Contains("..") || Bundle.Contains(':') || !Bundle.EndsWith(".bundle", StringComparison.OrdinalIgnoreCase)))
            throw new InvalidDataException("Bundle must be a relative .bundle file inside this pack's folder.");
        if (Bundle.Length > 0 && (string.IsNullOrWhiteSpace(ShaderAsset) || UnityVersion.Length == 0)) throw new InvalidDataException("ShaderAsset and UnityVersion are required for a compiled shader pack.");
    }
    private static void Range(float value, float min, float max)
    { if (float.IsNaN(value) || float.IsInfinity(value) || value < min || value > max) throw new InvalidDataException("Shader parameter outside supported bounds."); }
    private static void Tint(float[] value)
    { if (value == null || value.Length != 3) throw new InvalidDataException("A tint needs three RGB values."); foreach (float v in value) Range(v, 0, 2); }
    internal static Vector4 Color(float[] value) => new(value[0], value[1], value[2], 1);

    internal static ShaderPreset[] BuiltIns() => new[]
    {
        new ShaderPreset { Name = "Zenith Cinematic", Author = "Zenith", Description = "Soft bloom, warm highlights, cool contact shadows and cinematic depth.", Atmosphere = 1, Haze = .12f, Vignette = .12f },
        new ShaderPreset { Name = "Emerald Dreams", Author = "Zenith", Description = "Golden sunlight, lush greens, deep contact shadows and atmospheric light shafts.", Atmosphere = 0, Saturation = 1.25f, Bloom = .65f, ContactShadows = 1.2f, Haze = .28f, SunRays = 1.2f, ShadowTint = new[] { .78f, .98f, 1.12f }, LightTint = new[] { 1.16f, 1.13f, .84f } },
        new ShaderPreset { Name = "Neon Afterdark", Author = "Zenith", Description = "Electric blue shadows, magenta highlights and glowing color edges.", Exposure = -.6f, Contrast = 1.35f, Saturation = 1.5f, Bloom = 1.3f, Outlines = .55f, Vignette = .3f, ShadowTint = new[] { .48f, .70f, 1.7f }, LightTint = new[] { 1.6f, .55f, 1.3f }, HazeTint = new[] { .08f, .03f, .2f }, Haze = .35f },
        new ShaderPreset { Name = "Chrome Future", Author = "Zenith", Description = "Silver color separation, reflective-looking edge highlights and cold industrial contrast.", Contrast = 1.35f, Saturation = .25f, Metallic = .85f, Bloom = .4f, Outlines = .2f, ShadowTint = new[] { .65f, .80f, 1.12f }, LightTint = new[] { 1.15f, 1.25f, 1.4f }, Haze = .05f },
        new ShaderPreset { Name = "Golden Paradise", Author = "Zenith", Description = "Amber sunset haze, soft golden bloom and generous sunlight.", Atmosphere = 0, Exposure = .15f, Bloom = .9f, Haze = .4f, SunRays = 1.5f, ContactShadows = .35f, ShadowTint = new[] { .95f, .66f, .5f }, LightTint = new[] { 1.35f, 1.08f, .65f }, HazeTint = new[] { .85f, .53f, .22f } },
        new ShaderPreset { Name = "Inkstorm", Author = "Zenith", Description = "Posterized cel shading, bold ink outlines and graphic novel contrast.", Contrast = 1.2f, Saturation = 1.2f, Bloom = 0, CelSteps = 5, Outlines = 1.5f, ContactShadows = .3f, Haze = 0, SunRays = 0, ShadowTint = new[] { .85f, .9f, 1f }, LightTint = new[] { 1.05f, 1.05f, 1.05f } },
        new ShaderPreset { Name = "VHS Nightmare", Author = "Zenith", Description = "Faded tape colors, animated scanlines, film grain and optional chromatic drift.", Exposure = -.2f, Contrast = 1.2f, Saturation = .55f, Bloom = .4f, Chromatic = 2, Grain = .09f, Scanlines = .25f, Vignette = .5f, Haze = 0, SunRays = 0, ShadowTint = new[] { .85f, 1.08f, .8f }, LightTint = new[] { 1.15f, .85f, .7f } },
        new ShaderPreset { Name = "Frostbite", Author = "Zenith", Description = "Icy blue light, pale distance fog, cool highlights and restrained color.", Atmosphere = 1, Saturation = .55f, Bloom = .65f, Haze = .65f, SunRays = .2f, ShadowTint = new[] { .6f, .88f, 1.25f }, LightTint = new[] { .92f, 1.18f, 1.4f }, HazeTint = new[] { .65f, .82f, 1f } },
        new ShaderPreset { Name = "Retro Console", Author = "Zenith", Description = "Chunky pixels, a limited color palette, ordered dithering and hard shade bands.", Bloom = 0, PixelSize = 5, Palette = 6, CelSteps = 8, Outlines = .25f, Haze = 0, SunRays = 0, Saturation = 1.2f },
        new ShaderPreset { Name = "Voidwalker", Author = "Zenith", Description = "Deep shadows, violet atmosphere and isolated glowing edges.", Exposure = -.8f, Contrast = 1.6f, Saturation = .8f, Bloom = 1.2f, Outlines = .85f, Haze = .5f, Vignette = .45f, ShadowTint = new[] { .32f, .18f, .65f }, LightTint = new[] { 1.25f, .65f, 1.6f }, HazeTint = new[] { .18f, .04f, .3f } },
        new ShaderPreset { Name = "Obsidian Ember", Author = "Zenith", Description = "Charcoal shadows, molten orange highlights and ember edge glow.", Exposure = -.5f, Contrast = 1.45f, Saturation = .9f, Bloom = 1.1f, Outlines = .75f, Metallic = .2f, Haze = .35f, ShadowTint = new[] { .45f, .24f, .18f }, LightTint = new[] { 1.6f, .68f, .2f }, HazeTint = new[] { .24f, .045f, .012f } },
        new ShaderPreset { Name = "Ocean Glass", Author = "Zenith", Description = "Pearlescent highlights, cyan atmosphere and glassy silver edges.", Atmosphere = 1, Saturation = .75f, Metallic = .35f, Bloom = .85f, Haze = .35f, Contrast = 1.12f, ShadowTint = new[] { .45f, .95f, 1.2f }, LightTint = new[] { .85f, 1.35f, 1.5f }, HazeTint = new[] { .18f, .58f, .7f } },
        new ShaderPreset { Name = "Moonlit Grove", Author = "Zenith", Description = "Deep blue moonlight, lavender highlights and dark woodland haze.", Exposure = -.7f, Contrast = 1.2f, Saturation = .7f, ContactShadows = 1.4f, Haze = .45f, Bloom = .45f, ShadowTint = new[] { .32f, .5f, .95f }, LightTint = new[] { .75f, .85f, 1.4f }, HazeTint = new[] { .08f, .12f, .28f } },
        new ShaderPreset { Name = "Candy Voltage", Author = "Zenith", Description = "Bright pastel cel shading, candy highlights and soft electric bloom.", Exposure = .25f, Saturation = 1.6f, CelSteps = 8, Outlines = .25f, Bloom = 1.1f, ContactShadows = .3f, Haze = .1f, ShadowTint = new[] { .85f, .7f, 1.3f }, LightTint = new[] { 1.3f, 1.05f, 1.2f } },
        new ShaderPreset { Name = "Noir", Author = "Zenith", Description = "High-contrast black and white, deep contact shadows and optional film grain.", Saturation = 0, Contrast = 1.55f, Exposure = -.3f, Bloom = .3f, Vignette = .4f, Grain = .05f, ContactShadows = 1.1f, Haze = 0, SunRays = 0 },
        new ShaderPreset { Name = "Blueprint", Author = "Zenith", Description = "Cyan technical outlines and a blueprint grid on deep navy paper.", Blueprint = 1, Outlines = 1, Bloom = 0, Haze = 0, SunRays = 0, ContactShadows = 0 },
        new ShaderPreset { Name = "Thermal Vision", Author = "Zenith", Description = "False-color brightness and visible depth visualization. Does not measure temperature or reveal hidden objects.", Heatmap = 1, Bloom = 0, Haze = 0, SunRays = 0, ContactShadows = 0, Vignette = .12f },
        new ShaderPreset { Name = "Night Vision", Author = "Zenith", Description = "Green phosphor tone mapping, lifted visible shadows and optional sensor grain.", NightVision = 1, Exposure = .65f, Contrast = 1.1f, Bloom = .55f, Grain = .04f, Vignette = .4f, Haze = 0, SunRays = 0, ContactShadows = .25f }
    };
}
