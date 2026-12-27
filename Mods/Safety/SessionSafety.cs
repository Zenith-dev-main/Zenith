// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Photon.Pun;
using UnityEngine;
using Zenith.Core.Managers;
using Zenith.Stuff;
using Zenith.Libraries;

namespace Zenith.Mods.Safety;

internal static class SessionSafety
{
    private static object? lastRoom;
    private static bool started;
    private static float nextNotice;
    internal static bool On(string name, bool fallback = true) => ButtonManager.GetButton(name)?.Enabled ?? fallback;
    internal static bool Protected(ButtonManager.ButtonData button) => ProtectedCategory(button.Category);
    internal static bool ProtectedCategory(string category) => category is not ("Settings" or "Safety" or "Visual" or "Visuals" or "Shaders" or "Weather" or "Room" or "Main");
    internal static bool Permitted(bool inRoom, bool visible, bool modded, bool privateOnly, bool offlineOnly) =>
        !inRoom || !offlineOnly && (!privateOnly || !visible && modded);
    internal static string RoomKind()
    {
        var room = PhotonNetwork.CurrentRoom;
        if (!PhotonNetwork.InRoom || room == null) return "offline";
        return (room.IsVisible ? "public" : "private") + (IsModded() ? "-modded" : "-standard");
    }
    private static bool IsModded() => PhotonNetwork.CurrentRoom?.CustomProperties["gameMode"] is string mode &&
        mode.IndexOf("MODDED", StringComparison.OrdinalIgnoreCase) >= 0;
    internal static bool GameplayAllowed() => Permitted(PhotonNetwork.InRoom, PhotonNetwork.CurrentRoom?.IsVisible ?? true,
        IsModded(), On("Private Modded Rooms Only", false), On("Offline Practice Only", false));
    internal static bool AllowService(string name)
    {
        if (GameplayAllowed()) return true;
        SafetyJournal.Record("blocked-service", name);
        SafetyMods.Warning(name + " blocked by Safety room restrictions.");
        return false;
    }
    internal static bool Allow(ButtonManager.ButtonData button, bool notify = true)
    {
        if (!Protected(button)) return true;
        bool allowed = (!ButtonManager.Restoring || !On("Safe State Restore", false)) && GameplayAllowed();
        if (!allowed && notify && Time.unscaledTime >= nextNotice)
        {
            nextNotice = Time.unscaledTime + 3f;
            SafetyMods.Warning("Gameplay mod blocked by Safety settings. Use offline practice or a private MODDED room.");
            SafetyJournal.Record("blocked", button.Name);
        }
        return allowed;
    }
    internal static void Tick()
    {
        var room = PhotonNetwork.CurrentRoom;
        if (!started || !ReferenceEquals(room, lastRoom))
        {
            bool transition = started;
            started = true;
            lastRoom = room;
            SafetyJournal.Record("room", RoomKind());
            if (transition && On("Stop Gameplay On Room Change", false)) StopGameplay();
        }
        if (GameplayAllowed()) return;
        if (MacroManager.IsPlaying || MacroManager.Recording || MacroManager.HasInjectedPose) MacroManager.Stop();
        if (SoundboardManager.Playing != null) SoundboardManager.Stop();
        bool stopped = false;
        foreach (var button in ButtonManager.EnabledMods.ToArray())
            if (Protected(button) && button.Enabled) { ButtonManager.SetEnabled(button, false); stopped = true; }
        if (stopped)
        {
            StopGameplay();
            SafetyJournal.Record("policy-stop", RoomKind());
            SafetyMods.Warning("Gameplay mods stopped by room restrictions.");
        }
    }
    internal static void StopGameplay()
    {
        foreach (var button in ButtonManager.EnabledMods.ToArray())
            if (Protected(button)) ButtonManager.SetEnabled(button, false);
        NetworkSafety.CancelTag();
        MacroManager.Stop();
        SoundboardManager.Stop();
    }
    [MenuButton("Private Modded Rooms Only", ButtonType.Toggle, Category = "Safety", Order = 20, DefaultEnabled = false, runOption = RunOption.Once,
        Description = "Restrict gameplay, rig, macro and soundboard tools to offline practice or private MODDED rooms")]
    public static void PrivateOnly() => Tick();
    [MenuButton("Offline Practice Only", ButtonType.Toggle, Category = "Safety", Order = 21, DefaultEnabled = false, runOption = RunOption.Once,
        Description = "Block gameplay tools in every online room")]
    public static void OfflineOnly() => Tick();
    [MenuButton("Safe State Restore", ButtonType.Toggle, Category = "Safety", Order = 22, DefaultEnabled = false, runOption = RunOption.Once,
        Description = "Do not automatically restore saved gameplay toggles")]
    public static void SafeRestore() { }
    [MenuButton("Stop Gameplay On Room Change", ButtonType.Toggle, Category = "Safety", Order = 23, DefaultEnabled = false, runOption = RunOption.Once,
        Description = "Stop gameplay tools, macros and playback when joining, leaving or changing rooms")]
    public static void ChangeRoom() { }
    [MenuButton("Malformed Voice Protection", ButtonType.Toggle, Category = "Safety", Order = 24, DefaultEnabled = true, runOption = RunOption.Once,
        Description = "Reject malformed voice frame headers before decoding; does not filter reports or moderation")]
    public static void VoiceProtection() { }
    [MenuButton("Incoming Data Protection", ButtonType.Toggle, Category = "Safety", Order = 28, DefaultEnabled = true, runOption = RunOption.Once,
        Description = "Reject nonfinite local throw velocities and malformed signal event envelopes")]
    public static void DataProtection() { }
    [MenuButton("Block Mass Reports", ButtonType.Toggle, Category = "Safety", Order = 29, DefaultEnabled = true, runOption = RunOption.Once,
        Description = "Prevent Report All from submitting reports for every player")]
    public static void MassReportProtection() { }
    [MenuButton("Safety Status", ButtonType.Press, Category = "Safety", Order = 25, Notify = false)]
    public static void Status() => SafetyMods.Toast($"{RoomKind()} | Gameplay {(GameplayAllowed() ? "permitted" : "blocked")} | {PatchLoader.SafetyStatus}");
}
