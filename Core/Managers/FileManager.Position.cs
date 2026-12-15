using Newtonsoft.Json;
using UnityEngine;
using Zenith.Libraries.Notifications;
using Zenith.Stuff;

namespace Zenith.Core.Managers;

public static partial class FileManager
{
    public static string PositionPath => Path.Combine(RootFolder, "position.json");

    public static void SavePosition()
    {
        try
        {
            var position = new
            {
                Version = Constantss.Build,
                Hand = ButtonManager.GetButton("Menu Hand")!.Option,
                Alignment = ButtonManager.GetButton("Menu Position")!.Option,
                MenuSize = ButtonManager.GetButton("Menu Size")!.Option,
                Left = MenuPreferences.LeftPalm,
                Right = MenuPreferences.RightPalm
            };
            Directory.CreateDirectory(RootFolder);
            string temp = PositionPath + ".tmp";
            File.WriteAllText(temp, JsonConvert.SerializeObject(position, Formatting.Indented));
            if (File.Exists(PositionPath)) File.Replace(temp, PositionPath, null);
            else File.Move(temp, PositionPath);
            MenuFeedback.Confirm();
            NotifyLib.SendNotificationALL(TranslationManager.T("Saved to Zenith/position.json"), 3500);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[{Constantss.GUID}] Save position: {ex.Message}");
            NotifyLib.SendWarning(TranslationManager.T("Couldn't save position."), 3500);
        }
    }
}
