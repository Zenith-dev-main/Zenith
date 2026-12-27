// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Photon.Pun;
using UnityEngine;
using Zenith.Stuff;

namespace Zenith.Mods.Safety;

internal static class NicknameChecks
{
    private static float next;
    private static string warned = "";

    [MenuButton("Check My Nickname", ButtonType.Press, Category = "Safety", Order = 30, Notify = false)]
    public static void Check()
    {
        string name = PhotonNetwork.NickName ?? "";
        if (string.IsNullOrWhiteSpace(name)) SafetyMods.Toast("Nickname is empty.");
        else if (name.Length > 12) SafetyMods.Warning($"Nickname is {name.Length} characters (over 12).");
        else if (name.ToUpperInvariant().Any(c => c is not (>= 'A' and <= 'Z' or >= '0' and <= '9')))
            SafetyMods.Toast("Use A-Z and 0-9 in your nickname.");
        else SafetyMods.Toast($"Nickname length OK: {name.Length}/12.");
    }

    [MenuButton("Nickname Length Alert", ButtonType.Toggle, Category = "Safety", Order = 31, Description = "Warn when your nickname exceeds 12 characters.")]
    public static void Watch()
    {
        if (Time.unscaledTime < next) return;
        next = Time.unscaledTime + 3;
        string name = PhotonNetwork.NickName ?? "";
        if (name.Length <= 12) warned = "";
        else if (warned != name) { warned = name; Check(); }
    }
}
