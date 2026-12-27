// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Mods.Settings;
using Zenith.Stuff;
using UnityEngine;
using Object = UnityEngine.Object;
using MenuMain = Zenith.Core.Main;
using Zenith.Core;

namespace Zenith.Mods.SoundBoard;

public static class BeatHalo
{
    private static LineRenderer? halo;
    private static readonly Transform?[] Orbs = new Transform?[12];
    private static float envelope;
    [MenuButton("Beat Halo", ButtonType.Toggle, Category = "Soundboard", Order = 400, runOption = RunOption.LateUpdate, Description = "A local music-reactive halo or orb ring beside the playback status in SB Control")]
    public static void Tick()
    {
        PortTools.Register(Clear);
        bool visible = MenuMain.MenuMain != null && MenuMain.MenuMain.activeInHierarchy && MenuMain.SoundboardControlOpen && SoundManager.IsPlaying;
        if (!visible)
        {
            if (halo != null) halo.enabled = false;
            foreach (Transform? orb in Orbs) if (orb != null) orb.gameObject.SetActive(false);
            envelope = 0f;
            return;
        }
        Transform menu = MenuMain.MenuMain!.transform;
        envelope = Mathf.Lerp(envelope, Mathf.Clamp01(CreativeTools.AudioLevel * 8f), 1f - Mathf.Exp(-12f * Mathf.Min(Time.unscaledDeltaTime, 0.1f)));
        float radius = Mathf.Min(19f, (10f + envelope * 6f * CreativeSettings.EffectIntensity) * CreativeSettings.EffectSize);
        Vector3 center = new(214f - MenuLayout.Width * .5f, MenuLayout.Height * .5f - 533f, -2f);
        Color color = CreativeSettings.Color(CreativeTools.Theme);
        if (CreativeSettings.HaloStyle == 0)
        {
            if (halo == null) halo = CreativeTools.Line("Beat Halo", 40, 0.003f, true);
            halo.enabled = true; halo.startColor = halo.endColor = color;
            for (int i = 0; i < halo.positionCount; i++)
            {
                float angle = i * Mathf.PI * 2f / halo.positionCount;
                halo.SetPosition(i, menu.TransformPoint(center + new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f)));
            }
            halo.startWidth = halo.endWidth = menu.TransformVector(Vector3.up * 3f).magnitude;
            foreach (Transform? orb in Orbs) if (orb != null) orb.gameObject.SetActive(false);
            return;
        }
        if (halo != null) halo.enabled = false;
        int count = CreativeSettings.EffectQuality < 1f ? 6 : 12;
        for (int i = 0; i < Orbs.Length; i++)
        {
            if (i >= count) { if (Orbs[i] != null) Orbs[i]!.gameObject.SetActive(false); continue; }
            if (Orbs[i] == null) Orbs[i] = CreativeTools.Marker("Audio Orb", 0.01f);
            Transform orb = Orbs[i]!;
            float angle = i * Mathf.PI * 2f / count + Time.unscaledTime * 0.5f;
            orb.position = menu.TransformPoint(center + new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f));
            orb.localScale = Vector3.one * menu.TransformVector(Vector3.up * (3f + envelope * 1.5f)).magnitude * CreativeSettings.EffectSize;
            CreativeTools.Paint(orb.GetComponent<Renderer>(), color);
            orb.gameObject.SetActive(true);
        }
    }
    [MenuDisable("Beat Halo")]
    public static void Clear()
    {
        if (halo != null) Object.Destroy(halo.gameObject);
        halo = null;
        for (int i = 0; i < Orbs.Length; i++) { if (Orbs[i] != null) Object.Destroy(Orbs[i]!.gameObject); Orbs[i] = null; }
        envelope = 0f;
    }
}
