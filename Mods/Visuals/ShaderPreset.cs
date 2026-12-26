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
    public int ArtStyle;
    public float ArtStrength = 1, PatternScale = 1, AnimationSpeed;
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
        LightTint = (float[])LightTint.Clone(), HazeTint = (float[])HazeTint.Clone(), ArtStyle = ArtStyle,
        ArtStrength = ArtStrength, PatternScale = PatternScale, AnimationSpeed = AnimationSpeed, Directory = Directory, CustomShader = CustomShader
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
        if (ArtStyle < 0 || ArtStyle > 28) throw new InvalidDataException("Unsupported shader art style.");
        Range(ArtStrength, 0, 1); Range(PatternScale, .5f, 3);
        Range(AnimationSpeed, 0, 2);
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
        new ShaderPreset { Name = "Night Vision", Author = "Zenith", Description = "Green phosphor tone mapping, lifted visible shadows and optional sensor grain.", NightVision = 1, Exposure = .65f, Contrast = 1.1f, Bloom = .55f, Grain = .04f, Vignette = .4f, Haze = 0, SunRays = 0, ContactShadows = .25f },
        new ShaderPreset { Name = "Graphite Draft", Author = "Zenith", Description = "Warm paper, graphite edges and directional cross-hatching. Fine patterns respect VR Stylized Effects.", ArtStyle = 1, Saturation = 0, Contrast = 1.15f, Bloom = 0, ContactShadows = 0, Haze = 0, SunRays = 0 },
        new ShaderPreset { Name = "Print Shop", Author = "Zenith", Description = "CMYK-style ink dots on warm paper, with a smooth ink grade when VR Stylized Effects is off.", ArtStyle = 2, Saturation = 1.15f, Bloom = 0, ContactShadows = 0, Haze = 0, SunRays = 0 },
        new ShaderPreset { Name = "Pocket Phosphor", Author = "Zenith", Description = "A fixed four-color green palette with optional chunky pixels and ordered dithering.", ArtStyle = 3, PixelSize = 4, Bloom = 0, ContactShadows = 0, Haze = 0, SunRays = 0 },
        new ShaderPreset { Name = "Paper Cut", Author = "Zenith", Description = "Layered warm paper tones and cutout shading along visible scenery edges.", ArtStyle = 4, Bloom = 0, ContactShadows = 0, Haze = 0, SunRays = 0 },
        new ShaderPreset { Name = "Prism Rim", Author = "Zenith", Description = "Iridescent color bands along visible edges with restrained scene colors.", ArtStyle = 5, Saturation = .65f, Bloom = .25f, ContactShadows = .2f, Haze = 0, SunRays = 0 },
        new ShaderPreset { Name = "Holo Scan", Author = "Zenith", Description = "Cyan projection shading, luminous edges and static scan bands. No flashing or camera distortion.", ArtStyle = 6, Bloom = .3f, ContactShadows = 0, Haze = 0, SunRays = 0 },
        new ShaderPreset { Name = "Natural Light", Author = "Zenith", Description = "Neutral colors, gentle contact shadows and restrained bloom while preserving the map's lighting.", Contrast = 1, Saturation = 1, Bloom = .15f, ContactShadows = .25f, Haze = 0, SunRays = 0, ShadowTint = new[] { 1f, 1f, 1f }, LightTint = new[] { 1f, 1f, 1f } },
        new ShaderPreset { Name = "Clear Day", Author = "Zenith", Description = "Bright daylight, crisp colors and a small amount of blue distance haze.", Atmosphere = 1, Exposure = .08f, Contrast = 1.08f, Saturation = 1.12f, Bloom = .2f, ContactShadows = .45f, Haze = .06f, SunRays = .15f, ShadowTint = new[] { .96f, .99f, 1.03f }, LightTint = new[] { 1.04f, 1.02f, .97f }, HazeTint = new[] { .64f, .74f, .84f } },
        new ShaderPreset { Name = "Soft Shade", Author = "Zenith", Description = "Lifted shadows, softer contrast and quiet highlights without extra haze or outlines.", Exposure = .18f, Contrast = .9f, Saturation = .92f, Bloom = .12f, ContactShadows = .15f, Haze = 0, SunRays = 0, ShadowTint = new[] { 1.04f, 1.04f, 1.06f }, LightTint = new[] { 1f, 1f, 1f } },
        new ShaderPreset { Name = "Amber Film", Author = "Zenith", Description = "Warm film highlights, cool shadows and subtle bloom with the original scene lighting.", Contrast = 1.14f, Saturation = .9f, Bloom = .3f, ContactShadows = .3f, Haze = .08f, SunRays = .1f, Vignette = .08f, ShadowTint = new[] { .83f, .98f, 1.04f }, LightTint = new[] { 1.16f, 1.04f, .85f }, HazeTint = new[] { .61f, .53f, .42f } },
        new ShaderPreset { Name = "Blue Hour", Author = "Zenith", Description = "Cool evening grading, muted colors and soft blue distance haze. Keeps the map's sun unchanged.", Exposure = -.18f, Contrast = 1.08f, Saturation = .8f, Bloom = .25f, ContactShadows = .3f, Haze = .12f, SunRays = 0, ShadowTint = new[] { .76f, .88f, 1.14f }, LightTint = new[] { .95f, 1.01f, 1.14f }, HazeTint = new[] { .24f, .34f, .5f } },
        new ShaderPreset { Name = "Forest Rich", Author = "Zenith", Description = "Fuller foliage colors, deeper contact shadows and lightly warmed highlights.", Exposure = .03f, Contrast = 1.12f, Saturation = 1.25f, Bloom = .18f, ContactShadows = .65f, Haze = .04f, SunRays = 0, ShadowTint = new[] { .91f, 1.02f, .94f }, LightTint = new[] { 1.06f, 1.05f, .95f }, HazeTint = new[] { .46f, .53f, .44f } },
        new ShaderPreset { Name = "Soft Film", Author = "Zenith", Description = "Faded film colors, open shadows and creamy highlights without grain or distortion.", Exposure = .12f, Contrast = .82f, Saturation = .72f, Bloom = .22f, ContactShadows = .2f, Haze = 0, SunRays = 0, Vignette = .06f, ShadowTint = new[] { 1.02f, 1.04f, 1.07f }, LightTint = new[] { 1.08f, 1.04f, .94f } },
        new ShaderPreset { Name = "Clean Contrast", Author = "Zenith", Description = "Stronger tonal separation, neutral highlights and no added bloom, haze or screen patterns.", Contrast = 1.28f, Saturation = 1.05f, Bloom = 0, ContactShadows = .4f, Haze = 0, SunRays = 0, ShadowTint = new[] { .96f, .98f, 1.02f }, LightTint = new[] { 1.02f, 1.02f, 1.02f } },
        new ShaderPreset { Name = "Reality Fracture", Author = "Zenith", Description = "Crystal-like scene facets and luminous fracture seams. Fine seams are reduced in VR by default.", ArtStyle = 7, Bloom = .35f, Contrast = 1.12f, ContactShadows = 0, Haze = 0, SunRays = 0 },
        new ShaderPreset { Name = "Blacklight", Author = "Zenith", Description = "Ultraviolet shadows, fluorescent scene colors and glowing whites.", ArtStyle = 8, Bloom = .65f, Contrast = 1.18f, ContactShadows = .2f, Haze = 0, SunRays = 0 },
        new ShaderPreset { Name = "Solar Flare", Author = "Zenith", Description = "Red shadows, amber midtones and bright solar highlights with controlled bloom.", ArtStyle = 9, Bloom = .9f, Contrast = 1.2f, ContactShadows = .25f, Haze = .08f, SunRays = .3f, HazeTint = new[] { .8f, .28f, .06f } },
        new ShaderPreset { Name = "Frozen Time", Author = "Zenith", Description = "Pale icy scenery with crystalline frost concentrated around the screen border.", ArtStyle = 10, Saturation = .55f, Bloom = .25f, ContactShadows = .2f, Haze = 0, SunRays = 0 },
        new ShaderPreset { Name = "Liquid Chrome", Author = "Zenith", Description = "Metallic-looking flowing bands driven by visible scene shading. Stylized highlights, not real reflections.", ArtStyle = 11, AnimationSpeed = .25f, Bloom = .3f, ContactShadows = 0, Haze = 0, SunRays = 0 },
        new ShaderPreset { Name = "Galaxy Ink", Author = "Zenith", Description = "Indigo scene shadows filled with procedural stars and soft nebula colors.", ArtStyle = 12, Bloom = .3f, ContactShadows = 0, Haze = 0, SunRays = 0 },
        new ShaderPreset { Name = "Dimension Shift", Author = "Zenith", Description = "Slow cyan, violet and amber color transitions. Set Shader Animation to Static to freeze the palette.", ArtStyle = 13, AnimationSpeed = .25f, Bloom = .3f, ContactShadows = .15f, Haze = 0, SunRays = 0 },
        new ShaderPreset { Name = "Supernova", Author = "Zenith", Description = "Dark space-like shadows, colored light halos and brilliant warm highlights.", ArtStyle = 14, Bloom = 1.2f, Contrast = 1.15f, ContactShadows = 0, Haze = 0, SunRays = 0 },
        new ShaderPreset { Name = "Obsidian Glass", Author = "Zenith", Description = "Near-black scenery, silver edge highlights and polished-looking shade bands. No refraction.", ArtStyle = 15, Bloom = .25f, ContactShadows = 0, Haze = 0, SunRays = 0 },
        new ShaderPreset { Name = "Dreamscape", Author = "Zenith", Description = "Soft pastel colors, luminous highlights and a gentle lavender-to-peach gradient.", ArtStyle = 16, Exposure = .1f, Contrast = .9f, Bloom = .7f, ContactShadows = .1f, Haze = 0, SunRays = 0 },
        new ShaderPreset { Name = "Voltage", Author = "Zenith", Description = "Electric cyan and violet edges over dark desaturated scenery.", ArtStyle = 17, Bloom = .5f, ContactShadows = 0, Haze = 0, SunRays = 0 },
        new ShaderPreset { Name = "Acid Spectrum", Author = "Zenith", Description = "Smooth psychedelic color mapping driven by visible scene brightness, with optional slow color motion.", ArtStyle = 18, AnimationSpeed = .25f, Bloom = .25f, ContactShadows = 0, Haze = 0, SunRays = 0 },
        new ShaderPreset { Name = "Contour World", Author = "Zenith", Description = "Topographic height lines reconstructed from visible scene depth. Requires a supported depth texture.", ArtStyle = 19, Bloom = .12f, ContactShadows = 0, Haze = 0, SunRays = 0 },
        new ShaderPreset { Name = "Light Sculpture", Author = "Zenith", Description = "Clean geometric shade bands and sculpted edge lighting.", ArtStyle = 20, Bloom = .2f, ContactShadows = .2f, Haze = 0, SunRays = 0 },
        new ShaderPreset { Name = "Watercolor World", Author = "Zenith", Description = "Edge-aware color washes, softened pigment regions and a subtle paper texture. Filtering follows Shader Preset Quality.", ArtStyle = 21, Contrast = .95f, Bloom = .1f, ContactShadows = 0, Haze = 0, SunRays = 0 },
        new ShaderPreset { Name = "Infrared Film", Author = "Zenith", Description = "Green scene colors become pale pink while blue areas deepen. A false-color film effect, not an infrared sensor.", ArtStyle = 22, Bloom = .2f, ContactShadows = .15f, Haze = 0, SunRays = 0 },
        new ShaderPreset { Name = "Negative Space", Author = "Zenith", Description = "Selective luminance inversion with cool shadows and restrained original color.", ArtStyle = 23, Bloom = 0, ContactShadows = 0, Haze = 0, SunRays = 0 },
        new ShaderPreset { Name = "Glass Mosaic", Author = "Zenith", Description = "Irregular colored scene tiles divided by dark seams. Fine tiles are reduced in VR by default.", ArtStyle = 24, Bloom = .15f, ContactShadows = 0, Haze = 0, SunRays = 0 },
        new ShaderPreset { Name = "Velvet Night", Author = "Zenith", Description = "Rich blue-black shadows, jewel-colored midtones and soft magenta highlights.", ArtStyle = 25, Bloom = .3f, ContactShadows = .3f, Haze = 0, SunRays = 0 },
        new ShaderPreset { Name = "Porcelain", Author = "Zenith", Description = "Ivory shading, delicate blue edges and smooth glossy-looking highlights.", ArtStyle = 26, Bloom = .2f, ContactShadows = .15f, Haze = 0, SunRays = 0 },
        new ShaderPreset { Name = "Deep Signal", Author = "Zenith", Description = "Blue depth bands, static scan marks and bright edges on visible geometry. Does not reveal hidden objects.", ArtStyle = 27, Bloom = .2f, ContactShadows = 0, Haze = 0, SunRays = 0 },
        new ShaderPreset { Name = "Eclipse", Author = "Zenith", Description = "Deeply darkened midtones, warm visible edges and isolated bright highlights.", ArtStyle = 28, Bloom = .5f, ContactShadows = .2f, Haze = 0, SunRays = 0 }
    };
}
