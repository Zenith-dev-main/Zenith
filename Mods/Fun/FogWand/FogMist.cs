// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using Zenith.Libraries;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Zenith.Mods.Fun;

internal sealed class FogMist
{
    private const int MaxParticles = 220;
    private static Material? sharedMaterial;
    private static Texture2D? softTexture;
    private static bool registered;
    private GameObject? holder;
    private ParticleSystem? system;
    private float emitAccumulator;

    internal FogMist(Transform? parent, string name)
    {
        try
        {
            holder = new GameObject(name);
            if (parent != null) holder.transform.SetParent(parent, false);
            system = holder.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var renderer = holder.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = SmokeMaterial();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.alignment = ParticleSystemRenderSpace.View;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
    
            var main = system.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = MaxParticles;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 2.0f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.075f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.92f, 0.96f, 1f, 0.5f));
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = -0.025f;
            var emission = system.emission;
            emission.enabled = false;
    
            var color = system.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(new Color(0.92f, 0.96f, 1f), 0f), new GradientColorKey(new Color(0.98f, 0.98f, 1f), 1f) },
                new[] { new GradientAlphaKey(0.55f, 0f), new GradientAlphaKey(0.32f, 0.35f), new GradientAlphaKey(0f, 1f) });
            color.color = new ParticleSystem.MinMaxGradient(gradient);
    
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.65f), new Keyframe(1f, 1.9f)));
            system.Play();
        }
        catch { Dispose(); throw; }
    }

    private static Material SmokeMaterial()
    {
        if (sharedMaterial != null) return sharedMaterial;
        if (softTexture == null)
        {
            const int size = 32;
            softTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Zenith Fog Wand Mist",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float alpha = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    alpha = alpha * alpha * (3f - 2f * alpha);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            softTexture.SetPixels32(pixels);
            softTexture.Apply(false, true);
        }
        sharedMaterial = new Material(CreativeTools.Material)
        {
            name = "Zenith Fog Wand Mist",
            mainTexture = softTexture
        };
        if (!registered)
        {
            registered = true;
            PortTools.Register(ReleaseShared);
        }
        return sharedMaterial;
    }

    private static void ReleaseShared()
    {
        registered = false;
        if (sharedMaterial != null) Object.Destroy(sharedMaterial);
        if (softTexture != null) Object.Destroy(softTexture);
        sharedMaterial = null;
        softTexture = null;
    }

    internal void TickBurst(Vector3 origin, Vector3 forward, Vector3 up, float intensity, float dt, bool active, bool justStarted)
    {
        if (system == null) return;
        intensity = Mathf.Clamp(intensity, 0.35f, 2.5f);
        if (justStarted && active)
        {
            int burst = Mathf.Clamp(Mathf.RoundToInt(10f * intensity), 6, 24);
            for (int i = 0; i < burst; i++) EmitOne(origin, forward, up, intensity);
        }
        if (!active)
        {
            emitAccumulator = 0f;
            return;
        }
        emitAccumulator += Mathf.Clamp(dt, 0f, 0.1f) * 28f * intensity;
        int count = Mathf.Min((int)emitAccumulator, 8);
        emitAccumulator -= count;
        for (int i = 0; i < count; i++) EmitOne(origin, forward, up, intensity);
    }

    private void EmitOne(Vector3 origin, Vector3 forward, Vector3 up, float intensity)
    {
        if (system == null) return;
        if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
        if (up.sqrMagnitude < 0.001f) up = Vector3.up;
        forward.Normalize();
        up.Normalize();
        Vector3 spread = Random.insideUnitSphere * 0.42f;
        Vector3 direction = (forward + up * 0.35f + spread).normalized;
        Vector3 position = origin + Random.insideUnitSphere * 0.025f + forward * 0.02f;
        if (!CreativeTools.Finite(position)) return;
        float speed = Random.Range(0.16f, 0.42f) * (0.8f + 0.2f * intensity);
        var emit = new ParticleSystem.EmitParams
        {
            position = position,
            velocity = direction * speed + Vector3.up * Random.Range(0.04f, 0.12f),
            startLifetime = Random.Range(1.0f, 2.0f),
            startSize = Random.Range(0.035f, 0.075f) * (0.8f + 0.15f * intensity),
            startColor = new Color(0.92f, 0.96f, 1f, Random.Range(0.32f, 0.55f)),
            rotation = Random.Range(0f, Mathf.PI * 2f),
            angularVelocity = Random.Range(-35f, 35f)
        };
        system.Emit(emit, 1);
    }

    internal void Dispose()
    {
        if (system != null) system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (holder != null) Object.Destroy(holder);
        holder = null;
        system = null;
        emitAccumulator = 0f;
    }
}
