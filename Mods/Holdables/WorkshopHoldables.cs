// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Mods.Movement;
using Zenith.Mods.Settings;
using Zenith.Stuff;
using UnityEngine;
namespace Zenith.Mods.Holdables;

internal sealed class WorkshopHoldables : BetaFeature
{
    private Transform? tool;
    private int handIndex = -1;
    private TextMesh? readout;
    private LineRenderer? guide;
    private AudioSource? audio;
    private AudioClip? tone;
    private float nextText, nextTone;
    protected override void Setup()
    {
        tool = Shape("Workshop Handle", PrimitiveType.Cube, CreativeTools.Right.position, new Vector3(.035f, .11f, .025f)).transform;
        readout = Label(Mode, CreativeTools.Right.position, .008f);
        guide = Line("Workshop Guide", Mode == "Drawing Compass" ? 48 : 3, Mode == "Drawing Compass");
        if (Mode == "Tuning Fork")
        {
            SoundboardManager.Stopped += StopTone;
            tone = AudioClip.Create("Zenith Tuning Fork", 22050, 1, 44100, false);
            var samples = new float[22050];
            for (int i = 0; i < samples.Length; i++) samples[i] = Mathf.Sin(i * Mathf.PI * 880f / 44100f) * Mathf.Exp(-i / 5000f) * .2f;
            tone.SetData(samples, 0); audio = tool.gameObject.AddComponent<AudioSource>(); audio.spatialBlend = 1f; audio.maxDistance = 4f;
        }
    }
    protected override void Tick()
    {
        var hand = ExpansionPreferences.LeftHand ? CreativeTools.Left : CreativeTools.Right;
        tool!.SetPositionAndRotation(hand.TransformPoint(ExpansionPreferences.HoldableOffset), hand.rotation * Quaternion.Euler(ExpansionPreferences.HoldableRotation));
        HandTools.UpdateHand(this, Mode, ref handIndex);
        readout!.transform.SetPositionAndRotation(tool.position + tool.up * .12f, CreativeTools.Head.rotation);
        bool refresh = Time.unscaledTime >= nextText;
        string value = Mode;
        var origin = tool.position;
        switch (Mode)
        {
            case "Laser Distance Meter":
                bool hit = Physics.Raycast(origin, tool.forward, out var target, 100f, NoClipState.CollisionLayers, QueryTriggerInteraction.Ignore);
                guide!.SetPosition(0, origin); guide.SetPosition(1, hit ? target.point : origin + tool.forward * 10f); guide.SetPosition(2, hit ? target.point : origin + tool.forward * 10f);
                if (refresh) value = hit ? target.distance.ToString("F2") + " m" : "No surface within 100 m";
                break;
            case "Protractor":
                guide!.SetPosition(0, origin + CreativeTools.Left.forward * .25f); guide.SetPosition(1, origin); guide.SetPosition(2, origin + CreativeTools.Right.forward * .25f);
                if (refresh) value = Vector3.Angle(CreativeTools.Left.forward, CreativeTools.Right.forward).ToString("F1") + " degrees";
                break;
            case "Plumb Bob":
                bool floor = Physics.Raycast(origin, Vector3.down, out var ground, 30f, NoClipState.CollisionLayers, QueryTriggerInteraction.Ignore);
                var bottom = floor ? ground.point : origin + Vector3.down * 3f;
                guide!.SetPosition(0, origin); guide.SetPosition(1, bottom); guide.SetPosition(2, bottom);
                if (refresh) value = floor ? "Drop: " + ground.distance.ToString("F2") + " m" : "No ground within 30 m";
                break;
            case "Drawing Compass":
                float radius = Mathf.Clamp(Vector3.Distance(CreativeTools.Left.position, CreativeTools.Right.position), .05f, 2f);
                CreativeTools.Circle(guide!, origin, tool.up, radius);
                if (refresh) value = "Radius: " + radius.ToString("F2") + " m";
                break;
            case "Tuning Fork":
                guide!.SetPosition(0, tool.position + tool.rotation * new Vector3(-.025f, .04f, 0)); guide.SetPosition(1, tool.position + tool.rotation * new Vector3(0, -.01f, 0)); guide.SetPosition(2, tool.position + tool.rotation * new Vector3(.025f, .04f, 0));
                if (CreativeTools.Pressed(A || InputLib.RightTrigger || Vector3.Distance(CreativeTools.Left.position, CreativeTools.Right.position) < .1f, ref primary) && HoldableFeedback.AllowInput && Time.unscaledTime >= nextTone)
                { nextTone = Time.unscaledTime + .6f; audio!.PlayOneShot(tone); }
                value = "440 Hz / A4";
                break;
        }
        if (refresh) { nextText = Time.unscaledTime + .1f; readout.text = value; }
    }
    private void StopTone()
    {
        if (audio != null) audio.Stop();
    }
    protected override void Cleanup()
    {
        SharedHoldables.RemoveOwner(this);
        SoundboardManager.Stopped -= StopTone;
        StopTone();
        if (tone != null) Destroy(tone);
    }
    [MenuButton("Laser Distance Meter", ButtonType.Toggle, Category = "Holdables", Order = 3600, runOption = RunOption.Once, Description = "Handheld laser measurement to the surface you point at. Local readout.")]
    public static void StartLaser() => HandTools.Equip<WorkshopHoldables>("Laser Distance Meter");
    [MenuDisable("Laser Distance Meter")] public static void StopLaser() => Disable("Laser Distance Meter");
    [MenuButton("Protractor", ButtonType.Toggle, Category = "Holdables", Order = 3601, runOption = RunOption.Once, Description = "Measure the angle between your two controller directions.")]
    public static void StartProtractor() => HandTools.Equip<WorkshopHoldables>("Protractor");
    [MenuDisable("Protractor")] public static void StopProtractor() => Disable("Protractor");
    [MenuButton("Plumb Bob", ButtonType.Toggle, Category = "Holdables", Order = 3602, runOption = RunOption.Once, Description = "A vertical gravity guide with ground-clearance measurement.")]
    public static void StartPlumb() => HandTools.Equip<WorkshopHoldables>("Plumb Bob");
    [MenuDisable("Plumb Bob")] public static void StopPlumb() => Disable("Plumb Bob");
    [MenuButton("Drawing Compass", ButtonType.Toggle, Category = "Holdables", Order = 3603, runOption = RunOption.Once, Description = "Use hand spacing to lay out a measured circle in the world.")]
    public static void StartCompass() => HandTools.Equip<WorkshopHoldables>("Drawing Compass");
    [MenuDisable("Drawing Compass")] public static void StopCompass() => Disable("Drawing Compass");
    [MenuButton("Tuning Fork", ButtonType.Toggle, Category = "Holdables", Order = 3604, runOption = RunOption.Once, Controls = "Tap hands / A / RT", Description = "A locally audible A4 tuning fork with a decaying synthesized tone.")]
    public static void StartFork() => HandTools.Equip<WorkshopHoldables>("Tuning Fork");
    [MenuDisable("Tuning Fork")] public static void StopFork() => Disable("Tuning Fork");
}
