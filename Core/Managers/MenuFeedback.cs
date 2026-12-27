// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using GorillaLocomotion;
using UnityEngine;
using Zenith.Stuff;
using Object = UnityEngine.Object;

namespace Zenith.Core.Managers;

public static class MenuFeedback
{
    private enum Pack { Zenith, Custom, Off }
    private enum Cue { None, Notification, Press1, Press2, Press3, Back, UiOpen, MenuOpen, Confirm, Warning, Click, Open }
    private static readonly int[] SoundIds = { 8, 9, 66, 67, 84, 106 };
    private static readonly float[] Volumes = { 0.4f, 0.25f, 0.5f, 0.75f, 1f };
    private static readonly Dictionary<Cue, AudioClip?> clips = new();
    private static readonly AudioSource?[] channels = new AudioSource?[3];
    private static GameObject? host;
    private static Cue pending;
    private static bool? hand;
    private static float nextClick, nextNotice, nextWarning;
    private static int stoppedFrame = -1;

    private static int Index(string name) => ButtonManager.GetButton(name)?.OptionIndex ?? 0;
    private static bool Enabled(string name) => ButtonManager.GetButton(name)?.Enabled != false;
    private static Pack Current => (Pack)Index("Sound Pack");

    [MenuButton("Sound Pack", ButtonType.Option, Category = "Settings", Order = 39, Options = new[] { "Zenith", "Custom", "Off" },
        Description = "Zenith plays a different sound for each action. Custom uses your Click Sound and Open Sound.", Notify = false)]
    public static void SetPack()
    {
        if (Current == Pack.Off) Stop();
    }

    [MenuButton("Click Sound", ButtonType.Option, Category = "Settings", Order = 40, Options = new[] { "Original", "Wood", "Keyboard", "Default", "Bubble", "Jar", "Embedded", "Off", "Press 1", "Press 2", "Press 3", "Apple Pay", "Back" },
        Description = "Choose a fixed click for the Custom pack. Embedded uses Click.wav.", Notify = false)]
    public static void SetSound() => SelectCustom();

    [MenuButton("Click Volume", ButtonType.Option, Category = "Settings", Order = 41, Options = new[] { "40%", "25%", "50%", "75%", "100%" }, Notify = false)]
    public static void SetVolume() => SetGain(false);

    [MenuButton("Menu Open Sound", ButtonType.Toggle, Category = "Settings", Order = 43, DefaultEnabled = true, runOption = RunOption.Once, Notify = false)]
    public static void EnableOpen() => SetGain(true);

    [MenuDisable("Menu Open Sound")]
    public static void DisableOpen()
    {
        var source = channels[1];
        if (source != null) source.Stop();
    }

    [MenuButton("Open Sound", ButtonType.Option, Category = "Settings", Order = 44, Options = new[] { "Original", "Wood", "Keyboard", "Default", "Bubble", "Jar", "Embedded", "Off", "Menu Open", "UI Open" },
        Description = "Choose a fixed opening sound for the Custom pack. Embedded uses Open.wav.", Notify = false)]
    public static void SetOpenSound()
    {
        if (SelectCustom()) PlayOpen();
    }

    [MenuButton("Open Volume", ButtonType.Option, Category = "Settings", Order = 45, Options = new[] { "40%", "25%", "50%", "75%", "100%" }, Notify = false)]
    public static void SetOpenVolume() => SetGain(true);

    [MenuButton("Notification FX", ButtonType.Option, Category = "Settings", Order = 46, Options = new[] { "All", "Warnings", "Off" },
        Description = "Zenith notifications and safety warnings use Click Volume.", Notify = false)]
    public static void SetNotifications()
    {
        var source = channels[2];
        if (Index("Notification FX") != 0 && source != null) source.Stop();
    }

    private static bool SelectCustom()
    {
        if (!Main.IsMenuOpen || ButtonManager.Restoring || Current == Pack.Off) return false;
        if (ButtonManager.GetButton("Sound Pack") is { } pack) ButtonManager.SetOption(pack, (int)Pack.Custom);
        return true;
    }

    private static float Gain(bool open) => Volumes[Mathf.Clamp(Index(open ? "Open Volume" : "Click Volume"), 0, Volumes.Length - 1)];

    private static void SetGain(bool open)
    {
        float volume = Gain(open);
        for (int i = 0; i < channels.Length; i++)
        {
            var source = channels[i];
            if (source != null && (i == 1) == open) source.volume = volume;
        }
    }

    public static void PlayOpen() => Queue(Cue.MenuOpen);
    internal static void OpenUI() => Queue(Cue.UiOpen);
    internal static void Back() => Queue(Cue.Back);
    internal static void Confirm() => Queue(Cue.Confirm);
    internal static void Notification() => Queue(Cue.Notification);
    internal static void Warning() => Queue(Cue.Warning);

    public static void Play(bool? rightHand = null, bool? toggle = null)
    {
        hand = rightHand;
        Queue(toggle switch { true => Cue.Press2, false => Cue.Press3, _ => Cue.Press1 });
    }

    private static void Queue(Cue cue)
    {
        if (!ButtonManager.Initialized || ButtonManager.Restoring || stoppedFrame == Time.frameCount || cue <= pending) return;
        if (Current == Pack.Off) return;
        if (Current == Pack.Custom && cue is not (Cue.Press1 or Cue.Press2 or Cue.Press3 or Cue.MenuOpen)) return;
        if (cue is Cue.Warning or Cue.Notification)
        {
            int mode = Index("Notification FX");
            if (mode == 2 || mode == 1 && cue == Cue.Notification) return;
        }
        else if (cue is Cue.MenuOpen or Cue.UiOpen)
        {
            if (!Enabled("Menu Open Sound")) return;
        }
        else if (!Enabled("Click Sounds")) return;
        pending = cue;
    }

    internal static void Flush()
    {
        if (pending == Cue.None) return;
        Cue cue = pending;
        bool right = hand ?? true;
        pending = Cue.None;
        hand = null;
        if (Current == Pack.Off || ButtonManager.Restoring) return;
        float now = Time.unscaledTime;
        bool open = cue is Cue.MenuOpen or Cue.UiOpen;
        int channel = open ? 1 : cue is Cue.Notification or Cue.Warning ? 2 : 0;
        if (channel == 0)
        {
            if (!Enabled("Click Sounds") || now < nextClick && cue != Cue.Confirm) return;
            nextClick = now + 0.04f;
        }
        if (open && !Enabled("Menu Open Sound")) return;
        if (cue == Cue.Notification && now < nextNotice || cue == Cue.Warning && now < nextWarning) return;
        if (cue == Cue.Warning) nextWarning = now + 0.7f;
        if (channel == 2) nextNotice = now + 1.2f;

        AudioClip? clip;
        if (Current == Pack.Custom)
        {
            int choice = Index(open ? "Open Sound" : "Click Sound");
            if (choice == 7) return;
            clip = Custom(choice, open);
        }
        else clip = Embedded(cue);
        float gain = Gain(open);
        if (clip == null)
        {
            if (VRRig.LocalRig != null) VRRig.LocalRig.PlayHandTapLocal(8, right, gain);
            return;
        }
        var source = Source(channel);
        source.Stop();
        source.volume = gain;
        source.pitch = CodeRot.Pitch;
        source.clip = clip;
        source.Play();
    }

    internal static void ResetRotPitch()
    {
        foreach (var source in channels) if (source != null) source.pitch = 1;
    }

    private static AudioClip? Custom(int choice, bool open)
    {
        Cue fallback = open ? Cue.Open : Cue.Click;
        if ((uint)choice < SoundIds.Length) return BuiltIn(SoundIds[choice]) ?? Embedded(fallback);
        Cue cue = (open, choice) switch
        {
            (true, 8) => Cue.MenuOpen,
            (true, 9) => Cue.UiOpen,
            (false, 8) => Cue.Press1,
            (false, 9) => Cue.Press2,
            (false, 10) => Cue.Press3,
            (false, 11) => Cue.Confirm,
            (false, 12) => Cue.Back,
            _ => fallback
        };
        return Embedded(cue) ?? BuiltIn(8);
    }

    private static AudioSource Source(int channel)
    {
        if (channels[channel] != null) return channels[channel]!;
        if (host == null)
        {
            host = new GameObject("Zenith Menu Feedback");
            Object.DontDestroyOnLoad(host);
        }
        var source = host.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.ignoreListenerPause = true;
        channels[channel] = source;
        return source;
    }

    private static AudioClip? BuiltIn(int id)
    {
        var materials = GTPlayer.Instance != null ? GTPlayer.Instance.materialData : null;
        if (materials == null || materials.Count == 0) return null;
        if (id >= materials.Count) id = materials.Count > 8 ? 8 : 0;
        var surface = materials[id];
        return surface.overrideAudio && surface.audio != null ? surface.audio : materials[0].audio;
    }

    private static AudioClip? Embedded(Cue cue)
    {
        if (clips.TryGetValue(cue, out var clip)) return clip;
        try
        {
            using var file = typeof(MenuFeedback).Assembly.GetManifestResourceStream($"Zenith.Sounds.{cue}.wav");
            if (!EmbeddedSound.TryRead(file, out var samples, out int channels, out int rate))
                throw new InvalidDataException("Use mono or stereo PCM16 WAV, 8-96 kHz, up to 5 seconds.");
            clip = AudioClip.Create("Zenith " + cue, samples.Length / channels, channels, rate, false);
            if (clip == null || !clip.SetData(samples, 0)) throw new InvalidDataException("Could not load audio samples.");
            clips[cue] = clip;
            return clip;
        }
        catch (Exception ex)
        {
            if (clip != null) Object.Destroy(clip);
            clips[cue] = null;
            Debug.LogWarning($"[{Constantss.Name}] {cue}.wav: {ex.Message}");
            return null;
        }
    }

    internal static void Stop()
    {
        stoppedFrame = Time.frameCount;
        pending = Cue.None;
        hand = null;
        foreach (var source in channels) if (source != null) source.Stop();
    }

    public static void Shutdown()
    {
        Stop();
        if (host != null) Object.Destroy(host);
        host = null;
        Array.Clear(channels, 0, channels.Length);
        foreach (var clip in clips.Values) if (clip != null) Object.Destroy(clip);
        clips.Clear();
        nextClick = nextNotice = nextWarning = 0f;
        stoppedFrame = -1;
    }
}
