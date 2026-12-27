// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Libraries.Notifications;
using Zenith.Stuff;
using UnityEngine;
using UnityEngine.Rendering;

namespace Zenith.Mods.Visuals;

public static class VisualMods
{
    private static bool SavedFog, OldFog;
    private static bool SavedAmbient;
    private static Color OldAmbient;
    private static AmbientMode OldAmbientMode;

    [MenuButton("Hide Fog", ButtonType.Toggle, Category = "Visual", Order = 0, runOption = RunOption.Once, Description = "Disable scene fog and zone ground fog, including Forest Halloween fog")]
    public static void HideFog()
    {
        if (!SavedFog) { OldFog = RenderSettings.fog; SavedFog = true; }
        try { GroundFogController.Enable(); RenderSettings.fog = false; }
        catch { RestoreFog(); throw; }
    }

    [MenuDisable("Hide Fog")]
    public static void RestoreFog()
    {
        try { GroundFogController.Stop(); }
        finally
        {
            if (SavedFog) RenderSettings.fog = OldFog;
            SavedFog = false;
        }
    }


    [MenuButton("Ambient Tint", ButtonType.Option, Category = "Visual", Order = 1, Options = new[] { "Default", "Purple", "Warm" }, Description = "Change ambient scene lighting")]
    public static void AmbientTint()
    {
        int mode = ButtonManager.GetButton("Ambient Tint")!.OptionIndex;
        if (!SavedAmbient)
        {
            PortTools.Register(RestoreAmbient);
            OldAmbient = RenderSettings.ambientLight;
            OldAmbientMode = RenderSettings.ambientMode;
            SavedAmbient = true;
        }
        if (mode == 0) RestoreAmbient();
        else
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = mode == 1 ? new Color(0.36f, 0.17f, 0.46f) : new Color(0.72f, 0.52f, 0.32f);
        }
    }

    private static void RestoreAmbient()
    {
        if (!SavedAmbient) return;
        RenderSettings.ambientMode = OldAmbientMode;
        RenderSettings.ambientLight = OldAmbient;
        SavedAmbient = false;
    }

    [MenuButton("Visual Info", ButtonType.Press, Category = "Visual", Order = 2, Notify = false, Description = "Show current scene fog and ambient settings")]
    public static void VisualInfo() => NotifyLib.MessageToast($"Fog: {(RenderSettings.fog ? "ON" : "OFF")} | Ambient: {RenderSettings.ambientMode}", 3500);
}
