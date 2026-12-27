// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using GorillaTagScripts;
using HarmonyLib;
using Zenith.Libraries;
using Zenith.Stuff;


namespace Zenith.Mods.Detected;

public static class VIMmanager
{
    private const string HarmonyId = "Zenith.UnlockVIM";
    private static Harmony? harmony;
    private static bool enabled;

    [HarmonyPatch(typeof(SubscriptionManager), "IsLocalSubscribed")]
    public class IsLocalSubscribed
    {
        private static bool Prefix(ref bool __result)
        {
            if (!enabled) return true;   
            __result = true;             
            return false;                
        }
    }

    [MenuButton("Unlock VIM", ButtonType.Toggle, Category = "Detected", Order = 1, runOption = RunOption.Once, messageEnable = "Gives you VIM, buggy and might be detected.", Description = "Unlocks VIM for you")]
    public static void Enable()
    {
        if (enabled) return;
        harmony = new Harmony(HarmonyId);
        harmony.CreateClassProcessor(typeof(IsLocalSubscribed)).Patch();
        enabled = true;
        PortTools.Register(Disable);
    }

    [MenuDisable("Unlock VIM")]
    public static void Disable()
    {
        if (!enabled) return;
        harmony?.UnpatchSelf();
        harmony = null;
        enabled = false;
    }
}
