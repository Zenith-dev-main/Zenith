// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;
using UnityEngine;

namespace Zenith.Mods.Fun;

internal sealed class PlayerColorModes : BetaFeature
{
    private static readonly string[] Names = { "RGB Monke", "RGB Monke Network", "Rainbow Model", "Galaxy Monke", "Ghost Color Fade", "Ember Color" };
    private readonly MaterialPropertyBlock original = new();
    private readonly MaterialPropertyBlock tint = new();
    private VRRig? rig;
    private SkinnedMeshRenderer? skin;
    private Color originalColor;
    private float nextColor;

    [MenuButton("RGB Monke", ButtonType.Toggle, Category = "Fun", Order = 460, runOption = RunOption.Once, Description = "Cycle your local rig color.")]
    public static void EnableRgb() => Start(Names[0]);
    [MenuDisable("RGB Monke")]
    public static void DisableRgb() => Disable(Names[0]);

    [MenuButton("RGB Monke Network", ButtonType.Toggle, Category = "Fun", Order = 461, runOption = RunOption.Once, Description = "Cycle your player color through the game's normal color update.")]
    public static void EnableNetwork() => Start(Names[1]);
    [MenuDisable("RGB Monke Network")]
    public static void DisableNetwork() => Disable(Names[1]);

    [MenuButton("Rainbow Model", ButtonType.Toggle, Category = "Fun", Order = 462, runOption = RunOption.Once, Description = "Cycle a bright rainbow tint on your local rig.")]
    public static void EnableRainbow() => Start(Names[2]);
    [MenuDisable("Rainbow Model")]
    public static void DisableRainbow() => Disable(Names[2]);

    [MenuButton("Galaxy Monke", ButtonType.Toggle, Category = "Fun", Order = 463, runOption = RunOption.Once, Description = "Cycle a dark blue and violet tint on your local rig.")]
    public static void EnableGalaxy() => Start(Names[3]);
    [MenuDisable("Galaxy Monke")]
    public static void DisableGalaxy() => Disable(Names[3]);

    [MenuButton("Ghost Color Fade", ButtonType.Toggle, Category = "Fun", Order = 464, runOption = RunOption.Once, Description = "Fade your avatar between black and an icy tint using normal game color updates.")]
    public static void EnableGhostFade() => Start(Names[4]);
    [MenuDisable("Ghost Color Fade")]
    public static void DisableGhostFade() => Disable(Names[4]);
    [MenuButton("Ember Color", ButtonType.Toggle, Category = "Fun", Order = 465, runOption = RunOption.Once, Description = "Pulse your avatar dark-red and orange using normal game color updates.")]
    public static void EnableEmber() => Start(Names[5]);
    [MenuDisable("Ember Color")]
    public static void DisableEmber() => Disable(Names[5]);

    private static void Start(string name)
    {
        foreach (string other in Names)
            if (other != name) ButtonManager.SetEnabled(other, false);
        Enable<PlayerColorModes>(name);
    }

    protected override void Setup()
    {
        rig = VRRig.LocalRig;
        skin = rig?.mainSkin;
        if (skin == null) { Unavailable("Local rig is not ready."); return; }
        originalColor = rig!.playerColor;
        skin.GetPropertyBlock(original);
    }

    protected override void Tick()
    {
        if (rig == null || skin == null || rig != VRRig.LocalRig) { Unavailable("Local rig changed."); return; }
        float t = Time.unscaledTime;
        Color color = Mode switch
        {
            "Rainbow Model" => Color.HSVToRGB(Mathf.Repeat(t * .17f, 1f), .85f, 1f),
            "Ghost Color Fade" => Color.Lerp(Color.black, new Color(.75f, .9f, 1f), .5f + .5f * Mathf.Sin(t * .7f)),
            "Ember Color" => Color.Lerp(new Color(.15f, .005f, 0), new Color(1f, .4f, .02f), .5f + .5f * Mathf.Sin(t * 2f)),
            "Galaxy Monke" => Color.Lerp(new Color(.08f, .06f, .28f), new Color(.55f, .12f, .75f), (Mathf.Sin(t * 1.3f) + 1f) * .5f),
            _ => Color.HSVToRGB(Mathf.Repeat(t * .12f, 1f), .9f, .9f)
        };
        if (Mode == Names[1] || Mode == Names[4] || Mode == Names[5])
        {
            if (t < nextColor || GorillaTagger.Instance == null) return;
            nextColor = t + (Mode == Names[1] ? .25f : 1f);
            GorillaTagger.Instance.UpdateColor(color.r, color.g, color.b);
            return;
        }
        skin.GetPropertyBlock(tint);
        tint.SetColor("_Color", color);
        tint.SetColor("_BaseColor", color);
        skin.SetPropertyBlock(tint);
    }

    protected override void Cleanup()
    {
        if (skin != null) skin.SetPropertyBlock(original);
        if ((Mode == Names[1] || Mode == Names[4] || Mode == Names[5]) && GorillaTagger.Instance != null)
            GorillaTagger.Instance.UpdateColor(originalColor.r, originalColor.g, originalColor.b);
    }
}
