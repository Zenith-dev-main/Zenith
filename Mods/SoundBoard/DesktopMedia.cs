// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.InteropServices;
using Zenith.Stuff;
using UnityEngine;

namespace Zenith.Mods.SoundBoard;

public static class DesktopMedia
{
    [DllImport("user32.dll")]
    private static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);

    [MenuButton("Desktop Media Play / Pause", ButtonType.Press, Category = "Soundboard", Order = 40)]
    public static void PlayPause() => MediaKey(0xB3);
    [MenuButton("Desktop Media Next", ButtonType.Press, Category = "Soundboard", Order = 41)]
    public static void Next() => MediaKey(0xB0);
    [MenuButton("Desktop Media Previous", ButtonType.Press, Category = "Soundboard", Order = 42)]
    public static void Previous() => MediaKey(0xB1);
    private static void MediaKey(byte key)
    {
        if (Application.platform != RuntimePlatform.WindowsPlayer) return;
        keybd_event(key, 0, 0, UIntPtr.Zero); keybd_event(key, 0, 2, UIntPtr.Zero);
    }
}
