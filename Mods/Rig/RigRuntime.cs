// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using Zenith.Core.Managers;
using Zenith.Libraries;
using GorillaLocomotion;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using Object = UnityEngine.Object;

namespace Zenith.Mods.Rig;

internal abstract class RigBehaviour
{
    internal bool Enabled { get; private set; }
    internal void Begin() { Enabled = true; Start(); OnEnable(); }
    internal void End() { Enabled = false; OnDisable(); }
    internal void TickUpdate() => Update();
    internal void TickLateUpdate() => LateUpdate();
    protected virtual void Start() { }
    protected virtual void OnEnable() { }
    protected virtual void OnDisable() { }
    protected virtual void Update() { }
    protected virtual void LateUpdate() { }
}

internal sealed class RigRuntime : MonoBehaviour
{
    private static RigRuntime? instance;
    private RigBehaviour? active;
    private string owner = "";
    private Snapshot? snapshot;
    private bool changing;
    private static readonly string[] ExternalPoses = { "Tag Gun", "Tag Self", "Tag All", "Fake Power Off", "Rewind", "Predictions" };

    internal static bool Ready => CreativeTools.Ready && GorillaTagger.Instance.bodyCollider != null &&
        GorillaTagger.Instance.leftHandTransform != null && GorillaTagger.Instance.rightHandTransform != null && VRRig.LocalRig != null &&
        VRRig.LocalRig.head?.rigTarget != null && VRRig.LocalRig.leftHand?.rigTarget != null && VRRig.LocalRig.rightHand?.rigTarget != null;
    internal static bool InVR => XRSettings.isDeviceActive;
    internal static bool SharingGhost => instance?.active?.Enabled == true && instance.owner is "Ghost Monke" or "Invis Monke" && !IsRigEnabled;
    internal static bool IsRigEnabled => VRRig.LocalRig != null && VRRig.LocalRig.enabled;
    internal static Vector3 RigPosition
    {
        get => VRRig.LocalRig.transform.position;
        set => VRRig.LocalRig.transform.position = value;
    }
    internal static Quaternion RigRotation
    {
        get => VRRig.LocalRig.transform.rotation;
        set => VRRig.LocalRig.transform.rotation = value;
    }

    private static RigRuntime Get()
    {
        if (instance != null) return instance;
        Zenith.Core.Main main = Object.FindFirstObjectByType<Zenith.Core.Main>();
        if (main == null) throw new InvalidOperationException("Zenith runtime is unavailable.");
        instance = main.GetComponent<RigRuntime>() ?? main.gameObject.AddComponent<RigRuntime>();
        return instance;
    }

    internal static void Enable<T>(string name) where T : RigBehaviour, new()
    {
        RigRuntime manager = Get();
        manager.changing = true;
        try
        {
            foreach (var button in ButtonManager.Buttons)
                if (button.Category == "Rig" && button.Type == Zenith.Stuff.ButtonType.Toggle &&
                    button.Name != name && button.Name != "Max Quest Score" &&
                    !(IsGhost(name) && IsGhost(button.Name) && !Mods.Settings.ControllerSettings.WandMode)) ButtonManager.SetEnabled(button, false);
            foreach (string other in ExternalPoses) ButtonManager.SetEnabled(other, false);
            if (IsGhost(name) && manager.active is GhostMonke ghost)
            {
                manager.owner = name;
                ghost.Refresh();
                return;
            }
            if (IsGun(name)) PortTools.ClaimPointer(name);
            manager.Stop();
            manager.owner = name;
            manager.active = new T();
            manager.enabled = true;
            manager.BeginWhenReady();
        }
        catch
        {
            manager.Stop();
            throw;
        }
        finally { manager.changing = false; }
    }

    internal static void Disable(string name)
    {
        if (instance?.active is GhostMonke ghost && IsGhost(name))
        {
            string other = name == "Ghost Monke" ? "Invis Monke" : "Ghost Monke";
            if (ButtonManager.GetButton(other)?.Enabled == true)
            {
                instance.owner = other;
                ghost.Refresh();
                return;
            }
        }
        if (instance != null && instance.owner == name) instance.Stop();
    }

    private static bool IsGhost(string name) => name is "Ghost Monke" or "Invis Monke";

    internal static void RefreshWandMode()
    {
        if (!Mods.Settings.ControllerSettings.WandMode || instance?.active is not GhostMonke) return;
        if (ButtonManager.GetButton("Ghost Monke")?.Enabled == true && ButtonManager.GetButton("Invis Monke")?.Enabled == true)
            ButtonManager.SetEnabled(instance.owner == "Invis Monke" ? "Ghost Monke" : "Invis Monke", false);
    }

    private void DisableCurrent()
    {
        bool wasChanging = changing;
        changing = true;
        try
        {
            if (IsGhost(owner))
            {
                ButtonManager.SetEnabled("Ghost Monke", false);
                ButtonManager.SetEnabled("Invis Monke", false);
            }
            else ButtonManager.SetEnabled(owner, false);
        }
        finally { changing = wasChanging; }
    }

    private void Awake()
    {
        if (instance != null && instance != this) { Destroy(this); return; }
        instance = this;
        enabled = false;
        PortTools.Register(Cleanup);
        ButtonManager.OnButtonsChanged += CheckConflicts;
    }

    private static void Cleanup() { if (instance != null) instance.Stop(); }

    private void CheckConflicts()
    {
        if (changing || active == null) return;
        foreach (string name in ExternalPoses)
            if (ButtonManager.GetButton(name)?.Enabled == true) { DisableCurrent(); return; }
        if (!IsGun(owner)) return;
        foreach (string name in PortTools.PointerButtons)
            if (name != owner && ButtonManager.GetButton(name)?.Enabled == true) { ButtonManager.SetEnabled(owner, false); return; }
    }

    private static bool IsGun(string name) => name.EndsWith(" Gun", StringComparison.Ordinal);

    private void BeginWhenReady()
    {
        if (active == null || active.Enabled || !Ready) return;
        snapshot = new Snapshot(VRRig.LocalRig);
        active.Begin();
    }

    private void Update() => RunPhase(false);
    private void LateUpdate() => RunPhase(true);

    private void RunPhase(bool late)
    {
        if (active == null) return;
        try
        {
            bool ready = Ready;
            if (snapshot != null && (!ready || snapshot.Rig != VRRig.LocalRig))
            {
                DisableCurrent();
                return;
            }
            if (!ready) return;
            BeginWhenReady();
            if (late)
            {
                active?.TickLateUpdate();
                GhostHands.Tick(owner == "Ghost Monke" || owner == "Invis Monke", !IsRigEnabled);
            }
            else active?.TickUpdate();
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            DisableCurrent();
        }
    }

    private void Stop()
    {
        GhostHands.Hide();
        RigBehaviour? previous = active;
        active = null;
        enabled = false;
        owner = "";
        var saved = snapshot;
        snapshot = null;
        try { if (previous?.Enabled == true) previous.End(); }
        finally { saved?.Restore(); }
    }

    internal static void ToggleRig(bool enabled)
    {
        var saved = instance?.snapshot;
        if (saved == null || saved.Rig == null || saved.Rig != VRRig.LocalRig) return;
        saved.Rig.enabled = enabled && saved.WasEnabled;
    }
    internal static void RestorePose() => instance?.snapshot?.Restore();
    internal static void ToggleRig(bool enabled, Vector3 position)
    {
        ToggleRig(enabled);
        var rig = instance?.snapshot?.Rig;
        if (rig != null && rig == VRRig.LocalRig) rig.transform.position = position;
    }

    private void OnDestroy()
    {
        ButtonManager.OnButtonsChanged -= CheckConflicts;
        Stop();
        if (instance == this) instance = null;
    }

    private sealed class Snapshot
    {
        internal readonly VRRig Rig;
        internal readonly bool WasEnabled;
        private readonly LocalPose[] poses;

        internal Snapshot(VRRig rig)
        {
            Rig = rig;
            WasEnabled = rig.enabled;
            var player = GTPlayer.Instance;
            poses = new[]
            {
                new LocalPose(rig.transform, player.bodyCollider.transform),
                new LocalPose(rig.head.rigTarget, player.headCollider.transform),
                new LocalPose(rig.leftHand.rigTarget, player.LeftHand.controllerTransform),
                new LocalPose(rig.rightHand.rigTarget, player.RightHand.controllerTransform)
            };
        }

        internal void Restore()
        {
            if (Rig == null) return;
            try
            {
                foreach (var pose in poses) pose.Restore(WasEnabled && Rig == VRRig.LocalRig);
            }
            finally { Rig.enabled = WasEnabled; }
        }
    }

    private readonly struct LocalPose
    {
        private readonly Transform target, tracker;
        private readonly Vector3 offset, position;
        private readonly Quaternion turn, rotation;

        internal LocalPose(Transform value, Transform source)
        {
            target = value;
            tracker = source;
            position = value.localPosition;
            rotation = value.localRotation;
            offset = source.InverseTransformPoint(value.position);
            turn = Quaternion.Inverse(source.rotation) * value.rotation;
        }

        internal void Restore(bool follow)
        {
            if (target == null || target == tracker) return;
            if (follow && tracker != null) target.SetPositionAndRotation(tracker.TransformPoint(offset), tracker.rotation * turn);
            else target.SetLocalPositionAndRotation(position, rotation);
        }
    }
}

internal static class RigExtensions
{
    internal static bool IsLocalRig(this VRRig rig) => rig != null && (rig == VRRig.LocalRig || rig.isLocal);
}

internal sealed class RigInput
{
    private static readonly RigInput instance = new();
    internal static RigInput Instance { get { instance.Refresh(); return instance; } }
    internal readonly RigButton RightPrimary = new(), RightSecondary = new(), LeftPrimary = new(), LeftSecondary = new(), LeftGrip = new(), RightGrip = new();
    internal readonly RigStick LeftJoystick = new(true), RightJoystick = new(false);
    private int frame = -1;
    private void Refresh()
    {
        if (frame == Time.frameCount) return;
        frame = Time.frameCount;
        if (ControllerInputPoller.instance == null)
        {
            RightPrimary.Set(false); RightSecondary.Set(false); LeftPrimary.Set(false); LeftSecondary.Set(false);
            LeftGrip.Set(false); RightGrip.Set(false);
            return;
        }
        RightPrimary.Set(InputLib.RightControllerAButton); RightSecondary.Set(InputLib.RightControllerBButton);
        LeftPrimary.Set(InputLib.LeftControllerXButton); LeftSecondary.Set(InputLib.LeftControllerYButton);
        LeftGrip.Set(InputLib.LeftGrab); RightGrip.Set(InputLib.RightGrab);
    }
}
internal sealed class RigButton
{
    internal bool IsPressed, WasPressed;
    internal void Set(bool current) { WasPressed = current && !IsPressed; IsPressed = current; }
}

internal readonly struct RigStick
{
    private readonly bool left;
    internal RigStick(bool left) => this.left = left;
    internal Vector2 Axis => left ? InputLib.LeftJoyStickAxis : InputLib.RightJoyStickAxis;
}

internal static class RigKeys
{
    private static UnityEngine.InputSystem.Controls.KeyControl? Get(KeyCode key)
    {
        Keyboard? keyboard = Keyboard.current;
        if (keyboard == null) return null;
        return key switch
        {
            KeyCode.UpArrow => keyboard.upArrowKey, KeyCode.DownArrow => keyboard.downArrowKey,
            KeyCode.LeftArrow => keyboard.leftArrowKey, KeyCode.RightArrow => keyboard.rightArrowKey,
            KeyCode.RightControl => keyboard.rightCtrlKey, KeyCode.RightShift => keyboard.rightShiftKey,
            KeyCode.R => keyboard.rKey, _ => null
        };
    }
    internal static bool Held(KeyCode key) => Get(key)?.isPressed == true;
    internal static bool Pressed(KeyCode key) => Get(key)?.wasPressedThisFrame == true;
}
