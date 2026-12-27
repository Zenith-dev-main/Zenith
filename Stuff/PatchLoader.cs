// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using System.Reflection;
using HarmonyLib;
using Zenith.Mods.Safety;
using Zenith.Mods.Rig;

namespace Zenith.Stuff;

public class PatchLoader
{
    private static Harmony? safety;
    internal static readonly List<string> Audit = new();
    internal static string SafetyStatus { get; private set; } = "not started";
    public static void Apply()
    {
        if (safety != null) return;
        safety = new Harmony(Constantss.GUID);
        try
        {
            safety.PatchAll(typeof(PatchLoader).Assembly);
            int count = Harmony.GetAllPatchedMethods().Count(method => Harmony.GetPatchInfo(method)?.Owners.Contains(Constantss.GUID) == true);
            SafetyStatus = "PatchAll applied to " + count + " methods";
            Audit.Add(SafetyStatus);
            SafetyJournal.Record("patch-start", SafetyStatus);
            UnityEngine.Debug.Log("[Zenith] " + SafetyStatus);
        }
        catch (Exception ex)
        {
            SafetyStatus = "PatchAll failed (" + ex.GetType().Name + ")";
            Audit.Add(SafetyStatus);
            UnityEngine.Debug.LogError("[Zenith] " + SafetyStatus + ": " + ex);
            throw;
        }
    }

    internal static void RemoveSafety()
    {
        safety?.UnpatchSelf();
        safety = null;
        Audit.Clear();
        SafetyStatus = "stopped";
    }

    private static Harmony? fingers;
    private static Harmony? rigPoses;

    internal static void ApplyRigPoses()
    {
        if (rigPoses != null) return;
        rigPoses = new Harmony(Constantss.GUID + ".RigPoses");
        try
        {
            foreach (var type in new[] { typeof(PCRigPatch), typeof(RigTweaks_LateUpdatePatch), typeof(RigTweaksV2_LateUpdatePatch) })
                rigPoses.CreateClassProcessor(type).Patch();
        }
        catch (Exception ex)
        {
            RemoveRigPoses();
            Audit.Add("RigPoses: failed (" + ex.GetType().Name + ")");
            UnityEngine.Debug.LogError("[Zenith] Rig pose patches failed: " + ex.GetType().Name);
        }
    }

    internal static void RemoveRigPoses()
    {
        rigPoses?.UnpatchSelf();
        rigPoses = null;
    }

    internal static void ApplyFingerPose()
    {
        if (fingers != null) return;
        fingers = new Harmony(Constantss.GUID + ".NoFingerPose");
        try
        {
            foreach (var type in typeof(NoFingerPose).GetNestedTypes(BindingFlags.NonPublic))
                if (type.IsDefined(typeof(HarmonyPatch), false)) fingers.CreateClassProcessor(type).Patch();
        }
        catch (Exception ex)
        {
            RemoveFingerPose();
            UnityEngine.Debug.LogError($"[{Constantss.Name}] No Finger Gestures failed to load: {ex}");
        }
    }

    internal static void RemoveFingerPose()
    {
        NoFingerPose.Disable();
        fingers?.UnpatchSelf();
        fingers = null;
    }
}
