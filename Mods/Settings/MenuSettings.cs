// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Libraries.Notifications;
using Zenith.Libraries.Notifications.CanvasNotify;
using Zenith.Stuff;

namespace Zenith.Mods.Settings;

public static class MenuSettings
{
    [MenuButton("PC View", ButtonType.Press, Category = "Settings", Order = 0, Notify = false)]
    public static void PCView() => Core.Main.OpenPC();

    [MenuButton("Array List", ButtonType.Toggle, Category = "Settings", Order = 1, DefaultEnabled = true, runOption = RunOption.Once, Notify = false)]
    public static void ArrayList() => GUIManager.ArrayListEnabled = true;
    [MenuDisable("Array List")]
    public static void ArrayListOff() => GUIManager.ArrayListEnabled = false;

    [MenuButton("GUI Input", ButtonType.Option, Category = "Settings", Order = 2, Options = new[] { "Tab", "CapsLock", "Esc", "Shift", "Q", "E" }, Notify = false)]
    public static void GUIInput() => GUIManager.SetOpenKey(ButtonManager.GetButton("GUI Input")!.OptionIndex);

    [MenuButton("Close GUI Input", ButtonType.Option, Category = "Settings", Order = 3, Options = new[] { "Tab", "CapsLock", "Esc", "Shift", "Q", "E" }, Notify = false)]
    public static void CloseInput() => GUIManager.SetCloseKey(ButtonManager.GetButton("Close GUI Input")!.OptionIndex);

    [MenuButton("Close All GUIs", ButtonType.Press, Category = "Settings", Order = 4)]
    public static void CloseAll() => GUIManager.CloseAll();

    [MenuButton("Save Menu State", ButtonType.Press, Category = "Settings", Order = 5, Notify = false, Description = "Restore the current toggles and options next time you start Zenith")]
    public static void SaveMenuState() => FileManager.SaveMenuState();

    [MenuButton("Canvas Notifications", ButtonType.Toggle, Category = "Settings", Order = 6, DefaultEnabled = true, runOption = RunOption.Once, Notify = false)]
    public static void Notifications() => CanvasNotifyLib.Enabled = true;
    [MenuDisable("Canvas Notifications")]
    public static void NotificationsOff()
    {
        CanvasNotifyLib.Clear();
        CanvasNotifyLib.Enabled = false;
    }

    public static bool ShowFps => Enabled("Show FPS");
    public static bool ShowControls => Enabled("Show Controls");
    public static bool Remember { get; private set; }
    private static bool Vibrate, ClickSound, ShowHelp;
    public static bool DesktopKeyboard => Enabled("Desktop Keyboard");
    public static bool RightPalm => Index("Menu Hand") == 1;
    internal enum Alignment { Default, Palm, Position, FaceHead }
    internal static Alignment Mode => (Alignment)Index("Menu Alignment");
    public static bool FaceHead => Mode == Alignment.FaceHead;
    public static float Size => Index("Menu Size") switch { 1 => 0.84f, 2 => 1.16f, _ => 1f };

    private static bool Enabled(string name) => ButtonManager.GetButton(name)?.Enabled == true;
    private static int Index(string name) => ButtonManager.GetButton(name)?.OptionIndex ?? 0;

    internal static void Initialize()
    {
        ButtonManager.GetButton("Menu Alignment")!.OptionIndex = (int)Alignment.Default;
        ButtonManager.GetButton("GUI Input")!.OptionIndex = 4;
        ButtonManager.GetButton("Close GUI Input")!.OptionIndex = 5;
        ButtonManager.SetOption(ButtonManager.GetButton("Tag Method")!, 1);
        MenuPreferences.Load();
    }

    internal static bool GripHeld(bool right) => ControllerInputPoller.instance != null &&
        (right ? InputLib.RightGrab : InputLib.LeftGrab);

    internal static bool FavoriteHeld(bool right) => Index("Favorite Input") switch
    {
        1 => GripHeld(right),
        2 => InputLib.RightControllerAButton,
        3 => InputLib.RightControllerBButton,
        4 => InputLib.LeftControllerXButton,
        5 => InputLib.LeftControllerYButton,
        6 => right ? InputLib.RightJoystickClick : InputLib.LeftJoystickClick,
        7 => InputLib.LeftJoystickClick,
        8 => InputLib.RightJoystickClick,
        _ => right ? InputLib.RightTrigger : InputLib.LeftTrigger
    };

    internal static string FavoriteHint => "Shift-click a button or hold " +
        (ButtonManager.GetButton("Favorite Input")?.Option ?? "Trigger") + "\nwhile tapping it to add a favorite.";

    [MenuButton("Favorite Input", ButtonType.Option, Category = "Settings", Order = 240,
        Options = new[] { "Trigger", "Grip", "A", "B", "X", "Y", "Joystick Click", "Left Joystick Click", "Right Joystick Click" },
        Notify = false, Description = "Hold this input while tapping a mod to favorite it. Trigger, grip and Joystick Click use the tapping hand. Saves automatically.")]
    public static void FavoritesInput()
    {
        Core.Main.RequestRefresh();
        if (ButtonManager.Initialized) MenuPreferences.Save();
    }

    internal static void Feedback(bool? right, bool? toggle = null)
    {
        if (right.HasValue && Vibrate && GorillaTagger.Instance != null)
        {
            var tagger = GorillaTagger.Instance;
            tagger.StartVibration(right.Value, tagger.tagHapticStrength * 0.5f, tagger.tagHapticDuration * 0.5f);
        }
        if (ClickSound) MenuFeedback.Play(right, toggle);
    }

    [MenuButton("Show Controls", ButtonType.Toggle, Category = "Settings", Order = -5, DefaultEnabled = true, runOption = RunOption.Once, Notify = false)]
    public static void Controls() => Core.Main.RequestRefresh();

    [MenuButton("Show FPS", ButtonType.Toggle, Category = "Settings", Order = -4, DefaultEnabled = true, runOption = RunOption.Once, Notify = false)]
    public static void FPS() => Core.Main.RequestRefresh();

    [MenuButton("Adjust Position", ButtonType.Press, Category = "Settings", Order = -7, Notify = false, Description = "Adjust the VR menu for each hand and export your position")]
    public static void AdjustPosition() => Core.Main.OpenPosition();

    [MenuButton("Menu Hand", ButtonType.Option, Category = "Settings", Order = -3, Options = new[] { "Left", "Right" }, Notify = false)]
    public static void Hand() => Core.Main.PositionHand();

    [MenuButton("Menu Alignment", ButtonType.Option, Category = "Settings", Order = -9, Options = new[] { "Default", "Align to Palm", "Pos Alignment", "Face Head" }, Notify = false)]
    public static void Position() => Core.Main.PositionHand();

    [MenuButton("Save Palm Pos", ButtonType.Press, Category = "Settings", Order = -8, Notify = false,
        Description = "Save the current VR palm placement as this hand's default and export palm-position.json")]
    public static void SavePalm() => FileManager.SavePalmPosition();

    [MenuButton("Menu Size", ButtonType.Option, Category = "Settings", Order = -1, Options = new[] { "Normal", "Small", "Large" }, Notify = false)]
    public static void Scale() => Core.Main.PositionHand();

    [MenuButton("Desktop Keyboard", ButtonType.Toggle, Category = "Settings", Order = 17, DefaultEnabled = true, runOption = RunOption.Once, Notify = false)]
    public static void Keyboard() => Core.Main.RequestRefresh();

    [MenuButton("Click Vibrations", ButtonType.Toggle, Category = "Settings", Order = 7, DefaultEnabled = true, runOption = RunOption.Once, Notify = false)]
    public static void Vibrations() => Vibrate = true;
    [MenuDisable("Click Vibrations")]
    public static void VibrationsOff() => Vibrate = false;

    [MenuButton("Click Sounds", ButtonType.Toggle, Category = "Settings", Order = 8, DefaultEnabled = true, runOption = RunOption.Once, Notify = false)]
    public static void Sounds() => ClickSound = true;
    [MenuDisable("Click Sounds")]
    public static void SoundsOff() => ClickSound = false;

    [MenuButton("Remember Last Category", ButtonType.Toggle, Category = "Settings", Order = 9, DefaultEnabled = true, runOption = RunOption.Once, Notify = false)]
    public static void RememberPage() => Remember = true;
    [MenuDisable("Remember Last Category")]
    public static void ForgetPage() => Remember = false;

    [MenuButton("Button Help", ButtonType.Toggle, Category = "Settings", Order = 14, runOption = RunOption.Once, Notify = false)]
    public static void ButtonHelp() => ShowHelp = true;
    [MenuDisable("Button Help")]
    public static void ButtonHelpOff() => ShowHelp = false;

    internal static void Help(ButtonManager.ButtonData button)
    {
        if (!ShowHelp || string.IsNullOrWhiteSpace(button.Attribute.Description)) return;
        NotifiLib.SendNotificationALL(button.Attribute.Description, 3500);
    }

    internal static void FavoriteNotice(ButtonManager.ButtonData button)
    {
        bool added = CategoryManager.IsFavorite(button);
        if (added) MenuFeedback.Confirm();
        else MenuFeedback.Back();
        string message = added ? "Added to Favorites" : "Removed from Favorites";
        NotifiLib.SendNotificationALL(TranslationManager.T(message) + " • " + TranslationManager.T(button.Name), 2200);
    }

    [MenuButton("Soundboard Text Scrolling", ButtonType.Toggle, Category = "Settings", Order = 15, DefaultEnabled = true, runOption = RunOption.Once, Notify = false)]
    public static void TextScrolling() => Core.Main.RequestRefresh();

    [MenuButton("Soundboard Scroll Speed", ButtonType.Option, Category = "Settings", Order = 16, Options = new[] { "Normal", "Slow", "Fast", "Very Fast" }, Notify = false)]
    public static void ScrollSpeed() => Core.Main.RequestRefresh();

    internal static bool Scrolling => Enabled("Soundboard Text Scrolling");
    internal static float SongSpeed => Index("Soundboard Scroll Speed") switch { 1 => 40, 2 => 110, 3 => 160, _ => 70 };
}
