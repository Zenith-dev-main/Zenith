// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using Zenith.Core.AGUI.GUIHelpers;
using Zenith.Core.Managers;
using Zenith.Mods.Settings;
using Zenith.Stuff;

namespace Zenith.Mods.SoundBoard;

public static class SoundboardGUI
{
    private static bool visible;
    public static bool Visible
    {
        get => visible;
        set
        {
            if (visible == value) return;
            visible = value;
            if (visible) MenuFeedback.OpenUI();
            else MenuFeedback.Back();
        }
    }
    public static Rect Window = new(165f, 145f, 530f, 460f);
    private static Vector2 Scroll;
    private static int Tab;
    private static readonly string[] Tabs = { "Playlist", "Settings" };

    public static void GUIWindow()
    {
        if (!Visible) return;
        GlobalStyles.INIT();
        Window = GUILayout.Window(847189, Window, UIM, Constantss.SoundBoardGUIName, GlobalStyles.WindowStyle);
    }

    public static void UIM(int id)
    {
        Tab = MenuHelper.Toolbar(Tab, Tabs);
        if (Tab == 0) Sounds();
        else Settings();
        MenuHelper.Space();
        if (MenuHelper.Button("Close")) Visible = false;
        GUI.DragWindow();
    }

    public static void Sounds()
    {
        var track = SoundboardManager.Playing ?? SoundboardManager.Selected;
        string status = SoundboardManager.IsLoading ? "Loading" : SoundManager.IsPaused ? "Paused" : SoundManager.IsPlaying ? "Playing" : "Selected";
        string artist = track == null || track.Artist.Length == 0 ? "" : $"  /  {track.Artist}";
        if (SoundboardManager.LastError.Length > 0) MenuHelper.Label(SoundboardManager.LastError);
        else if (track == null) MenuHelper.Label($"Add MP3, WAV or OGG files to {Constantss.GameRootPath}/Sounds and reload.");
        else MenuHelper.Label($"{status}   {track.Title}{artist}");

        float elapsed = SoundManager.CurrentTime, length = SoundManager.CurrentLength;
        MenuHelper.Label($"{SoundboardManager.Clock(elapsed)} / {SoundboardManager.Clock(length)}     {SoundboardManager.Clock(length - elapsed)} left");
        bool enabled = GUI.enabled;
        GUI.enabled = enabled && length > 0f && SoundManager.Mode == SoundManager.PlaybackMode.Local;
        float position = MenuHelper.Slider(elapsed, 0f, Mathf.Max(length, 1f));
        if (GUI.enabled && !Mathf.Approximately(position, elapsed)) SoundManager.Seek(position);
        GUI.enabled = enabled;

        GUILayout.BeginHorizontal();
        if (MenuHelper.Button("Previous")) SoundboardManager.Previous();
        if (MenuHelper.Button(SoundManager.IsPaused ? "Resume" : SoundManager.IsPlaying ? "Pause" : "Play")) SoundboardManager.TogglePause();
        if (MenuHelper.Button("Stop")) SoundboardManager.Stop();
        if (MenuHelper.Button("Next")) SoundboardManager.Next();
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        if (MenuHelper.Button(State("Autoplay", SoundboardManager.AutoPlay))) SoundboardManager.SetAutoPlay(!SoundboardManager.AutoPlay);
        if (MenuHelper.Button(State("Repeat", SoundboardManager.Repeat))) SoundboardManager.SetRepeat(!SoundboardManager.Repeat);
        if (MenuHelper.Button(State("Shuffle", SoundboardManager.Shuffle))) SoundboardManager.SetShuffle(!SoundboardManager.Shuffle);
        GUILayout.EndHorizontal();

        MenuHelper.Label($"Tracks   {SoundboardManager.Sounds.Count}");
        Scroll = GUILayout.BeginScrollView(Scroll, GUILayout.Height(170f));
        for (int i = 0; i < SoundboardManager.Sounds.Count; i++)
        {
            var sound = SoundboardManager.Sounds[i];
            string prefix = sound == track ? ">  " : "";
            if (sound.Path.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) prefix += "[Link] ";
            string name = sound.Name.Length > 52 ? sound.Name.Substring(0, 49) + "..." : sound.Name;
            if (MenuHelper.Button(prefix + name))
            {
                SoundboardManager.Select(i);
                SoundboardManager.Play();
            }
        }
        GUILayout.EndScrollView();
        if (MenuHelper.Button("Reload Sounds")) SoundboardManager.Reload();
    }

    private static string State(string name, bool enabled) => $"{name} [{(enabled ? "ON" : "OFF")}]";

    public static void Settings()
    {
        MenuHelper.Label($"Output   {SoundManager.Mode}");
        GUILayout.BeginHorizontal();
        if (MenuHelper.Button("Local")) SoundboardManager.SetPlaybackMode(SoundManager.PlaybackMode.Local);
        if (MenuHelper.Button("Microphone")) SoundboardManager.SetPlaybackMode(SoundManager.PlaybackMode.Microphone);
        if (MenuHelper.Button("Both")) SoundboardManager.SetPlaybackMode(SoundManager.PlaybackMode.Both);
        GUILayout.EndHorizontal();
        MenuHelper.Label("Microphone and Both send audio through your active voice chat.");
        MenuHelper.Space();
        Volume("Local", SoundManager.Volume, SoundboardManager.VolumeIndex, SoundboardManager.SetVolume);
        Volume("Microphone", SoundManager.MicrophoneVolume, SoundboardManager.MicVolumeIndex, SoundboardManager.SetMicVolume);
        MenuHelper.Space();
        var binding = ButtonManager.GetButton("Sound Bindings");
        if (binding != null)
        {
            string text = MenuSettings.ShowControls ? binding.DisplayName : State(binding.Name, binding.Enabled);
            if (MenuHelper.Button(text)) ButtonManager.Press(binding);
        }
        var input = ButtonManager.GetButton("Soundboard Bind Input");
        if (input != null && MenuHelper.Button(input.DisplayName)) ButtonManager.Press(input);
    }

    private static void Volume(string label, float value, int index, Action<int> change)
    {
        MenuHelper.Label($"{label} volume    {value:P0}");
        GUILayout.BeginHorizontal();
        if (MenuHelper.Button("-")) change(index - 1);
        if (MenuHelper.Button("+")) change(index + 1);
        GUILayout.EndHorizontal();
    }
}
