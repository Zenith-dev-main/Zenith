// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using GorillaLocomotion;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Zenith.Mods.Fun;

internal sealed class VapeEffects
{
    internal const int ExperimentalCount = 9;
    private const int Hiccup = 0, Invert = 1, Confetti = 2, Floaty = 3, Sticky = 4, Bubbles = 5, Tiny = 6, Cough = 7, Aura = 8;
    private static readonly string[] ExperimentalNames =
    {
        "Hiccup Jump", "Inverted Turn", "Confetti Sneeze", "Floaty Camera", "Sticky Hands",
        "Bubble Trail", "Tiny Player", "Loud Cough", "Chromatic Aura"
    };

    private static Harmony? turnHarmony;
    private static bool turnPatchActive, turnInverted;

    private Transform? host;
    private float coreUntil, experimentalUntil, strength = 1f;
    private int activeExperimental = -1;

    private GTPlayer? speedOwner;
    private float baseSpeed, baseMultiplier, appliedSpeed, appliedMultiplier;
    private bool speedOwned;

    private Transform? scaleOwner;
    private Vector3 scaleBase, scaleRestore, scaleAppliedScale;
    private bool scaleOwned;

    private Camera? fovCamera;
    private float fovBase, fovApplied;
    private bool fovOwned, fovAppliedSet;

    private PhysicsMaterial? stickyMaterial;
    private readonly List<(Collider collider, PhysicsMaterial? original)> stickyRestore = new();

    private ParticleSystem? confettiSystem, bubbleSystem;
    private float confettiCleanupAt, bubbleAccumulator;
    private LineRenderer? auraOuter, auraInner;
    private VapeAudio? audio;
    private float nextHiccup, invertUntil, stunUntil;

    internal bool CoreActive => Time.unscaledTime < coreUntil;
    internal bool ExperimentalActive => activeExperimental >= 0 && Time.unscaledTime < experimentalUntil;
    internal float Remaining
    {
        get
        {
            float now = Time.unscaledTime;
            float core = Mathf.Max(0f, coreUntil - now);
            float experimental = activeExperimental >= 0 ? Mathf.Max(0f, experimentalUntil - now) : 0f;
            return Mathf.Max(core, experimental);
        }
    }
    internal string ExperimentalName => activeExperimental >= 0 && activeExperimental < ExperimentalNames.Length ? ExperimentalNames[activeExperimental] : "";

    internal VapeEffects(Transform host) => this.host = host;

    internal void ApplyPuff(float duration, float strength, bool experimental)
    {
        float now = Time.unscaledTime;
        duration = Mathf.Clamp(duration, 1f, 60f);
        this.strength = Mathf.Clamp(strength, 0.5f, 2f);
        coreUntil = now + duration;
        ApplySpeed(this.strength);
        if (!experimental)
        {
            StopExperimental();
            return;
        }
        int next = Random.Range(0, ExperimentalCount);
        if (next == activeExperimental) next = (next + 1 + Random.Range(0, ExperimentalCount - 1)) % ExperimentalCount;
        StopExperimental();
        activeExperimental = next;
        experimentalUntil = now + duration;
        try
        {
            SetupExperimental(next, this.strength, now);
            if (next == Cough) VapeCooldown.Extend(1.5f + 0.5f * this.strength);
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[Zenith] Vape experimental effect setup failed: " + ex.Message);
            StopExperimental();
        }
    }

    internal void Tick(float dt, bool experimentalEnabled)
    {
        float now = Time.unscaledTime;
        bool core = now < coreUntil;
        if (!core)
        {
            if (speedOwned) RestoreSpeed();
            if (activeExperimental >= 0) StopExperimental();
        }
        else
        {
            if (!experimentalEnabled && activeExperimental >= 0) StopExperimental();
            if (activeExperimental == Invert && now >= invertUntil)
            {
                StopInverted();
                activeExperimental = -1;
                experimentalUntil = 0f;
            }
            else if (activeExperimental >= 0 && now >= experimentalUntil)
            {
                StopExperimental();
            }
            else if (activeExperimental == Bubbles && bubbleSystem != null)
            {
                EmitBubbles(dt);
            }
        }
        if (confettiSystem != null && now >= confettiCleanupAt)
        {
            DestroyParticles(ref confettiSystem);
            confettiCleanupAt = 0f;
        }
    }

    internal void LateUpdate()
    {
        float now = Time.unscaledTime;
        bool core = now < coreUntil;
        bool tiny = core && activeExperimental == Tiny;
        float reach = core ? 1f + 0.28f * strength : 1f;
        float tinyFactor = tiny ? Mathf.Clamp(1f - 0.30f * strength, 0.45f, 0.82f) : 1f;
        UpdateScale(reach, tinyFactor);
        UpdateFov(now);
        UpdateAura(now, core);
    }

    internal void FixedUpdate()
    {
        float now = Time.unscaledTime;
        bool core = now < coreUntil;
        bool stunned = now < stunUntil;
        if (!core && !stunned) return;
        var tagger = GorillaTagger.Instance;
        if (tagger == null || tagger.rigidbody == null) return;
        if (core && VapeUtil.Ready)
            tagger.rigidbody.AddForce(Vector3.up * (6.66f * strength), ForceMode.Acceleration);
        if (stunned)
        {
            Vector3 velocity = tagger.rigidbody.linearVelocity;
            velocity.x *= 0.25f;
            velocity.z *= 0.25f;
            if (velocity.y > 0f) velocity.y *= 0.5f;
            tagger.rigidbody.linearVelocity = velocity;
        }
        if (core && activeExperimental == Hiccup && now >= nextHiccup && VapeUtil.Ready)
        {
            Vector3 velocity = tagger.rigidbody.linearVelocity;
            if (velocity.y < 8f + strength * 2f)
            {
                velocity.y += 1.8f + 1.2f * strength;
                tagger.rigidbody.linearVelocity = velocity;
            }
            nextHiccup = now + Random.Range(1.1f, 1.8f);
        }
    }

    private void ApplySpeed(float amount)
    {
        var player = GTPlayer.Instance;
        if (player == null) return;
        if (!speedOwned || speedOwner != player)
        {
            if (speedOwned) RestoreSpeed();
            speedOwner = player;
            baseSpeed = player.maxJumpSpeed;
            baseMultiplier = player.jumpMultiplier;
        }
        else
        {
            if (!Mathf.Approximately(player.maxJumpSpeed, appliedSpeed)) baseSpeed = player.maxJumpSpeed;
            if (!Mathf.Approximately(player.jumpMultiplier, appliedMultiplier)) baseMultiplier = player.jumpMultiplier;
        }
        float desiredSpeed = baseSpeed >= 30f ? baseSpeed : Mathf.Max(baseSpeed, Mathf.Min(30f, baseSpeed + 3.2f * amount));
        float desiredMultiplier = baseMultiplier >= 3f ? baseMultiplier : Mathf.Max(baseMultiplier, Mathf.Min(3f, baseMultiplier * (1f + 0.15f * amount)));
        player.maxJumpSpeed = appliedSpeed = desiredSpeed;
        player.jumpMultiplier = appliedMultiplier = desiredMultiplier;
        speedOwned = true;
    }

    private void RestoreSpeed()
    {
        if (speedOwner != null)
        {
            if (Mathf.Approximately(speedOwner.maxJumpSpeed, appliedSpeed)) speedOwner.maxJumpSpeed = baseSpeed;
            if (Mathf.Approximately(speedOwner.jumpMultiplier, appliedMultiplier)) speedOwner.jumpMultiplier = baseMultiplier;
        }
        speedOwner = null;
        speedOwned = false;
    }

    private void UpdateScale(float reach, float tiny)
    {
        var player = GTPlayer.Instance;
        if (player == null) { if (scaleOwned) RestoreScale(); return; }
        Transform target = player.transform;
        Vector3 factor = new(Mathf.Clamp(reach * tiny, 0.25f, 3.5f), Mathf.Clamp(tiny, 0.25f, 3.5f), Mathf.Clamp(reach * tiny, 0.25f, 3.5f));
        if ((factor - Vector3.one).sqrMagnitude < 0.000001f)
        {
            if (scaleOwned) RestoreScale();
            return;
        }
        if (!scaleOwned || scaleOwner != target)
        {
            if (scaleOwned) RestoreScale();
            scaleOwner = target;
            scaleBase = scaleRestore = target.localScale;
            scaleOwned = false;
        }
        else if ((target.localScale - scaleAppliedScale).sqrMagnitude > 0.00000001f)
        {
            Vector3 external = target.localScale;
            scaleRestore = external;
            scaleBase = new Vector3(
                external.x / Mathf.Max(0.0001f, factor.x),
                external.y / Mathf.Max(0.0001f, factor.y),
                external.z / Mathf.Max(0.0001f, factor.z));
        }
        target.localScale = scaleAppliedScale = Vector3.Scale(scaleBase, factor);
        scaleOwned = true;
    }

    private void RestoreScale()
    {
        if (scaleOwned && scaleOwner != null && (scaleOwner.localScale - scaleAppliedScale).sqrMagnitude <= 0.00000001f)
            scaleOwner.localScale = scaleRestore;
        scaleOwner = null;
        scaleOwned = false;
    }

    private void SetupExperimental(int id, float amount, float now)
    {
        switch (id)
        {
            case Hiccup:
                nextHiccup = now + 0.6f;
                break;
            case Invert:
                invertUntil = Mathf.Min(experimentalUntil, now + 3f);
                SetInverted(true);
                break;
            case Confetti:
                StartConfetti(now, amount);
                break;
            case Floaty:
                StartFov();
                break;
            case Sticky:
                StartSticky(amount);
                break;
            case Bubbles:
                StartBubbles();
                break;
            case Cough:
                StartCough(amount);
                break;
            case Aura:
                StartAura();
                break;
            case Tiny:
                break;
        }
    }

    private void StopExperimental()
    {
        StopInverted();
        RestoreFov();
        RestoreSticky();
        DestroyParticles(ref confettiSystem);
        DestroyParticles(ref bubbleSystem);
        DestroyAura();
        if (audio != null) audio.Stop();
        confettiCleanupAt = bubbleAccumulator = 0f;
        activeExperimental = -1;
        experimentalUntil = 0f;
    }

    private void StartConfetti(float now, float amount)
    {
        DestroyParticles(ref confettiSystem);
        confettiSystem = MakeParticles("VapeMod Confetti", ps =>
        {
            var main = ps.main;
            main.loop = true;
            main.maxParticles = 64;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.7f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.055f);
            main.gravityModifier = 0.55f;
            var emission = ps.emission;
            emission.enabled = false;
        });
        confettiCleanupAt = now + 3.2f;
        if (confettiSystem == null || !VapeUtil.Ready) return;
        Transform head = VapeUtil.Head;
        Vector3 origin = head.position + head.forward * 0.16f - head.up * 0.04f;
        for (int i = 0; i < 44; i++)
        {
            Vector3 direction = (head.forward * Random.Range(0.7f, 1.3f) + head.up * Random.Range(0.1f, 0.65f) + Random.insideUnitSphere * 0.55f).normalized;
            var emit = new ParticleSystem.EmitParams
            {
                position = origin + Random.insideUnitSphere * 0.06f,
                velocity = direction * Random.Range(1.2f, 3.2f) * (0.8f + 0.2f * amount),
                startLifetime = Random.Range(0.9f, 1.7f),
                startSize = Random.Range(0.025f, 0.055f),
                startColor = Color.HSVToRGB(Random.value, 0.9f, 1f),
                rotation = Random.Range(0f, Mathf.PI * 2f),
                angularVelocity = Random.Range(-360f, 360f)
            };
            confettiSystem.Emit(emit, 1);
        }
    }

    private void StartBubbles()
    {
        DestroyParticles(ref bubbleSystem);
        bubbleSystem = MakeParticles("VapeMod Bubbles", ps =>
        {
            var main = ps.main;
            main.loop = true;
            main.maxParticles = 90;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.8f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.06f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.72f, 0.95f, 1f, 0.75f));
            main.gravityModifier = -0.08f;
            var emission = ps.emission;
            emission.enabled = false;
            var color = ps.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(new Color(0.75f, 0.95f, 1f), 0f), new GradientColorKey(new Color(1f, 0.8f, 1f), 1f) },
                new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0.55f, 0.5f), new GradientAlphaKey(0f, 1f) });
            color.color = new ParticleSystem.MinMaxGradient(gradient);
        });
        bubbleAccumulator = 0f;
    }

    private void EmitBubbles(float dt)
    {
        if (bubbleSystem == null || !VapeUtil.Ready) return;
        bubbleAccumulator += Mathf.Clamp(dt, 0f, 0.1f) * 9f * strength;
        int count = Mathf.Min((int)bubbleAccumulator, 4);
        bubbleAccumulator -= count;
        if (count <= 0) return;
        Transform head = VapeUtil.Head;
        for (int i = 0; i < count; i++)
        {
            Transform source = (i & 1) == 0 ? (i & 2) == 0 ? VapeUtil.Left : VapeUtil.Right : head;
            Vector3 origin = source.position + Random.insideUnitSphere * 0.12f;
            Vector3 velocity = Vector3.up * Random.Range(0.12f, 0.38f) + head.forward * Random.Range(0.03f, 0.18f) + Random.insideUnitSphere * 0.12f;
            var emit = new ParticleSystem.EmitParams
            {
                position = origin,
                velocity = velocity,
                startLifetime = Random.Range(0.8f, 1.6f),
                startSize = Random.Range(0.025f, 0.06f),
                startColor = new Color(0.75f, 0.95f, 1f, Random.Range(0.45f, 0.8f)),
                rotation = Random.Range(0f, Mathf.PI * 2f),
                angularVelocity = Random.Range(-90f, 90f)
            };
            bubbleSystem.Emit(emit, 1);
        }
    }

    private void StartFov()
    {
        RestoreFov();
        var camera = Camera.main;
        if (camera == null) return;
        fovCamera = camera;
        fovBase = camera.fieldOfView;
        fovApplied = fovBase;
        fovOwned = true;
        fovAppliedSet = false;
    }

    private void UpdateFov(float now)
    {
        if (!fovOwned) return;
        if (!CoreActive || activeExperimental != Floaty)
        {
            RestoreFov();
            return;
        }
        var camera = Camera.main;
        if (camera == null)
        {
            fovCamera = null;
            fovOwned = fovAppliedSet = false;
            return;
        }
        if (!ReferenceEquals(camera, fovCamera))
        {
            RestoreFov();
            fovCamera = camera;
            fovBase = camera.fieldOfView;
            fovApplied = fovBase;
            fovOwned = true;
            fovAppliedSet = false;
        }
        if (fovAppliedSet && Mathf.Abs(camera.fieldOfView - fovApplied) > 0.05f && Mathf.Abs(camera.fieldOfView - fovBase) > 0.05f)
            fovBase = camera.fieldOfView;
        float amplitude = 4f * strength;
        float target = Mathf.Clamp(fovBase + Mathf.Sin(now * (1.2f + 0.15f * strength)) * amplitude, 10f, 120f);
        camera.fieldOfView = fovApplied = target;
        fovAppliedSet = true;
    }

    private void RestoreFov()
    {
        if (fovOwned && fovAppliedSet && fovCamera != null && Mathf.Abs(fovCamera.fieldOfView - fovApplied) <= 0.15f)
            fovCamera.fieldOfView = fovBase;
        fovCamera = null;
        fovOwned = fovAppliedSet = false;
    }

    private void StartSticky(float amount)
    {
        RestoreSticky();
        float friction = 1.1f + 0.7f * amount;
        stickyMaterial = new PhysicsMaterial("VapeMod Sticky")
        {
            dynamicFriction = friction,
            staticFriction = friction,
            bounciness = 0f,
            frictionCombine = PhysicsMaterialCombine.Maximum,
            bounceCombine = PhysicsMaterialCombine.Minimum
        };
        var seen = new HashSet<Collider>();
        void Collect(Transform? hand)
        {
            if (hand == null) return;
            foreach (var collider in hand.GetComponentsInChildren<Collider>(true))
                if (collider != null && seen.Add(collider))
                {
                    stickyRestore.Add((collider, collider.sharedMaterial));
                    collider.sharedMaterial = stickyMaterial;
                }
        }
        var player = GTPlayer.Instance;
        if (player != null)
        {
            Collect(player.LeftHand.controllerTransform);
            Collect(player.RightHand.controllerTransform);
        }
        var tagger = GorillaTagger.Instance;
        if (tagger != null)
        {
            Collect(tagger.leftHandTransform);
            Collect(tagger.rightHandTransform);
        }
    }

    private void RestoreSticky()
    {
        foreach (var item in stickyRestore)
            if (item.collider != null && item.collider.sharedMaterial == stickyMaterial)
                item.collider.sharedMaterial = item.original;
        stickyRestore.Clear();
        if (stickyMaterial != null) Object.Destroy(stickyMaterial);
        stickyMaterial = null;
    }

    private void StartCough(float amount)
    {
        audio ??= new VapeAudio();
        Vector3 position = VapeUtil.Ready ? VapeUtil.Head.position + VapeUtil.Head.forward * 0.08f : (host != null ? host.position : Vector3.zero);
        audio.PlayCough(host, position, amount);
        stunUntil = Time.unscaledTime + Mathf.Clamp(0.55f + 0.25f * amount, 0.4f, 1.2f);
    }

    private void StartAura()
    {
        DestroyAura();
        auraOuter = Line("VapeMod Aura Outer", 33, 0.012f, true);
        auraInner = Line("VapeMod Aura Inner", 25, 0.010f, true);
    }

    private void UpdateAura(float now, bool core)
    {
        if (!core || activeExperimental != Aura || !VapeUtil.Ready)
        {
            if (auraOuter != null) auraOuter.enabled = core && activeExperimental == Aura;
            if (auraInner != null) auraInner.enabled = core && activeExperimental == Aura;
            return;
        }
        float scale = VapeUtil.Scale;
        Vector3 center = VapeUtil.Head.position - Vector3.up * (0.35f * scale);
        if (auraOuter != null)
        {
            auraOuter.enabled = true;
            Circle(auraOuter, center, Vector3.up, 0.55f * scale * (1f + 0.08f * strength));
            auraOuter.startColor = auraOuter.endColor = Color.HSVToRGB(Mathf.Repeat(now * 0.25f, 1f), 0.85f, 1f);
        }
        if (auraInner != null)
        {
            auraInner.enabled = true;
            Circle(auraInner, VapeUtil.Head.position + Vector3.up * (0.12f * scale), Vector3.up, 0.32f * scale);
            auraInner.startColor = auraInner.endColor = Color.HSVToRGB(Mathf.Repeat(now * 0.25f + 0.33f, 1f), 0.85f, 1f);
        }
    }

    private void DestroyAura()
    {
        if (auraOuter != null) Object.Destroy(auraOuter.gameObject);
        if (auraInner != null) Object.Destroy(auraInner.gameObject);
        auraOuter = null;
        auraInner = null;
    }

    private static ParticleSystem? MakeParticles(string name, Action<ParticleSystem> configure)
    {
        var holder = new GameObject(name);
        holder.layer = 2;
        holder.transform.localScale = Vector3.one * VapeUtil.Scale;
        var particles = holder.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var renderer = holder.GetComponent<ParticleSystemRenderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = VapeMaterials.Particle;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
        var main = particles.main;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        configure(particles);
        particles.Play();
        return particles;
    }

    private static LineRenderer Line(string name, int points, float width, bool loop)
    {
        var obj = new GameObject(name);
        obj.layer = 2;
        var line = obj.AddComponent<LineRenderer>();
        line.sharedMaterial = VapeMaterials.Line;
        line.useWorldSpace = true;
        line.positionCount = points;
        line.startWidth = line.endWidth = width;
        line.numCapVertices = line.numCornerVertices = 3;
        line.loop = loop;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        return line;
    }

    private static void Circle(LineRenderer line, Vector3 center, Vector3 normal, float radius)
    {
        Quaternion rotation = Quaternion.FromToRotation(Vector3.forward, normal.sqrMagnitude > 0.001f ? normal.normalized : Vector3.up);
        for (int i = 0; i < line.positionCount; i++)
        {
            float angle = i * Mathf.PI * 2f / line.positionCount;
            line.SetPosition(i, center + rotation * new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius);
        }
    }

    private static void DestroyParticles(ref ParticleSystem? particles)
    {
        if (particles != null)
        {
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            Object.Destroy(particles.gameObject);
        }
        particles = null;
    }

    private static void SetInverted(bool active)
    {
        if (active)
        {
            turnInverted = true;
            if (turnPatchActive) return;
            try
            {
                var target = AccessTools.Method(typeof(GTPlayer), nameof(GTPlayer.Turn), new[] { typeof(float) });
                if (target == null)
                {
                    turnInverted = false;
                    return;
                }
                turnHarmony = new Harmony("astra.vapemod.turn");
                turnHarmony.Patch(target, prefix: new HarmonyMethod(typeof(VapeEffects), nameof(InvertTurnPrefix)));
                turnPatchActive = true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[Zenith] Vape could not patch GTPlayer.Turn: " + ex.Message);
                StopInverted();
            }
        }
        else StopInverted();
    }

    private static void InvertTurnPrefix(ref float degrees)
    {
        if (turnInverted) degrees = -degrees;
    }

    private static void StopInverted()
    {
        turnInverted = false;
        if (turnHarmony != null)
        {
            try { turnHarmony.UnpatchSelf(); }
            catch (Exception ex) { Debug.LogWarning("[Zenith] Vape could not unpatch GTPlayer.Turn: " + ex.Message); }
            turnHarmony = null;
        }
        turnPatchActive = false;
    }

    internal void Cleanup()
    {
        RestoreSpeed();
        RestoreScale();
        StopInverted();
        RestoreFov();
        RestoreSticky();
        DestroyParticles(ref confettiSystem);
        DestroyParticles(ref bubbleSystem);
        DestroyAura();
        if (audio != null) { audio.Dispose(); audio = null; }
        coreUntil = experimentalUntil = strength = 0f;
        activeExperimental = -1;
        nextHiccup = invertUntil = stunUntil = confettiCleanupAt = bubbleAccumulator = 0f;
    }
}
