// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Photon.Pun;

namespace Zenith.Mods.Expansion;

internal static class ExperimentalRoomGuard
{
    internal static bool Allowed(bool master = false)
    {
        var room = PhotonNetwork.CurrentRoom;
        return PhotonNetwork.InRoom && room != null && !room.IsVisible &&
            (!master || PhotonNetwork.IsMasterClient) &&
            room.CustomProperties["gameMode"] is string mode && mode.IndexOf("MODDED", StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
