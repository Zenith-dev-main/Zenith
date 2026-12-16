// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra

using GorillaLocomotion;
using UnityEngine;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;

namespace Zenith.Mods.Utility;

public static class FirstPersonCamera
{
    private static readonly float[] Smoothings = { 0f, 0.15f, 0.3f, 0.5f };
    private static float smoothing = 0f;

    private static Transform? cam;
    private static Behaviour? brain;
    private static Vector3 savedPos;
    private static Quaternion savedRot;
    private static bool saved;

    private static Transform? GetCamera()
    {
        if (cam != null) return cam;
        var tagger = GorillaTagger.Instance;
        if (tagger == null || tagger.thirdPersonCamera == null) return null;

        var root = tagger.thirdPersonCamera.transform;
        cam = root.childCount > 0 ? root.GetChild(0) : root;

        // Only look for the brain if the Cinemachine type actually exists.
        // Otherwise brain stays null and nothing gets disabled by accident.
        var brainType = System.Type.GetType("Unity.Cinemachine.CinemachineBrain, Unity.Cinemachine");
        brain = brainType != null ? cam.GetComponentInChildren(brainType) as Behaviour : null;
        return cam;
    }

    [MenuEnable("First Person Camera")]
    public static void Enable()
    {
        var c = GetCamera();
        if (c == null) return;
        savedPos = c.position;
        savedRot = c.rotation;
        saved = true;
        if (brain != null) brain.enabled = false;
        PortTools.Register(Disable);
    }

    [MenuButton("First Person Camera", ButtonType.Toggle, Category = "Utility", Order = 400, Notify = false,
        Description = "Moves the spectator camera to your head so recordings show your point of view")]
    public static void Mod()
    {
        if (!CreativeTools.Ready) return;
        var c = GetCamera();
        var player = GTPlayer.Instance;
        if (c == null || player == null) return;

        Transform head = player.headCollider.transform;
        Vector3 targetPos = head.position + head.forward * 0.1f * Mathf.Clamp(player.scale, 0.2f, 3f);
        Quaternion targetRot = head.rotation;
        if (!CreativeTools.Finite(targetPos)) return;

        if (smoothing <= 0f)
        {
            c.SetPositionAndRotation(targetPos, targetRot);
            return;
        }

        float t = 1f - Mathf.Pow(smoothing, Time.deltaTime * 60f);
        c.position = Vector3.Lerp(c.position, targetPos, t);
        c.rotation = Quaternion.Slerp(c.rotation, targetRot, t);
    }

    [MenuDisable("First Person Camera")]
    public static void Disable()
    {
        if (brain != null) brain.enabled = true;
        if (saved && cam != null) cam.SetPositionAndRotation(savedPos, savedRot);
        saved = false;
    }

    [MenuButton("First Person Smoothing", ButtonType.Option, Category = "Settings", ForMods = new[] { "First Person Camera" }, Order = 401, Options = new[] { "Off", "0.15", "0.3", "0.5" }, Notify = false)]
    public static void SetSmoothing() => smoothing = Smoothings[ButtonManager.GetButton("First Person Smoothing")!.OptionIndex];
}