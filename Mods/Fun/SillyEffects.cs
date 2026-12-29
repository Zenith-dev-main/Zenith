// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Libraries;
using Zenith.Stuff;
using UnityEngine;
using GorillaLocomotion;
using Object = UnityEngine.Object;
using UnityEngine.InputSystem;
using Zenith.Libraries.Notifications;

namespace Zenith.Mods.Fun;

public static class SillyEffects
{
    private static readonly Dictionary<string, ParticleSystem> Effects = new();

    [MenuButton("Silly Controls", ButtonType.Press, Category = "Fun", Order = 459, Controls = "(Left Grab + X)")]
    public static void Controlsss()
    {
        NotifyLib.SendNotificationALL("Fixed Control settings for ALL: Left Grab, VR. X PC", 1000);
    }

    [MenuButton("Lemon Stream", ButtonType.Toggle, Category = "Fun", Order = 460, runOption = RunOption.Once)]
    public static void LemonStream() => Enable("Lemon Stream", new Color(1f, .85f, .1f), .06f, 3f, 45f);

    [MenuButton("Mud Drop", ButtonType.Toggle, Category = "Fun", Order = 461, runOption = RunOption.Once)]
    public static void MudDrop() => Enable("Mud Drop", new Color(.35f, .18f, .07f), .18f, 1f, 5f);

    [MenuButton("Slime Spray", ButtonType.Toggle, Category = "Fun", Order = 462, runOption = RunOption.Once)]
    public static void SlimeSpray() => Enable("Slime Spray", new Color(.3f, .8f, .1f), .09f, 2f, 35f);

    [MenuButton("Foam Burst", ButtonType.Toggle, Category = "Fun", Order = 463, runOption = RunOption.Once)]
    public static void FoamBurst() => Enable("Foam Burst", Color.white, .08f, 2.5f, 25f);

    [MenuButton("Water Spit", ButtonType.Toggle, Category = "Fun", Order = 464, runOption = RunOption.Once)]
    public static void WaterSpit() => Enable("Water Spit", new Color(.3f, .7f, 1f), .04f, 4f, 12f);

    [MenuDisable("Lemon Stream")]
    public static void StopLemon() => Disable("Lemon Stream");

    [MenuDisable("Mud Drop")]
    public static void StopMud() => Disable("Mud Drop");

    [MenuDisable("Slime Spray")]
    public static void StopSlime() => Disable("Slime Spray");

    [MenuDisable("Foam Burst")]
    public static void StopFoam() => Disable("Foam Burst");

    [MenuDisable("Water Spit")]
    public static void StopWater() => Disable("Water Spit");

    private static void Enable(string name, Color color, float size, float speed, float rate)
    {
        if (!PortTools.Ready || Effects.ContainsKey(name)) return;
        GameObject obj = new($"Zenith {name}");
        obj.SetActive(false);
        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startColor = color;
        main.startSize = size;
        main.startSpeed = speed;
        main.startLifetime = 1.2f;
        main.gravityModifier = 1f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 128;
        var emission = ps.emission;
        emission.rateOverTime = rate;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 10f;
        shape.radius = .015f;
        Effects.Add(name, ps);
        obj.SetActive(true);
        ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        PortTools.Register(Cleanup, Tick);
    }

    private static void Tick()
    {
        if (!PortTools.Ready) return;
        var hand = GTPlayer.Instance.RightHand.controllerTransform;
        if (hand == null) return;
        bool active = InputLib.LeftGrab || (Keyboard.current?.xKey.isPressed ?? false);
        foreach (var ps in Effects.Values)
        {
            if (ps == null) continue;
            ps.transform.SetPositionAndRotation(hand.position, hand.rotation);
            if (active)
            {
                if (!ps.isPlaying) ps.Play();
            }
            else if (ps.isPlaying)
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }

    private static void Disable(string name)
    {
        if (!Effects.TryGetValue(name, out var ps)) return;
        if (ps != null) Object.Destroy(ps.gameObject);
        Effects.Remove(name);
        if (Effects.Count == 0) PortTools.RemoveTick(Tick);
    }

    private static void Cleanup()
    {
        foreach (var ps in Effects.Values)
        {
            if (ps != null) Object.Destroy(ps.gameObject);
        }
        Effects.Clear();
        PortTools.RemoveTick(Tick);
    }
}