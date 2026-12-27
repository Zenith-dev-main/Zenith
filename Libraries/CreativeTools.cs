// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core.Managers;
using Zenith.Libraries.Notifications;
using Zenith.Mods.Movement;
using GorillaLocomotion;
using Photon.Pun;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Zenith.Libraries;

internal static class CreativeTools
{
    private static Material? material, solid;
    private static readonly MaterialPropertyBlock Colors = new();
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly float[] Samples = new float[256];
    private static AudioClip? audioClip, unavailableClip;
    private static int audioFrame = -1;
    private static float audioTime, average, nextBeat, level;
    private static bool beat;
    internal static bool Ready => PortTools.Ready && GTPlayer.Instance.bodyCollider != null && GTPlayer.Instance.headCollider != null && GTPlayer.Instance.LeftHand.controllerTransform != null && GTPlayer.Instance.RightHand.controllerTransform != null && Finite(GTPlayer.Instance.scale) && GTPlayer.Instance.scale > 0f;
    internal static Rigidbody Body => GorillaTagger.Instance.rigidbody;
    internal static Vector3 Position => GTPlayer.Instance.bodyCollider.transform.position;
    internal static Transform Head => GTPlayer.Instance.headCollider.transform;
    internal static Transform Left => GTPlayer.Instance.LeftHand.controllerTransform;
    internal static Transform Right => GTPlayer.Instance.RightHand.controllerTransform;
    internal static float Scale => Mathf.Clamp(GTPlayer.Instance.scale, 0.2f, 3f);
    internal static Color Theme => Zenith.Core.Main.PrimaryColorValue;
    internal static float AudioLevel { get { Analyze(); return level; } }
    internal static bool AudioBeat { get { Analyze(); return beat; } }
    private static Shader Supported(params string[] names)
    {
        foreach (string name in names)
        {
            Shader shader = Shader.Find(name);
            if (shader != null && shader.isSupported) return shader;
        }
        throw new InvalidOperationException("No compatible shader for " + names[0]);
    }
    internal static Material SolidMaterial
    {
        get
        {
            if (solid != null) return solid;
            Shader shader = Supported("GorillaTag/UberShader", "Universal Render Pipeline/Simple Lit", "Universal Render Pipeline/Lit", "Universal Render Pipeline/Unlit", "Unlit/Color");
            solid = new Material(shader) { name = "Zenith Props" };
            PortTools.Register(Release);
            return solid;
        }
    }
    internal static Material Material
    {
        get
        {
            if (material != null) return material;
            Shader shader = Supported("Sprites/Default", "Universal Render Pipeline/Particles/Unlit", "Unlit/Color");
            material = new Material(shader) { name = "Zenith Creative Effects" };
            PortTools.Register(Release);
            return material;
        }
    }
    internal sealed class Session
    {
        private GTPlayer? player;
        private object? room;
        private int scene = -1;
        internal bool Changed()
        {
            var current = GTPlayer.Instance;
            object? currentRoom = PhotonNetwork.CurrentRoom;
            int currentScene = SceneManager.GetActiveScene().handle;
            bool changed = player != current || !ReferenceEquals(room, currentRoom) || scene != currentScene;
            player = current; room = currentRoom; scene = currentScene;
            return changed;
        }
    }
    internal static bool Pressed(bool held, ref bool previous) { bool pressed = held && !previous; previous = held; return pressed; }
    internal static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    internal static bool Finite(Vector3 value) => Finite(value.x) && Finite(value.y) && Finite(value.z);
    internal static Vector3 Vector(float[]? values, Vector3 fallback)
    {
        if (values == null || values.Length < 3) return fallback;
        Vector3 result = new(values[0], values[1], values[2]);
        return Finite(result) ? result : fallback;
    }
    internal static bool Ground(out RaycastHit hit, float extra = 0.12f)
    {
        Bounds bounds = GTPlayer.Instance.bodyCollider.bounds;
        return Physics.Raycast(bounds.center, Vector3.down, out hit, bounds.extents.y + extra * Scale, NoClipState.CollisionLayers, QueryTriggerInteraction.Ignore) && hit.collider != null && hit.collider.GetComponentInParent<VRRig>() == null && hit.normal.y > 0.4f;
    }
    internal static Transform Marker(string name, float size)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        obj.name = "Zenith " + name;
        obj.layer = 2;
        Collider collider = obj.GetComponent<Collider>();
        collider.enabled = false;
        Object.Destroy(collider);
        obj.transform.localScale = Vector3.one * size;
        Renderer renderer = obj.GetComponent<Renderer>();
        renderer.sharedMaterial = Material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        Paint(renderer, Theme);
        return obj.transform;
    }
    internal static LineRenderer Line(string name, int points, float width, bool loop = false)
    {
        LineRenderer line = PortTools.Line("Zenith " + name, width, points);
        line.sharedMaterial = Material;
        line.loop = loop;
        line.gameObject.layer = 2;
        return line;
    }
    internal static void Paint(Renderer renderer, Color color)
    {
        Colors.Clear();
        Colors.SetColor(ColorId, color);
        Colors.SetColor(BaseColorId, color);
        renderer.SetPropertyBlock(Colors);
    }
    internal static void Circle(LineRenderer line, Vector3 center, Vector3 normal, float radius)
    {
        Quaternion rotation = Quaternion.FromToRotation(Vector3.forward, normal.sqrMagnitude > 0.001f ? normal.normalized : Vector3.up);
        for (int i = 0; i < line.positionCount; i++)
        {
            float angle = i * Mathf.PI * 2f / line.positionCount;
            line.SetPosition(i, center + rotation * new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius);
        }
    }
    internal static void Notice(string text) => NotifyLib.SendNotificationALL(text, 3500);
    private static void Analyze()
    {
        if (audioFrame == Time.frameCount) return;
        audioFrame = Time.frameCount;
        beat = false;
        AudioClip? clip = SoundManager.CurrentClip;
        float time = SoundManager.CurrentTime;
        if (clip == null || !SoundManager.IsPlaying || clip.loadState != AudioDataLoadState.Loaded) { level = average = 0f; audioClip = clip; audioTime = time; return; }
        bool changed = audioClip != clip || Mathf.Abs(time - audioTime) > 0.25f;
        audioClip = clip; audioTime = time;
        if (unavailableClip == clip) { level = 0f; return; }
        int sample = Mathf.Clamp((int)(time * clip.frequency), 0, Mathf.Max(0, clip.samples - 1));
        if (!clip.GetData(Samples, sample)) { unavailableClip = clip; level = 0f; return; }
        float sum = 0f;
        for (int i = 0; i < Samples.Length; i++) sum += Samples[i] * Samples[i];
        level = Mathf.Sqrt(sum / Samples.Length);
        if (!Finite(level)) level = 0f;
        if (changed) { average = level; nextBeat = Time.unscaledTime + 0.2f; return; }
        beat = level > 0.015f && level > average * 1.45f && Time.unscaledTime >= nextBeat;
        if (beat) nextBeat = Time.unscaledTime + 0.22f;
        average = Mathf.Lerp(average, level, 1f - Mathf.Exp(-4f * Mathf.Min(Time.unscaledDeltaTime, 0.1f)));
    }
    private static void Release()
    {
        if (material != null) Object.Destroy(material);
        if (solid != null) Object.Destroy(solid);
        solid = null;
        material = null; audioClip = unavailableClip = null; audioFrame = -1; level = average = 0f;
    }
}
