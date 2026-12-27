// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Libraries;
using Zenith.Core.Managers;
using Zenith.Stuff;
using GorillaLocomotion;
using UnityEngine;

namespace Zenith.Mods.Movement;

public static partial class MovementMods
{
    private const float HandSpeed = 15f;
    private static bool DashWasHeld;
    private static GameObject? LeftPlatform, RightPlatform;
    private static bool Leftspawn, Rightspawn;
    private static GTPlayer? freezeOwner;
    private static bool oldFreeze;

    [MenuButton("Low Gravity", ButtonType.Toggle, Category = "Movement", Order = 1, runOption = RunOption.FixedUpdate, Description = "Reduce gravity locally")]
    public static void LowGravity()
    {
        if (!PortTools.Ready) return;
        GorillaTagger.Instance.rigidbody.AddForce(Vector3.up * (6.66f * CodeRot.Factor("Rot Low Gravity")), ForceMode.Acceleration);
    }

    [MenuButton("High Gravity", ButtonType.Toggle, Category = "Movement", Order = 2, runOption = RunOption.FixedUpdate, Description = "Increase gravity locally")]
    public static void HighGravity()
    {
        if (!PortTools.Ready) return;
        GorillaTagger.Instance.rigidbody.AddForce(Vector3.down * 7.77f, ForceMode.Acceleration);
    }

    [MenuButton("Zero Gravity", ButtonType.Toggle, Category = "Movement", Order = 3, runOption = RunOption.FixedUpdate, Description = "Counteract default gravity")]
    public static void ZeroGravity()
    {
        if (!PortTools.Ready) return;
        var body = GorillaTagger.Instance.rigidbody;
        if (body.useGravity) body.AddForce(-Physics.gravity, ForceMode.Acceleration);
    }

    [MenuButton("Dash (X)", ButtonType.Toggle, Category = "Movement", Order = 4, runOption = RunOption.FixedUpdate, Description = "Press X to dash in your head's forward direction")]
    public static void Dash()
    {
        if (!PortTools.Ready || GTPlayer.Instance.headCollider == null) { DashWasHeld = false; return; }
        bool pressed = InputLib.LeftControllerXButton;
        if (pressed && !DashWasHeld)
            GorillaTagger.Instance.rigidbody.linearVelocity += GTPlayer.Instance.headCollider.transform.forward.normalized * 12f;
        DashWasHeld = pressed;
    }

    [MenuDisable("Dash (X)")]
    public static void DisableDash() => DashWasHeld = false;

    [MenuButton("Fly (X)", ButtonType.Toggle, Category = "Movement", Order = 5, runOption = RunOption.FixedUpdate, Description = "Hold X to fly forward.")]
    public static void Fly()
    {
        if (!PortTools.Ready || GTPlayer.Instance.headCollider == null) return;
        if (InputLib.LeftControllerXButton)
        {
            GTPlayer.Instance.transform.position += GTPlayer.Instance.headCollider.transform.forward * Time.deltaTime * HandSpeed * CodeRot.Factor("Rot Fly");
            GorillaTagger.Instance.rigidbody.linearVelocity = Vector3.zero;
        }
    }

    [MenuButton("Slingshot Fly (A)", ButtonType.Toggle, Category = "Movement", Order = 6, runOption = RunOption.FixedUpdate, Description = "Hold A to accelerate forward.")]
    public static void UpdateSlingshotFly()
    {
        if (!PortTools.Ready || GTPlayer.Instance.headCollider == null) return;
        if (InputLib.RightControllerAButton)
            GorillaTagger.Instance.rigidbody.linearVelocity += GTPlayer.Instance.headCollider.transform.forward * (50f * Time.fixedDeltaTime);
    }

    [MenuButton("Up And Down", ButtonType.Toggle, Category = "Movement", Order = 7, Controls = "(LT / RT)", runOption = RunOption.FixedUpdate, Description = "Use the triggers to move up or down.")]
    public static void UpdateUpAndDown()
    {
        if (!PortTools.Ready) return;
        Rigidbody rb = GorillaTagger.Instance.rigidbody;
        if (InputLib.LeftTrigger) rb.AddForce(Vector3.up * 50f, ForceMode.Acceleration);
        if (InputLib.RightTrigger) rb.AddForce(Vector3.down * 50f, ForceMode.Acceleration);
    }

    [MenuButton("Iron Man", ButtonType.Toggle, Category = "Movement", Order = 8, Controls = "(LG / RG)", runOption = RunOption.FixedUpdate, Description = "Use either grip to thrust away from your palms.")]
    public static void UpdateIronMan()
    {
        if (!PortTools.Ready) return;
        Rigidbody rb = GorillaTagger.Instance.rigidbody;
        const float speed = 37.5f;

        if (InputLib.LeftGrab && GorillaTagger.Instance.leftHandTransform != null)
            rb.AddForce(-GorillaTagger.Instance.leftHandTransform.right * speed * Time.fixedDeltaTime, ForceMode.VelocityChange);
        if (InputLib.RightGrab && GorillaTagger.Instance.rightHandTransform != null)
            rb.AddForce(GorillaTagger.Instance.rightHandTransform.right * speed * Time.fixedDeltaTime, ForceMode.VelocityChange);
    }

    [MenuButton("Trigger Fly", ButtonType.Toggle, Category = "Movement", Order = 9, Controls = "(LT)")]
    public static void TriggerFly()
    {
        if (!PortTools.Ready || GTPlayer.Instance.headCollider == null) return;
        if (InputLib.LeftTrigger)
        {
            GorillaTagger.Instance.rigidbody.linearVelocity = GTPlayer.Instance.headCollider.transform.forward * HandSpeed;
        }
    }

    [MenuButton("Joystick Fly (LJ)", ButtonType.Toggle, Category = "Movement", Order = 10)]
    public static void JoyFly()
    {
        if (!PortTools.Ready || GTPlayer.Instance.headCollider == null) return;
        Vector2 joy = InputLib.LeftJoyStickAxis;
        if (Mathf.Abs(joy.x) > 0.3 || Mathf.Abs(joy.y) > 0.3)
        {
            Vector3 M = GTPlayer.Instance.headCollider.transform.forward * joy.y + GTPlayer.Instance.headCollider.transform.right * joy.x;
            GorillaTagger.Instance.rigidbody.linearVelocity = M.normalized * HandSpeed;
        }
    }

    [MenuButton("Zero Grav Fly (A)", ButtonType.Toggle, Category = "Movement", Order = 11)]
    public static void ZGFly()
    {
        if (!PortTools.Ready || GTPlayer.Instance.headCollider == null) return;
        if (InputLib.RightControllerAButton)
        {
            GTPlayer.Instance.transform.position += GTPlayer.Instance.headCollider.transform.forward * Time.deltaTime * HandSpeed;
            GorillaTagger.Instance.rigidbody.linearVelocity = Vector3.zero;
            ZeroGravity();
        }
    }

    [MenuButton("BarkFly (JR)(JL)", ButtonType.Toggle, Category = "Movement", Order = 12)]
    public static void BarkFly()
    {
        if (!PortTools.Ready || GTPlayer.Instance.bodyCollider == null) return;
        Vector3 JoyL = InputLib.LeftJoyStickAxis;
        Vector3 JoyR = InputLib.RightJoyStickAxis;

        Vector3 InputDirection = new(JoyL.x, JoyR.y, JoyL.y);
        Vector3 PlayerF = GTPlayer.Instance.bodyCollider.transform.forward.X_Z();
        Vector3 PlayerR = GTPlayer.Instance.bodyCollider.transform.right.X_Z();
        Vector3 Vel = InputDirection.x * PlayerR + InputDirection.y * Vector3.up + InputDirection.z * PlayerF;
        Vel *= HandSpeed;
        GorillaTagger.Instance.rigidbody.linearVelocity = Vector3.Lerp(GorillaTagger.Instance.rigidbody.linearVelocity, Vel, 0.12885f);
        ZeroGravity();
    }

    [MenuButton("Velocity BarkFly (JR)(JL)", ButtonType.Toggle, Category = "Movement", Order = 13)]
    public static void VelBark()
    {
        if (!PortTools.Ready) return;
        Vector3 JoyL = InputLib.LeftJoyStickAxis;
        Vector3 JoyR = InputLib.RightJoyStickAxis;
        if (Mathf.Abs(JoyL.x) > 0.3 || Mathf.Abs(JoyL.y) > 0.3 || Mathf.Abs(JoyR.x) > 0.3 || Mathf.Abs(JoyR.y) > 0.3)
            BarkFly();
    }

    [MenuButton("Hand Fly (B)", ButtonType.Toggle, Category = "Movement", Order = 14)]
    public static void HandFly()
    {
        if (!PortTools.Ready || GTPlayer.Instance.headCollider == null) return;
        if (InputLib.RightControllerBButton && GTPlayer.Instance.RightHand.controllerTransform != null)
        {
            GorillaTagger.Instance.rigidbody.linearVelocity = GTPlayer.Instance.RightHand.controllerTransform.forward * HandSpeed;
        }
    }

    [MenuButton("NoGrav SlingshotFly (B)", ButtonType.Toggle, Category = "Movement", Order = 15)]
    public static void GravSling()
    {
        if (!PortTools.Ready || GTPlayer.Instance.headCollider == null) return;
        if (InputLib.RightControllerBButton)
        {
            ZeroGravity();
            GorillaTagger.Instance.rigidbody.linearVelocity += GTPlayer.Instance.headCollider.transform.forward * (50f * Time.fixedDeltaTime);
        }
    }

    [MenuButton("Platforms", ButtonType.Toggle, Category = "Movement", Order = 18, Controls = "(LG / RG)", runOption = RunOption.FixedUpdate, Description = "Hold either grip to place a platform.")]
    public static void UpdatePlatforms()
    {
        if (!PortTools.Ready) return;
        PortTools.Register(DisablePlatforms);
        bool leftGrip = InputLib.LeftGrab;
        bool rightGrip = InputLib.RightGrab;
        if (leftGrip && LeftPlatform == null) LeftPlatform = CreateLeftPlatform();
        if (rightGrip && RightPlatform == null) RightPlatform = CreateRightPlatfrom();
        if (leftGrip && LeftPlatform != null && !Leftspawn)
        {
            LeftPlatform.transform.localScale = CodeRot.PlatformScale(LeftPlatform.transform.localScale);
            LeftPlatform.transform.position = GTPlayer.Instance.LeftHand.controllerTransform.position;
            LeftPlatform.transform.rotation = GTPlayer.Instance.LeftHand.controllerTransform.rotation;
            Leftspawn = true;
            Physics.SyncTransforms();
        }
        if (rightGrip && RightPlatform != null && !Rightspawn)
        {
            RightPlatform.transform.localScale = CodeRot.PlatformScale(RightPlatform.transform.localScale);
            RightPlatform.transform.position = GTPlayer.Instance.RightHand.controllerTransform.position;
            RightPlatform.transform.rotation = GTPlayer.Instance.RightHand.controllerTransform.rotation;
            Rightspawn = true;
            Physics.SyncTransforms();
        }

        if (!leftGrip && LeftPlatform != null)
        {
            GameObject.Destroy(LeftPlatform);
            LeftPlatform = null;
            Leftspawn = false;
        }
        if (!rightGrip && RightPlatform != null)
        {
            GameObject.Destroy(RightPlatform);
            RightPlatform = null;
            Rightspawn = false;
        }
    }

    [MenuDisable("Platforms")]
    public static void DisablePlatforms()
    {
        if (LeftPlatform != null) GameObject.Destroy(LeftPlatform);
        if (RightPlatform != null) GameObject.Destroy(RightPlatform);
        RightPlatform = null;
        LeftPlatform = null;
        Leftspawn = false;
        Rightspawn = false;
    }

    [MenuEnable("Platforms")]
    public static void EnablePlatfroms()
    {
        PlatformMods.Activate("Platforms");
        LeftPlatform = null;
        RightPlatform = null;
        Leftspawn = false;
        Rightspawn = false;
    }

    [MenuButton("No Tag Freeze", ButtonType.Toggle, Category = "Movement", Order = 20)]
    public static void NTF() => SetFreeze(false);

    [MenuEnable("No Tag Freeze")]
    public static void StartNoTagFreeze() => ButtonManager.SetEnabled("Tag Freeze", false);

    [MenuDisable("No Tag Freeze")]
    public static void StopNoTagFreeze() => RestoreFreeze();

    [MenuButton("Tag Freeze", ButtonType.Toggle, Category = "Movement", Order = 21)]
    public static void ForceTagFreeze() => SetFreeze(true);

    [MenuEnable("Tag Freeze")]
    public static void StartTagFreeze() => ButtonManager.SetEnabled("No Tag Freeze", false);

    [MenuDisable("Tag Freeze")]
    public static void StopTagFreeze() => RestoreFreeze();

    private static void SetFreeze(bool value)
    {
        GTPlayer player = GTPlayer.Instance;
        if (player == null) return;
        if (freezeOwner != player)
        {
            RestoreFreeze();
            freezeOwner = player;
            oldFreeze = player.disableMovement;
            PortTools.Register(RestoreFreeze);
        }
        player.disableMovement = value;
    }

    private static void RestoreFreeze()
    {
        if (freezeOwner != null) freezeOwner.disableMovement = oldFreeze;
        freezeOwner = null;
    }

    internal static GameObject CreateLeftPlatform()
    {
        GameObject platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
        GameObject.Destroy(platform.GetComponent<Rigidbody>());
        GameObject.Destroy(platform.GetComponent<Renderer>());
        platform.transform.localScale = new Vector3(0.25f, 0.3f, 0.25f);
        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
        GameObject.Destroy(visual.GetComponent<Rigidbody>());
        visual.transform.SetParent(platform.transform);
        visual.transform.rotation = Quaternion.identity;
        visual.transform.localScale = new Vector3(0.1f, 1f, 1f);
        Renderer renderer = visual.GetComponent<Renderer>();
        renderer.material.shader = Shader.Find("GorillaTag/UberShader");
        renderer.material.color = GorillaTagger.Instance.offlineVRRig.playerColor;
        visual.transform.localPosition = new Vector3(0.02f, 0f, 0f);
        return platform;
    }

    internal static GameObject CreateRightPlatfrom()
    {
        GameObject platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
        GameObject.Destroy(platform.GetComponent<Rigidbody>());
        GameObject.Destroy(platform.GetComponent<Renderer>());
        platform.transform.localScale = new Vector3(0.25f, 0.3f, 0.25f);
        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
        GameObject.Destroy(visual.GetComponent<Rigidbody>());
        visual.transform.SetParent(platform.transform);
        visual.transform.rotation = Quaternion.identity;
        visual.transform.localScale = new Vector3(0.1f, 1f, 1f);
        Renderer renderer = visual.GetComponent<Renderer>();
        renderer.material.shader = Shader.Find("GorillaTag/UberShader");
        renderer.material.color = GorillaTagger.Instance.offlineVRRig.playerColor;
        visual.transform.localPosition = new Vector3(-0.02f, 0f, 0f);
        return platform;
    }
}
