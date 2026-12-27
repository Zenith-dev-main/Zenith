// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using GorillaLocomotion;
using Photon.Pun;
using UnityEngine;
using Zenith.Stuff;

namespace Zenith.Core.Managers;

internal static class CodeRot
{
    internal enum Effect { None, Identity, Theme, Gravity, Molt, Translation, Budget, Ancient, Memory, Sound, Maintenance, Bloom, Clarity }
    private static readonly System.Random random = new();
    private static readonly string[] mods = { "Rot Fly", "Rot Speed Boost", "Rot Platforms", "Rot Low Gravity", "Rot Grappling Hooks", "Rot Holdables" };
    private static readonly string[] titles = { "Zenith.exe", "Probably Zenith", "Untitled Menu", "Zenith (recovered)" };
    private static readonly string[] messages = { "", "identity could not be verified", "theme borrowed without asking", "decorations forgot gravity", "buttons are shedding", "localization has escaped", "rendering budget exhausted", "last updated: probably", "duplicate title detected", "audio driver is fermenting", "maintenance department online", "cosmetic damage detected", "issue could not be reproduced" };
    private static GTPlayer? owner;
    private static object? room;
    private static bool running;
    private static float nextEvent, eventEnd, nextRefresh, nextBehavior;
    private static int variant;
    internal static Effect Event { get; private set; }
    private static Effect secondary;
    private static string eventMessage = "";
    internal static int Revision { get; private set; }
    internal static int TextMode { get; private set; }
    internal static int Level => ButtonManager.GetButton("Rot Level")?.OptionIndex ?? 0;
    internal static bool Visual => running && Main.IsMenuOpen && Application.isFocused && !UsageTelemetry.ConsentOpen && !CategoryManager.ConfirmingDetected;
    internal static bool Has(Effect effect) => effect != Effect.None && Visual && (Event == effect || secondary == effect);
    internal static bool TextEvent => Has(Effect.Translation);
    internal static string Title(string normal) => Has(Effect.Identity) ? titles[variant % titles.Length] : normal;
    internal static string Message => Visual ? eventMessage : "";
    internal static float Pitch => Has(Effect.Sound) ? .75f + variant * .12f : 1;
    internal static bool NoOutlines => Has(Effect.Budget);
    internal static int Shape => Has(Effect.Ancient) ? 1 : Has(Effect.Molt) ? 2 + variant % 2 : 0;

    [MenuButton("Code Rot", ButtonType.Toggle, Category = "Settings", Order = 80, runOption = RunOption.Once, RememberState = false,
        Description = "Temporary menu chaos and optional variations for selected enabled mods. Turn OFF to restore normal behavior.")]
    public static void Enable()
    {
        running = true;
        owner = GTPlayer.Instance; room = PhotonNetwork.CurrentRoom;
        nextEvent = Time.unscaledTime + 2; nextBehavior = 0;
        Changed();
    }
    [MenuDisable("Code Rot")]
    public static void Disable()
    {
        running = false; Event = secondary = Effect.None; owner = null; room = null;
        variant = 0; nextEvent = eventEnd = nextBehavior = 0;
        MenuFeedback.ResetRotPitch();
        Changed();
    }
    [MenuButton("Rot Level", ButtonType.Option, Category = "Settings", Order = 81, Notify = false,
        Options = new[] { "Stale", "Rotten", "Completely Cooked" })]
    public static void Changed()
    {
        Revision++;
        MenuTextStyle.Changed();
    }
    [MenuButton("Behavior Rot", ButtonType.Toggle, Category = "Settings", Order = 82, DefaultEnabled = true, runOption = RunOption.Once, Notify = false)]
    [MenuDisable("Behavior Rot")]
    public static void BehaviorChanged() => Changed();
    [MenuButton("Rot Fly", ButtonType.Toggle, Category = "Settings", Order = 83, DefaultEnabled = true, runOption = RunOption.Once, Notify = false)]
    [MenuDisable("Rot Fly")]
    public static void FlyChanged() => Changed();
    [MenuButton("Rot Speed Boost", ButtonType.Toggle, Category = "Settings", Order = 84, DefaultEnabled = true, runOption = RunOption.Once, Notify = false)]
    [MenuDisable("Rot Speed Boost")]
    public static void SpeedChanged() => Changed();
    [MenuButton("Rot Platforms", ButtonType.Toggle, Category = "Settings", Order = 85, DefaultEnabled = true, runOption = RunOption.Once, Notify = false)]
    [MenuDisable("Rot Platforms")]
    public static void PlatformsChanged() => Changed();
    [MenuButton("Rot Low Gravity", ButtonType.Toggle, Category = "Settings", Order = 86, runOption = RunOption.Once, Notify = false)]
    [MenuDisable("Rot Low Gravity")]
    public static void GravityChanged() => Changed();
    [MenuButton("Rot Grappling Hooks", ButtonType.Toggle, Category = "Settings", Order = 87, runOption = RunOption.Once, Notify = false)]
    [MenuDisable("Rot Grappling Hooks")]
    public static void GrappleChanged() => Changed();
    [MenuButton("Rot Holdables", ButtonType.Toggle, Category = "Settings", Order = 88, runOption = RunOption.Once, Notify = false, Description = "Vary local premade holdables. Sharing pauses the cosmetic effect.")]
    [MenuDisable("Rot Holdables")]
    public static void HoldablesChanged() => Changed();
    [MenuButton("Shuffle Affected Mods", ButtonType.Press, Category = "Settings", Order = 89, Notify = false)]
    public static void Shuffle()
    {
        bool any = false;
        for (int i = 0; i < mods.Length; i++)
        {
            bool enabled = random.Next(2) == 0;
            any |= enabled;
            ButtonManager.SetEnabled(mods[i], enabled);
        }
        if (!any) ButtonManager.SetEnabled(mods[random.Next(mods.Length)], true);
        Changed();
    }
    internal static void Tick()
    {
        if (!running) return;
        float now = Time.unscaledTime;
        if (owner != GTPlayer.Instance || !ReferenceEquals(room, PhotonNetwork.CurrentRoom))
        {
            owner = GTPlayer.Instance; room = PhotonNetwork.CurrentRoom;
            Event = secondary = Effect.None; variant = 0; nextEvent = now + 4; nextBehavior = now + 4;
            MenuFeedback.ResetRotPitch(); Changed();
        }
        if (!Application.isFocused || GTPlayer.Instance == null)
        {
            if (Event != Effect.None) { Event = secondary = Effect.None; MenuFeedback.ResetRotPitch(); Changed(); }
            nextEvent = now + 4;
            return;
        }
        if (now >= nextBehavior)
        {
            variant = random.Next(4); nextBehavior = now + 8 + random.Next(9);
            if (Main.IsMenuOpen) Main.RequestRefresh();
        }
        if (!Visual)
        {
            if (Event != Effect.None) { Event = secondary = Effect.None; MenuFeedback.ResetRotPitch(); Changed(); }
            return;
        }
        if (Event != Effect.None && now >= eventEnd)
        {
            Event = secondary = Effect.None; nextEvent = now + 8 + random.Next(13) - Level * 2;
            MenuFeedback.ResetRotPitch(); Changed();
        }
        else if (Event == Effect.None && now >= nextEvent)
        {
            Event = (Effect)random.Next(1, 13); TextMode = random.Next(1, 9);
            secondary = Level == 2 && Event != Effect.Clarity ? random.Next(4) switch { 0 => Effect.Identity, 1 => Effect.Theme, 2 => Effect.Molt, _ => Effect.Sound } : Effect.None;
            if (secondary == Event || Event == Effect.Ancient && secondary == Effect.Molt) secondary = Effect.None;
            eventMessage = messages[(int)Event] + (secondary == Effect.None ? "" : " / " + messages[(int)secondary]);
            eventEnd = now + 4 + Level * 2;
            Changed();
        }
        if (Has(Effect.Gravity) && now >= nextRefresh)
        {
            nextRefresh = now + .5f;
            Main.RequestRefresh();
        }
    }
    internal static bool Affects(string name) => running && Application.isFocused && GTPlayer.Instance != null &&
        ButtonManager.GetButton("Behavior Rot")?.Enabled == true && ButtonManager.GetButton(name)?.Enabled == true;
    internal static float Factor(string name)
    {
        if (!Affects(name)) return 1;
        float wave = .5f + .5f * Mathf.Sin(Time.unscaledTime * .8f);
        if (name == "Rot Low Gravity") return Mathf.Lerp(.8f, 1.15f, wave);
        return variant switch { 0 => .8f, 1 => Mathf.Lerp(.85f, 1.15f, wave), 2 => 1.15f, _ => .65f };
    }
    internal static Vector3 PlatformScale(Vector3 scale)
    {
        if (!Affects("Rot Platforms")) return scale;
        return Vector3.Scale(scale, variant switch { 0 => new Vector3(1.25f, 1, 1.25f), 1 => new Vector3(1.5f, 1, 1), 2 => new Vector3(1, 1, 1.5f), _ => new Vector3(1.4f, .8f, 1.1f) });
    }
    private static bool LocalHoldable => Affects("Rot Holdables") && ButtonManager.GetButton("Networked Holdables")?.Enabled != true;
    internal static float HoldableFactor => LocalHoldable ? variant switch { 0 => .65f, 1 => 1.4f, 2 => 1.8f, _ => 1 } : 1;
    internal static Quaternion HoldableRotation => LocalHoldable ? Quaternion.Euler(0, 0, variant == 3 ? 35 : 0) : Quaternion.identity;
    internal static string Behavior(string key) => key switch
    {
        "Fly (X)" when Affects("Rot Fly") => variant == 1 ? "Rot: Pulsing" : variant == 3 ? "Rot: Precision" : "Rot: Cruise",
        "Speed Boost" when Affects("Rot Speed Boost") => "Rot: Variable boost",
        "Platforms" when Affects("Rot Platforms") => "Rot: Next placement varies",
        "Low Gravity" when Affects("Rot Low Gravity") => "Rot: Drifting gravity",
        "Grappling Hooks" when Affects("Rot Grappling Hooks") => "Rot: Variable reel",
        "Equip Premade Holdable" when Affects("Rot Holdables") => LocalHoldable ? "Rot: Odd proportions" : "Rot: Paused while sharing",
        _ => ""
    };
    internal static Color Tint(Color color)
    {
        if (!Visual) return color;
        if (Has(Effect.Theme)) return Color.Lerp(color, Color.HSVToRGB((variant * .22f + .3f) % 1, .65f, Mathf.Clamp(color.maxColorComponent, .03f, .9f)), .55f);
        if (Has(Effect.Ancient)) return Color.Lerp(color, new Color(.04f, .14f, .07f), .6f);
        return color;
    }
    internal static void Click()
    {
        if (Visual && Event == Effect.Maintenance) { Revision++; Main.RequestRefresh(); }
    }
}
