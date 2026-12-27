// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Stuff;
using Zenith.Mods.Safety;
using Photon.Pun;
using UnityEngine;
using Hashtable = ExitGames.Client.Photon.Hashtable;
namespace Zenith.Libraries;

internal static class CompanionState
{
    internal const string Key = "zenith.capabilities.v1";
    private static int flags;
    private static object? room;
    private static bool advertised;
    private static float next;
    internal static void Set(int bit, bool enabled)
    {
        int value = enabled ? flags | bit : flags & ~bit;
        if (value == flags) return;
        flags = value;
        next = 0;
        if (flags == 0) Clear();
        else PortTools.Register(Clear, Tick);
    }

    private static void Clear()
    {
        PortTools.RemoveTick(Tick);
        flags = 0;
        bool pending = advertised && ReferenceEquals(room, PhotonNetwork.CurrentRoom);
        room = null;
        advertised = false;
        if (PhotonNetwork.InRoom && PhotonNetwork.LocalPlayer != null && (pending || PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey(Key)))
            PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { [Key] = null });
    }
    internal static void Tick()
    {
        if (!ReferenceEquals(room, PhotonNetwork.CurrentRoom)) { room = PhotonNetwork.CurrentRoom; advertised = false; next = 0; }
        if (flags == 0 || !PhotonNetwork.InRoom || PhotonNetwork.LocalPlayer == null || Time.unscaledTime < next) return;
        next = Time.unscaledTime + 5f;
        string value = "2|" + flags + "|" + Constantss.Build;
        var properties = PhotonNetwork.LocalPlayer.CustomProperties;
        if (!properties.TryGetValue(Key, out var previous) || !Equals(previous, value))
        {
            if (!NetworkSafety.TryRPC() || !PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { [Key] = value }))
                next = Time.unscaledTime + 0.5f;
            else advertised = true;
        }
    }
    internal static bool Newer(int incoming, int previous) => CompanionProtocol.Newer(incoming, previous);
    internal static bool Valid(Vector3 point) => CreativeTools.Finite(point) && point.sqrMagnitude < 100000000f;
}
