// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra

using GorillaLocomotion;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenith.Libraries;
using Zenith.Stuff;

namespace Zenith.Mods.Movement;

public static partial class MovementMods
{
    public static float FlySpeed = 10f;
    public static float ShiftMultiplier = 2.5f;
    public static float MouseSensitivity = 0.15f;

    private static float Pitch;
    private static bool Looking;
    private static CursorLockMode PreviousLock;
    private static bool PreviousVisibility;
    private static bool HasOverriden = false;

    [MenuButton("WASD Fly", ButtonType.Toggle, Category = "Movement", Order = 16, runOption = RunOption.Update)]
    public static void WASD()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        Rigidbody rb = GorillaTagger.Instance.rigidbody;
        if (!Application.isFocused || keyboard == null || !PortTools.Ready || GTPlayer.Instance.headCollider == null || GTPlayer.Instance.turnParent == null)
        {
            StopLooking();
            return;
        }
        
        Transform head = GTPlayer.Instance.headCollider.transform;
        if (mouse != null && mouse.rightButton.isPressed)
        {
            if (!Looking)
            {
                Looking = true;
                PreviousLock = Cursor.lockState;
                PreviousVisibility = Cursor.visible;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            else
            {
                Vector2 delta = mouse.delta.ReadValue();
                Transform pivot = GTPlayer.Instance.turnParent.transform;
                float yaw = delta.x * MouseSensitivity;
                float newPitch = Mathf.Clamp(Pitch - delta.y * MouseSensitivity, -80f, 80f);
                float pitchDelta = newPitch - Pitch;
                pivot.RotateAround(head.position, Vector3.up, yaw);
                pivot.RotateAround(head.position, head.right, pitchDelta);
                Pitch = newPitch;
            }
        }
        else
        {
            StopLooking();
        }
        VRRig.LocalRig.head.rigTarget.transform.rotation = head.rotation;
        Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        Vector3 direction = Vector3.zero;
        if (keyboard.wKey.isPressed) direction += forward;
        if (keyboard.sKey.isPressed) direction -= forward;
        if (keyboard.dKey.isPressed) direction += right;
        if (keyboard.aKey.isPressed) direction -= right;
        if (keyboard.spaceKey.isPressed) direction += Vector3.up;
        if (keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed) direction -= Vector3.up;
        bool shift = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
        float speed = FlySpeed * (shift ? ShiftMultiplier : 1f);
        rb.linearVelocity = Vector3.zero; // I think this is. - Lexi
        if (!HasOverriden) // so apparently this isn't the fix to stop it from making me fly in random directions - Lexi
        {
            GorillaLocomotion.GTPlayer.Instance.SetGravityOverride(GorillaLocomotion.GTPlayer.Instance,
                q => q.AddForce(Vector3.zero, ForceMode.Acceleration));
            HasOverriden = true;
        }

        if (direction.sqrMagnitude > 0f) GTPlayer.Instance.transform.position += direction.normalized * speed * Time.deltaTime;
    }

    [MenuDisable("WASD Fly")]
    public static void WASDDisable()
    {
        StopLooking();
        if (GTPlayer.Instance != null && GTPlayer.Instance.headCollider != null && GTPlayer.Instance.turnParent != null)
        {
            Transform head = GTPlayer.Instance.headCollider.transform;
            GTPlayer.Instance.turnParent.transform.RotateAround(head.position, head.right, -Pitch);
        }

        HasOverriden = false;
        Pitch = 0f;
        if (GorillaTagger.Instance != null && GorillaTagger.Instance.rigidbody != null) GorillaTagger.Instance.rigidbody.linearVelocity = Vector3.zero;
        if (GTPlayer.Instance != null) GTPlayer.Instance.UnsetGravityOverride(GorillaLocomotion.GTPlayer.Instance);
    }

    private static void StopLooking()
    {
        if (!Looking) return;

        Looking = false;
        Cursor.lockState = PreviousLock;
        Cursor.visible = PreviousVisibility;
    }
}
