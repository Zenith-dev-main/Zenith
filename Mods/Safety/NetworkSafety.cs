// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Photon.Pun;
using UnityEngine;
using Zenith.Stuff;
using Hashtable = ExitGames.Client.Photon.Hashtable;
using PhotonPlayer = Photon.Realtime.Player;

namespace Zenith.Mods.Safety;

internal sealed partial class NetworkSafety : Photon.Realtime.IInRoomCallbacks
{
    private static readonly NetworkSafety listener = new();
    private static readonly CallWindow changes = new(4, 3f);
    private static Photon.Realtime.Room? masterRoom;
    private static bool watching, leaving;
    internal static bool RPCProtection { get; private set; } = true;

    [MenuButton("RPC Protection", ButtonType.Toggle, Category = "Safety", Order = 13, DefaultEnabled = true, runOption = RunOption.Once,
        Description = "Limit participating Zenith network updates to four per second")]
    public static void EnableLimit() { RPCProtection = true; Reset(); }

    [MenuDisable("RPC Protection")]
    public static void DisableLimit() { RPCProtection = false; Reset(); }

    internal static void Reset()
    {
        CancelTag();
        room = PhotonNetwork.CurrentRoom;
        Targets.Clear();
        Calls.Reset();
    }

    internal static bool TryRPC()
    {
        if (!SessionSafety.GameplayAllowed()) return false;
        if (!PhotonNetwork.InRoom || !PhotonNetwork.IsConnectedAndReady || PhotonNetwork.LocalPlayer == null) return false;
        if (!ReferenceEquals(room, PhotonNetwork.CurrentRoom)) Reset();
        return !RPCProtection || Calls.TryTake(Time.unscaledTime);
    }

    [MenuButton("Rapid Master Protection", ButtonType.Toggle, Category = "Safety", Order = 14, DefaultEnabled = true, runOption = RunOption.Once,
        Description = "Stop gameplay mods and leave after five master changes within three seconds")]
    public static void EnableWatch()
    {
        if (watching) return;
        PhotonNetwork.AddCallbackTarget(listener);
        watching = true;
    }

    [MenuDisable("Rapid Master Protection")]
    public static void DisableWatch()
    {
        if (!watching) return;
        watching = leaving = false;
        masterRoom = null;
        changes.Reset();
        PhotonNetwork.RemoveCallbackTarget(listener);
    }

    public void OnMasterClientSwitched(PhotonPlayer player)
    {
        if (!watching) return;
        var room = PhotonNetwork.CurrentRoom;
        if (!ReferenceEquals(masterRoom, room))
        {
            masterRoom = room;
            changes.Reset();
            leaving = false;
        }
        if (room == null || !PhotonNetwork.InRoom || leaving || changes.TryTake(Time.unscaledTime)) return;
        changes.Reset();
        leaving = true;
        SafetyMods.StopToggles(keepSafety: true);
        Leave();
        SafetyMods.Warning("Leaving after five rapid master changes.");
    }

    internal static void Leave()
    {
        Zenith.Mods.Room.RoomSession.Cancel();
        if (PhotonNetwork.InRoom) PhotonNetwork.Disconnect();
    }

    public void OnPlayerEnteredRoom(PhotonPlayer player) { }
    public void OnPlayerLeftRoom(PhotonPlayer player) { foreach (var rig in Targets.Keys.Where(r => r == null || r.Creator == null || r.Creator.ActorNumber == player.ActorNumber).ToArray()) Targets.Remove(rig); }
    public void OnRoomPropertiesUpdate(Hashtable properties) { }
    public void OnPlayerPropertiesUpdate(PhotonPlayer player, Hashtable properties) { }
}
