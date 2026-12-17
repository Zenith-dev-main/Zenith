// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra

using Zenith.Stuff;

namespace Zenith.Mods.Visuals;

internal static class ShaderMenuPresets
{
    [MenuButton("Zenith Cinematic", ButtonType.Press, Category = "Shaders", Order = 100, Notify = false, Description = "Apply the Zenith Cinematic shader preset")]
    public static void Select0() => ShaderSelector.ChooseBuiltIn(0);
    [MenuButton("Emerald Dreams", ButtonType.Press, Category = "Shaders", Order = 101, Notify = false, Description = "Apply the Emerald Dreams shader preset")]
    public static void Select1() => ShaderSelector.ChooseBuiltIn(1);
    [MenuButton("Neon Afterdark", ButtonType.Press, Category = "Shaders", Order = 102, Notify = false, Description = "Apply the Neon Afterdark shader preset")]
    public static void Select2() => ShaderSelector.ChooseBuiltIn(2);
    [MenuButton("Chrome Future", ButtonType.Press, Category = "Shaders", Order = 103, Notify = false, Description = "Apply the Chrome Future shader preset")]
    public static void Select3() => ShaderSelector.ChooseBuiltIn(3);
    [MenuButton("Golden Paradise", ButtonType.Press, Category = "Shaders", Order = 104, Notify = false, Description = "Apply the Golden Paradise shader preset")]
    public static void Select4() => ShaderSelector.ChooseBuiltIn(4);
    [MenuButton("Inkstorm", ButtonType.Press, Category = "Shaders", Order = 105, Notify = false, Description = "Apply the Inkstorm shader preset")]
    public static void Select5() => ShaderSelector.ChooseBuiltIn(5);
    [MenuButton("VHS Nightmare", ButtonType.Press, Category = "Shaders", Order = 106, Notify = false, Description = "Apply the VHS Nightmare shader preset")]
    public static void Select6() => ShaderSelector.ChooseBuiltIn(6);
    [MenuButton("Frostbite", ButtonType.Press, Category = "Shaders", Order = 107, Notify = false, Description = "Apply the Frostbite shader preset")]
    public static void Select7() => ShaderSelector.ChooseBuiltIn(7);
    [MenuButton("Retro Console", ButtonType.Press, Category = "Shaders", Order = 108, Notify = false, Description = "Apply the Retro Console shader preset")]
    public static void Select8() => ShaderSelector.ChooseBuiltIn(8);
    [MenuButton("Voidwalker", ButtonType.Press, Category = "Shaders", Order = 109, Notify = false, Description = "Apply the Voidwalker shader preset")]
    public static void Select9() => ShaderSelector.ChooseBuiltIn(9);
    [MenuButton("Obsidian Ember", ButtonType.Press, Category = "Shaders", Order = 110, Notify = false, Description = "Apply the Obsidian Ember shader preset")]
    public static void Select10() => ShaderSelector.ChooseBuiltIn(10);
    [MenuButton("Ocean Glass", ButtonType.Press, Category = "Shaders", Order = 111, Notify = false, Description = "Apply the Ocean Glass shader preset")]
    public static void Select11() => ShaderSelector.ChooseBuiltIn(11);
    [MenuButton("Moonlit Grove", ButtonType.Press, Category = "Shaders", Order = 112, Notify = false, Description = "Apply the Moonlit Grove shader preset")]
    public static void Select12() => ShaderSelector.ChooseBuiltIn(12);
    [MenuButton("Candy Voltage", ButtonType.Press, Category = "Shaders", Order = 113, Notify = false, Description = "Apply the Candy Voltage shader preset")]
    public static void Select13() => ShaderSelector.ChooseBuiltIn(13);
    [MenuButton("Noir", ButtonType.Press, Category = "Shaders", Order = 114, Notify = false, Description = "Apply the Noir shader preset")]
    public static void Select14() => ShaderSelector.ChooseBuiltIn(14);
    [MenuButton("Blueprint", ButtonType.Press, Category = "Shaders", Order = 115, Notify = false, Description = "Apply the Blueprint shader preset")]
    public static void Select15() => ShaderSelector.ChooseBuiltIn(15);
    [MenuButton("Thermal Vision", ButtonType.Press, Category = "Shaders", Order = 116, Notify = false, Description = "Apply the Thermal Vision shader preset")]
    public static void Select16() => ShaderSelector.ChooseBuiltIn(16);
    [MenuButton("Night Vision", ButtonType.Press, Category = "Shaders", Order = 117, Notify = false, Description = "Apply the Night Vision shader preset")]
    public static void Select17() => ShaderSelector.ChooseBuiltIn(17);
}
