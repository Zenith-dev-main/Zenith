// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
//
// This file is part of Zenith.
// Zenith is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License version 3,
// as published by the Free Software Foundation.
//
// Zenith is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with Zenith. If not, see <https://www.gnu.org/licenses/>.

using GorillaNetworking;
using HarmonyLib;
using Photon.Pun;
using UnityEngine;

namespace Zenith.Mods.Room;

public class Room : MonoBehaviourPunCallbacks
{
    private static string? pendingRegion;
    public static bool IsEnabled;

    public static void JoinRandom() => RoomSession.JoinRandom();

    public static void Leave()
    {
        RoomSession.Cancel();
        PhotonNetwork.Disconnect();
    }

    internal static bool ValidCode(string? code) => code is { Length: >= 1 and <= 12 } && code.All(c => c is >= 'A' and <= 'Z' or >= '0' and <= '9');

    public static void JoinRoom(string? text)
    {
        string code = text?.Trim().ToUpperInvariant() ?? "";
        if (!ValidCode(code)) { Zenith.Libraries.CreativeTools.Notice("Use a room code with 1-12 letters or numbers."); return; }
        RoomSession.JoinRoom(code);
    }

    public static void ConnectToRegion(string region)
    {
        if (string.IsNullOrEmpty(region))
            return;

        string? currentRegion = PhotonNetwork.CloudRegion?.Split('/')[0];

        if (currentRegion == region)
            return;

        pendingRegion = region;

        if (PhotonNetwork.NetworkClientState == Photon.Realtime.ClientState.Disconnected)
        {
            pendingRegion = null;
            PhotonNetwork.ConnectToRegion(region);
        }
        else
            PhotonNetwork.Disconnect();
    }

    public override void OnDisconnected(Photon.Realtime.DisconnectCause cause)
    {
        if (string.IsNullOrEmpty(pendingRegion))
            return;

        string region = pendingRegion;
        pendingRegion = null;

        PhotonNetwork.ConnectToRegion(region);
    }
}

[HarmonyPatch(typeof(GorillaNetworkJoinTrigger), nameof(GorillaNetworkJoinTrigger.OnBoxTriggered))]
public static class NoNetworkTriggersPatch
{
    private static bool Prefix() => !Room.IsEnabled;
}