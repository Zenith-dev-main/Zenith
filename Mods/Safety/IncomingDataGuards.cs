// SPDX-License-Identifier: GPL-3.0-or-later
// Adapted from ii's Stupid Menu DroppedByPlayer and GTSignalRelayOnEvent.
// Copyright (C) 2026 Goldentrophy Software; Zenith adaptations (C) 2026 Astra.
// https://tianjo.cc/goldentrophy/iis.Stupid.Menu/src/commit/2d21f8bbe922735e9b439e8df11bc05eabc34dbe/Patches/Safety/AntiCrash

using ExitGames.Client.Photon;
using HarmonyLib;
using UnityEngine;

namespace Zenith.Mods.Safety;

[HarmonyPatch(typeof(VRRig), nameof(VRRig.DroppedByPlayer))]
internal static class FiniteThrowGuard
{
    private static bool Prefix(VRRig __instance, Vector3 throwVelocity) => !SessionSafety.On("Incoming Data Protection") ||
        !__instance.isLocal || NetworkSafety.Finite(throwVelocity);
}

[HarmonyPatch(typeof(GTSignalRelay), "Photon.Realtime.IOnEventCallback.OnEvent", new[] { typeof(EventData) })]
internal static class SignalEnvelopeGuard
{
    internal static bool Valid(byte code, object? payload) => code != 186 || payload is object[] values && values.Length > 0 && values[0] is int;
    private static bool Prefix(EventData eventData) => !SessionSafety.On("Incoming Data Protection") ||
        eventData != null && Valid(eventData.Code, eventData.CustomData);
}
