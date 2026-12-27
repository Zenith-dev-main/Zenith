// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections;
using Photon.Voice.Unity;
using UnityEngine;
using UnityEngine.Networking;
using Zenith.Stuff;

namespace Zenith.Core.Managers;

public static class SoundManager
{
    public enum PlaybackMode { Local, Microphone, Both }

    private static readonly Dictionary<string, AudioClip> Cache = new();
    private static readonly Queue<string> CachedPaths = new();
    private static AudioSource? Source;
    private static Recorder? MicRecorder;
    private static AudioClip? MicClip;
    private static Recorder.InputSourceType OriginalSource;
    private static AudioClip? OriginalClip;
    private static bool OriginalLoop;
    private static bool OriginalRecording;
    private static bool Paused;
    private static bool PausedBeforeStart;
    private static bool WasPlaying;
    private static bool ManualStop;

    public static AudioSource? PlaybackSource => Source;
    public static AudioClip? CurrentClip => Source != null ? Source.clip : null;
    public static bool IsPlaying => Source != null && Source.isPlaying;
    public static bool IsPaused => Paused;
    public static float CurrentTime => Source != null && Source.clip != null ? Source.time : 0f;
    public static float CurrentLength => CurrentClip != null ? CurrentClip.length : 0f;
    public static float Volume { get; private set; } = 0.75f;
    public static float MicrophoneVolume { get; private set; } = 1f;
    public static PlaybackMode Mode { get; private set; } = PlaybackMode.Local;
    public static bool Repeat { get; private set; }
    public static event Action? ClipFinished;

    public static void Init()
    {
        if (Source != null) return;
        GameObject obj = new(Constantss.GUID + ".SoundObject");
        UnityEngine.Object.DontDestroyOnLoad(obj);
        Source = obj.AddComponent<AudioSource>();
        Source.playOnAwake = false;
        Source.spatialBlend = 0f;
        Source.volume = Volume;
    }

    public static void SetVolume(float volume)
    {
        Volume = Mathf.Clamp01(volume);
        ApplyVolume();
    }

    private static void ApplyVolume()
    {
        if (Source != null) Source.volume = Mode == PlaybackMode.Microphone && MicRecorder != null ? 0f : Volume;
    }

    public static void SetMicrophoneVolume(float volume)
    {
        MicrophoneVolume = Mathf.Clamp01(volume);
        RestartMicIfPlaying();
    }

    public static void SetPlaybackMode(PlaybackMode mode)
    {
        if (Mode == mode || !Enum.IsDefined(typeof(PlaybackMode), mode)) return;
        Mode = mode;
        RestartMicIfPlaying();
    }

    public static void SetRepeat(bool repeat)
    {
        Repeat = repeat;
        if (Source != null) Source.loop = repeat;
        if (MicRecorder != null) MicRecorder.LoopAudioClip = repeat;
    }

    public static void Play(AudioClip clip) => Play(clip, false);

    public static void Play(AudioClip clip, bool paused)
    {
        if (clip == null) return;
        Init();
        if (Source == null) return;

        StopMic();
        Source.Stop();
        Source.clip = clip;
        Source.loop = Repeat;
        if (!paused) Source.Play();

        Paused = paused;
        PausedBeforeStart = paused;
        WasPlaying = true;
        ManualStop = false;

        RestartMicIfPlaying();
    }

    public static void Pause()
    {
        if (Source == null || !Source.isPlaying) return;
        Source.Pause();
        StopMic();
        Paused = true;
    }

    public static void Resume()
    {
        if (Source == null || !Paused) return;
        if (Source.clip == null) return;
        if (PausedBeforeStart) Source.Play();
        else Source.UnPause();
        PausedBeforeStart = false;
        Paused = false;
        WasPlaying = true;
        RestartMicIfPlaying();
    }

    public static void Seek(float seconds)
    {
        if (Source == null || Source.clip == null || float.IsNaN(seconds) || float.IsInfinity(seconds)) return;
        Source.time = Mathf.Clamp(seconds, 0f, Mathf.Max(0f, Source.clip.length - 0.001f));
        if (MicRecorder != null) RestartMicIfPlaying();
    }

    public static void Stop()
    {
        ManualStop = true;
        PausedBeforeStart = false;
        Paused = false;
        WasPlaying = false;
        StopMic();
        if (Source != null)
        {
            Source.Stop();
            Source.clip = null;
        }
    }

    public static void Tick()
    {
        if (Source == null || !WasPlaying || Paused) return;
        bool playing = Source.isPlaying;
        if (WasPlaying && !playing && !Paused && !ManualStop && Source.clip != null)
        {
            WasPlaying = false;
            StopMic();
            ClipFinished?.Invoke();
            return;
        }
        WasPlaying = playing;
    }

    private static bool StartMic(AudioClip clip)
    {
        Recorder? recorder = GorillaTagger.Instance != null ? GorillaTagger.Instance.myRecorder : null;
        if (recorder == null || !recorder.IsRecording || !recorder.TransmitEnabled || Source == null) return false;

        try
        {
            MicClip = CreateMicrophoneClip(clip, MicrophoneVolume, Source.timeSamples);
            OriginalSource = recorder.SourceType;
            OriginalClip = recorder.AudioClip;
            OriginalLoop = recorder.LoopAudioClip;
            OriginalRecording = recorder.IsRecording;
            MicRecorder = recorder;
            recorder.SourceType = Recorder.InputSourceType.AudioClip;
            recorder.AudioClip = MicClip;
            recorder.LoopAudioClip = Repeat;
            recorder.RestartRecording(true);
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[{Constantss.GUID}] Mic playback failed: {ex}");
            StopMic(true);
            return false;
        }
    }

    private static AudioClip CreateMicrophoneClip(AudioClip clip, float volume, int offset)
    {
        if (Mathf.Approximately(volume, 1f) && offset == 0) return clip;

        int length = clip.samples, channels = clip.channels;
        AudioClip copy = AudioClip.Create(clip.name + "_Mic", length, channels, clip.frequency, false);
        try
        {
            const int block = 16384;
            float[] samples = new float[checked(Math.Min(length, block) * channels)];
            for (int i = 0; i < length; i += block)
            {
                if (length - i < block && i > 0) samples = new float[(length - i) * channels];
                if (!clip.GetData(samples, (i + offset) % length)) throw new InvalidOperationException("Unable to read sound samples.");
                if (volume < 1f)
                    for (int j = 0; j < samples.Length; j++) samples[j] *= volume;
                if (!copy.SetData(samples, i)) throw new InvalidOperationException("Unable to write sound samples.");
            }
            return copy;
        }
        catch
        {
            UnityEngine.Object.Destroy(copy);
            throw;
        }
    }

    private static void StopMic(bool rollback = false)
    {
        Recorder? recorder = MicRecorder;
        MicRecorder = null;
        if (recorder != null && (rollback || recorder.AudioClip == MicClip))
        {
            try
            {
                bool resume = OriginalRecording && (rollback || recorder.IsRecording);
                recorder.StopRecording();
                recorder.SourceType = OriginalSource;
                recorder.AudioClip = OriginalClip;
                recorder.LoopAudioClip = OriginalLoop;
                if (resume) recorder.StartRecording();
            }
            catch (Exception ex) { Debug.LogWarning($"[{Constantss.GUID}] Could not restore microphone: {ex.Message}"); }
        }

        if (MicClip != null && MicClip != CurrentClip) UnityEngine.Object.Destroy(MicClip);
        MicClip = null;
        OriginalClip = null;
    }

    private static void RestartMicIfPlaying()
    {
        StopMic();
        if (Mode != PlaybackMode.Local && IsPlaying && CurrentClip != null && !StartMic(CurrentClip))
            Debug.LogWarning($"[{Constantss.GUID}] Mic playback unavailable. Playing locally.");
        ApplyVolume();
    }

    public static IEnumerator Load(string path, Action<AudioClip?> result)
    {
        if (Cache.TryGetValue(path, out var cached) && cached != null) { result(cached); yield break; }
        bool remote = Uri.TryCreate(path, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps;
        if (!remote && uri != null && !uri.IsFile) { result(null); yield break; }
        string source = remote ? path : new Uri(Path.GetFullPath(path)).AbsoluteUri;
        string ext = remote ? Path.GetExtension(uri!.AbsolutePath).ToLowerInvariant() : Path.GetExtension(path).ToLowerInvariant();
        AudioType type = ext == ".mp3" ? AudioType.MPEG : ext == ".ogg" ? AudioType.OGGVORBIS : ext == ".wav" ? AudioType.WAV : AudioType.UNKNOWN;
        if (type == AudioType.UNKNOWN) { result(null); yield break; }
        using UnityWebRequest request = UnityWebRequestMultimedia.GetAudioClip(source, type);
        request.timeout = 15;
        yield return request.SendWebRequest();
        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"[{Constantss.GUID}] Could not load sound: {request.error}");
            result(null);
            yield break;
        }
        AudioClip clip = DownloadHandlerAudioClip.GetContent(request);
        if (clip != null)
        {
            if (!Cache.ContainsKey(path)) CachedPaths.Enqueue(path);
            Cache[path] = clip;
            while (CachedPaths.Count > 4)
            {
                string oldest = CachedPaths.Dequeue();
                var expired = Cache[oldest];
                if (expired != null && expired == CurrentClip) { CachedPaths.Enqueue(oldest); continue; }
                Cache.Remove(oldest);
                if (expired != null) UnityEngine.Object.Destroy(expired);
            }
        }
        result(clip);
    }

    internal static void ClearCache()
    {
        foreach (AudioClip clip in Cache.Values) if (clip != null) UnityEngine.Object.Destroy(clip);
        Cache.Clear();
        CachedPaths.Clear();
    }

    public static void Shutdown()
    {
        Stop();
        if (Source != null) UnityEngine.Object.Destroy(Source.gameObject);
        Source = null;
        ClearCache();
    }
}
