// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using UnityEngine.XR;
using Zenith.Core.AGUI.GUIHelpers;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;

namespace Zenith.Mods.Visuals;

internal static class ShaderSelector
{
    internal static ShaderPreset? Current { get; private set; }
    private static bool visible, loaded, customizing, comparing;
    private static Rect window = new(160, 100, 500, 650);
    private static Vector2 scroll;
    private static Vector2 customizationScroll;
    private static Vector2 bodyScroll;
    private static string saveName = "My Shader", status = "Choose a preset to apply it. Original Graphics restores the scene.";
    private static readonly float[] artLevels = { 1, .75f, .5f, .25f }, patternSizes = { 1, .5f, 1.5f, 2, 3 }, animationSpeeds = { 0, .25f, .5f, 1, 2 };
    internal static int Quality => ButtonManager.GetButton("Shader Preset Quality")?.OptionIndex ?? 0;
    internal static float Strength => ShaderAtmosphere.Strength(ButtonManager.GetButton("Shader Strength")?.OptionIndex ?? 0);
    internal static bool VrEffects => ButtonManager.GetButton("VR Stylized Effects")?.Enabled == true;

    [MenuButton("Shader Selector", ButtonType.Press, Category = "Visual", Order = 719, Notify = false,
        Description = "Browse built-in looks, load custom shader packs, customize effects and compare with original graphics")]
    public static void Open()
    {
        if (!loaded) Reload();
        CategoryManager.Open("Shaders");
    }
    [MenuButton("Shader Selector Window", ButtonType.Press, Category = "Shaders", Order = 10, Notify = false,
        Description = "Open the desktop customization window and live comparison controls")]
    public static void OpenWindow()
    {
        if (!loaded) Reload();
        GUIManager.Register("Shader Selector", SetVisible, () => visible, Draw, () => window);
        visible = true;
    }
    [MenuButton("Shader Preset", ButtonType.Option, Category = "Settings", ForMods = new[] { "Shader Effects" }, Order = 731, RememberState = false, Notify = false,
        Options = new[] { "Original Graphics", "Zenith Cinematic", "Emerald Dreams", "Neon Afterdark", "Chrome Future", "Golden Paradise", "Inkstorm", "VHS Nightmare", "Frostbite", "Retro Console", "Voidwalker", "Obsidian Ember", "Ocean Glass", "Moonlit Grove", "Candy Voltage", "Noir", "Blueprint", "Thermal Vision", "Night Vision", "Blood Moon", "Reality Fracture", "Midnight Run", "Blacklight", "Dead Silence", "Galaxy Ink", "Aftermath", "Supernova", "Cold Sweat", "Voltage", "Steel Horizon", "Liquid Chrome", "Crimson Dread", "Dimension Shift", "Toxic Hollow", "Graphite Draft", "Print Shop", "Pocket Phosphor", "Paper Cut", "Prism Rim", "Holo Scan", "Solar Flare", "Frozen Time", "Obsidian Glass", "Dreamscape", "Acid Spectrum", "Contour World", "Light Sculpture", "Watercolor World", "Infrared Film", "Negative Space", "Glass Mosaic", "Velvet Night", "Porcelain", "Deep Signal", "Eclipse", "Red Room", "Grave Mist", "Dead Channel", "Night Terror", "Neon Rain", "Arcade Rush", "Hotline", "Ultraviolet", "Event Horizon", "Deep Orbit", "Void Cathedral", "Nebula Drift" })]
    public static void SelectOption()
    {
        FinishCompare();
        int index = ButtonManager.GetButton("Shader Preset")?.OptionIndex ?? 0;
        if (index <= 0 || index > ShaderCatalog.Presets.Count) { Reset(); return; }
        try
        {
            var preset = ShaderCatalog.Presets[index - 1];
            ShaderCatalog.LoadShader(preset);
            Current = preset.Copy(); saveName = preset.Name + " Custom";
            SyncArtControls();
            var custom = ButtonManager.GetButton("Custom Shader Pack");
            if (custom != null) custom.OptionIndex = index <= ShaderCatalog.BuiltInCount ? 0 : index - ShaderCatalog.BuiltInCount;
            ButtonManager.SetEnabled("Shader Effects", true);
            GraphicsModes.RefreshSelector(false);
            status = preset.Name + " | " + preset.Author + "\n" + preset.Description;
        }
        catch (Exception ex)
        {
            Current = null; ButtonManager.SetEnabled("Shader Effects", false);
            ButtonManager.GetButton("Shader Preset")!.OptionIndex = 0;
            status = "Shader pack could not be applied: " + ex.Message;
            CreativeTools.Notice(status);
        }
    }
    [MenuButton("Shader Preset Quality", ButtonType.Option, Category = "Settings", ForMods = new[] { "Shader Effects" }, Order = 732, Notify = false,
        Options = new[] { "Performance", "Balanced", "Ultra" }, Description = "Adjust contact-shadow samples and native shadow quality")]
    public static void SetQuality() => GraphicsModes.RefreshSelector(true);
    [MenuButton("VR Stylized Effects", ButtonType.Toggle, Category = "Settings", ForMods = new[] { "Shader Effects" }, Order = 733, runOption = RunOption.Once, Notify = false,
        Description = "Allow preset pixelation, grain, scanlines and chromatic drift in VR. OFF by default.")]
    public static void EnableVrEffects() => GraphicsModes.RefreshSelector(false);
    [MenuDisable("VR Stylized Effects")]
    public static void DisableVrEffects() => GraphicsModes.RefreshSelector(false);
    [MenuButton("Reload Shader Packs", ButtonType.Press, Category = "Visual", Order = 734, Notify = false,
        Description = "Reload compatible .zenithshader.json packs from Zenith/Shaders")]
    public static void Reload()
    {
        FinishCompare();
        Current = null; ButtonManager.SetEnabled("Shader Effects", false);
        try
        {
            ShaderCatalog.Reload(); loaded = true;
            var button = ButtonManager.GetButton("Shader Preset");
            if (button != null) { button.Attribute.Options = ShaderCatalog.Names; ButtonManager.SetOption(button, 0); }
            var custom = ButtonManager.GetButton("Custom Shader Pack");
            if (custom != null) { custom.Attribute.Options = new[] { "Select Custom Pack" }.Concat(ShaderCatalog.Presets.Skip(ShaderCatalog.BuiltInCount).Select(p => p.Name)).ToArray(); custom.OptionIndex = 0; }
            status = ShaderCatalog.Presets.Count + " presets available. " + ShaderCatalog.Errors.Count + " pack errors.";
        }
        catch (Exception ex) { status = "Shader folder could not be loaded: " + ex.Message; CreativeTools.Notice(status); }
    }
    [MenuButton("Reset Graphics", ButtonType.Press, Category = "Visual", Order = 735, Notify = false,
        Description = "Disable Zenith graphics presets and restore the original scene")]
    public static void Reset()
    {
        comparing = false;
        ButtonManager.SetEnabled("Compare Original", false);
        foreach (string name in new[] { "Shader Effects", "Enhanced Graphics", "Very Low Quality", "Ultra Low Quality", "Optimize Game", "Fullbright", "Ambient Tint", "Hide Fog" }) ButtonManager.SetEnabled(name, false);
        Current = null;
        var button = ButtonManager.GetButton("Shader Preset"); if (button != null && button.OptionIndex != 0) ButtonManager.SetOption(button, 0);
        var custom = ButtonManager.GetButton("Custom Shader Pack"); if (custom != null) custom.OptionIndex = 0;
        status = "Original Graphics restored.";
    }
    private static void SetVisible(bool value) { visible = value; if (!value) FinishCompare(); }
    internal static void StopComparison() { if (comparing) Reset(); }
    private static void FinishCompare()
    {
        if (!comparing) return;
        comparing = false;
        ButtonManager.SetEnabled("Compare Original", false);
        if (Current != null) ButtonManager.SetEnabled("Shader Effects", true);
    }
    private static void Choose(int index)
    {
        FinishCompare();
        var button = ButtonManager.GetButton("Shader Preset");
        if (button == null) return;
        if (button.OptionIndex == index) SelectOption(); else ButtonManager.SetOption(button, index);
    }
    [MenuButton("Custom Shader Pack", ButtonType.Option, Category = "Shaders", Order = 3, RememberState = false, Notify = false,
        Options = new[] { "Select Custom Pack" }, Description = "Choose an imported custom pack. Reload Shader Packs after adding files.")]
    public static void ChooseCustom()
    {
        int index = ButtonManager.GetButton("Custom Shader Pack")?.OptionIndex ?? 0;
        if (index > 0) Choose(index + ShaderCatalog.BuiltInCount);
        else if (ShaderCatalog.Presets.Count <= ShaderCatalog.BuiltInCount) CreativeTools.Notice("Add packs to Zenith/Shaders, then choose Reload Shader Packs.");
    }
    [MenuButton("Original Graphics", ButtonType.Press, Category = "Shaders", Order = 0, Notify = false)]
    public static void Original() => Reset();
    [MenuButton("Current Shader", ButtonType.Press, Category = "Shaders", Order = 1, Notify = false)]
    public static void Info() => CreativeTools.Notice(Current == null ? "Original Graphics" : Current.Name + (ButtonManager.GetButton("Shader Effects")?.Enabled == true ? " | Active" : " | Paused") + "\n" + Current.Description);
    [MenuButton("Compare Original", ButtonType.Toggle, Category = "Shaders", Order = 2, RememberState = false, runOption = RunOption.Once, Notify = false,
        Description = "Temporarily restore original graphics; turn OFF to return to your shader")]
    public static void BeginCompare()
    {
        if (Current == null) { ButtonManager.SetEnabled("Compare Original", false); return; }
        comparing = true;
        ButtonManager.SetEnabled("Shader Effects", false);
    }
    [MenuDisable("Compare Original")]
    public static void EndCompare() => FinishCompare();
    [MenuButton("Save Shader Preset", ButtonType.Press, Category = "Shaders", Order = 4, Notify = false,
        Description = "Save the current shader as a new local preset, then reload the pack list")]
    public static void SaveNative()
    {
        if (Current == null) { CreativeTools.Notice("Select a shader first."); return; }
        try
        {
            string name = Current.Name.Substring(0, Math.Min(56, Current.Name.Length)) + " " + DateTime.Now.ToString("HHmmss");
            ShaderCatalog.Save(Current, name); Reload();
            int index = ShaderCatalog.Presets.FindIndex(p => p.Name == name);
            if (index >= 0) Choose(index + 1);
            CreativeTools.Notice("Custom shader preset saved.");
        }
        catch (Exception ex) { CreativeTools.Notice("Could not save shader: " + ex.Message); }
    }
    [MenuButton("Shader Art Strength", ButtonType.Option, Category = "Shaders", Order = 5, RememberState = false, Notify = false,
        Options = new[] { "100%", "75%", "50%", "25%" }, Description = "Blend the selected art effect with its base shader grade")]
    public static void SetArtStrength()
    {
        if (Current == null) return;
        Current.ArtStrength = artLevels[Mathf.Clamp(ButtonManager.GetButton("Shader Art Strength")?.OptionIndex ?? 0, 0, artLevels.Length - 1)];
        if (!comparing) GraphicsModes.RefreshSelector(false);
    }
    [MenuButton("Shader Pattern Size", ButtonType.Option, Category = "Shaders", Order = 6, RememberState = false, Notify = false,
        Options = new[] { "1x", "0.5x", "1.5x", "2x", "3x" }, Description = "Change the selected shader's pattern, tile or contour size")]
    public static void SetPatternSize()
    {
        if (Current == null) return;
        Current.PatternScale = patternSizes[Mathf.Clamp(ButtonManager.GetButton("Shader Pattern Size")?.OptionIndex ?? 0, 0, patternSizes.Length - 1)];
        if (!comparing) GraphicsModes.RefreshSelector(false);
    }
    [MenuButton("Shader Animation", ButtonType.Option, Category = "Shaders", Order = 7, RememberState = false, Notify = false,
        Options = new[] { "Static", "Slow", "Normal", "Fast", "Very Fast" }, Description = "Control supported shader animation. VR also requires VR Stylized Effects.")]
    public static void SetAnimation()
    {
        if (Current == null) return;
        Current.AnimationSpeed = animationSpeeds[Mathf.Clamp(ButtonManager.GetButton("Shader Animation")?.OptionIndex ?? 0, 0, animationSpeeds.Length - 1)];
        if (!comparing) GraphicsModes.RefreshSelector(false);
    }
    private static void SyncArtControls()
    {
        if (Current == null) return;
        SyncArtOption("Shader Art Strength", Current.ArtStrength, artLevels);
        SyncArtOption("Shader Pattern Size", Current.PatternScale, patternSizes);
        SyncArtOption("Shader Animation", Current.AnimationSpeed, animationSpeeds);
    }
    private static void SyncArtOption(string name, float value, float[] values)
    {
        var button = ButtonManager.GetButton(name);
        if (button == null) return;
        int nearest = 0;
        for (int i = 1; i < values.Length; i++) if (Mathf.Abs(values[i] - value) < Mathf.Abs(values[nearest] - value)) nearest = i;
        button.OptionIndex = nearest;
    }
    private static void Draw()
    { window = MenuHelper.MakeWindow(879430, window, Window, "Shader Selector", GUILayout.Width(500), GUILayout.Height(Mathf.Min(720, Screen.height - 50))); }
    private static void Window(int id)
    {
        bodyScroll = GUILayout.BeginScrollView(bodyScroll, GUILayout.Height(Mathf.Max(180, Mathf.Min(620, Screen.height - 140))));
        MenuHelper.Label(status);
        GUILayout.BeginHorizontal();
        if (MenuHelper.Button("Original Graphics")) Reset();
        if (MenuHelper.Button("Reload Packs")) Reload();
        if (MenuHelper.Button("Close")) SetVisible(false);
        GUILayout.EndHorizontal();
        scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(230));
        for (int i = 0; i < ShaderCatalog.Presets.Count; i++)
        {
            var preset = ShaderCatalog.Presets[i];
            string prefix = Current?.Name == preset.Name ? "> " : "";
            if (MenuHelper.Button(prefix + preset.Name + " â€” " + preset.Author)) Choose(i + 1);
        }
        GUILayout.EndScrollView();
        Option("Shader Preset Quality"); Option("Shader Strength");
        if (Current != null)
        {
            bool held = GUILayout.RepeatButton("Hold To Compare Original", GlobalStyles.Buttonss);
            if (Event.current.type == EventType.Repaint && held != comparing)
            {
                if (held) BeginCompare(); else FinishCompare();
            }
            customizing = MenuHelper.Toggle("Customize Shader", customizing);
            if (customizing) { customizationScroll = GUILayout.BeginScrollView(customizationScroll, GUILayout.Height(180)); Customize(); GUILayout.EndScrollView(); }
            saveName = GUILayout.TextField(saveName, 64);
            if (MenuHelper.Button("Save Custom Preset"))
            {
                try { string path = ShaderCatalog.Save(Current, saveName); status = "Saved " + Path.GetFileName(path) + ". Reload Packs to list it."; }
                catch (Exception ex) { status = "Could not save preset: " + ex.Message; }
            }
        }
        if (XRSettings.enabled) MenuHelper.Label(VrEffects ? "VR stylized effects enabled." : "VR: pixelation, grain, scanlines and chromatic drift are OFF.");
        foreach (string error in ShaderCatalog.Errors.Take(4)) MenuHelper.Label(error);
        GUILayout.EndScrollView();
        GUI.DragWindow(new Rect(0, 0, 500, 26));
    }
    private static void Option(string name)
    {
        var button = ButtonManager.GetButton(name);
        if (button != null && MenuHelper.Button(button.Name + ": " + button.Option)) ButtonManager.ChangeOption(button, 1);
    }
    private static void Customize()
    {
        if (Current == null) return;
        bool changed = false;
        Slider("Exposure", ref Current.Exposure, -2, 2, ref changed);
        Slider("Contrast", ref Current.Contrast, .5f, 2, ref changed);
        Slider("Saturation", ref Current.Saturation, 0, 2, ref changed);
        Slider("Bloom", ref Current.Bloom, 0, 2, ref changed);
        Slider("Contact Shadows", ref Current.ContactShadows, 0, 2, ref changed);
        Slider("Haze", ref Current.Haze, 0, 1, ref changed);
        Slider("Light Shafts", ref Current.SunRays, 0, 2, ref changed);
        Slider("Outlines", ref Current.Outlines, 0, 2, ref changed);
        if (Current.ArtStyle > 0)
        {
            Slider("Art Strength", ref Current.ArtStrength, 0, 1, ref changed);
            Slider("Pattern Scale", ref Current.PatternScale, .5f, 3, ref changed);
            Slider("Animation Speed", ref Current.AnimationSpeed, 0, 2, ref changed);
        }
        if (Current.CelSteps > 0) Slider("Cel Shade Steps", ref Current.CelSteps, 2, 16, ref changed);
        if (Current.Metallic > 0) Slider("Metallic Highlights", ref Current.Metallic, 0, 1, ref changed);
        if (Current.PixelSize > 0) Slider("Pixel Size", ref Current.PixelSize, 0, 16, ref changed);
        if (Current.Palette > 0) Slider("Palette Steps", ref Current.Palette, 2, 32, ref changed);
        if (Current.Chromatic > 0) Slider("Chromatic Drift", ref Current.Chromatic, 0, 4, ref changed);
        if (Current.Grain > 0) Slider("Grain", ref Current.Grain, 0, .2f, ref changed);
        if (Current.Scanlines > 0) Slider("Scanlines", ref Current.Scanlines, 0, .5f, ref changed);
        Slider("Vignette", ref Current.Vignette, 0, .8f, ref changed);
        if (changed)
        {
            SyncArtControls();
            if (!comparing) GraphicsModes.RefreshSelector(false);
        }
    }
    private static void Slider(string label, ref float value, float min, float max, ref bool changed)
    {
        MenuHelper.Label(label + ": " + value.ToString("F2"));
        float next = MenuHelper.Slider(value, min, max);
        if (Mathf.Abs(next - value) > .001f) { value = next; changed = true; }
    }
}
