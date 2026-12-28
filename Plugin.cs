// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using BepInEx;
using BepInEx.Bootstrap;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenith.Core;
using Zenith.Core.Managers.CustomBoards;
using Zenith.Stuff;


namespace Zenith;

[BepInPlugin(Constantss.GUID, Constantss.Name, Constantss.PluginVersion)]
public class Plugin : BaseUnityPlugin
{
    private GameObject? Runtime;

    private void Start()
    {
        bool shared = Chainloader.PluginInfos.ContainsKey("ChudOS.Menu");
        Main.OpenKey = Config.Bind("Input", "Desktop", Key.None, "None uses Z.").Value;
        if (Main.OpenKey == Key.None) Main.OpenKey = Key.Z;
        var face = Config.Bind("Input", "Controller", Main.FaceButton.Auto, "Auto uses Y, or B alongside ChudOS.").Value;
        Main.OpenButton = face == Main.FaceButton.Auto ? (shared ? Main.FaceButton.B : Main.FaceButton.Y) : face;
        PatchLoader.Apply();
        Runtime = new GameObject(Constantss.ObjectName);
        DontDestroyOnLoad(Runtime);
        Runtime.AddComponent<Main>();
        Runtime.AddComponent<Changetext>();
    }

    private void OnDestroy()
    {
        PatchLoader.RemoveFingerPose();
        PatchLoader.RemoveRigPoses();
        PatchLoader.RemoveSafety();
        if (Runtime != null) Destroy(Runtime);
    }
}
