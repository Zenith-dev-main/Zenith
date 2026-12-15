using System.Reflection;
using HarmonyLib;
using Zenith.Mods.Safety;

namespace Zenith.Stuff;

public class PatchLoader
{
    public static void Apply() => new Harmony(Constantss.GUID).PatchAll();

    private static Harmony? fingers;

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
