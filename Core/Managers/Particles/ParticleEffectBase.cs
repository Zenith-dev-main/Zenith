// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Mods.Settings;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Zenith.Core.Managers.Particles;

internal abstract class ParticleEffectBase
{
    protected readonly GameObject Root;
    private sealed class ParticleDefaults
    {
        internal readonly ParticleSystem System;
        internal ParticleSystem.MinMaxCurve Size, Rate;
        internal ParticleSystem.MinMaxGradient Color;
        internal int Maximum;
        internal bool Captured;

        internal ParticleDefaults(ParticleSystem system) => System = system;
    }
    private readonly List<ParticleDefaults> defaults = new();
    internal bool Enabled { get; private set; }
    internal bool Alive => Root != null;

    protected ParticleEffectBase(string name)
    {
        Root = new GameObject($"Zenith {name}");
        Root.SetActive(false);
    }
    internal abstract void Create();
    internal virtual bool Tick(float delta) => true;
    protected virtual void OnStop() { }

    internal void Start(Vector3 position)
    {
        Root.transform.position = position;
        Enabled = true;
        if (!Tick(0f)) throw new InvalidOperationException("The effect could not find its player transforms.");
        ApplySettings();
        Root.SetActive(true);
        foreach (var entry in defaults) if (entry.System != null) entry.System.Play(false);
    }
    internal void Stop()
    {
        if (!Enabled) return;
        Enabled = false;
        if (Root == null) return;
        foreach (var entry in defaults)
            if (entry.System != null) entry.System.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        try { OnStop(); }
        catch (Exception ex) { Debug.LogException(ex); }
        finally { Root.SetActive(false); }
    }
    internal void Destroy()
    {
        Stop();
        if (Root != null) Object.Destroy(Root);
        defaults.Clear();
    }
    protected ParticleSystem Particles(string name, Color color, float size, float lifetime, float speed, int maximum, float rate, float radius)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(Root.transform, false);
        var system = obj.AddComponent<ParticleSystem>();
        var main = system.main;
        main.playOnAwake = false;
        main.loop = true;
        main.startColor = color;
        main.startSize = size;
        main.startLifetime = lifetime;
        main.startSpeed = speed;
        main.maxParticles = maximum;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = system.emission;
        emission.rateOverTime = rate;
        var shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = radius;
        var renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = ParticleManager.ParticleMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        defaults.Add(new ParticleDefaults(system));
        return system;
    }
    internal void ApplySettings()
    {
        foreach (ParticleDefaults entry in defaults)
        {
            if (entry.System == null) continue;
            var main = entry.System.main;
            var emission = entry.System.emission;
            if (!entry.Captured)
            {
                entry.Size = main.startSize;
                entry.Rate = emission.rateOverTime;
                entry.Color = main.startColor;
                entry.Maximum = main.maxParticles;
                entry.Captured = true;
            }
            main.startSize = ScaleCurve(entry.Size, CreativeSettings.EffectSize);
            main.maxParticles = Mathf.Max(1, Mathf.RoundToInt(entry.Maximum * CreativeSettings.EffectQuality));
            float multiplier = CreativeSettings.EffectIntensity * CreativeSettings.EffectQuality;
            emission.rateOverTime = ScaleCurve(entry.Rate, multiplier);
            main.startColor = CreativeSettings.EffectColor == 0 ? entry.Color : new ParticleSystem.MinMaxGradient(CreativeSettings.Color(Color.white));
        }
    }
    private static ParticleSystem.MinMaxCurve ScaleCurve(ParticleSystem.MinMaxCurve curve, float multiplier)
    {
        if (curve.mode == ParticleSystemCurveMode.Constant) curve.constant *= multiplier;
        else if (curve.mode == ParticleSystemCurveMode.TwoConstants) { curve.constantMin *= multiplier; curve.constantMax *= multiplier; }
        else curve.curveMultiplier *= multiplier;
        return curve;
    }
    protected LineRenderer Line(GameObject obj, float width)
    {
        var line = obj.AddComponent<LineRenderer>();
        line.sharedMaterial = ParticleManager.LineMaterial;
        line.useWorldSpace = true;
        line.positionCount = 2;
        line.startWidth = line.endWidth = width;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        return line;
    }
}
