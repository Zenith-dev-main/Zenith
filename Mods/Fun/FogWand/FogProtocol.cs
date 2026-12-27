// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Photon.Pun;
using UnityEngine;

namespace Zenith.Mods.Fun;

internal static class FogProtocol
{
    internal const int Version = 1, Length = 6, EquippedFlag = 1, ActiveFlag = 2, MaxActiveMs = 6000;

    internal readonly struct State
    {
        internal readonly int Sequence;
        internal readonly bool Equipped, Active;
        internal readonly int Hand, ActiveMs, Timestamp;

        internal State(int sequence, bool equipped, bool active, int hand, int activeMs, int timestamp)
        {
            Sequence = sequence;
            Equipped = equipped;
            Active = active;
            Hand = hand;
            ActiveMs = activeMs;
            Timestamp = timestamp;
        }
    }

    internal static int[] Encode(int sequence, bool equipped, bool active, int hand, int activeMs)
    {
        activeMs = equipped && active ? Mathf.Clamp(activeMs, 0, MaxActiveMs) : 0;
        int flags = (equipped ? EquippedFlag : 0) | (activeMs > 0 ? ActiveFlag : 0);
        return new[]
        {
            Version,
            sequence,
            flags,
            Mathf.Clamp(hand, 0, 1),
            Mathf.Clamp(activeMs, 0, MaxActiveMs),
            PhotonNetwork.ServerTimestamp
        };
    }

    internal static bool TryDecode(object? raw, out State state)
    {
        state = default;
        if (raw is not int[] values || values.Length != Length || values[0] != Version) return false;
        int sequence = values[1];
        if (sequence < 0) return false;
        int flags = values[2];
        if ((flags & ~(EquippedFlag | ActiveFlag)) != 0) return false;
        bool equipped = (flags & EquippedFlag) != 0;
        bool active = (flags & ActiveFlag) != 0;
        if (active && !equipped) return false;
        int hand = values[3];
        if (hand < 0 || hand > 1) return false;
        int activeMs = values[4];
        if (activeMs < 0 || activeMs > MaxActiveMs || active != (activeMs > 0)) return false;
        state = new State(sequence, equipped, active, hand, activeMs, values[5]);
        return true;
    }

    internal static bool FreshBurst(in State state, int serverNow, out float remainingSeconds)
    {
        remainingSeconds = 0f;
        if (!state.Active || state.ActiveMs <= 0) return false;
        int age = unchecked(serverNow - state.Timestamp);
        if (age < -1000 || age >= state.ActiveMs) return false;
        remainingSeconds = Mathf.Clamp(state.ActiveMs - Mathf.Max(0, age), 0, state.ActiveMs) * 0.001f;
        return remainingSeconds > 0.05f;
    }
}
