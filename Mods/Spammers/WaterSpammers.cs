// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using UnityEngine.InputSystem;
using Zenith.Core;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;

namespace Zenith.Mods.Spammers;

internal sealed class WaterSpammers : BetaFeature
{
    private static readonly string[] Names = { "Water Splash Spam", "Water Jet", "Water Fountain" };
    private int step;

    [MenuButton("Water Splash Spam", ButtonType.Toggle, Category = "Spammers", Order = 710, runOption = RunOption.Once, Controls = "(RT / LMB)", Description = "Make repeated local water splashes at your right hand.")]
    public static void StartSplash() => Enable<WaterSpammers>("Water Splash Spam");

    [MenuEnable("Water Splash Spam")]
    public static void SelectSplash() => Select("Water Splash Spam");

    [MenuDisable("Water Splash Spam")]
    public static void StopSplash() => Disable("Water Splash Spam");

    [MenuButton("Water Jet", ButtonType.Toggle, Category = "Spammers", Order = 711, runOption = RunOption.Once, Controls = "(RT / LMB)", Description = "Send local water splashes forward from your right hand.")]
    public static void StartJet() => Enable<WaterSpammers>("Water Jet");

    [MenuEnable("Water Jet")]
    public static void SelectJet() => Select("Water Jet");

    [MenuDisable("Water Jet")]
    public static void StopJet() => Disable("Water Jet");

    [MenuButton("Water Fountain", ButtonType.Toggle, Category = "Spammers", Order = 712, runOption = RunOption.Once, Controls = "(RT / LMB)", Description = "Make a rising local water fountain from your right hand.")]
    public static void StartFountain() => Enable<WaterSpammers>("Water Fountain");

    [MenuEnable("Water Fountain")]
    public static void SelectFountain() => Select("Water Fountain");

    [MenuDisable("Water Fountain")]
    public static void StopFountain() => Disable("Water Fountain");

    private static void Select(string name)
    {
        foreach (string other in Names)
            if (other != name) ButtonManager.SetEnabled(other, false);
    }

    protected override void Tick()
    {
        if (Zenith.Core.Main.IsMenuOpen || Zenith.Core.Main.TextInputActive || Time.unscaledTime < nextAction) return;
        bool pc = ModInput.DesktopAllowed && Mouse.current?.leftButton.isPressed == true;
        if (!InputLib.RightTrigger && !pc) return;
        nextAction = Time.unscaledTime + .13f;

        Transform hand = CreativeTools.Right;
        Vector3 position = hand.position;
        float scale = .7f;
        if (Mode == "Water Jet")
        {
            position += hand.forward * (.3f + step % 8 * .16f);
            scale = .4f;
        }
        else if (Mode == "Water Fountain")
        {
            float angle = step * .65f;
            position += Vector3.up * (.15f + step % 7 * .09f) +
                new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * .2f;
            scale = .35f;
        }

        step++;
        WaterEffects.Splash(position, hand.rotation, scale, Local: true);
    }
}
