// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using UnityEngine.InputSystem;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;

namespace Zenith.Mods.SoundBoard;

public static class SoundboardButtons
{
    [MenuButton("SB Control", ButtonType.Press, Category = "Soundboard", Order = -1, Notify = false, Description = "Control the current track on the menu")]
    public static void ControlPage() => Core.Main.OpenSoundboardControl();

    [MenuButton("Play / Stop", ButtonType.Press, Category = "Soundboard", Order = 0, Notify = false)]
    public static void PlayStop() => SoundboardManager.TogglePlay();

    [MenuButton("Pause / Resume", ButtonType.Press, Category = "Soundboard", Order = 1, Notify = false)]
    public static void PauseResume() => SoundboardManager.TogglePause();

    [MenuButton("Previous Sound", ButtonType.Press, Category = "Soundboard", Order = 2, Notify = false)]
    public static void PreviousSound() => SoundboardManager.Previous();

    [MenuButton("Next Sound", ButtonType.Press, Category = "Soundboard", Order = 3, Notify = false)]
    public static void NextSound() => SoundboardManager.Next();

    [MenuButton("Volume", ButtonType.Option, Category = "Soundboard", Order = 4, Options = new[] { "25%", "50%", "75%", "100%" })]
    public static void Volume() => SoundboardManager.SetVolume(ButtonManager.GetButton("Volume")!.OptionIndex);

    [MenuButton("Sound Output", ButtonType.Option, Category = "Soundboard", Order = 5, Options = new[] { "Local", "Microphone", "Both" })]
    public static void Output() => SoundboardManager.SetPlaybackMode((SoundManager.PlaybackMode)ButtonManager.GetButton("Sound Output")!.OptionIndex);

    [MenuButton("Mic Volume", ButtonType.Option, Category = "Soundboard", Order = 6, Options = new[] { "25%", "50%", "75%", "100%" })]
    public static void MicVolume() => SoundboardManager.SetMicVolume(ButtonManager.GetButton("Mic Volume")!.OptionIndex);

    [MenuButton("Autoplay", ButtonType.Toggle, Category = "Soundboard", Order = 7, runOption = RunOption.Once)]
    public static void Autoplay() => SoundboardManager.SetAutoPlay(true);
    [MenuDisable("Autoplay")]
    public static void DisableAutoplay() => SoundboardManager.SetAutoPlay(false);

    [MenuButton("Repeat", ButtonType.Toggle, Category = "Soundboard", Order = 8, runOption = RunOption.Once)]
    public static void Repeat() => SoundboardManager.SetRepeat(true);
    [MenuDisable("Repeat")]
    public static void DisableRepeat() => SoundboardManager.SetRepeat(false);

    [MenuButton("Shuffle", ButtonType.Toggle, Category = "Soundboard", Order = 9, runOption = RunOption.Once)]
    public static void Shuffle() => SoundboardManager.SetShuffle(true);
    [MenuDisable("Shuffle")]
    public static void DisableShuffle() => SoundboardManager.SetShuffle(false);

    [MenuButton("Open Soundboard GUI", ButtonType.Press, Category = "Soundboard", Order = 10, Notify = false)]
    public static void GUI() => SoundboardGUI.Visible = !SoundboardGUI.Visible;

    [MenuButton("Reload Sounds", ButtonType.Press, Category = "Soundboard", Order = 11)]
    public static void Reload() => SoundboardManager.Reload();

    private static bool Held, Ready;
    private static string Input = "RJ";

    [MenuButton("Sound Bindings", ButtonType.Toggle, Category = "Soundboard", Order = 12, Controls = "(RJ / F9)", Description = "Play or stop the selected track with a shortcut")]
    public static void Bindings()
    {
        if (Core.Main.TextInputActive || Core.Main.IsMenuOpen || GUIManager.HasVisibleWindows || !Application.isFocused) { Ready = false; return; }
        bool held = ControllerInputPoller.instance != null && ControllerHeld();
        if ((Ready && held && !Held) || Keyboard.current?.f9Key.wasPressedThisFrame == true)
            SoundboardManager.TogglePlay();
        Ready = true;
        Held = held;
    }
    [MenuDisable("Sound Bindings")]
    public static void ResetBinding() { Ready = false; Held = false; }

    [MenuButton("Soundboard Bind Input", ButtonType.Option, Category = "Soundboard", Order = 13, Options = new[] { "RJ", "RT", "LT", "RG", "LG", "A", "B", "X", "Y", "LJ", "None" }, Notify = false)]
    public static void SetBinding()
    {
        Ready = false;
        Held = false;
        Input = ButtonManager.GetButton("Soundboard Bind Input")?.Option ?? "RJ";
        var button = ButtonManager.GetButton("Sound Bindings");
        if (button != null) button.Attribute.Controls = Input == "None" ? "(F9)" : $"({Input} / F9)";
    }

    private static bool ControllerHeld() => Input switch
    {
        "RT" => InputLib.RightTrigger,
        "LT" => InputLib.LeftTrigger,
        "RG" => InputLib.RightGrab,
        "LG" => InputLib.LeftGrab,
        "A" => InputLib.RightControllerAButton,
        "B" => InputLib.RightControllerBButton,
        "X" => InputLib.LeftControllerXButton,
        "Y" => InputLib.LeftControllerYButton,
        "RJ" => InputLib.RightJoystickClick,
        "LJ" => InputLib.LeftJoystickClick,
        _ => false
    };
}
