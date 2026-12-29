// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;
using Random = UnityEngine.Random;

namespace Zenith.Mods.Fun;

public static class SplashEffects
{
    private static float auraAngle;
    private static float spiralAngle;
    private static float waveDistance;
    private static float nextTrail;
    private static Vector3 lastTrailPosition;

    public static bool IsNetworked = false;

    private static bool PCInput => Application.isFocused && (Keyboard.current?.fKey.isPressed ?? false);
    private static bool Active => XRSettings.isDeviceActive ? InputLib.RightGrab : PCInput;

    [MenuButton("Splash Network Mode", ButtonType.Option, Category = "Settings", Order = 474, Options = new[] { "Local", "Networked" }, ForMods = new[] { "Splash Trail", "Splash Aura", "Splash Rain", "Splash Wave", "Splash Spiral Gun" }, Notify = false, Description = "Change the rendering mode for all splash effects.")]
    public static void SetNetworkMode()
    {
        IsNetworked = ButtonManager.GetButton("Splash Network Mode")?.OptionIndex == 1;
    }

    [MenuButton("Splash Trail", ButtonType.Toggle, Category = "Fun", Order = 469, runOption = RunOption.Once, Controls = "(RG)(F PC)", Description = "Leave water splashes behind while moving.")]
    public static void EnableTrail() => PortTools.Register(DisableTrail, Trail);

    [MenuDisable("Splash Trail")]
    public static void DisableTrail()
    {
        PortTools.RemoveTick(Trail);
        lastTrailPosition = Vector3.zero;
        nextTrail = 0f;
    }

    [MenuButton("Splash Aura", ButtonType.Toggle, Category = "Fun", Order = 470, runOption = RunOption.Once, Controls = "(RG)(F PC)", Description = "Create a rotating water aura around yourself.")]
    public static void EnableAura() => PortTools.Register(DisableAura, Aura);

    [MenuDisable("Splash Aura")]
    public static void DisableAura()
    {
        PortTools.RemoveTick(Aura);
        auraAngle = 0f;
    }

    [MenuButton("Splash Rain", ButtonType.Toggle, Category = "Fun", Order = 471, runOption = RunOption.Once, Controls = "(RG)(F PC)", Description = "Create rain effects above yourself.")]
    public static void EnableRain() => PortTools.Register(DisableRain, Rain);

    [MenuDisable("Splash Rain")]
    public static void DisableRain() => PortTools.RemoveTick(Rain);

    [MenuButton("Splash Wave", ButtonType.Toggle, Category = "Fun", Order = 472, runOption = RunOption.Once, Controls = "(RG)(F PC)", Description = "Send a wave of water splashes forward.")]
    public static void EnableWave() => PortTools.Register(DisableWave, Wave);

    [MenuDisable("Splash Wave")]
    public static void DisableWave()
    {
        PortTools.RemoveTick(Wave);
        waveDistance = 0f;
    }

    [MenuButton("Splash Spiral Gun", ButtonType.Toggle, Category = "Fun", Order = 473, runOption = RunOption.Once, Controls = "(RG)(F PC)", Description = "Create a water spiral around the selected surface.")]
    public static void EnableSpiral()
    {
        PortTools.ClaimPointer("Splash Spiral Gun");
        PortTools.Register(DisableSpiral, Spiral);
    }

    [MenuDisable("Splash Spiral Gun")]
    public static void DisableSpiral()
    {
        PortTools.RemoveTick(Spiral);
        GunLib.Hide();
        spiralAngle = 0f;
    }

    private static void Trail()
    {
        if (!PortTools.Ready || !Active || Time.time < nextTrail) return;
        var body = GorillaTagger.Instance.bodyCollider.transform;
        Vector3 position = body.position - Vector3.up * .65f;
        if ((position - lastTrailPosition).sqrMagnitude < .09f) return;
        lastTrailPosition = position;
        nextTrail = Time.time + .1f;
        WaterEffects.Splash(position, Quaternion.identity, .8f, Local: !IsNetworked);
    }

    private static void Aura()
    {
        if (!PortTools.Ready || !Active) return;
        auraAngle = Mathf.Repeat(auraAngle + 240f * Time.deltaTime, 360f);
        float rad = auraAngle * Mathf.Deg2Rad;
        Vector3 center = GorillaTagger.Instance.bodyCollider.transform.position;
        Vector3 offset = new(Mathf.Cos(rad) * 1.2f, Mathf.Sin(rad * 2f) * .35f, Mathf.Sin(rad) * 1.2f);
        WaterEffects.Splash(center + offset, Quaternion.identity, .7f, Local: !IsNetworked);
    }

    private static void Rain()
    {
        if (!PortTools.Ready || !Active) return;
        Vector3 center = GorillaTagger.Instance.bodyCollider.transform.position;
        Vector3 offset = new(Random.Range(-1.5f, 1.5f), Random.Range(1.5f, 2.5f), Random.Range(-1.5f, 1.5f));
        WaterEffects.Splash(center + offset, Quaternion.Euler(180f, 0f, 0f), .3f, .1f, false, false, Local: !IsNetworked);
    }

    private static void Wave()
    {
        if (!PortTools.Ready) return;
        if (!Active)
        {
            waveDistance = 0f;
            return;
        }
        var hand = GorillaTagger.Instance.rightHandTransform;
        if (hand == null) return;
        waveDistance = Mathf.Repeat(waveDistance + 5f * Time.deltaTime, 6f);
        Vector3 position = hand.position + hand.forward * waveDistance;
        position.y += Mathf.Sin(waveDistance * 2f) * .3f;
        WaterEffects.Splash(position, hand.rotation, .9f, Local: !IsNetworked);
    }

    private static void Spiral()
    {
        if (!PortTools.Ready)
        {
            GunLib.Hide();
            return;
        }
        bool active = Active;
        if (!GunLib.UpdateGun(GorillaTagger.Instance.rightHandTransform, active, active, out Vector3 point))
        {
            spiralAngle = 0f;
            return;
        }
        spiralAngle = Mathf.Repeat(spiralAngle + 480f * Time.deltaTime, 720f);
        float rad = spiralAngle * Mathf.Deg2Rad;
        float height = spiralAngle / 720f * 2.5f;
        Vector3 offset = new(Mathf.Cos(rad) * .85f, height, Mathf.Sin(rad) * .85f);
        WaterEffects.Splash(point + offset, Quaternion.identity, .65f, Local: !IsNetworked);
    }
} 