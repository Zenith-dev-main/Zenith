// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using GorillaLocomotion;
using UnityEngine;
using UnityEngine.Rendering;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;

namespace Zenith.Mods.Utility;

public static class Fullbright
{
    private static readonly float[] Levels = { 0.5f, 1f, 1.5f, 2f };
    private static float level = 0.5f;

    private static bool saved;
    private static AmbientMode oldMode;
    private static Color oldAmbient;
    private static float oldIntensity;
    private static Light? headLight;

    [MenuEnable("Fullbright")]
    public static void Enable()
    {
        oldMode = RenderSettings.ambientMode;
        oldAmbient = RenderSettings.ambientLight;
        oldIntensity = RenderSettings.ambientIntensity;
        saved = true;


        var option = ButtonManager.GetButton("Fullbright Brightness");
        if (option != null) level = Levels[option.OptionIndex];

        PortTools.Register(Disable);
    }

    [MenuButton("Fullbright", ButtonType.Toggle, Category = "Utility", Order = 10, Notify = false,
        Description = "Local fullbright. Lights up dark areas for you only")]
    public static void Mod()
    {
        if (!CreativeTools.Ready) return;
        var player = GTPlayer.Instance;
        if (player == null) return;


        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Color.white;
        RenderSettings.ambientIntensity = level;

        Transform head = player.headCollider.transform;
        if (headLight == null)
        {
            var go = new GameObject("Zenith_Fullbright");
            headLight = go.AddComponent<Light>();
            headLight.type = LightType.Point;
            headLight.range = 60f;
            headLight.shadows = LightShadows.None;
        }
        if (headLight.transform.parent != head)
        {
            headLight.transform.SetParent(head, false);
            headLight.transform.localPosition = Vector3.zero;
        }
        headLight.intensity = level * 1.2f;
    }

    [MenuDisable("Fullbright")]
    public static void Disable()
    {
        if (saved)
        {
            RenderSettings.ambientMode = oldMode;
            RenderSettings.ambientLight = oldAmbient;
            RenderSettings.ambientIntensity = oldIntensity;
            saved = false;
        }
        if (headLight != null) GameObject.Destroy(headLight.gameObject);
        headLight = null;
    }

    [MenuButton("Fullbright Brightness", ButtonType.Option, Category = "Settings", ForMods = new[] { "Fullbright" }, Order = 11,
        Options = new[] { "0.5", "1", "1.5", "2" }, Notify = false)]
    public static void SetBrightness() => level = Levels[ButtonManager.GetButton("Fullbright Brightness")!.OptionIndex];
}
