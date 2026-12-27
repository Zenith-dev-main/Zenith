// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Stuff;

namespace Zenith.Mods.Rig;

public static class RigMods
{

    [MenuButton("Dance", ButtonType.Toggle, Category = "Rig", Order = 1, runOption = RunOption.Once, Controls = "(A)", Description = "Hold A to dance")]
    public static void EnableDance() => RigRuntime.Enable<Dance>("Dance");

    [MenuDisable("Dance")]
    public static void DisableDance() => RigRuntime.Disable("Dance");

    [MenuButton("Griddy", ButtonType.Toggle, Category = "Rig", Order = 4, runOption = RunOption.Once, Controls = "(A)", Description = "Hold A to perform the moving dance")]
    public static void EnableGriddy() => RigRuntime.Enable<Griddy>("Griddy");

    [MenuDisable("Griddy")]
    public static void DisableGriddy() => RigRuntime.Disable("Griddy");

    [MenuButton("Rec Room Rig", ButtonType.Toggle, Category = "Rig", Order = 9, runOption = RunOption.Once, Description = "Turns your torso using your head and hand directions")]
    public static void EnableRecRoomRig() => RigRuntime.Enable<RecRoomRig>("Rec Room Rig");

    [MenuDisable("Rec Room Rig")]
    public static void DisableRecRoomRig() => RigRuntime.Disable("Rec Room Rig");

    [MenuButton("Smooth Rig", ButtonType.Toggle, Category = "Rig", Order = 13, runOption = RunOption.Once, Description = "Smooths your avatar and hand movement")]
    public static void EnableSmoothRig() => RigRuntime.Enable<SmoothRig>("Smooth Rig");

    [MenuDisable("Smooth Rig")]
    public static void DisableSmoothRig() => RigRuntime.Disable("Smooth Rig");

    [MenuButton("Spin Bot", ButtonType.Toggle, Category = "Rig", Order = 14, runOption = RunOption.Once, Description = "Rotates your avatar around its vertical axis")]
    public static void EnableSpinBot() => RigRuntime.Enable<SpinBot>("Spin Bot");

    [MenuDisable("Spin Bot")]
    public static void DisableSpinBot() => RigRuntime.Disable("Spin Bot");

    [MenuButton("Spazz Rig", ButtonType.Toggle, Category = "Rig", Order = 22, runOption = RunOption.Once, Controls = "(A)", Description = "Hold A to shake your rig's tracking offsets")]
    public static void EnableSpazzRig() => RigRuntime.Enable<SpazzRig>("Spazz Rig");
    [MenuDisable("Spazz Rig")]
    public static void DisableSpazzRig() => RigRuntime.Disable("Spazz Rig");

    [MenuButton("Spazz Hands", ButtonType.Toggle, Category = "Rig", Order = 23, runOption = RunOption.Once, Controls = "(A)", Description = "Hold A to randomize your rig's hand poses")]
    public static void EnableSpazzHands() => RigRuntime.Enable<SpazzHands>("Spazz Hands");
    [MenuDisable("Spazz Hands")]
    public static void DisableSpazzHands() => RigRuntime.Disable("Spazz Hands");

    [MenuButton("Grab Rig", ButtonType.Toggle, Category = "Rig", Order = 25, runOption = RunOption.Once, Controls = "(RG)", Description = "Hold right grip to move your own rig with your hand")]
    public static void EnableGrabRig() => RigRuntime.Enable<GrabRig>("Grab Rig");
    [MenuDisable("Grab Rig")]
    public static void DisableGrabRig() => RigRuntime.Disable("Grab Rig");

    [MenuButton("Helicopter", ButtonType.Toggle, Category = "Rig", Order = 27, runOption = RunOption.Once, Controls = "(A)", Description = "Hold A to spin and raise your rig with its arms extended")]
    public static void EnableHelicopter() => RigRuntime.Enable<Helicopter>("Helicopter");
    [MenuDisable("Helicopter")]
    public static void DisableHelicopter() => RigRuntime.Disable("Helicopter");

    [MenuButton("T-Pose", ButtonType.Toggle, Category = "Rig", Order = 28, runOption = RunOption.Once, Controls = "(A)", Description = "Hold A to extend your rig's arms sideways")]
    public static void EnableTPose() => RigRuntime.Enable<TPose>("T-Pose");
    [MenuDisable("T-Pose")]
    public static void DisableTPose() => RigRuntime.Disable("T-Pose");

    [MenuButton("Freeze Rig Body", ButtonType.Toggle, Category = "Rig", Order = 29, runOption = RunOption.Once, Description = "Anchor your rig's body while your hands and head rotation follow tracking")]
    public static void EnableFreezeRigBody() => RigRuntime.Enable<FreezeRigBody>("Freeze Rig Body");
    [MenuDisable("Freeze Rig Body")]
    public static void DisableFreezeRigBody() => RigRuntime.Disable("Freeze Rig Body");

    [MenuButton("Freeze Rig Limbs", ButtonType.Toggle, Category = "Rig", Order = 30, runOption = RunOption.Once, Description = "Keep your rig's head and hands stationary while its body follows you")]
    public static void EnableFreezeRigLimbs() => RigRuntime.Enable<FreezeRigLimbs>("Freeze Rig Limbs");
    [MenuDisable("Freeze Rig Limbs")]
    public static void DisableFreezeRigLimbs() => RigRuntime.Disable("Freeze Rig Limbs");
}
