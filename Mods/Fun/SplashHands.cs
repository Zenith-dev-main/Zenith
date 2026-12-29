// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;
using UnityEngine;

namespace Zenith.Mods.Fun;

public static class SplashHands
{
    private static bool Local = true;

    [MenuButton("Splash Hands", ButtonType.Toggle, Category = "Fun", Order = 465, runOption = RunOption.Once, Controls = "(LG)(RG)")]
    public static void Enable()
    {
        PortTools.Register(Disable, Tick);
    }

    [MenuButton("Splash Hands Mode", ButtonType.Option, Category = "Settings", Order = 466, Options = new[] { "Local", "Networked" }, ForMods = new[] { "Splash Hands" }, Notify = false)]
    public static void SetMode()
    {
        Local = ButtonManager.GetButton("Splash Hands Mode")?.OptionIndex != 1;
    }

    [MenuDisable("Splash Hands")]
    public static void Disable()
    {
        PortTools.RemoveTick(Tick);
    }

    private static void Tick()
    {
        if (!PortTools.Ready) return;
        var tagger = GorillaTagger.Instance;
        Transform? hand = InputLib.RightGrab ? tagger.rightHandTransform : InputLib.LeftGrab ? tagger.leftHandTransform : null;
        if (hand == null) return;
        WaterEffects.Splash(hand.position, hand.rotation, Local: Local);
    }
}