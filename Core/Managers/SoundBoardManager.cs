// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections;
using UnityEngine;
using Zenith.Mods.SoundBoard;
using Zenith.Stuff;

namespace Zenith.Core.Managers;

public static class SoundboardManager
{
    public sealed class SoundData
    {
        public string Name, Path, Title, Artist;
        private bool Tagged;

        public SoundData(string name, string path)
        {
            Name = SoundTags.Label(name);
            Path = path;
            int split = Name.IndexOf(" - ", StringComparison.Ordinal);
            Artist = split > 0 ? Name.Substring(0, split).Trim() : "";
            Title = split > 0 ? Name.Substring(split + 3).Trim() : Name;
        }

        public void ReadMetadata()
        {
            if (Tagged) return;
            Tagged = true;
            SoundTags.Read(Path, ref Title, ref Artist);
        }
    }

    public static readonly List<SoundData> Sounds = new();
    public static readonly float[] Presets = { 0.25f, 0.50f, 0.75f, 1f };
    public static int SelectedIndex;
    public static int VolumeIndex = 2;
    public static int MicVolumeIndex = 3;
    public static bool AutoPlay, Shuffle, Repeat;
    public static string CurrentName => Selected?.Name ?? "No Sounds";
    public static string NextName => Sounds.Count == 0 ? "No Sounds" : Sounds[(CurrentIndex + 1) % Sounds.Count].Name;
    private static int CurrentIndex => Playing == null ? Mathf.Clamp(SelectedIndex, 0, Sounds.Count - 1) : Mathf.Max(0, Sounds.IndexOf(Playing));
    public static bool IsPlaying => SoundManager.IsPlaying;
    public static bool IsLoading { get; private set; }
    public static string LastError { get; private set; } = "";
    public static SoundData? Playing { get; private set; }
    public static SoundData? Selected => Sounds.Count == 0 ? null : Sounds[Mathf.Clamp(SelectedIndex, 0, Sounds.Count - 1)];
    public static event Action? Changed;
    internal static event Action? Stopped;

    private static MonoBehaviour? Host;
    private static Coroutine? Loading;
    private static IEnumerator? Request;
    private static AudioClip? TrackClip;
    private static bool PauseAfterLoad;

    public static string Clock(float seconds)
    {
        int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
        return $"{total / 60}:{total % 60:00}";
    }

    public static void Initialize(MonoBehaviour host)
    {
        if (Host != null) return;
        Host = host;
        SoundManager.Init();
        SoundManager.ClipFinished += Finished;
        SetVolume(VolumeIndex);
        SetMicVolume(MicVolumeIndex);
        SetPlaybackMode(SoundManager.PlaybackMode.Local);
        Reload();
        host.StartCoroutine(DemoSounds.Download(RefreshList));
    }

    public static void Reload()
    {
        ResetPlayback();
        SoundManager.ClearCache();
        RefreshList();
    }

    public static void RefreshDownloaded(string path)
    {
        RefreshList();
        int index = Sounds.FindIndex(sound => string.Equals(sound.Path, path, StringComparison.OrdinalIgnoreCase));
        if (index >= 0) Select(index);
    }

    private static void RefreshList()
    {
        string? selected = Selected?.Path;
        Sounds.Clear();
        var paths = new HashSet<string>(StringComparer.Ordinal);
        foreach (var sound in FileManager.GetSounds())
            if (paths.Add(sound.Source)) Sounds.Add(new SoundData(sound.Name, sound.Source));
        SelectedIndex = Mathf.Max(0, Sounds.FindIndex(track => track.Path == selected));
        Selected?.ReadMetadata();
        Changed?.Invoke();
    }

    public static void SetVolume(int index)
    {
        VolumeIndex = Mathf.Clamp(index, 0, Presets.Length - 1);
        SoundManager.SetVolume(Presets[VolumeIndex]);
        var button = ButtonManager.GetButton("Volume");
        if (button != null) button.OptionIndex = VolumeIndex;
        Changed?.Invoke();
    }

    public static void SetMicVolume(int index)
    {
        MicVolumeIndex = Mathf.Clamp(index, 0, Presets.Length - 1);
        SoundManager.SetMicrophoneVolume(Presets[MicVolumeIndex]);
        var button = ButtonManager.GetButton("Mic Volume");
        if (button != null) button.OptionIndex = MicVolumeIndex;
        Changed?.Invoke();
    }

    public static void SetPlaybackMode(SoundManager.PlaybackMode mode)
    {
        SoundManager.SetPlaybackMode(mode);
        var button = ButtonManager.GetButton("Sound Output");
        if (button != null) button.OptionIndex = (int)SoundManager.Mode;
        Changed?.Invoke();
    }

    public static void Select(int index)
    {
        if (Sounds.Count == 0) return;
        SelectedIndex = (index % Sounds.Count + Sounds.Count) % Sounds.Count;
        Selected?.ReadMetadata();
        Changed?.Invoke();
    }

    public static void Next() => Skip(1);
    public static void Previous() => Skip(-1);
    private static void Skip(int step)
    {
        bool paused = SoundManager.IsPaused || IsLoading && PauseAfterLoad;
        if (Sounds.Count > 0) Select(CurrentIndex + step);
        StartTrack(paused);
    }

    public static void SetRepeat(bool value)
    {
        if (Repeat == value) return;
        Repeat = value;
        SoundManager.SetRepeat(value);
        ButtonManager.SetEnabled("Repeat", value);
        Changed?.Invoke();
    }

    public static void SetAutoPlay(bool value)
    {
        if (AutoPlay == value) return;
        AutoPlay = value;
        ButtonManager.SetEnabled("Autoplay", value);
        Changed?.Invoke();
    }

    public static void SetShuffle(bool value)
    {
        if (Shuffle == value) return;
        Shuffle = value;
        ButtonManager.SetEnabled("Shuffle", value);
        Changed?.Invoke();
    }

    public static void Play() => StartTrack(SoundManager.IsPaused && Playing != Selected || IsLoading && PauseAfterLoad);

    private static void StartTrack(bool paused)
    {
        if (!Mods.Safety.SessionSafety.AllowService("Soundboard playback")) return;
        Mods.Safety.SafetyJournal.Record("soundboard", "play");
        if (Host == null) return;
        var selected = Selected;
        if (selected == null)
        {
            MenuFeedback.Warning();
            LastError = $"Add files to {Constantss.GameRootPath}/Sounds and reload.";
            Changed?.Invoke();
            return;
        }
        ResetPlayback();
        PauseAfterLoad = paused;
        Playing = selected;
        selected.ReadMetadata();
        IsLoading = true;
        Loading = Host.StartCoroutine(PlayRoutine(selected));
        Changed?.Invoke();
    }

    private static IEnumerator PlayRoutine(SoundData track)
    {
        yield return null;
        var request = SoundManager.Load(track.Path, clip => TrackClip = clip);
        Request = request;
        try
        {
            while (true)
            {
                try
                {
                    if (!request.MoveNext()) break;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[{Constantss.GUID}] Sound load failed: {ex.GetType().Name}");
                    break;
                }
                yield return request.Current;
            }
        }
        finally
        {
            (request as IDisposable)?.Dispose();
            if (Request == request) Request = null;
        }
        Loading = null;
        IsLoading = false;
        if (!Mods.Safety.SessionSafety.GameplayAllowed()) { ResetPlayback(); yield break; }
        if (TrackClip != null) SoundManager.Play(TrackClip, PauseAfterLoad);
        else
        {
            MenuFeedback.Warning();
            LastError = "Could not load " + track.Name;
            Playing = null;
        }
        PauseAfterLoad = false;
        Changed?.Invoke();
    }

    private static void ResetPlayback()
    {
        if (Loading != null && Host != null) Host.StopCoroutine(Loading);
        (Request as IDisposable)?.Dispose();
        Request = null;
        Loading = null;
        TrackClip = null;
        Playing = null;
        IsLoading = false;
        LastError = "";
        PauseAfterLoad = false;
        SoundManager.Stop();
    }

    public static void Stop()
    {
        ResetPlayback();
        Stopped?.Invoke();
        Changed?.Invoke();
    }

    public static void TogglePlay()
    {
        if (IsPlaying || IsLoading || SoundManager.IsPaused) Stop();
        else Play();
    }

    public static void TogglePause()
    {
        if (IsLoading) return;
        if (SoundManager.IsPaused) SoundManager.Resume();
        else if (IsPlaying) SoundManager.Pause();
        else { Play(); return; }
        Changed?.Invoke();
    }

    public static void Tick()
    {
        if (Playing != null && !IsLoading && SoundManager.CurrentClip != TrackClip)
        {
            Playing = null;
            TrackClip = null;
            Changed?.Invoke();
        }
        SoundManager.Tick();
    }

    private static void Finished()
    {
        if (Playing == null) return;
        if (AutoPlay && !Repeat && Sounds.Count > 0)
        {
            int step = Shuffle && Sounds.Count > 1 ? UnityEngine.Random.Range(1, Sounds.Count) : 1;
            Skip(step);
        }
        else
        {
            ResetPlayback();
            Changed?.Invoke();
        }
    }

    public static void Shutdown()
    {
        SoundManager.ClipFinished -= Finished;
        Stop();
        SoundManager.Shutdown();
        Host = null;
    }
}
