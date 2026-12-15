using GorillaLocomotion;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenith.Core;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;

namespace Zenith.Mods.Movement;

public static class WASDFly
{
    [MenuButton("WASD Fly", ButtonType.Toggle, Category = "Movement", Order = -1, Notify = false,
        Description = "Lets you move around with the standard movement keys.")]
    public static void Mod() // super descriptive name - Lexi
    {
        float movespeed = 0.03f; // I'm so tired of changing all of the values. - Lexi
        VRRig.LocalRig.head.rigTarget.rotation = GTPlayer.Instance.headCollider.transform.rotation;
        if (Keyboard.current.wKey.isPressed) GTPlayer.Instance.transform.position += GTPlayer.Instance.headCollider.transform.forward * movespeed;
        if (Keyboard.current.sKey.isPressed) GTPlayer.Instance.transform.position -= GTPlayer.Instance.headCollider.transform.forward * movespeed;
        if (Keyboard.current.aKey.isPressed) GTPlayer.Instance.transform.position -= GTPlayer.Instance.headCollider.transform.right * movespeed;
        if (Keyboard.current.dKey.isPressed) GTPlayer.Instance.transform.position += GTPlayer.Instance.headCollider.transform.right * movespeed;
        if (Keyboard.current.spaceKey.isPressed)
        {
            GorillaTagger.Instance.rigidbody.linearVelocity = Vector3.zero;
            GTPlayer.Instance.transform.position += GTPlayer.Instance.headCollider.transform.up * movespeed;
        }        
        if (Keyboard.current.ctrlKey.isPressed)
        {
            GorillaTagger.Instance.rigidbody.linearVelocity = Vector3.zero;
            GTPlayer.Instance.transform.position -= GTPlayer.Instance.headCollider.transform.up * movespeed;
        }
        
        if (Mouse.current.rightButton.isPressed)
        {
            Vector2 mouseDelta = Mouse.current.delta.ReadValue() * 0.35f;
            GTPlayer.Instance.turnParent.transform.Rotate(Vector3.up, mouseDelta.x, Space.World);
            GTPlayer.Instance.headCollider.transform.Rotate(Vector3.right, -mouseDelta.y, Space.Self);
        }
    }
}
