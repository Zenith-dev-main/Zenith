// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

// Adapted from ChudOS's grouped settings navigation.

namespace Zenith.Core.Managers;

internal static class SettingsGroups
{
    internal const string Root = "Settings";
    internal const string ArrayList = "Settings/Array List", Flow = ArrayList + "/Flow";
    private const string Prefix = Root + "/";
    private static readonly Dictionary<string, List<ButtonManager.ButtonData>> Groups = new(StringComparer.OrdinalIgnoreCase);
    private static string[] Paths = Array.Empty<string>();
    internal static IReadOnlyList<string> Names => Paths;
    internal static ButtonManager.ButtonData? Position { get; private set; }
    internal static int IndexOf(string path) => Array.IndexOf(Paths, path == Flow ? ArrayList : path);

    internal static void Initialize()
    {
        Groups.Clear();
        Position = ButtonManager.GetButton("Adjust Position");
        foreach (var button in ButtonManager.Buttons)
        {
            if (!string.Equals(button.Category, Root, StringComparison.OrdinalIgnoreCase)) continue;
            string path = Prefix + Group(button);
            if (!Groups.TryGetValue(path, out var buttons)) Groups.Add(path, buttons = new());
            buttons.Add(button);
        }
        Paths = Groups.Keys.Where(path => path != Flow).OrderBy(path => Name(path) switch
        {
            "Menu Controls" => 0,
            "Menu & Profiles" => 1,
            "Themes & Fonts" => 2,
            "Input" => 3,
            _ => 4
        }).ThenBy(Name, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    internal static string Name(string path) => path == Flow ? "Flow" : path.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase) ? path.Substring(Prefix.Length) : path;
    internal static bool IsGroup(string path) => Groups.ContainsKey(path);
    internal static IReadOnlyList<ButtonManager.ButtonData> Buttons(string path) => Groups[path];

    internal static string Group(ButtonManager.ButtonData button)
    {
        if (!string.Equals(button.Category, Root, StringComparison.OrdinalIgnoreCase)) return "";
        if (button.Name == "Array List") return "Array List";
        if (button.Name == "Receive Head Pats") return "Head Pats";
        if (button.Name == "Menu Font") return "Themes & Fonts";
        if (button.Name.StartsWith("Holdable", StringComparison.Ordinal) || button.Name.StartsWith("Flashlight", StringComparison.Ordinal) || button.Name == "Reset Holdable Placement") return "Holdables";
        if (button.Name is "Favorite Input" or "GUI Input" or "Close GUI Input" or "Gun Hand" or "PC Look Sensitivity" or "PC Walking Speed" or "PC Sprint Multiplier") return "Input";
        if (button.Name is "Soundboard Text Scrolling" or "Soundboard Scroll Speed" or "Sound Normalization Target" or "Practice Audio Volume") return "Soundboard";
        if (button.Name is "Click Sounds" or "Click Vibrations") return "Sounds & Haptics";
        if (button.Name == "Desktop Keyboard") return "Keyboard";
        if (button.Name == "Macro Camera Rate") return "Macros";
        if (button.Name == "Local Emitter Interval") return "Projectiles";
        if (button.Name is "Nearby Alert Targets" or "Tracer Filter" or "Expansion Visual Range") return "Rig & Visuals";
        return button.Run.Method.DeclaringType?.Name switch
        {
            "BoardGames" => "Board Games",
            "NameChanger" => "Player",
            "TrollingPoses" => "Rig & Visuals",
            "PullMod" => "PullMod",
            "FogWand" => "Fun",
            "Vape" => "Fun",
            "GraphicsModes" or "ShaderSelector" => "Rig & Visuals",
            "MenuThemes" or "CustomThemeSettings" or "MenuDesignSettings" or "DesignStudio" => "Themes & Fonts",
            "JarvisSettings" => "Jarvis",
            "ArraySettings" when button.Name.StartsWith("Flow ", StringComparison.Ordinal) && button.Name != "Flow Settings" => "Array List/Flow",
            "ArraySettings" => "Array List",
            "KeyboardSettings" => "Keyboard",
            "MenuFeedback" => "Sounds & Haptics",
            "MenuSettings" when button.Name is "Menu Hand" or "Menu Alignment" or "Save Palm Pos" or "Menu Size" or "Adjust Position" or "PC View" => "Menu Controls",
            "MenuSettings" or "MenuPreferences" => "Menu & Profiles",
            "GunLib" or "ControllerSettings" => "Input",
            "Changetext" or "TranslationManager" or "MenuTextStyle" => "Boards & Language",
            "CodeRot" => "Code Rot",
            "MacroSettings" => "Macros",
            "LongArmMods" or "CustomArms" => "Arm Length",
            "PlatformMods" => "Platforms",
            "SpeedBoostSettings" => "Speed",
            "WallWalkContact" or "WallWalkV2" => "Wall Walk",
            "PredictionSettings" => "Predictions",
            "PitGeoSettings" => "PitGeo",
            "ExtraMovementSettings" when button.Name.StartsWith("Velocity", StringComparison.Ordinal) || button.Name.StartsWith("Drone", StringComparison.Ordinal) => "Flight & Velocity",
            "PortSettings" when button.Name.StartsWith("Portal", StringComparison.Ordinal) || button.Name.StartsWith("C4 ", StringComparison.Ordinal) => "Sandbox & Gadgets",
            "NoClipMods" or "TravelMods" or "PortSettings" or "ExtraMovementSettings" or "GorillaLegs" => "Movement",
            "ExpansionSettings" when button.Name.StartsWith("Expansion Movement", StringComparison.Ordinal) => "Movement",
            "CreativeSettings" when button.Name is "Pose Transition Time" or "Desktop Camera Smoothing" or "Beat Halo Style" || button.Name.StartsWith("Effect ", StringComparison.Ordinal) => "Rig & Visuals",
            "CreativeSettings" when button.Name is not "Gate Runner Size" and not "Quick Wheel Slots" => "Movement",
            "ExpansionPreferences" or "ExpansionSettings" or "CreativeSettings" or "Beta4Preferences" => "Sandbox & Gadgets",
            "SharedHoldables" or "HoldableCatalogSettings" => "Holdables",
            "ProjectileCatalog" or "ThrowableSpam" or "SharedProjectiles" => "Projectiles",
            "GhostHands" or "PlayerHighlightSettings" or "FunMods" => "Rig & Visuals",
            "NetworkSafety" or "SafetyMods" or "RoomSession" or "UsageStatistics" => "Network & Privacy",
            "SoundboardTextSettings" or "SoundboardBindings" or "SoundboardButtons" or "SoundStudio" or "VoiceMods" => "Soundboard",
            _ => "Other Mod Settings"
        };
    }
}
