using System.Reflection;
using HarmonyLib;
using Zenith.Mods.Safety;
using Zenith.Mods.Rig;

namespace Zenith.Stuff;

public class PatchLoader
{
    public static void Apply() => new Harmony(Constantss.GUID).PatchAll();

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
        catch
        {
            RemoveRigPoses();
            throw;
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
