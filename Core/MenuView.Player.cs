// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using UnityEngine.UI;
using Zenith.Core.Managers;
using static Zenith.Core.Main;
using static Zenith.Core.MenuWidgets;

namespace Zenith.Core;

internal sealed partial class MenuView
{
    private MenuSurface track = null!, progress = null!;
    private SongLabel song = null!, artist = null!;
    private Text state = null!, elapsed = null!, remaining = null!;
    private float nextUpdate;
    private int lastTime, lastLength;

    private void CreatePlayer()
    {
        song = new SongLabel(root, "Song", new Rect(124, 350, 576, 100), 43, true);
        artist = new SongLabel(root, "Artist", new Rect(124, 450, 576, 52), 30, false);
        state = Caption("Playback", new Rect(124, 510, 576, 46));
        elapsed = Caption("Elapsed", new Rect(121, 565, 106, 46));
        remaining = Caption("Remaining", new Rect(597, 565, 106, 46));
        track = Surface("Track", new Rect(232, 581, 360, 14));
        progress = Surface("Progress", new Rect(232, 581, 360, 14));
    }

    private void SetPlayerVisible(bool visible)
    {
        song.Show(visible);
        artist.Show(visible);
        state.enabled = elapsed.enabled = remaining.enabled = track.enabled = visible;
        if (!visible) progress.enabled = false;
    }

    private void PlayerControls()
    {
        var item = SoundboardManager.Playing ?? SoundboardManager.Selected;
        bool loaded = item != null;
        string status = SoundboardManager.LastError;
        if (status.Length == 0)
            status = SoundboardManager.IsLoading ? "Loading..." : SoundManager.IsPaused ? "Paused" :
                SoundboardManager.IsPlaying ? "Playing" : loaded ? "Stopped" : "";
        bool concept = MenuDesigns.Current.Concept;
        Rect bar = MenuDesigns.MapContent(new Rect(232, 581, 360, 14));
        song.Place(MenuDesigns.MapContent(new Rect(124, 350, 576, 100)));
        artist.Place(MenuDesigns.MapContent(new Rect(124, 450, 576, 52)));
        Place(state.rectTransform, MenuDesigns.MapContent(new Rect(124, 510, 576, 46)));
        Place(elapsed.rectTransform, MenuDesigns.MapContent(new Rect(concept ? 122 : 121, 565, concept ? 105 : 106, 46)));
        Place(remaining.rectTransform, MenuDesigns.MapContent(new Rect(597, 565, concept ? 105 : 106, 46)));
        Place(track.rectTransform, bar);
        Place(progress.rectTransform, bar);
        song.Set(item?.Title ?? TranslationManager.T("No sounds yet"), TextColor);
        artist.Set(loaded ? item!.Artist : TranslationManager.T("Add files to") + " " + Stuff.Constantss.GameRootPath + "/Sounds", MutedTextColor);
        SetLabel(state, TranslationManager.T(status), 27, true, TextColor);
        SetLabel(elapsed, "0:00", 26, false, MutedTextColor);
        SetLabel(remaining, "-0:00", 26, false, MutedTextColor);
        track.Style(7, ButtonColor, ButtonColor, ButtonColor, 0);
        progress.Style(7, MenuOutlineColor, MenuOutlineColor, MenuOutlineColor, 0);
        Button(MenuDesigns.MapContent(new Rect(122, 640, 176, 92)), "Previous", loaded ? SoundboardManager.Previous : null);
        Button(MenuDesigns.MapContent(new Rect(324, 640, 176, 92)), SoundboardManager.IsPlaying ? "Pause" : "Play",
            loaded ? SoundboardManager.TogglePause : null, active: SoundboardManager.IsPlaying);
        Button(MenuDesigns.MapContent(new Rect(526, 640, 176, 92)), "Next", loaded ? SoundboardManager.Next : null);
        Button(MenuDesigns.MapContent(new Rect(122, 752, 280, 84)), "Stop", loaded ? SoundboardManager.Stop : null);
        Button(MenuDesigns.MapContent(new Rect(422, 752, 280, 84)), "Reload", SoundboardManager.Reload);
        Button(MenuDesigns.MapContent(new Rect(122, 856, 580, 84)), TranslationManager.T("Back to") + " " + TranslationManager.T(CategoryManager.CategoryLabel), CloseSoundboardControl);
        lastTime = lastLength = -1;
        nextUpdate = 0;
        UpdatePlayer();
    }

    internal void UpdatePlayer()
    {
        if (!SoundboardControlOpen) return;
        song.Tick();
        artist.Tick();
        if (Time.unscaledTime < nextUpdate) return;
        nextUpdate = Time.unscaledTime + 0.2f;
        float length = SoundboardManager.Playing == null ? 0 : SoundManager.CurrentLength;
        float time = length > 0 ? SoundManager.CurrentTime : 0;
        int seconds = Mathf.FloorToInt(time), left = Mathf.Max(0, Mathf.FloorToInt(length - time));
        if (lastTime != seconds) elapsed.text = SoundboardManager.Clock(seconds);
        if (lastLength != left) remaining.text = "-" + SoundboardManager.Clock(left);
        lastTime = seconds;
        lastLength = left;
        Rect bar = MenuDesigns.MapContent(new Rect(232, 581, 360, 14));
        float width = length > 0 ? bar.width * Mathf.Clamp01(time / length) : 0;
        progress.enabled = width > 0;
        if (progress.enabled) Place(progress.rectTransform, new Rect(bar.x, bar.y, width, bar.height));
    }
}
