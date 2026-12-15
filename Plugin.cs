using BepInEx;
using BepInEx.Bootstrap;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenith.Core;
using Zenith.Core.Managers.CustomBoards;
using Zenith.Stuff;

namespace Zenith;

[BepInPlugin(Constantss.GUID, Constantss.Name, Constantss.Version)]
public class Plugin : BaseUnityPlugin
{
    private GameObject? Runtime;

    private void Start()
    {
        bool shared = Chainloader.PluginInfos.ContainsKey("ChudOS.Menu");
        Main.OpenKey = Config.Bind("Input", "Desktop", Key.None, "None uses H, or J alongside ChudOS.").Value;
        if (Main.OpenKey == Key.None) Main.OpenKey = shared ? Key.J : Key.H;
        var face = Config.Bind("Input", "Controller", Main.FaceButton.Auto, "Auto uses Y, or B alongside ChudOS.").Value;
        Main.OpenButton = face == Main.FaceButton.Auto ? (shared ? Main.FaceButton.B : Main.FaceButton.Y) : face;
        PatchLoader.ApplyFingerPose();
        PatchLoader.ApplyRigPoses();
        Runtime = new GameObject(Constantss.ObjectName);
        DontDestroyOnLoad(Runtime);
        Runtime.AddComponent<Main>();
        Runtime.AddComponent<Changetext>();
    }

    private void OnDestroy()
    {
        PatchLoader.RemoveFingerPose();
        PatchLoader.RemoveRigPoses();
        if (Runtime != null) Destroy(Runtime);
    }
}
// TODO: Figure out why this works before touching it again.
