// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Newtonsoft.Json;
using UnityEngine;
using Zenith.Libraries.Notifications;
using Zenith.Stuff;
using Zenith.Mods.Settings;

namespace Zenith.Core.Managers;

public static partial class FileManager
{
    public static string PositionPath => Path.Combine(RootFolder, "position.json");
    public static string PalmPositionPath => Path.Combine(RootFolder, "palm-position.json");

    public static void SavePosition()
    {
        MenuPreferences.Save();
        WritePosition(PositionPath, new
        {
            Version = Constantss.Build,
            Hand = ButtonManager.GetButton("Menu Hand")!.Option,
            Alignment = ButtonManager.GetButton("Menu Alignment")!.Option,
            MenuSize = ButtonManager.GetButton("Menu Size")!.Option,
            Left = MenuPreferences.LeftPalm,
            Right = MenuPreferences.RightPalm
        }, "Saved to Zenith/position.json");
    }

    public static void SavePalmPosition()
    {
        var pose = Main.CurrentPalmPose();
        if (pose == null)
        {
            NotifyLib.SendWarning(TranslationManager.T("Open Zenith in VR and select Align to Palm first."), 3500);
            return;
        }
        bool right = MenuSettings.RightPalm;
        var leftPose = right ? MenuPreferences.LeftDefault : pose;
        var rightPose = right ? pose : MenuPreferences.RightDefault;
        if (!WritePosition(PalmPositionPath, new
        {
            Version = Constantss.Build,
            Hand = ButtonManager.GetButton("Menu Hand")!.Option,
            Alignment = "Align to Palm",
            MenuSize = ButtonManager.GetButton("Menu Size")!.Option,
            Left = leftPose,
            Right = rightPose
        }, "Saved to Zenith/palm-position.json")) return;

        MenuPreferences.LeftDefault = leftPose;
        MenuPreferences.RightDefault = rightPose;
        ButtonManager.SetOption(ButtonManager.GetButton("Menu Alignment")!, (int)MenuSettings.Alignment.Default);
        MenuPreferences.Save();
    }

    private static bool WritePosition(string path, object position, string message)
    {
        try
        {
            Directory.CreateDirectory(RootFolder);
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonConvert.SerializeObject(position, Formatting.Indented));
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[{Constantss.GUID}] Save position: {ex.Message}");
            NotifyLib.SendWarning(TranslationManager.T("Couldn't save position."), 3500);
            return false;
        }
        MenuFeedback.Confirm();
        NotifyLib.SendNotificationALL(TranslationManager.T(message), 3500);
        return true;
    }
}
