using HarmonyLib;

namespace Zenith.Stuff;

public class PatchLoader
{
    public static void Apply() => new Harmony(Constantss.GUID).PatchAll();
}
