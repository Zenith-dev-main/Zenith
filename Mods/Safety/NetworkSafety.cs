// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra

using Photon.Pun;
using UnityEngine;
using Zenith.Stuff;
using Hashtable = ExitGames.Client.Photon.Hashtable;
using PhotonPlayer = Photon.Realtime.Player;

namespace Zenith.Mods.Safety;

internal sealed partial class NetworkSafety : Photon.Realtime.IInRoomCallbacks
{
    private static readonly NetworkSafety listener = new();
    private static readonly CallWindow calls = new(4, 1f);
    private static readonly CallWindow changes = new(4, 3f);
    private static Photon.Realtime.Room? rpcRoom, masterRoom;
    private static bool watching, leaving;
    internal static bool RPCProtection { get; private set; } = true;

    [MenuButton("RPC Protection", ButtonType.Toggle, Category = "Safety", Order = 13, DefaultEnabled = true, runOption = RunOption.Once,
        Description = "Limit participating Zenith network updates to four per second")]
    public static void EnableLimit() { RPCProtection = true; Reset(); }

    [MenuDisable("RPC Protection")]
    public static void DisableLimit() { RPCProtection = false; Reset(); }

    internal static void Reset()
    {
        rpcRoom = null;
        calls.Reset();
        TagCooldowns.Clear();
        nextAttempt = nextNotice = 0f;
    }

    internal static bool TryRPC()
    {
        var room = PhotonNetwork.CurrentRoom;
        if (room == null || !PhotonNetwork.InRoom || !PhotonNetwork.IsConnectedAndReady || PhotonNetwork.LocalPlayer == null) return false;
        if (!ReferenceEquals(room, rpcRoom))
        {
            Reset();
            rpcRoom = room;
        }
        return !RPCProtection || calls.TryTake(Time.unscaledTime);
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
        if (NetworkSystem.Instance != null && NetworkSystem.Instance.InRoom) _ = NetworkSystem.Instance.ReturnToSinglePlayer();
        else if (PhotonNetwork.InRoom) Core.Main.LeaveRoom();
    }

    public void OnPlayerEnteredRoom(PhotonPlayer player) { }
    public void OnPlayerLeftRoom(PhotonPlayer player) => TagCooldowns.Remove(player.ActorNumber);
    public void OnRoomPropertiesUpdate(Hashtable properties) { }
    public void OnPlayerPropertiesUpdate(PhotonPlayer player, Hashtable properties) { }
}
