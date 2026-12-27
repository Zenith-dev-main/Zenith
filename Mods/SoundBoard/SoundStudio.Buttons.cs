// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Stuff;

namespace Zenith.Mods.SoundBoard;

internal sealed partial class SoundStudio
{
    [MenuButton("Playback Equalizer", ButtonType.Toggle, Category = "Soundboard", Order = 4094, runOption = RunOption.Once, Description = "Adjust bass, mids and treble on local playback.")]
    public static void StartEqualizer() => Enable<SoundStudio>("Playback Equalizer");
    [MenuDisable("Playback Equalizer")]
    public static void StopEqualizer() => Disable("Playback Equalizer");
    [MenuButton("Playback Compressor", ButtonType.Toggle, Category = "Soundboard", Order = 4095, runOption = RunOption.Once, Description = "Soften loud peaks with a threshold and ratio.")]
    public static void StartCompressor() => Enable<SoundStudio>("Playback Compressor");
    [MenuDisable("Playback Compressor")]
    public static void StopCompressor() => Disable("Playback Compressor");
    [MenuButton("Speech Ducking", ButtonType.Toggle, Category = "Soundboard", Order = 4096, runOption = RunOption.Once, Description = "Lower playback volume while you are talking.")]
    public static void StartDucking() => Enable<SoundStudio>("Speech Ducking");
    [MenuDisable("Speech Ducking")]
    public static void StopDucking() => Disable("Speech Ducking");
    [MenuButton("Beat-Synced Sample Pads", ButtonType.Toggle, Category = "Soundboard", Order = 4097, runOption = RunOption.Once, Description = "Assign up to four clips and queue them on the next beat.")]
    public static void StartPads() => Enable<SoundStudio>("Beat-Synced Sample Pads");
    [MenuDisable("Beat-Synced Sample Pads")]
    public static void StopPads() => Disable("Beat-Synced Sample Pads");
    [MenuButton("Audio Cue Sheet", ButtonType.Toggle, Category = "Soundboard", Order = 4098, runOption = RunOption.Once, Description = "Pair tracks with notes and play through your list in order.")]
    public static void StartCues() => Enable<SoundStudio>("Audio Cue Sheet");
    [MenuDisable("Audio Cue Sheet")]
    public static void StopCues() => Disable("Audio Cue Sheet");
}
