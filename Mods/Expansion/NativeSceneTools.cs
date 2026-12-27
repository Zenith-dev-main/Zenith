// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core.AGUI.GUIHelpers;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;
using Zenith.Mods.Safety;
using UnityEngine;
namespace Zenith.Mods.Expansion;
internal sealed class NativeSceneTools : ExpansionWindowFeature
{
    private readonly List<GameObject> preview = new();
    private static readonly string[] Modes = { "Impact Sound Sequencer", "Water Splash Brush", "Custom Projectile Formation Designer", "Elevator Director", "Hit Target Director", "PaintBrawl Match Director" };
    private GRElevator[] lifts = Array.Empty<GRElevator>();
    private HitTargetNetworkState[] targets = Array.Empty<HitTargetNetworkState>();
    private int sent, sound = 66, count = 8;
    private bool Director => Mode is "Elevator Director" or "Hit Target Director" or "PaintBrawl Match Director";
    private Vector2 scroll;

    protected override void Setup() => OpenWindow(872300 + Array.IndexOf(Modes, Mode), Mode);

    protected override void Tick()
    {
        if (Time.unscaledTime < nextAction) return;
        if (Director)
        {
            nextAction = Time.unscaledTime + 2;
            if (Mode == "Elevator Director") lifts = FindObjectsByType<GRElevator>(FindObjectsSortMode.None);
            if (Mode == "Hit Target Director") targets = FindObjectsByType<HitTargetNetworkState>(FindObjectsSortMode.None);
            return;
        }

        if (Core.Main.IsMenuOpen || sent >= 64) return;
        var point = CreativeTools.Right.position;
        if (Mode == "Water Splash Brush")
        {
            if (!GunLib.UpdateGun(GunLib.AimHand, GunLib.AimPressed, GunLib.SelectPressed, out point)) return;
        }
        else if (!RG) return;
        nextAction = Time.unscaledTime + .5f;
        switch (Mode)
        {
            case "Impact Sound Sequencer": if (sound < GorillaLocomotion.GTPlayer.Instance.materialData.Count) { VRRig.LocalRig.PlayHandTapLocal(sound, false, 0.25f); sent++; } break;
            case "Water Splash Brush":
                var water = GorillaLocomotion.GTPlayer.Instance.waterParams;
                if (water != null && water.splashEffect != null && ObjectPools.instance != null)
                {
                    var effect = ObjectPools.instance.Instantiate(water.splashEffect, point, Quaternion.identity, 0.3f);
                    if (effect != null && effect.TryGetComponent<WaterSplashEffect>(out var splash)) { splash.PlayEffect(false, true, 0.3f); sent++; }
                }
                break;
            case "Custom Projectile Formation Designer":
                Formation(point); sent++; break;
        }
    }
    private void Formation(Vector3 center)
    {
        while (preview.Count < count) preview.Add(Shape("Formation Preview", PrimitiveType.Sphere, center, Vector3.one * 0.04f));
        for (int i = 0; i < preview.Count; i++) preview[i].SetActive(i < count);
        for (int i = 0; i < count; i++)
        {
            float angle = i * Mathf.PI * 2f / count;
            preview[i].transform.position = center + CreativeTools.Head.rotation * new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * 0.4f;
        }
    }
    protected override void Window(int id)
    {
        if (Director)
        {
            if (!ExperimentalRoomGuard.Allowed(true)) { MenuHelper.Label("Host a private MODDED room to use this director."); GUI.DragWindow(); return; }
        }
        else
        {
            MenuHelper.Label(Mode == "Water Splash Brush" ? "Aim and select a surface." : "Hold right grip or RMB.");
            MenuHelper.Label("Local effects: " + sent + " / 64");
            if (MenuHelper.Button("Reset Counter")) sent = 0;
        }
        if (Mode == "Custom Projectile Formation Designer")
        {
            count = Mathf.RoundToInt(MenuHelper.Slider(count, 3, 24));
            if (MenuHelper.Button("Preview Formation At Hand")) Formation(CreativeTools.Right.position);
            if (MenuHelper.Button("Export Formation"))
            {
                Formation(CreativeTools.Right.position);
                var points = preview.Take(count).Where(p => p != null).Select(p => new[] { p.transform.position.x - CreativeTools.Right.position.x, p.transform.position.y - CreativeTools.Right.position.y, p.transform.position.z - CreativeTools.Right.position.z });
                System.IO.File.WriteAllText(System.IO.Path.Combine(FileManager.RootFolder, "ProjectileFormation.json"), Newtonsoft.Json.JsonConvert.SerializeObject(points));
            }
        }
        if (Mode == "Impact Sound Sequencer") { sound = Mathf.RoundToInt(MenuHelper.Slider(sound, 0, 300)); MenuHelper.Label("Local hand-tap sound ID: " + sound); }
        if (Mode == "Elevator Director")
        {
            if (lifts.Length == 0) MenuHelper.Label("No active elevators here.");
            scroll = GUILayout.BeginScrollView(scroll);
            foreach (var lift in lifts)
            {
                if (lift == null) continue;
                MenuHelper.Label(lift.name);
                if (Command("Open")) lift.PressButton(4);
                if (Command("Close")) lift.PressButton(5);
                for (int i = 1; i <= 3; i++) if (Command("Floor " + i)) lift.PressButton(i);
            }
            GUILayout.EndScrollView();
        }
        if (Mode == "Hit Target Director")
        {
            if (targets.Length == 0) MenuHelper.Label("No active hit targets here.");
            scroll = GUILayout.BeginScrollView(scroll);
            foreach (var target in targets)
                if (target != null && Command("Hit " + target.name)) target.TargetHit(target.transform.position, Vector3.up);
            GUILayout.EndScrollView();
        }
        if (Mode == "PaintBrawl Match Director")
        {
            if (GorillaGameManager.instance is GorillaPaintbrawlManager paint)
            {
                if (Command("Reset Match")) paint.ResetGame();
                if (Command("Randomize Teams")) paint.RandomizeTeams();
            }
            else MenuHelper.Label("Join a PaintBrawl match first.");
        }
        GUI.DragWindow();
    }

    private static bool Command(string label) => MenuHelper.Button(label) && ExperimentalRoomGuard.Allowed(true) && NetworkSafety.TryRPC();

    protected override void Cleanup()
    {
        if (Mode == "Water Splash Brush") GunLib.Hide();
        base.Cleanup();
    }

    [MenuButton("Impact Sound Sequencer", ButtonType.Toggle, Category = "Spammers", Order = 1407, runOption = RunOption.Once, Controls = "(RG)", Description = "Local effect. Hold grip with the menu closed.")]
    public static void Start7() => Enable<NativeSceneTools>("Impact Sound Sequencer");
    [MenuDisable("Impact Sound Sequencer")]
    public static void Stop7() => Disable("Impact Sound Sequencer");
    [MenuButton("Water Splash Brush", ButtonType.Toggle, Category = "Spammers", Order = 1408, runOption = RunOption.Once, Controls = "(RG)(RT)", Description = "Local effect. Hold grip with the menu closed.")]
    public static void Start8() => Enable<NativeSceneTools>("Water Splash Brush");
    [MenuDisable("Water Splash Brush")]
    public static void Stop8() => Disable("Water Splash Brush");
    [MenuButton("Custom Projectile Formation Designer", ButtonType.Toggle, Category = "Spammers", Order = 1409, runOption = RunOption.Once, Controls = "(RG)", Description = "Local effect. Hold grip with the menu closed.")]
    public static void Start9() => Enable<NativeSceneTools>("Custom Projectile Formation Designer");
    [MenuDisable("Custom Projectile Formation Designer")]
    public static void Stop9() => Disable("Custom Projectile Formation Designer");
    [MenuButton("Elevator Director", ButtonType.Toggle, Category = "OP", Order = 1410, runOption = RunOption.Once, RememberState = false, Description = "Host-only control for the corresponding scene in private MODDED rooms.")]
    public static void Start10() => Enable<NativeSceneTools>("Elevator Director");
    [MenuDisable("Elevator Director")]
    public static void Stop10() => Disable("Elevator Director");
    [MenuButton("Hit Target Director", ButtonType.Toggle, Category = "OP", Order = 1412, runOption = RunOption.Once, RememberState = false, Description = "Host-only control for the corresponding scene in private MODDED rooms.")]
    public static void Start12() => Enable<NativeSceneTools>("Hit Target Director");
    [MenuDisable("Hit Target Director")]
    public static void Stop12() => Disable("Hit Target Director");
    [MenuButton("PaintBrawl Match Director", ButtonType.Toggle, Category = "OP", Order = 1413, runOption = RunOption.Once, RememberState = false, Description = "Host-only control for the corresponding scene in private MODDED rooms.")]
    public static void Start13() => Enable<NativeSceneTools>("PaintBrawl Match Director");
    [MenuDisable("PaintBrawl Match Director")]
    public static void Stop13() => Disable("PaintBrawl Match Director");
}
