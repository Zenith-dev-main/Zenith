// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using UnityEngine.XR;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Mods.Expansion;
using Zenith.Mods.Safety;
using Zenith.Mods.Spammers;
using Zenith.Stuff;

namespace Zenith.Mods.OP;

internal sealed class ProjectileExpansion : BetaFeature
{
    private static readonly string[] Modes = { "Snowball Hail", "Snowball Orbit", "Snowball Airburst", "Throwable Spread", "Throwable Arc Preview", "Water Arc Gun", "Water Ring" };
    private static bool networkedWater;
    private LineRenderer? arc;
    private GameObject? orbit;
    private bool held;
    private int burst, ringStep, spreadStep;
    private float burstUntil, nextNotice;

    private static void Start(string name)
    {
        foreach (string mode in Modes) if (mode != name) ButtonManager.SetEnabled(mode, false);
        Enable<ProjectileExpansion>(name);
    }

    [MenuButton("Snowball Hail", ButtonType.Toggle, Category = "OP", Order = 330, runOption = RunOption.Once, Controls = "(RT/LMB)", Description = "Hold fire for bounded upward snowball throws that fall back down.")]
    public static void Hail() => Start("Snowball Hail");
    [MenuDisable("Snowball Hail")]
    public static void StopHail() => Disable("Snowball Hail");
    [MenuButton("Snowball Orbit", ButtonType.Toggle, Category = "OP", Order = 331, runOption = RunOption.Once, Controls = "(RT/LMB)", Description = "Show an orbiting local snowball preview, then release a native snowball when fired.")]
    public static void Orbit() => Start("Snowball Orbit");
    [MenuDisable("Snowball Orbit")]
    public static void StopOrbit() => Disable("Snowball Orbit");
    [MenuButton("Snowball Airburst", ButtonType.Toggle, Category = "OP", Order = 332, runOption = RunOption.Once, Controls = "(RT/LMB)", Description = "Fire a three-shot snowball burst at the game's allowed release interval.")]
    public static void Airburst() => Start("Snowball Airburst");
    [MenuDisable("Snowball Airburst")]
    public static void StopAirburst() => Disable("Snowball Airburst");
    [MenuButton("Throwable Spread", ButtonType.Toggle, Category = "OP", Order = 333, runOption = RunOption.Once, Controls = "(RT/LMB)", Description = "Fire the selected throwable in a bounded alternating cone pattern.")]
    public static void Spread() => Start("Throwable Spread");
    [MenuDisable("Throwable Spread")]
    public static void StopSpread() => Disable("Throwable Spread");
    [MenuButton("Throwable Arc Preview", ButtonType.Toggle, Category = "OP", Order = 334, runOption = RunOption.Once, Description = "Show a local ballistic path from the selected hand.")]
    public static void Preview() => Start("Throwable Arc Preview");
    [MenuDisable("Throwable Arc Preview")]
    public static void StopPreview() => Disable("Throwable Arc Preview");
    [MenuButton("Water Arc Gun", ButtonType.Toggle, Category = "OP", Order = 335, runOption = RunOption.Once, Controls = "(RT/LMB)", Description = "Fire a splash along a short arc. Local by default; network mode is private-room only.")]
    public static void WaterArc() => Start("Water Arc Gun");
    [MenuDisable("Water Arc Gun")]
    public static void StopWaterArc() => Disable("Water Arc Gun");
    [MenuButton("Water Ring", ButtonType.Toggle, Category = "OP", Order = 336, runOption = RunOption.Once, Controls = "(RT/LMB)", Description = "Sweep a ring of splashes around you. Local by default; network mode is private-room only.")]
    public static void Ring() => Start("Water Ring");
    [MenuDisable("Water Ring")]
    public static void StopRing() => Disable("Water Ring");
    [MenuButton("Water Patterns Mode", ButtonType.Option, Category = "Settings", Order = 468, Options = new[] { "Local", "Networked" }, ForMods = new[] { "Water Arc Gun", "Water Ring" }, Notify = false)]
    public static void SetWaterMode() => networkedWater = ButtonManager.GetButton("Water Patterns Mode")?.OptionIndex == 1;

    protected override void Setup()
    {
        if (Mode == "Throwable Arc Preview") arc = Line("Throwable Arc", 24);
        if (Mode == "Snowball Orbit") orbit = Shape("Snowball Orbit Preview", PrimitiveType.Sphere, CreativeTools.Right.position, Vector3.one * 0.08f);
    }

    protected override void Tick()
    {
        float now = Time.unscaledTime;
        Transform hand = CreativeTools.Right;
        Vector3 origin = hand.position, forward = hand.forward;
        if (Mode == "Throwable Arc Preview")
        {
            if (arc == null) return;
            Vector3 velocity = forward * 8f + CreativeTools.Body.linearVelocity;
            for (int i = 0; i < 24; i++)
            {
                float t = i * 0.08f;
                arc.SetPosition(i, origin + velocity * t + Physics.gravity * (0.5f * t * t));
            }
            return;
        }
        if (orbit != null) orbit.transform.position = origin + new Vector3(Mathf.Cos(now * 2f), Mathf.Sin(now * 2f), 0f) * 0.25f;
        bool firing = GunLib.SelectPressed && (XRSettings.isDeviceActive || ModInput.DesktopAllowed && Application.isFocused) && !Zenith.Core.Main.IsMenuOpen && !Zenith.Core.Main.TextInputActive;
        bool edge = CreativeTools.Pressed(firing, ref held);
        if (Mode == "Snowball Airburst" && edge) { burst = 3; burstUntil = now + 3f; }
        if (Mode == "Snowball Airburst" && burst > 0 && now >= nextAction)
        {
            if (now > burstUntil) { burst = 0; return; }
            nextAction = now + 0.27f;
            if (Throw(ProjectileCatalog.Find("Snowball", false), forward * 8f + RandomSide() * 0.5f)) burst--;
            return;
        }
        if (!firing || now < nextAction) return;
        nextAction = now + 0.27f;
        if (Mode is "Water Arc Gun" or "Water Ring") { Water(now, origin, forward); return; }
        if (Mode == "Snowball Hail") Throw(ProjectileCatalog.Find("Snowball", false), Vector3.up * 6f + RandomSide() * 2f);
        else if (Mode == "Snowball Orbit") Throw(ProjectileCatalog.Find("Snowball", false), forward * 8f);
        else if (Mode == "Throwable Spread")
        {
            float angle = (spreadStep++ % 5 - 2) * 0.12f;
            Throw(ProjectileCatalog.Selected, (forward + hand.right * angle + hand.up * Mathf.Abs(angle) * 0.25f).normalized * 8f);
        }
    }

    private static Vector3 RandomSide() => new(UnityEngine.Random.Range(-1f, 1f), 0f, UnityEngine.Random.Range(-1f, 1f));

    private bool Throw(ProjectileCatalog.Entry? entry, Vector3 velocity)
    {
        if (ProjectileCatalog.Release(entry, false, velocity)) return true;
        if (ProjectileCatalog.LocalFallbackAvailable)
        {
            LocalProjectileFallback.Spawn(false, CreativeTools.Right.position, CreativeTools.Body.linearVelocity + velocity);
            return true;
        }
        if (Time.unscaledTime >= nextNotice) { nextNotice = Time.unscaledTime + 4f; CreativeTools.Notice(ProjectileCatalog.Status); }
        return false;
    }

    private void Water(float now, Vector3 origin, Vector3 forward)
    {
        Vector3 point;
        if (Mode == "Water Arc Gun")
        {
            const float t = 0.45f;
            point = origin + (forward * 6f + Vector3.up * 2f) * t + Physics.gravity * (0.5f * t * t);
        }
        else
        {
            float angle = ringStep++ * Mathf.PI / 4f;
            point = CreativeTools.Position + new Vector3(Mathf.Cos(angle), 0.15f, Mathf.Sin(angle)) * 1.1f;
        }
        bool useNetwork = networkedWater && ExperimentalRoomGuard.Allowed(true) && NetworkSafety.TryRPC();
        WaterEffects.Splash(point, Quaternion.identity, 0.5f, 0.25f, Local: !useNetwork);
    }

    protected override void Cleanup()
    {
        ProjectileCatalog.CancelPending();
        GunLib.Hide();
    }
}
