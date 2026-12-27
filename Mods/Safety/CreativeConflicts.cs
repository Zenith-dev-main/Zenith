// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core.Managers;
using Zenith.Stuff;

namespace Zenith.Mods.Safety;

internal static class CreativeConflicts
{
    private static readonly HashSet<string> Added = new(StringComparer.Ordinal) { "Momentum Bank", "Surface Skate", "Air Paddle", "Gravity Compass", "Landing Brake", "Advanced Checkpoints", "Climby Hands", "Auto Climb", "Bunny Hop", "PC Walking" };
    private static readonly HashSet<string> Velocity = new(StringComparer.Ordinal)
    {
        "Car", "Fly (X)", "Trigger Fly", "Joystick Fly (LJ)", "BarkFly (JR)(JL)", "Velocity BarkFly (JR)(JL)",
        "Hand Fly (B)", "WASD Fly", "NoClip Fly", "Drone Fly", "Velocity Movement", "Fly Towards Gun", "Spider Man", "Spider Monke",
        "Slingshot Fly (A)", "Zero Grav Fly (A)", "NoGrav SlingshotFly (B)"
    };
    private static readonly HashSet<string> Practice = new(StringComparer.Ordinal) { "Echo Race", "Gate Runner", "Beat Targets" };
    private static readonly HashSet<string> Existing = new(StringComparer.Ordinal)
    {
        "Grappling Hooks", "Wall Walk", "Wall Walk V2", "Low Gravity", "High Gravity", "Zero Gravity", "Throw", "Double Jump", "Rewind"
    };

    internal static bool Locomotion(string name) => Added.Contains(name) || Existing.Contains(name) || Velocity.Contains(name);

    internal static void OnEnable(ButtonManager.ButtonData button)
    {
        if (button.Type != ButtonType.Toggle) return;
        if ((button.Category == "Movement" || button.Category == "Rig") && (MacroManager.IsPlaying || MacroManager.Recording) && MacroManager.Conflicts(button))
            MacroManager.Stop();

        string name = button.Name;
        foreach (var other in ButtonManager.EnabledMods)
        {
            if (other == button || !other.Enabled) continue;
            bool conflict = Velocity.Contains(name) && Velocity.Contains(other.Name);
            conflict |= Added.Contains(name) && Locomotion(other.Name) || Locomotion(name) && Added.Contains(other.Name);
            conflict |= name == "Predictions" && other.Category == "Rig" || button.Category == "Rig" && other.Name == "Predictions";
            conflict |= Practice.Contains(name) && Practice.Contains(other.Name);
            if (conflict) ButtonManager.SetEnabled(other, false);
        }
    }
}
