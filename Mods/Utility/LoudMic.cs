// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Photon.Voice;
using Photon.Voice.Unity;
using UnityEngine;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;
using Object = UnityEngine.Object;

namespace Zenith.Mods.Utility;

public static class LoudMic
{
    private static Recorder? modifiedRecorder;
    private static LoudMicProcessor? processor;
    private static LoudMicPreview? preview;
    private static float originalGain;
    private static bool originalEnabled, ownedProcessor;
    private static AudioClip? previewClip;
    private static AudioSource? previewSource;
    private static string? previewDevice;
    private static bool previewStarted;
    private static readonly float[] Gains = { 1f, 1.25f, 1.5f, 1.75f, 2f };

    private static Recorder? Current => NetworkSystem.Instance?.VoiceConnection?.PrimaryRecorder ??
        (GorillaTagger.Instance != null ? GorillaTagger.Instance.myRecorder : null);

    [MenuButton("Loud Mic", ButtonType.Toggle, Category = "Utility", Order = 20, RememberState = false, runOption = RunOption.Once, Description = "Applies capped gain to your outgoing microphone audio.")]
    public static void Enable()
    {
        Recorder? recorder = Current;
        if (recorder == null) { ButtonManager.SetEnabled("Loud Mic", false); return; }
        Restore();
        modifiedRecorder = recorder;
        processor = recorder.GetComponent<LoudMicProcessor>();
        ownedProcessor = processor == null;
        if (processor == null) processor = recorder.gameObject.AddComponent<LoudMicProcessor>();
        originalEnabled = processor.enabled;
        originalGain = processor.Gain;
        processor.Gain = SelectedGain();
        processor.enabled = true;
        PortTools.Register(Restore);
        if (recorder.IsRecording) recorder.RestartRecording(true);
    }

    [MenuDisable("Loud Mic")]
    public static void Disable() => Restore();

    [MenuButton("Loud Mic Gain", ButtonType.Option, Category = "Utility", ForMods = new[] { "Loud Mic" }, Order = 21, Options = new[] { "100%", "125%", "150%", "175%", "200%" }, Notify = false, Description = "Caps amplification at 2x and limits samples below full scale.")]
    public static void SetGain()
    {
        float gain = SelectedGain();
        if (processor != null) processor.Gain = gain;
        if (preview != null) preview.Gain = gain;
    }

    [MenuButton("Loud Mic Local Preview", ButtonType.Press, Category = "Utility", ForMods = new[] { "Loud Mic" }, Order = 22, Notify = false, Description = "Locally monitors microphone input; preview audio is not sent to voice chat.")]
    public static void TogglePreview()
    {
        if (previewStarted) { StopPreview(); return; }
        if (Microphone.devices.Length == 0) { CreativeTools.Notice("No microphone is available for local preview."); return; }
        previewDevice = Microphone.devices[0];
        previewClip = Microphone.Start(previewDevice, true, 1, 48000);
        if (previewClip == null) { StopPreview(); return; }
        var sourceObject = new GameObject("Zenith Loud Mic Local Preview");
        previewSource = sourceObject.AddComponent<AudioSource>();
        previewSource.clip = previewClip;
        previewSource.loop = true;
        preview = sourceObject.AddComponent<LoudMicPreview>();
        preview.Gain = SelectedGain();
        previewSource.Play();
        previewStarted = true;
        PortTools.Register(StopPreview);
    }

    private static float SelectedGain()
    {
        int index = Mathf.Clamp(ButtonManager.GetButton("Loud Mic Gain")?.OptionIndex ?? 0, 0, Gains.Length - 1);
        return Gains[index];
    }

    private static void Restore()
    {
        if (processor != null)
        {
            processor.Gain = originalGain;
            processor.enabled = originalEnabled;
            if (ownedProcessor) Object.Destroy(processor);
        }
        if (modifiedRecorder != null && modifiedRecorder.IsRecording) modifiedRecorder.RestartRecording(true);
        modifiedRecorder = null;
        processor = null;
        ownedProcessor = false;
    }

    private static void StopPreview()
    {
        if (previewSource != null) Object.Destroy(previewSource.gameObject);
        if (!string.IsNullOrEmpty(previewDevice) && Microphone.IsRecording(previewDevice)) Microphone.End(previewDevice);
        previewSource = null;
        previewClip = null;
        previewDevice = null;
        preview = null;
        previewStarted = false;
    }
}

internal sealed class LoudMicPreview : MonoBehaviour
{
    internal float Gain = 1f;
    private void OnAudioFilterRead(float[] data, int channels)
    {
        float gain = Mathf.Clamp(Gain, 1f, 2f);
        for (int i = 0; i < data.Length; i++) data[i] = Mathf.Clamp(data[i] * gain, -0.95f, 0.95f);
    }
}

internal sealed class LoudMicProcessor : VoiceComponent
{
    internal float Gain = 1f;
    private FloatGainProcessor? floats;
    private ShortGainProcessor? shorts;

    public void PhotonVoiceCreated(PhotonVoiceCreatedParams parameters)
    {
        if (!enabled) return;
        if (parameters.Voice is LocalVoiceAudioFloat floatVoice)
        {
            floats = new FloatGainProcessor(this);
            floatVoice.AddPostProcessor(floats);
        }
        else if (parameters.Voice is LocalVoiceAudioShort shortVoice)
        {
            shorts = new ShortGainProcessor(this);
            shortVoice.AddPostProcessor(shorts);
        }
    }

    private void OnDisable()
    {
        if (floats != null) floats.Bypass = true;
        if (shorts != null) shorts.Bypass = true;
    }

    private sealed class FloatGainProcessor : IProcessor<float>
    {
        private readonly LoudMicProcessor owner;
        private float[] output = Array.Empty<float>();
        internal volatile bool Bypass;
        internal FloatGainProcessor(LoudMicProcessor owner) => this.owner = owner;
        public float[] Process(float[] input)
        {
            if (Bypass || input.Length == 0) return input;
            if (output.Length != input.Length) output = new float[input.Length];
            float gain = Mathf.Clamp(owner.Gain, 1f, 2f);
            for (int i = 0; i < input.Length; i++) output[i] = Mathf.Clamp(input[i] * gain, -0.95f, 0.95f);
            return output;
        }
        public void Dispose() => Bypass = true;
    }

    private sealed class ShortGainProcessor : IProcessor<short>
    {
        private readonly LoudMicProcessor owner;
        private short[] output = Array.Empty<short>();
        internal volatile bool Bypass;
        internal ShortGainProcessor(LoudMicProcessor owner) => this.owner = owner;
        public short[] Process(short[] input)
        {
            if (Bypass || input.Length == 0) return input;
            if (output.Length != input.Length) output = new short[input.Length];
            float gain = Mathf.Clamp(owner.Gain, 1f, 2f);
            for (int i = 0; i < input.Length; i++)
                output[i] = (short)Mathf.Clamp(input[i] * gain, -31129f, 31129f);
            return output;
        }
        public void Dispose() => Bypass = true;
    }
}
