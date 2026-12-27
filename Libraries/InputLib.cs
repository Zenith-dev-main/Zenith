// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using UnityEngine.XR;

namespace Zenith.Libraries;

internal class InputLib
{
    public static bool RightGrab => ControllerInputPoller.instance != null && ControllerInputPoller.instance.rightControllerGripFloat > 0.5f;
    public static bool LeftGrab => ControllerInputPoller.instance != null && ControllerInputPoller.instance.leftControllerGripFloat > 0.5f;
    public static bool RightTrigger => ControllerInputPoller.instance != null && ControllerInputPoller.instance.rightControllerTriggerButton;
    public static bool LeftTrigger => ControllerInputPoller.instance != null && ControllerInputPoller.instance.leftControllerTriggerButton;

    public static bool RightControllerAButton => ControllerInputPoller.instance != null && ControllerInputPoller.instance.rightControllerPrimaryButton;
    public static bool RightControllerBButton => ControllerInputPoller.instance != null && ControllerInputPoller.instance.rightControllerSecondaryButton;
    public static bool LeftControllerYButton => ControllerInputPoller.instance != null && ControllerInputPoller.instance.leftControllerSecondaryButton;
    public static bool LeftControllerXButton => ControllerInputPoller.instance != null && ControllerInputPoller.instance.leftControllerPrimaryButton;

    public static bool RightJoystickClick => StickPressed(false);
    public static bool LeftJoystickClick => StickPressed(true);
    public static Vector2 RightJoyStickAxis => StickAxis(false);
    public static Vector2 LeftJoyStickAxis => StickAxis(true);

    private static Vector2 StickAxis(bool left)
    {
        var poller = ControllerInputPoller.instance;
        if (poller == null || !(left ? poller.leftControllerIsValid : poller.rightControllerIsValid)) return Vector2.zero;
        return left ? poller.leftControllerPrimary2DAxis : poller.rightControllerPrimary2DAxis;
    }

    private static bool StickPressed(bool left)
    {
        var poller = ControllerInputPoller.instance;
        if (poller == null) return false;
        var device = left ? poller.leftControllerDevice : poller.rightControllerDevice;
        return device.isValid && device.TryGetFeatureValue(CommonUsages.primary2DAxisClick, out bool pressed) && pressed;
    }
}
