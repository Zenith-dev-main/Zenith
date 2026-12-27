// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core.Managers;
using UnityEngine;
using Zenith.Mods.Preview;

namespace Zenith.Mods.SoundBoard;

internal sealed class PlaybackDsp : MonoBehaviour
{
    internal sealed class Settings
    {
        internal double Low, Mid, High, Threshold = -18, Ratio = 4;
        internal bool Equalizer, Compressor;
    }

    internal volatile Settings Configuration = new();
    private readonly double[,] z1 = new double[3, 8], z2 = new double[3, 8];
    private readonly double[,] coeff = new double[3, 5];
    private Settings? configured;
    private double envelope;
    private int rate;
    private void Awake()
    {
        rate = AudioSettings.outputSampleRate;
    }

    private void OnAudioFilterRead(float[] data, int channels)
    {
        if (channels < 1 || channels > 8)
            return;
        var settings = Configuration;
        if (!settings.Equalizer && !settings.Compressor) return;
        if (!ReferenceEquals(settings, configured))
        {
            SetBand(0, 180, settings.Low);
            SetBand(1, 1000, settings.Mid);
            SetBand(2, 6500, settings.High);
            configured = settings;
        }

        double attack = Math.Exp(-1 / (.01 * Math.Max(8000, rate))), release = Math.Exp(-1 / (.12 * Math.Max(8000, rate)));
        for (int i = 0; i < data.Length; i++)
        {
            int channel = i % channels;
            double sample = data[i];
            if (settings.Equalizer)
                for (int band = 0; band < 3; band++)
                {
                    double output = sample * coeff[band, 0] + z1[band, channel];
                    z1[band, channel] = sample * coeff[band, 1] - output * coeff[band, 3] + z2[band, channel];
                    z2[band, channel] = sample * coeff[band, 2] - output * coeff[band, 4];
                    sample = output;
                }

            if (settings.Compressor)
            {
                double amplitude = Math.Abs(sample), c = amplitude > envelope ? attack : release;
                envelope = c * envelope + (1 - c) * amplitude;
                double db = 20 * Math.Log10(Math.Max(envelope, 1e-8));
                if (db > settings.Threshold)
                    sample *= Math.Pow(10, (settings.Threshold + (db - settings.Threshold) / settings.Ratio - db) / 20);
            }

            data[i] = (float)Math.Max(-1, Math.Min(1, sample));
        }
    }

    private void SetBand(int band, double frequency, double gain)
    {
        double a = Math.Pow(10, gain / 40), w = 2 * Math.PI * Math.Min(frequency, rate * .45) / Math.Max(8000, rate), alpha = Math.Sin(w) / 2, den = 1 + alpha / a;
        coeff[band, 0] = (1 + alpha * a) / den;
        coeff[band, 1] = -2 * Math.Cos(w) / den;
        coeff[band, 2] = (1 - alpha * a) / den;
        coeff[band, 3] = -2 * Math.Cos(w) / den;
        coeff[band, 4] = (1 - alpha / a) / den;
    }
}

internal sealed partial class SoundStudio : PreviewFeature
{
    private AudioSource? source;
    private PlaybackDsp? dsp;
    private float low, mid, high, threshold = -18, ratio = 4, bpm = 120;
    private bool changed;
    private readonly AudioClip?[] pads = new AudioClip?[4];
    private readonly AudioSource?[] padVoices = new AudioSource?[4];

    private readonly List<(SoundboardManager.SoundData track, string cue)> cues = new();
    private int cursor;
    private string cue = "";
    protected override void Setup()
    {
        Open();
        SoundManager.Init();
        source = SoundManager.PlaybackSource;
        if (source == null)
        {
            Unavailable("playback source unavailable");
            return;
        }

        if (Mode is "Playback Equalizer" or "Playback Compressor")
        {
            dsp = source.gameObject.AddComponent<PlaybackDsp>();
            Apply();
        }

        if (Mode == "Beat-Synced Sample Pads")
        {
            SoundboardManager.Stopped += SilencePads;
            for (int i = 0; i < 4; i++)
            {
                var obj = new GameObject("Zenith Pad Voice " + i);
                obj.transform.SetParent(transform, false);
                Objects.Add(obj);
                padVoices[i] = obj.AddComponent<AudioSource>();
                padVoices[i]!.playOnAwake = false;
                padVoices[i]!.volume = .5f;
            }
        }
    }

    private void Apply()
    {
        if (dsp != null)
            dsp.Configuration = new PlaybackDsp.Settings
            {
                Equalizer = Mode == "Playback Equalizer",
                Compressor = Mode == "Playback Compressor",
                Low = low,
                Mid = mid,
                High = high,
                Threshold = threshold,
                Ratio = ratio
            };
    }

    protected override void Tick()
    {
        if (source == null)
        {
            Unavailable("playback source changed");
            return;
        }

        if (Mode == "Speech Ducking")
        {
            if (SoundManager.Mode == SoundManager.PlaybackMode.Microphone)
            {
                Status = "Switch Sound Output to Local or Both for ducking";
                return;
            }
            var recorder = GorillaTagger.Instance.myRecorder;
            bool speech = recorder != null && recorder.SourceType == Photon.Voice.Unity.Recorder.InputSourceType.Microphone && recorder.IsCurrentlyTransmitting;
            float target = SoundManager.Volume * (speech ? .25f : 1f);
            source.volume = Mathf.MoveTowards(source.volume, target, Time.unscaledDeltaTime * (speech ? 4 : 1));
            changed = true;
            Status = recorder == null ? "Voice recorder unavailable" : speech ? "Voice active: playback ducked" : "Playback gain restored";
        }
    }

    protected override void Panel()
    {
        if (Mode == "Playback Equalizer")
        {
            low = Slider("180 Hz dB", low, -12, 12);
            mid = Slider("1 kHz dB", mid, -12, 12);
            high = Slider("6.5 kHz dB", high, -12, 12);
            if (dsp != null && (dsp.Configuration.Low != low || dsp.Configuration.Mid != mid || dsp.Configuration.High != high))
                Apply();
        }

        if (Mode == "Playback Compressor")
        {
            threshold = Slider("Threshold dBFS", threshold, -36, -3);
            ratio = Slider("Ratio", ratio, 1, 10);
            if (dsp != null && (dsp.Configuration.Threshold != threshold || dsp.Configuration.Ratio != ratio))
                Apply();
        }

        if (Mode == "Speech Ducking")
        {
            float value = Slider("Unducked gain", SoundManager.Volume, 0, 1);
            if (value != SoundManager.Volume)
                SoundManager.SetVolume(value);
            Text("Uses the game's voice-transmission activity; does not start or record your mic.");
        }

        if (Mode == "Beat-Synced Sample Pads")
        {
            bpm = Slider("BPM", bpm, 40, 200);
            for (int i = 0; i < 4; i++)
            {
                Text("Pad " + (i + 1) + ": " + (pads[i] != null ? pads[i]!.name : "empty"));
                if (Button("Assign current clip to pad " + (i + 1)))
                    pads[i] = SoundManager.CurrentClip;
                if (Button("Queue pad " + (i + 1)) && pads[i] != null)
                {
                    double step = 60 / bpm;
                    double scheduled = (Math.Floor((AudioSettings.dspTime + .05) / step) + 1) * step;
                    padVoices[i]!.Stop();
                    padVoices[i]!.clip = pads[i];
                    padVoices[i]!.PlayScheduled(scheduled);
                }
            }
        }

        if (Mode == "Audio Cue Sheet")
        {
            cue = GUILayout.TextField(cue, 120);
            if (Button("Add current clip and cue"))
            {
                if (cues.Count == 32) Status = "Cue sheet is full";
                else if (SoundboardManager.Playing is not { } track || SoundManager.CurrentClip == null) Status = "Play a track before adding a cue";
                else
                {
                    cues.Add((track, cue));
                    cue = "";
                    Status = "Added " + track.Name;
                }
            }
            for (int i = 0; i < cues.Count; i++)
                Text((cursor == i ? "> " : "") + cues[i].cue + " | " + cues[i].track.Name);
            if (Button("Play next cue") && cursor < cues.Count)
            {
                var entry = cues[cursor++];
                int index = SoundboardManager.Sounds.FindIndex(sound => string.Equals(sound.Path, entry.track.Path, StringComparison.OrdinalIgnoreCase));
                if (index < 0) Status = "Missing track " + entry.track.Name;
                else
                {
                    SoundboardManager.Select(index);
                    SoundboardManager.Play();
                    Status = entry.cue;
                }
            }

            if (Button("Reset cue cursor")) cursor = 0;
            if (Button("Clear cue sheet")) { cues.Clear(); cursor = 0; }
        }
    }

    private void SilencePads()
    {
        foreach (var voice in padVoices)
            if (voice != null)
                voice.Stop();
    }

    protected override void Cleanup()
    {
        if (dsp != null)
        {
            dsp.Configuration = new PlaybackDsp.Settings();
            dsp.enabled = false;
            Destroy(dsp);
        }

        if (changed && source != null) SoundManager.SetVolume(SoundManager.Volume);
        SoundboardManager.Stopped -= SilencePads;
        SilencePads();
        base.Cleanup();
    }
}
