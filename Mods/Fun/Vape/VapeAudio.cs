// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Zenith.Mods.Fun;

internal sealed class VapeAudio
{
    private const int SampleRate = 22050;
    private AudioSource? source;
    private AudioClip? clip;

    internal void PlayCough(Transform? host, Vector3 position, float strength)
    {
        clip ??= BuildCough();
        if (clip == null) return;
        if (source == null)
        {
            var obj = new GameObject("VapeMod Cough");
            obj.layer = 2;
            if (host != null) obj.transform.SetParent(host, false);
            source = obj.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 0.8f;
            source.maxDistance = 25f;
            source.dopplerLevel = 0f;
            source.clip = clip;
        }
        source.transform.position = position;
        source.volume = Mathf.Clamp(0.65f + 0.2f * strength, 0.5f, 1f);
        source.pitch = Random.Range(0.94f, 1.06f);
        source.Stop();
        source.Play();
    }

    private static AudioClip? BuildCough()
    {
        const float duration = 0.62f;
        int samples = Mathf.CeilToInt(duration * SampleRate);
        var data = new float[samples];
        var rng = new System.Random(1337);
        float filtered = 0f;
        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)SampleRate;
            float burst = Mathf.Exp(-Mathf.Pow((t - 0.08f) / 0.075f, 2f))
                + 0.9f * Mathf.Exp(-Mathf.Pow((t - 0.29f) / 0.095f, 2f))
                + 0.55f * Mathf.Exp(-Mathf.Pow((t - 0.47f) / 0.11f, 2f));
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            filtered = Mathf.Lerp(filtered, noise, 0.28f);
            float tone = Mathf.Sin(t * Mathf.PI * 2f * 82f) * 0.35f + Mathf.Sin(t * Mathf.PI * 2f * 123f) * 0.12f;
            float sample = (filtered * 0.78f + tone) * burst * 0.78f;
            data[i] = Mathf.Clamp(sample, -0.95f, 0.95f);
        }
        var created = AudioClip.Create("VapeMod Cough", samples, 1, SampleRate, false);
        if (created == null || !created.SetData(data, 0))
        {
            if (created != null) Object.Destroy(created);
            return null;
        }
        return created;
    }

    internal void Stop()
    {
        if (source != null) source.Stop();
    }

    internal void Dispose()
    {
        if (source != null) Object.Destroy(source.gameObject);
        if (clip != null) Object.Destroy(clip);
        source = null;
        clip = null;
    }
}
