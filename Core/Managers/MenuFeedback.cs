// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra

using GorillaLocomotion;
using UnityEngine;
using Zenith.Stuff;
using Object = UnityEngine.Object;

namespace Zenith.Core.Managers;

public static class MenuFeedback
{
    private static readonly int[] SoundIds = { 8, 9, 66, 67, 84, 106 };
    private static readonly float[] Volumes = { 0.4f, 0.25f, 0.5f, 0.75f, 1f };
    private static AudioSource? source;
    private static readonly AudioClip?[] clips = new AudioClip?[2];
    private static readonly bool[] loaded = new bool[2];
    private static int sound, openSound;
    private static bool openEnabled = true;
    private static float volume = 0.4f, openVolume = 0.4f, nextClick;

    private static int Index(string name, int max) => Mathf.Clamp(ButtonManager.GetButton(name)?.OptionIndex ?? 0, 0, max);

    [MenuButton("Click Sound", ButtonType.Option, Category = "Settings", Order = 40, Options = new[] { "Original", "Wood", "Keyboard", "Default", "Bubble", "Jar", "Embedded", "Off" }, Description = "Embedded uses Assets/Sounds/Click.wav from the DLL.", Notify = false)]
    public static void SetSound() => sound = Index("Click Sound", SoundIds.Length + 1);

    [MenuButton("Click Volume", ButtonType.Option, Category = "Settings", Order = 41, Options = new[] { "40%", "25%", "50%", "75%", "100%" }, Notify = false)]
    public static void SetVolume() => volume = Volumes[Index("Click Volume", Volumes.Length - 1)];

    [MenuButton("Menu Open Sound", ButtonType.Toggle, Category = "Settings", Order = 43, DefaultEnabled = true, runOption = RunOption.Once, Notify = false)]
    public static void EnableOpen() => openEnabled = true;
    [MenuDisable("Menu Open Sound")]
    public static void DisableOpen() => openEnabled = false;

    [MenuButton("Open Sound", ButtonType.Option, Category = "Settings", Order = 44, Options = new[] { "Original", "Wood", "Keyboard", "Default", "Bubble", "Jar", "Embedded", "Off" }, Description = "Embedded uses Assets/Sounds/Open.wav from the DLL.", Notify = false)]
    public static void SetOpenSound() => openSound = Index("Open Sound", SoundIds.Length + 1);

    [MenuButton("Open Volume", ButtonType.Option, Category = "Settings", Order = 45, Options = new[] { "40%", "25%", "50%", "75%", "100%" }, Notify = false)]
    public static void SetOpenVolume() => openVolume = Volumes[Index("Open Volume", Volumes.Length - 1)];

    public static void PlayOpen()
    {
        if (openEnabled) PlaySound(openSound, openVolume, true, null);
    }

    public static void Play(bool? rightHand = null)
    {
        if (Time.unscaledTime < nextClick || ButtonManager.GetButton("Click Sounds")?.Enabled == false) return;
        nextClick = Time.unscaledTime + 0.04f;
        PlaySound(sound, volume, false, rightHand);
    }

    private static AudioClip? BuiltIn(int id)
    {
        var materials = GTPlayer.Instance != null ? GTPlayer.Instance.materialData : null;
        if (materials == null || materials.Count == 0) return null;
        if (id >= materials.Count) id = materials.Count > 8 ? 8 : 0;
        var surface = materials[id];
        return surface.overrideAudio && surface.audio != null ? surface.audio : materials[0].audio;
    }

    private static AudioClip? Embedded(bool open)
    {
        int index = open ? 1 : 0;
        if (loaded[index]) return clips[index];
        loaded[index] = true;
        string name = open ? "Open" : "Click";
        AudioClip? clip = null;
        try
        {
            using var file = typeof(MenuFeedback).Assembly.GetManifestResourceStream($"Zenith.Sounds.{name}.wav");
            if (!EmbeddedSound.TryRead(file, out var samples, out int channels, out int rate))
                throw new InvalidDataException("Use mono or stereo PCM16 WAV, 8-96 kHz, up to 5 seconds.");
            clip = AudioClip.Create("Zenith " + name, samples.Length / channels, channels, rate, false);
            if (clip == null || !clip.SetData(samples, 0)) throw new InvalidDataException("Could not load audio samples.");
            clips[index] = clip;
            return clip;
        }
        catch (Exception ex)
        {
            if (clip != null) Object.Destroy(clip);
            Debug.LogWarning($"[{Constantss.Name}] {name}.wav: {ex.Message}");
            return null;
        }
    }

    private static void PlaySound(int selection, float gain, bool open, bool? rightHand)
    {
        if (selection > SoundIds.Length) return;
        AudioClip? clip = selection == SoundIds.Length
            ? Embedded(open) ?? BuiltIn(8)
            : BuiltIn(SoundIds[selection]) ?? Embedded(open);
        if (clip == null)
        {
            if (VRRig.LocalRig != null) VRRig.LocalRig.PlayHandTapLocal(8, rightHand ?? true, gain);
            return;
        }
        if (source == null)
        {
            GameObject obj = new("Zenith Menu Feedback");
            Object.DontDestroyOnLoad(obj);
            source = obj.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = true;
        }
        source.PlayOneShot(clip, gain);
    }

    internal static void Stop() { if (source != null) source.Stop(); }

    public static void Shutdown()
    {
        if (source != null) Object.Destroy(source.gameObject);
        source = null;
        for (int i = 0; i < clips.Length; i++)
        {
            if (clips[i] != null) Object.Destroy(clips[i]);
            clips[i] = null;
            loaded[i] = false;
        }
        nextClick = 0;
    }
}
