// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;

namespace Zenith.Libraries;

internal static class DesktopPointer
{
    private const string Key = "Astra.Companions.DesktopPointer.v1";
    private static readonly Dictionary<string, (int Priority, Func<Vector2, bool> Hit)> Entries = Shared();

    private static Dictionary<string, (int, Func<Vector2, bool>)> Shared()
    {
        if (AppDomain.CurrentDomain.GetData(Key) is Dictionary<string, (int, Func<Vector2, bool>)> entries) return entries;
        var created = new Dictionary<string, (int, Func<Vector2, bool>)>();
        AppDomain.CurrentDomain.SetData(Key, created);
        return created;
    }

    internal static void Register(string name, int priority, Func<Vector2, bool> hit) => Entries[name] = (priority, hit);
    internal static void Remove(string name) => Entries.Remove(name);

    internal static bool Blocked(int priority, Vector2 point)
    {
        foreach (var entry in Entries.Values)
            if (entry.Priority > priority && entry.Hit(point)) return true;
        return false;
    }
}
