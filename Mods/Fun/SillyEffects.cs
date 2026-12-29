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
    private static Material? particleMaterial;

    [MenuButton("Silly Controls", ButtonType.Press, Category = "Fun", Order = 459, Controls = "(Left Grab / X)")]
    public static void Controlsss()
    {
        NotifyLib.SendNotificationALL("Fixed Control settings for ALL: Left Grab VR, X PC", 6000);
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

    private static Material? GetMaterial()
    {
        if (particleMaterial != null) return particleMaterial;
        Shader shader = Shader.Find("Particles/Standard Unlit");
        if (shader == null || !shader.isSupported) shader = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
        if (shader == null || !shader.isSupported) shader = Shader.Find("Sprites/Default");
        if (shader == null || !shader.isSupported) return null;
        particleMaterial = new Material(shader)
        {
            name = "Zenith Silly Effects"
        };
        if (particleMaterial.HasProperty("_Color")) particleMaterial.SetColor("_Color", Color.white);
        if (particleMaterial.HasProperty("_MainTex")) particleMaterial.SetTexture("_MainTex", Texture2D.whiteTexture);
        return particleMaterial;
    }

    private static void Enable(string name, Color color, float size, float speed, float rate)
    {
        if (Effects.ContainsKey(name)) return;
        var material = GetMaterial();
        if (material == null) throw new InvalidOperationException("No supported particle shader found.");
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
        main.playOnAwake = false;
        main.loop = true;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = rate;
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 10f;
        shape.radius = .015f;
        var renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        Effects.Add(name, ps);
        obj.SetActive(true);
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        PortTools.Register(Cleanup, Tick);
    }

    private static void Tick()
    {
        bool active = false;
        Transform? hand = null;
        if (GTPlayer.Instance != null)
        {
            hand = GTPlayer.Instance.RightHand.controllerTransform;
            bool keyboard = Keyboard.current?.xKey.isPressed ?? false;
            bool grab = ControllerInputPoller.instance != null && InputLib.LeftGrab;
            active = hand != null && (grab || keyboard);
        }

        foreach (var ps in Effects.Values)
        {
            if (ps == null) continue;
            if (hand != null) ps.transform.SetPositionAndRotation(hand.position, hand.rotation);
            if (active && !ps.isEmitting) ps.Play();
            else if (!active && ps.isEmitting)  ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    private static void Disable(string name)
    {
        if (!Effects.TryGetValue(name, out var ps)) return;
        if (ps != null)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            Object.Destroy(ps.gameObject);
        }
        Effects.Remove(name);
        if (Effects.Count == 0) Cleanup();
    }

    private static void Cleanup()
    {
        PortTools.RemoveTick(Tick);
        foreach (var ps in Effects.Values)
        {
            if (ps == null) continue;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            Object.Destroy(ps.gameObject);
        }
        Effects.Clear();
        if (particleMaterial != null) Object.Destroy(particleMaterial);
        particleMaterial = null;
    }
}