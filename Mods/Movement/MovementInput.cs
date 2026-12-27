// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Libraries;

namespace Zenith.Mods.Movement;

internal static class MovementInput
{
    internal static bool Left(int input) => input switch
    {
        0 => InputLib.LeftGrab,
        1 => InputLib.LeftTrigger,
        2 => InputLib.LeftJoystickClick,
        5 => InputLib.LeftControllerXButton,
        6 => InputLib.LeftControllerYButton,
        _ => false
    };

    internal static bool Right(int input) => input switch
    {
        0 => InputLib.RightGrab,
        1 => InputLib.RightTrigger,
        2 => InputLib.RightJoystickClick,
        3 => InputLib.RightControllerAButton,
        4 => InputLib.RightControllerBButton,
        _ => false
    };

    internal static bool Both(int input) => input switch
    {
        0 => Left(1) && Right(1),
        1 => Left(0) && Right(0),
        2 => Left(2) && Right(2),
        3 => Left(5) && Right(3),
        4 => Left(6) && Right(4),
        _ => false
    };
}
