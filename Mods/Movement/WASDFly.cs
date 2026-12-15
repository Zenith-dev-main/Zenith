using GorillaLocomotion;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenith.Core.Managers;
using Zenith.Stuff;

namespace Zenith.Mods.Movement;

public static class WASDFly
{
    private static bool looking, wasVisible;
    private static CursorLockMode previousLock;

    [MenuButton("WASD Fly", ButtonType.Toggle, Category = "Movement", Order = -1, runOption = RunOption.Update, Notify = false,
        Controls = "(WASD)(RMB)", Description = "Space rises, Ctrl descends, Shift boosts and right mouse turns your head.")]
    public static void Mod()
    {
        Keyboard? keyboard = Keyboard.current;
        GTPlayer player = GTPlayer.Instance;
        if (!Application.isFocused || keyboard == null || player == null || player.headCollider == null ||
            player.turnParent == null || GorillaTagger.Instance == null || GorillaTagger.Instance.rigidbody == null)
        {
            StopLooking();
            return;
        }

        Transform head = player.headCollider.transform;
        bool blocked = Core.Main.IsMenuOpen || SearchManager.Typing || GUIManager.HasVisibleWindows;
        Mouse? mouse = Mouse.current;
        if (!blocked && mouse != null && mouse.rightButton.isPressed)
        {
            if (!looking)
            {
                previousLock = Cursor.lockState;
                wasVisible = Cursor.visible;
                looking = true;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            Vector2 mouseDelta = mouse.delta.ReadValue() * 0.35f;
            player.turnParent.transform.Rotate(Vector3.up, mouseDelta.x, Space.World);
            head.Rotate(Vector3.right, -mouseDelta.y, Space.Self);
        }
        else StopLooking();

        if (VRRig.LocalRig != null && VRRig.LocalRig.head.rigTarget != null) VRRig.LocalRig.head.rigTarget.rotation = head.rotation;
        GorillaTagger.Instance.rigidbody.linearVelocity = Vector3.zero;
        if (blocked) return;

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
        float speed = MovementMods.FlySpeed * (shift ? 2.5f : 1f);
        if (direction.sqrMagnitude > 0f) player.transform.position += direction.normalized * speed * Time.deltaTime;
    }

    [MenuDisable("WASD Fly")]
    public static void StopLooking()
    {
        if (!looking) return;
        looking = false;
        Cursor.lockState = previousLock;
        Cursor.visible = wasVisible;
    }
}
