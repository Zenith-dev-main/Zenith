// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Photon.Pun;
using UnityEngine;
using UnityEngine.XR;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Libraries.Notifications;
using Zenith.Stuff;

namespace Zenith.Mods.Safety;

public static class SafetyMods
{
    private static Photon.Realtime.Room? lastRoom;
    private static float nextBreak, nextCheck, lastTracked;
    private static bool armed;

    internal static void Toast(string message) => NotifyLib.SendNotificationALL(message, 3000);
    internal static void Warning(string message) => NotifyLib.SendWarning(message);

    internal static int StopToggles(bool movementOnly = false, bool keepSafety = false)
    {
        if (!movementOnly) Visuals.ShaderSelector.StopComparison();
        int stopped = 0;
        foreach (var button in ButtonManager.EnabledMods)
        {
            if (!button.Enabled || keepSafety && button.Category == "Safety") continue;
            if (movementOnly && button.Category != "Movement") continue;
            ButtonManager.SetEnabled(button, false);
            if (!button.Enabled) stopped++;
        }
        if (MacroManager.IsPlaying || MacroManager.Recording || MacroManager.HasInjectedPose) MacroManager.Stop();
        return stopped;
    }

    [MenuButton("Disable All Mods", ButtonType.Press, Category = "Safety", Order = 0, Notify = false, Description = "Turn off active mods and keep your menu settings")]
    public static void DisableAllMods() => Toast($"Disabled {StopToggles()} mod toggles.");

    [MenuButton("Disable Movement", ButtonType.Press, Category = "Safety", Order = 1, ForCategory = "Movement", Notify = false)]
    public static void DisableMovement() => Toast($"Disabled {StopToggles(true)} movement toggles.");

    [MenuButton("Stop All Sounds", ButtonType.Press, Category = "Safety", Order = 2, Notify = false, Description = "Stop Zenith playback and release the soundboard microphone")]
    public static void StopSounds()
    {
        SoundboardManager.Stop();
        MenuFeedback.Stop();
        Toast("Zenith audio stopped.");
    }

    [MenuButton("Close All Windows", ButtonType.Press, Category = "Safety", Order = 3, Notify = false)]
    public static void CloseAllWindows()
    {
        GUIManager.CloseAll();
        Core.Main.CloseSoundboardControl();
    }

    [MenuButton("Return Home", ButtonType.Press, Category = "Safety", Order = 4, Notify = false)]
    public static void ReturnHome() => Core.Main.GoHome();

    [MenuButton("Room Status", ButtonType.Press, Category = "Safety", Order = 5, Notify = false)]
    public static void RoomStatus()
    {
        var room = PhotonNetwork.CurrentRoom;
        Toast(room == null ? "You aren't in a room." : $"{(room.IsVisible ? "Public" : "Private")} room | {room.PlayerCount} players");
    }

    [MenuButton("Leave Room", ButtonType.Press, Category = "Safety", Order = 6, Notify = false)]
    public static void LeaveRoom() => Core.Main.LeaveRoom();

    [MenuEnable("Disable Mods On Leave")]
    public static void WatchRoom() => lastRoom = PhotonNetwork.CurrentRoom;

    [MenuButton("Disable Mods On Leave", ButtonType.Toggle, Category = "Safety", Order = 7, DefaultEnabled = false, Description = "Turn off other mods when leaving or changing rooms")]
    public static void LeaveProtection()
    {
        var room = PhotonNetwork.CurrentRoom;
        if (ReferenceEquals(room, lastRoom)) return;
        bool leaving = lastRoom != null;
        lastRoom = room;
        if (!leaving) return;
        int count = StopToggles(keepSafety: true);
        if (count > 0) Toast($"Room changed. Disabled {count} mod toggles.");
    }

    [MenuDisable("Disable Mods On Leave")]
    public static void StopWatchingRoom() => lastRoom = null;

    [MenuEnable("Break Reminder")]
    public static void StartReminder() => nextBreak = Time.unscaledTime + 1800f;

    [MenuButton("Break Reminder", ButtonType.Toggle, Category = "Safety", Order = 8, Description = "Remind me every 30 minutes")]
    public static void BreakReminder()
    {
        if (Time.unscaledTime < nextBreak) return;
        StartReminder();
        Toast("30 minutes have passed. Time for a quick break.");
    }

    [MenuEnable("Controller Loss Fail-Safe")]
    public static void ResetTracking()
    {
        armed = false;
        nextCheck = 0f;
    }

    [MenuButton("Controller Loss Fail-Safe", ButtonType.Toggle, Category = "Safety", Order = 9, Description = "Stop movement and macros if a VR controller disconnects")]
    public static void ControllerLoss()
    {
        float now = Time.unscaledTime;
        if (now < nextCheck) return;
        nextCheck = now + 0.25f;
        if (XRSettings.isDeviceActive && InputDevices.GetDeviceAtXRNode(XRNode.LeftHand).isValid &&
            InputDevices.GetDeviceAtXRNode(XRNode.RightHand).isValid)
        {
            lastTracked = now;
            armed = true;
            return;
        }
        if (!armed || now - lastTracked < 1f) return;
        armed = false;
        StopToggles(true);
        GunLib.Hide();
        Warning("Controller disconnected. Movement and macros stopped.");
    }

    [MenuButton("No Finger Gestures", ButtonType.Toggle, Category = "Safety", Order = 11, runOption = RunOption.Once, Description = "Keep your local fingers open while retaining normal menu inputs")]
    public static void NoFinger() => NoFingerPose.Enable();
    [MenuDisable("No Finger Gestures")]
    public static void RestoreFingers() => NoFingerPose.Disable();
}
