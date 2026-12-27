// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using GorillaLocomotion;
using UnityEngine;
using Zenith.Libraries;
using Zenith.Stuff;

namespace Zenith.Mods.Movement;

public static partial class PullMod
{
    private enum PullMode { Classic, Smooth, Dynamic, Default, Stable, Elastic, Directional, Curve }
    private enum HandMode { Both, Left, Right }
    private enum ActivationMode { Release, Touch, Hold, Toggle }

    private sealed class PullSettings
    {
        internal bool PullEnabled, OGSlider, ClampVelocity = true;
        internal float PullPower = 0.025f, UpHillPull = 0.020f, LegacyPower = 0.025f;
        internal float Momentum = 0.001f, MaxPull = 0.070f, ExtraPower = 1f, Smoothing = 12f;
        internal float ReleaseWindow = 0.10f, TouchLinger = 0.06f, MaxVelocity = 15f;
        internal int InputIndex;
        internal PullMode Method = PullMode.Classic;
        internal HandMode Hand = HandMode.Both;
        internal ActivationMode Activation = ActivationMode.Release;
    }

    private struct MethodState
    {
        internal Vector3 LastPull;
        internal bool Initialized;
    }

    private struct PreviewState
    {
        internal bool Initialized, LastLeftTouch, LastRightTouch, LastPressed, ToggleActive;
        internal float ReleaseTime, TouchTime;
        internal MethodState Method;
    }

    private static readonly PullSettings settings = new();
    private static PreviewState state;
    private static GTPlayer? lastPlayer;

    [MenuButton("PullMod", ButtonType.Toggle, Category = "Movement", Order = 135, runOption = RunOption.FixedUpdate, Controls = "(Right Grip)", Description = "Astra's PullMod V1.1 movement methods. Configure under Settings / PullMod.")]
    public static void Tick()
    {
        GTPlayer player = GTPlayer.Instance;
        if (!settings.PullEnabled || settings.OGSlider || player == null || GorillaTagger.Instance == null || GorillaTagger.Instance.rigidbody == null || ControllerInputPoller.instance == null)
        {
            Reset();
            return;
        }
        if (lastPlayer != player) state = default;
        lastPlayer = player;
        bool pressed = Pressed(settings.InputIndex);
        if (!Preview(settings, player.IsHandTouching(true), player.IsHandTouching(false), pressed, Time.fixedDeltaTime, ref state)) return;
        Vector3 forward = player.bodyCollider != null ? player.bodyCollider.transform.forward : player.transform.forward;
        player.transform.position += Run(settings, GorillaTagger.Instance.rigidbody.linearVelocity, forward, Time.fixedDeltaTime, ref state.Method);
    }

    [MenuEnable("PullMod")]
    public static void Enable() { settings.PullEnabled = true; Reset(); }

    [MenuDisable("PullMod")]
    public static void Disable() { settings.PullEnabled = false; Reset(); }

    private static void Reset() { state = default; lastPlayer = null; }

    private static bool Pressed(int input) => input switch
    {
        0 => InputLib.RightGrab,
        1 => InputLib.LeftGrab,
        2 => InputLib.RightTrigger,
        3 => InputLib.LeftTrigger,
        4 => InputLib.RightJoystickClick,
        5 => InputLib.LeftJoystickClick,
        6 => InputLib.RightControllerAButton,
        7 => InputLib.RightControllerBButton,
        8 => InputLib.LeftControllerXButton,
        9 => InputLib.LeftControllerYButton,
        10 => InputLib.LeftControllerXButton && InputLib.LeftControllerYButton,
        11 => InputLib.RightControllerAButton && InputLib.RightControllerBButton,
        _ => false
    };

    private static float Range(float value, float min, float max, float fallback) =>
        float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp(value, min, max);

    private static bool Preview(PullSettings settings, bool leftTouch, bool rightTouch, bool pressed, float deltaTime, ref PreviewState state)
    {
        deltaTime = Range(deltaTime, 0f, 1f, 0f);
        if (!settings.PullEnabled)
        {
            state = default;
            return false;
        }
        if (!state.Initialized)
        {
            state.LastLeftTouch = leftTouch;
            state.LastRightTouch = rightTouch;
            state.LastPressed = pressed;
            state.Initialized = true;
        }

        HandMode hand = settings.OGSlider ? HandMode.Both : settings.Hand;
        bool touch = CheckHand(hand, leftTouch, rightTouch);
        bool release = CheckHand(hand, !leftTouch && state.LastLeftTouch, !rightTouch && state.LastRightTouch);
        bool rising = pressed && !state.LastPressed;
        state.ReleaseTime = Mathf.Max(0f, state.ReleaseTime - deltaTime);
        state.TouchTime = Mathf.Max(0f, state.TouchTime - deltaTime);
        if (release) state.ReleaseTime = settings.ReleaseWindow;
        if (touch) state.TouchTime = settings.TouchLinger;

        bool active;
        if (settings.OGSlider || settings.Method == PullMode.Classic)
            active = pressed && release;
        else
        {
            if (settings.Activation == ActivationMode.Toggle && rising) state.ToggleActive = !state.ToggleActive;
            active = settings.Activation switch
            {
                ActivationMode.Release => pressed && state.ReleaseTime > 0f,
                ActivationMode.Touch => pressed && (touch || state.TouchTime > 0f),
                ActivationMode.Hold => pressed,
                ActivationMode.Toggle => state.ToggleActive,
                _ => false
            };
        }
        state.LastLeftTouch = leftTouch;
        state.LastRightTouch = rightTouch;
        state.LastPressed = pressed;
        if (!active) state.Method = default;
        return active;
    }

    private static bool CheckHand(HandMode hand, bool left, bool right)
    {
        return hand switch { HandMode.Left => left, HandMode.Right => right, HandMode.Both => left || right, _ => false };
    }

    private static Vector3 Run(PullSettings settings, Vector3 velocity, Vector3 forward, float deltaTime, ref MethodState state)
    {
        if (settings.OGSlider)
        {
            state = default;
            return LegacyPreview(settings.LegacyPower, velocity);
        }
        if (settings.Method != PullMode.Smooth) state = default;
        return settings.Method switch
        {
            PullMode.Classic => Classic(settings, velocity),
            PullMode.Stable => Stable(settings, velocity),
            PullMode.Default => Stable(settings, velocity),
            PullMode.Dynamic => Dynamic(settings, velocity),
            PullMode.Smooth => Smooth(settings, velocity, deltaTime, ref state),
            PullMode.Elastic => Elastic(settings, velocity),
            PullMode.Directional => Directional(settings, velocity, forward),
            PullMode.Curve => Curve(settings, velocity),
            _ => Vector3.zero
        };
    }

    private static Vector3 Classic(PullSettings settings, Vector3 velocity)
    {
        return AxisPull(velocity, settings.PullPower, settings.UpHillPull);
    }

    private static Vector3 Stable(PullSettings settings, Vector3 velocity)
    {
        velocity = SourceVelocity(settings, velocity);
        return LimitPull(settings, AxisPull(velocity, settings.PullPower, settings.UpHillPull));
    }

    private static Vector3 Dynamic(PullSettings settings, Vector3 velocity)
    {
        velocity = SourceVelocity(settings, velocity);
        float power = Mathf.Clamp(settings.PullPower + velocity.magnitude * settings.Momentum, settings.PullPower, settings.PullPower * 8f);
        float boost = Mathf.Lerp(.85f, 1.5f, NormalizedSpeed(settings, velocity));
        return LimitPull(settings, AxisPull(velocity, power, settings.UpHillPull) * boost);
    }

    private static Vector3 Smooth(PullSettings settings, Vector3 velocity, float deltaTime, ref MethodState state)
    {
        if (deltaTime <= 0f || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime))
            return state.Initialized ? state.LastPull : Vector3.zero;
        if (!state.Initialized)
        {
            state.LastPull = Vector3.zero;
            state.Initialized = true;
        }
        Vector3 target = Stable(settings, velocity);
        float response = 1f - Mathf.Exp(-Mathf.Max(0f, settings.Smoothing) * deltaTime);
        state.LastPull = LimitPull(settings, Vector3.Lerp(state.LastPull, target, response));
        return state.LastPull;
    }

    private static Vector3 Elastic(PullSettings settings, Vector3 velocity)
    {
        velocity = SourceVelocity(settings, velocity);
        float response = Mathf.Sin(NormalizedSpeed(settings, velocity) * Mathf.PI * .5f);
        float power = Mathf.Lerp(settings.PullPower * .25f, settings.PullPower * settings.ExtraPower, response);
        return LimitPull(settings, AxisPull(velocity, power, settings.UpHillPull));
    }

    private static Vector3 Directional(PullSettings settings, Vector3 velocity, Vector3 forward)
    {
        velocity = SourceVelocity(settings, velocity);
        if (forward.sqrMagnitude < .000001f) return Stable(settings, velocity);
        float alignment = Mathf.Clamp01(Vector3.Dot(velocity.normalized, forward.normalized));
        float power = settings.PullPower * Mathf.Lerp(.5f, settings.ExtraPower, alignment);
        return LimitPull(settings, AxisPull(velocity, power, settings.UpHillPull));
    }

    private static Vector3 Curve(PullSettings settings, Vector3 velocity)
    {
        velocity = SourceVelocity(settings, velocity);
        float speed = NormalizedSpeed(settings, velocity);
        float power = Mathf.Lerp(settings.PullPower * .25f, settings.PullPower * settings.ExtraPower, speed * speed);
        return LimitPull(settings, AxisPull(velocity, power, settings.UpHillPull));
    }

    private static Vector3 SourceVelocity(PullSettings settings, Vector3 velocity)
    {
        return settings.ClampVelocity ? Vector3.ClampMagnitude(velocity, Mathf.Max(0f, settings.MaxVelocity)) : velocity;
    }

    private static Vector3 AxisPull(Vector3 velocity, float power, float upHillPower)
    {
        return new Vector3(velocity.x * power, velocity.y * upHillPower, velocity.z * power);
    }

    private static Vector3 LimitPull(PullSettings settings, Vector3 pull)
    {
        return Vector3.ClampMagnitude(pull, Mathf.Max(0f, settings.MaxPull));
    }

    private static float NormalizedSpeed(PullSettings settings, Vector3 velocity)
    {
        return Mathf.Clamp01(velocity.magnitude / Mathf.Max(settings.MaxVelocity, .01f));
    }

    private static Vector3 LegacyPreview(float power, Vector3 velocity)
    {
        return velocity * Range(power, .001f, 5f, .025f);
    }
}
