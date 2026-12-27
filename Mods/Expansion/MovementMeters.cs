// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

#nullable disable
/*
 * Eclipse Menu  Mods/EclipseTools.cs
 * A brand-new mod menu for Gorilla Tag with over 1000+ mods
 *
 * Copyright (C) 2026  HZMGTX
 * https://github.com/HZMGTX/Eclipse-Menu
 *
 * This program is free software: you can redistribute it and/or modify
 * it under the terms of the GNU General Public License as published by
 * the Free Software Foundation, either version 3 of the License, or
 * (at your option) any later version.
 *
 * This program is distributed in the hope that it will be useful,
 * but WITHOUT ANY WARRANTY; without even the implied warranty of
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
 * GNU General Public License for more details.
 *
 * You should have received a copy of the GNU General Public License
 * along with this program.  If not, see <https://www.gnu.org/licenses/>.
 */

using GorillaLocomotion;
using TMPro;
using UnityEngine;
using Zenith.Libraries;
using Zenith.Stuff;
using static Zenith.Mods.Expansion.Beta4ActivityTools;

namespace Zenith.Mods.Expansion;

internal sealed class MovementMeters : BetaFeature
{
    private (Action Tick, Action Stop) meter;
    private static Color Accent => CreativeTools.Theme;
    private static Color Second => Core.Main.PressedColor;
    private static Vector3 BodyPosition => CreativeTools.Position;
    private static Vector3 Feet => BodyPosition + Vector3.down * (0.45f * Scale);
    private static Vector3 LeftHand => GorillaTagger.Instance.leftHandTransform.position;
    private static Vector3 RightHand => GorillaTagger.Instance.rightHandTransform.position;
    private static Color WithAlpha(Color color, float alpha) => new(color.r, color.g, color.b, alpha);

    protected override void Setup()
    {
        meter = Mode switch
        {
            "Hand Speed Meter" => (HandSpeed, DisableHandSpeed),
            "Lap Timer" => (LapTimer, DisableLapTimer),
            "Jump Height Meter" => (JumpHeight, DisableJumpHeight),
            "Air Time Meter" => (AirTime, DisableAirTime),
            "Hand Tap Counter" => (TapCounter, DisableTapCounter),
            "G-Force Meter" => (GForceMeter, DisableGForceMeter),
            "Speed Graph" => (SpeedGraph, DisableSpeedGraph),
            _ => throw new InvalidOperationException(Mode)
        };
        if (Mode == "Lap Timer") EnableLapTimer();
    }

    protected override void Tick() => meter.Tick();
    protected override void Cleanup() => meter.Stop?.Invoke();

    private static LineRenderer MakeRing(string name)
    {
        var ring = MakeLine(name, 0.02f);
        ring.positionCount = 48;
        ring.loop = true;
        return ring;
    }

    private static void PlaceRing(LineRenderer ring, Vector3 centre, Vector3 normal, float radius, float width, Color color)
    {
        CreativeTools.Circle(ring, centre, normal, radius);
        ring.startWidth = ring.endWidth = width;
        ring.startColor = ring.endColor = color;
    }

    private static TextMeshPro handSpeedText;
    private static Vector3 handSpeedLeftFrom, handSpeedRightFrom;
    private static float handSpeedLeft, handSpeedRight, handSpeedBestLeft, handSpeedBestRight, handSpeedNext;
    private static int handSpeedFrame = -2, handSpeedShown = -1, handSpeedBestShown = -1;
    private static bool handSpeedUnlocked;

    private static void HandSpeed()
    {
        if (handSpeedText == null)
        {
            handSpeedText = MakeWristText("Zenith HandSpeed", Color.white);
            handSpeedShown = handSpeedBestShown = -1;
        }

        float scale = Mathf.Max(Scale, 0.01f);
        Vector3 left = (LeftHand - Head.position) / scale;
        Vector3 right = (RightHand - Head.position) / scale;
        float dt = Time.unscaledDeltaTime;

        if (handSpeedFrame == Time.frameCount - 1 && dt > 0f)
        {
            handSpeedLeft = EaseHandSpeed(handSpeedLeft, (left - handSpeedLeftFrom).magnitude / dt, dt);
            handSpeedRight = EaseHandSpeed(handSpeedRight, (right - handSpeedRightFrom).magnitude / dt, dt);
            handSpeedBestLeft = Mathf.Max(handSpeedBestLeft, handSpeedLeft);
            handSpeedBestRight = Mathf.Max(handSpeedBestRight, handSpeedRight);

            if (!handSpeedUnlocked && Mathf.Max(handSpeedBestLeft, handSpeedBestRight) >= 10f)
            {
                handSpeedUnlocked = true;
                Beta4ActivityBridge.Achievement("Speedster");
            }
        }

        handSpeedLeftFrom = left;
        handSpeedRightFrom = right;
        handSpeedFrame = Time.frameCount;

        PlaceOnWrist(handSpeedText, 0.15f, true);
        if (Time.time < handSpeedNext)
            return;
        handSpeedNext = Time.time + 0.1f;
        handSpeedText.color = Color.Lerp(Color.white, Accent, Mathf.Clamp01(Mathf.Max(handSpeedLeft, handSpeedRight) / 8f));

        int shown = Mathf.RoundToInt(handSpeedLeft * 10f) * 1000 + Mathf.RoundToInt(handSpeedRight * 10f);
        int best = Mathf.RoundToInt(handSpeedBestLeft * 10f) * 1000 + Mathf.RoundToInt(handSpeedBestRight * 10f);
        if (shown == handSpeedShown && best == handSpeedBestShown)
            return;
        handSpeedShown = shown;
        handSpeedBestShown = best;

        handSpeedText.text = $"L {handSpeedLeft:0.0}  ·  R {handSpeedRight:0.0} m/s\n<size=55%>best {handSpeedBestLeft:0.0}  ·  {handSpeedBestRight:0.0}</size>";
    }

    private static float EaseHandSpeed(float speed, float reading, float dt) =>
        reading > 20f ? speed : Mathf.Lerp(speed, reading, 1f - Mathf.Exp(-12f * dt));

    private static void DisableHandSpeed()
    {
        DestroyText(ref handSpeedText);
        handSpeedLeft = handSpeedRight = 0f;
    }

    private static bool TouchingSomething() =>
        GTPlayer.Instance.IsGroundedHand || GTPlayer.Instance.IsGroundedButt;

    private static string LapClock(int tenths) =>
        $"{tenths / 600}:{tenths / 10 % 60:00}.{tenths % 10}";

    private const float LapGateRadius = 1.1f;
    private static LineRenderer lapRing, lapGlow;
    private static TextMeshPro lapText;
    private static Vector3 lapCentre, lapFacing;
    private static float lapSize, lapStart, lapFlash = -10f, lapNext;
    private static int lapCount, lapLast, lapBest, lapSide, lapSessionLaps, lapShown = int.MinValue, lapShownCount;
    private static bool lapHeld = true, lapPlaced, lapArmed, lapRunning;

    private static void EnableLapTimer()
    {
        lapHeld = true;
        lapPlaced = lapArmed = lapRunning = false;
        lapCount = 0;
        lapShown = int.MinValue;
    }

    private static void LapTimer()
    {
        float now = Time.unscaledTime;

        if (Pressed(A, ref lapHeld) && !Core.Main.IsMenuOpen)
        {
            lapSize = Scale;
            lapFacing = LookFlat();
            lapCentre = Feet + Vector3.up * (LapGateRadius * lapSize);
            lapPlaced = lapArmed = true;
            lapRunning = false;
            lapSide = -1;
            lapCount = 0;
            LayLapGate();
        }

        if (lapPlaced)
        {
            if (lapRing == null || lapGlow == null)
                LayLapGate();

            CrossLapGate(now);

            float flare = Mathf.Clamp01(1f - (now - lapFlash) / 0.6f);
            lapRing.startColor = lapRing.endColor = Accent;
            lapGlow.startColor = lapGlow.endColor = WithAlpha(Second, 0.25f + 0.55f * flare);
            lapGlow.startWidth = lapGlow.endWidth = (0.14f + 0.1f * flare) * lapSize;
        }

        if (lapText == null)
        {
            lapText = MakeWristText("Zenith LapTimer", Color.white);
            lapShown = int.MinValue;
        }

        PlaceOnWrist(lapText, 0.15f);

        int shown = lapRunning ? Mathf.FloorToInt((now - lapStart) * 10f) : lapPlaced ? -2 : -3;
        if (shown != lapShown || lapCount != lapShownCount)
        {
            lapShown = shown;
            lapShownCount = lapCount;
            lapText.text = shown == -3 ? "Lap Timer\n<size=55%>A to drop a start gate</size>"
                : shown == -2 ? "Ready\n<size=55%>go through the gate to start</size>"
                : lapCount == 0 ? $"{LapClock(shown)}\n<size=55%>lap 1</size>"
                : $"{LapClock(shown)}\n<size=55%>lap {lapCount + 1}  ·  last {LapClock(lapLast)}  ·  best {LapClock(lapBest)}</size>";
        }

        if (Time.time < lapNext)
            return;
        lapNext = Time.time + 0.1f;
        lapText.color = !lapPlaced ? Color.Lerp(Color.white, Second, 0.35f) : now - lapFlash < 1f ? Accent : Color.Lerp(Color.white, Accent, 0.35f);
    }

    private static void LayLapGate()
    {
        if (lapRing == null)
            lapRing = MakeRing("Zenith LapGate");
        if (lapGlow == null)
            lapGlow = MakeRing("Zenith LapGateGlow");

        float radius = LapGateRadius * lapSize;
        PlaceRing(lapRing, lapCentre, lapFacing, radius, 0.04f * lapSize, Accent);
        PlaceRing(lapGlow, lapCentre, lapFacing, radius, 0.14f * lapSize, WithAlpha(Second, 0.25f));
    }

    private static void CrossLapGate(float now)
    {
        Vector3 offset = BodyPosition - lapCentre;
        float along = Vector3.Dot(offset, lapFacing);
        float radius = LapGateRadius * lapSize;

        if (!lapArmed && offset.sqrMagnitude > radius * radius * 6.25f)
            lapArmed = true;

        float edge = 0.15f * lapSize;
        int side = along > edge ? 1 : along < -edge ? -1 : lapSide;
        if (side == lapSide)
            return;
        lapSide = side;

        if (!lapArmed || (offset - lapFacing * along).sqrMagnitude > radius * radius * 1.69f)
            return;

        lapArmed = false;
        lapFlash = now;
        if (lapRunning)
        {
            int lap = Mathf.FloorToInt((now - lapStart) * 10f);
            lapBest = lapCount == 0 ? lap : Mathf.Min(lapBest, lap);
            lapLast = lap;
            lapCount++;

            if (++lapSessionLaps == 10)
                Beta4ActivityBridge.Achievement("Lap Legend");
        }

        lapRunning = true;
        lapStart = now;
    }

    private static void DisableLapTimer()
    {
        DestroyLine(ref lapRing);
        DestroyLine(ref lapGlow);
        DestroyText(ref lapText);
        lapPlaced = lapRunning = false;
    }

    private const float JumpHeightLeast = 0.25f;
    private static TextMeshPro jumpHeightText;
    private static float jumpHeightFrom, jumpHeightPeak, jumpHeightLast = -1f, jumpHeightBest, jumpHeightNext;
    private static int jumpHeightFrame = -2, jumpHeightShown = int.MinValue, jumpHeightBestShown;
    private static bool jumpHeightReady, jumpHeightUp;

    private static void JumpHeight()
    {
        float height = BodyPosition.y;
        bool fresh = jumpHeightFrame != Time.frameCount - 1;
        jumpHeightFrame = Time.frameCount;

        if (TouchingSomething())
        {
            jumpHeightFrom = height;
            jumpHeightPeak = 0f;
            jumpHeightReady = true;
            jumpHeightUp = false;
        }
        else if (fresh)
        {
            jumpHeightReady = jumpHeightUp = false;
        }
        else if (jumpHeightReady)
        {
            jumpHeightPeak = Mathf.Max(jumpHeightPeak, height - jumpHeightFrom);
            if (jumpHeightPeak >= JumpHeightLeast * Scale)
            {
                jumpHeightUp = true;
                jumpHeightLast = jumpHeightPeak;
                jumpHeightBest = Mathf.Max(jumpHeightBest, jumpHeightPeak);
            }
        }

        if (jumpHeightText == null)
        {
            jumpHeightText = MakeWristText("Zenith JumpHeight", Color.white);
            jumpHeightShown = int.MinValue;
        }

        PlaceOnWrist(jumpHeightText, 0.27f);
        if (Time.time < jumpHeightNext)
            return;
        jumpHeightNext = Time.time + 0.1f;
        jumpHeightText.color = jumpHeightLast < 0f ? Color.Lerp(Color.white, Second, 0.35f) : jumpHeightUp ? Accent : Color.Lerp(Color.white, Accent, 0.25f);

        int last = Mathf.RoundToInt(jumpHeightLast * 10f);
        int shown = jumpHeightLast < 0f ? -1 : last * 2 + (jumpHeightUp ? 1 : 0);
        int best = Mathf.RoundToInt(jumpHeightBest * 10f);
        if (shown == jumpHeightShown && best == jumpHeightBestShown)
            return;
        jumpHeightShown = shown;
        jumpHeightBestShown = best;

        jumpHeightText.text = shown < 0 ? "Jump Height\n<size=55%>jump to measure</size>"
            : $"{last / 10f:0.0} m\n<size=55%>{(jumpHeightUp ? "this jump" : "last jump")}  ·  best {best / 10f:0.0} m</size>";
    }

    private static void DisableJumpHeight()
    {
        DestroyText(ref jumpHeightText);
        jumpHeightReady = jumpHeightUp = false;
    }

    private const float AirTimeLeast = 0.2f;
    private static TextMeshPro airTimeText;
    private static float airTimeStart, airTimeLast = -1f, airTimeLongest, airTimeNext;
    private static int airTimeFrame = -2, airTimeShown = int.MinValue, airTimeLongestShown;
    private static bool airTimeReady, airTimeUp;

    private static void AirTime()
    {
        float now = Time.unscaledTime;
        bool fresh = airTimeFrame != Time.frameCount - 1;
        airTimeFrame = Time.frameCount;

        if (TouchingSomething())
        {
            airTimeReady = true;
            airTimeUp = false;
        }
        else if (fresh)
        {
            airTimeReady = airTimeUp = false;
        }
        else if (airTimeReady && !airTimeUp)
        {
            airTimeUp = true;
            airTimeStart = now;
        }

        float flight = airTimeUp ? now - airTimeStart : 0f;
        bool counting = flight >= AirTimeLeast;
        if (counting)
        {
            airTimeLast = flight;
            airTimeLongest = Mathf.Max(airTimeLongest, flight);
        }

        if (airTimeText == null)
        {
            airTimeText = MakeWristText("Zenith AirTime", Color.white);
            airTimeShown = int.MinValue;
        }

        PlaceOnWrist(airTimeText, 0.39f);
        if (Time.time < airTimeNext)
            return;
        airTimeNext = Time.time + 0.1f;
        airTimeText.color = airTimeLast < 0f ? Color.Lerp(Color.white, Second, 0.35f) : counting ? Accent : Color.Lerp(Color.white, Accent, 0.25f);

        int last = Mathf.FloorToInt(airTimeLast * 10f);
        int shown = airTimeLast < 0f ? -1 : last * 2 + (counting ? 1 : 0);
        int longest = Mathf.FloorToInt(airTimeLongest * 10f);
        if (shown == airTimeShown && longest == airTimeLongestShown)
            return;
        airTimeShown = shown;
        airTimeLongestShown = longest;

        airTimeText.text = shown < 0 ? "Air Time\n<size=55%>jump to start</size>"
            : $"{last / 10f:0.0} s\n<size=55%>{(counting ? "in the air" : "last time up")}  ·  longest {longest / 10f:0.0} s</size>";
    }

    private static void DisableAirTime()
    {
        DestroyText(ref airTimeText);
        airTimeReady = airTimeUp = false;
    }

    private const int TapClearFrames = 5;
    private const float TapCooldown = 0.15f;
    private static readonly int[] tapCounterSeconds = new int[60];
    private static TextMeshPro tapCounterText;
    private static float tapCounterLeftAt = -10f, tapCounterRightAt = -10f, tapCounterNext;
    private static int tapCounterTotal, tapCounterSecond = -1, tapCounterFrame = -2, tapCounterLeftOff, tapCounterRightOff;
    private static int tapCounterShown = int.MinValue, tapCounterRateShown;

    private static void TapCounter()
    {
        float now = Time.unscaledTime;
        int second = Mathf.FloorToInt(now);
        int seconds = tapCounterSeconds.Length;

        if (tapCounterSecond < 0 || second - tapCounterSecond >= seconds)
            System.Array.Clear(tapCounterSeconds, 0, seconds);
        else
            for (int past = tapCounterSecond + 1; past <= second; past++)
                tapCounterSeconds[past % seconds] = 0;
        tapCounterSecond = second;

        bool fresh = tapCounterFrame != Time.frameCount - 1;
        tapCounterFrame = Time.frameCount;
        if (fresh || GTPlayer.Instance.inOverlay)
            tapCounterLeftOff = tapCounterRightOff = 0;
        else
        {
            CountTap(GTPlayer.Instance.IsHandTouching(true), ref tapCounterLeftOff, ref tapCounterLeftAt, now);
            CountTap(GTPlayer.Instance.IsHandTouching(false), ref tapCounterRightOff, ref tapCounterRightAt, now);
        }

        if (tapCounterText == null)
        {
            tapCounterText = MakeWristText("Zenith TapCounter", Color.white);
            tapCounterShown = int.MinValue;
        }

        PlaceOnWrist(tapCounterText, 0.27f, true);
        if (Time.time < tapCounterNext)
            return;
        tapCounterNext = Time.time + 0.1f;

        int rate = 0;
        for (int i = 0; i < seconds; i++)
            rate += tapCounterSeconds[i];

        tapCounterText.color = Color.Lerp(Color.white, Accent, Mathf.Clamp01(rate / 120f));
        if (tapCounterTotal == tapCounterShown && rate == tapCounterRateShown)
            return;
        tapCounterShown = tapCounterTotal;
        tapCounterRateShown = rate;

        tapCounterText.text = $"{tapCounterTotal} {(tapCounterTotal == 1 ? "tap" : "taps")}\n<size=55%>{rate} in the last minute</size>";
    }

    private static void CountTap(bool touching, ref int framesOff, ref float lastTap, float now)
    {
        if (!touching)
        {
            framesOff++;
            return;
        }

        if (framesOff >= TapClearFrames && now - lastTap >= TapCooldown)
        {
            lastTap = now;
            tapCounterTotal++;
            tapCounterSeconds[tapCounterSecond % tapCounterSeconds.Length]++;
        }

        framesOff = 0;
    }

    private static void DisableTapCounter() => DestroyText(ref tapCounterText);


    private const float GForceUnit = 9.81f;
    private const float GForceJump = 30f;
    private static TextMeshPro gForceText;
    private static Vector3 gForceFrom, gForceFelt;
    private static float gForce = 1f, gForceBest, gForceNext;
    private static int gForceFrame = -2, gForceShown = int.MinValue, gForceBestShown;

    private static void GForceMeter()
    {
        GTPlayer player = GTPlayer.Instance;
        if (player == null)
            return;

        Vector3 velocity = player.AveragedVelocity / Mathf.Max(Scale, 0.01f);
        float dt = Time.deltaTime;

        if (gForceFrame != Time.frameCount - 1)
        {
            gForceFelt = -Physics.gravity;
        }
        else if (dt > 0f && (velocity - gForceFrom).sqrMagnitude < GForceJump * GForceJump)
        {
            Vector3 felt = (velocity - gForceFrom) / dt - Physics.gravity;
            gForceFelt = Vector3.Lerp(gForceFelt, felt, 1f - Mathf.Exp(-6f * dt));
        }

        gForceFrom = velocity;
        gForceFrame = Time.frameCount;
        gForce = gForceFelt.magnitude / GForceUnit;
        gForceBest = Mathf.Max(gForceBest, gForce);

        if (gForceText == null)
        {
            gForceText = MakeWristText("Zenith GForceMeter", Color.white);
            gForceShown = int.MinValue;
        }

        PlaceOnWrist(gForceText, 0.51f);
        if (Time.time < gForceNext)
            return;
        gForceNext = Time.time + 0.1f;
        gForceText.color = gForce < 0.5f ? Color.Lerp(Color.white, Second, 0.5f) : Color.Lerp(Color.white, Accent, Mathf.Clamp01((gForce - 1f) / 3f));

        int shown = Mathf.RoundToInt(gForce * 10f);
        int best = Mathf.RoundToInt(gForceBest * 10f);
        if (shown == gForceShown && best == gForceBestShown)
            return;
        gForceShown = shown;
        gForceBestShown = best;

        gForceText.text = $"{shown / 10f:0.0} g\n<size=55%>{(shown < 3 ? "weightless  ·  " : "")}highest {best / 10f:0.0} g</size>";
    }

    private static void DisableGForceMeter()
    {
        DestroyText(ref gForceText);
        gForce = 1f;
        gForceFrame = -2;
    }

    private const int SpeedGraphLength = 60;
    private const float SpeedGraphSeconds = 10f, SpeedGraphWidth = 0.22f, SpeedGraphHeight = 0.07f;
    private static readonly float[] speedGraphSpeeds = new float[SpeedGraphLength];
    private static readonly Vector3[] speedGraphPoints = new Vector3[SpeedGraphLength];
    private static LineRenderer speedGraphLine;
    private static TextMeshPro speedGraphText;
    private static float speedGraphSum, speedGraphSpeed, speedGraphPeak, speedGraphRange = 1f, speedGraphSampleAt, speedGraphNext;
    private static int speedGraphHead, speedGraphCount, speedGraphFrame = -2, speedGraphShown = int.MinValue, speedGraphPeakShown;

    private static void SpeedGraph()
    {
        GTPlayer player = GTPlayer.Instance;
        if (player == null)
            return;

        float now = Time.unscaledTime;
        float dt = Time.unscaledDeltaTime;
        float every = SpeedGraphSeconds / SpeedGraphLength;

        float speed = player.AveragedVelocity.magnitude;
        bool fresh = speedGraphFrame != Time.frameCount - 1;
        speedGraphFrame = Time.frameCount;
        speedGraphSpeed = fresh ? speed : Mathf.Lerp(speedGraphSpeed, speed, 1f - Mathf.Exp(-10f * dt));
        if (fresh)
        {
            speedGraphSum = 0f;
            speedGraphCount = 0;
            speedGraphSampleAt = now + every;
        }

        speedGraphSum += speed;
        speedGraphCount++;
        if (now >= speedGraphSampleAt)
        {
            speedGraphSpeeds[speedGraphHead] = speedGraphSum / speedGraphCount;
            speedGraphHead = (speedGraphHead + 1) % SpeedGraphLength;
            speedGraphSum = 0f;
            speedGraphCount = 0;
            speedGraphSampleAt += every;
            if (speedGraphSampleAt < now)
                speedGraphSampleAt = now + every;

            speedGraphPeak = 0f;
            for (int i = 0; i < SpeedGraphLength; i++)
                speedGraphPeak = Mathf.Max(speedGraphPeak, speedGraphSpeeds[i]);
        }

        float range = Mathf.Max(speedGraphPeak, 1f);
        speedGraphRange = range >= speedGraphRange ? range : Mathf.Lerp(speedGraphRange, range, 1f - Mathf.Exp(-1.5f * dt));

        if (speedGraphLine == null)
        {
            speedGraphLine = MakeLine("Zenith SpeedGraph", 0.005f);
            speedGraphLine.positionCount = SpeedGraphLength;
        }

        float scale = Scale;
        Vector3 origin = RightHand + Vector3.up * (0.37f * scale);
        Vector3 toHead = Head.position - origin;
        toHead.y = 0f;
        Vector3 facing = toHead.sqrMagnitude < 0.0001f ? Vector3.forward : toHead.normalized;

        Vector3 across = Vector3.Cross(facing, Vector3.up);
        for (int i = 0; i < SpeedGraphLength; i++)
        {
            float height = Mathf.Min(speedGraphSpeeds[(speedGraphHead + i) % SpeedGraphLength] / speedGraphRange, 1f);
            speedGraphPoints[i] = origin
                + across * ((i / (float)(SpeedGraphLength - 1) - 0.5f) * SpeedGraphWidth * scale)
                + Vector3.up * (height * SpeedGraphHeight * scale);
        }

        speedGraphLine.SetPositions(speedGraphPoints);
        speedGraphLine.startWidth = speedGraphLine.endWidth = 0.005f * scale;
        speedGraphLine.startColor = WithAlpha(Second, 0.4f);
        speedGraphLine.endColor = Accent;

        if (speedGraphText == null)
        {
            speedGraphText = MakeWristText("Zenith SpeedGraphText", Color.white);
            speedGraphShown = int.MinValue;
        }

        PlaceOnWrist(speedGraphText, 0.50f, true);
        if (Time.time < speedGraphNext)
            return;
        speedGraphNext = Time.time + 0.1f;
        speedGraphText.color = Color.Lerp(Color.white, Accent, Mathf.Clamp01(speedGraphSpeed / 12f));

        int shown = Mathf.RoundToInt(speedGraphSpeed * 10f);
        int peak = Mathf.RoundToInt(speedGraphPeak * 10f);
        if (shown == speedGraphShown && peak == speedGraphPeakShown)
            return;
        speedGraphShown = shown;
        speedGraphPeakShown = peak;

        speedGraphText.text = $"{shown / 10f:0.0} m/s\n<size=55%>top {peak / 10f:0.0} in the last 10 s</size>";
    }

    private static void DisableSpeedGraph()
    {
        DestroyLine(ref speedGraphLine);
        DestroyText(ref speedGraphText);
        System.Array.Clear(speedGraphSpeeds, 0, SpeedGraphLength);
        speedGraphHead = speedGraphCount = 0;
        speedGraphSum = speedGraphSpeed = speedGraphPeak = 0f;
        speedGraphRange = 1f;
        speedGraphFrame = -2;
    }

    [MenuButton("Hand Speed Meter", ButtonType.Toggle, Category = "Movement", Order = 3030, runOption = RunOption.Once, Description = "How fast each of your hands is swinging, and your best this session, in metres a second on your right wrist. Local only.")]
    public static void StartHandSpeed() => Enable<MovementMeters>("Hand Speed Meter");
    [MenuDisable("Hand Speed Meter")]
    public static void StopHandSpeed() => Disable("Hand Speed Meter");

    [MenuButton("Lap Timer", ButtonType.Toggle, Category = "Movement", Order = 3035, Controls = "(A / Space)", runOption = RunOption.Once, Description = "A drops a glowing start gate where you stand; going through it starts the clock and every time after records a lap, on your left wrist. Local only.")]
    public static void StartLapTimer() => Enable<MovementMeters>("Lap Timer");
    [MenuDisable("Lap Timer")]
    public static void StopLapTimer() => Disable("Lap Timer");

    [MenuButton("Jump Height Meter", ButtonType.Toggle, Category = "Movement", Order = 3036, runOption = RunOption.Once, Description = "How high your current jump has taken you above where you left the ground, and your best this session, on your left wrist. Local only.")]
    public static void StartJumpHeight() => Enable<MovementMeters>("Jump Height Meter");
    [MenuDisable("Jump Height Meter")]
    public static void StopJumpHeight() => Disable("Jump Height Meter");

    [MenuButton("Air Time Meter", ButtonType.Toggle, Category = "Movement", Order = 3037, runOption = RunOption.Once, Description = "How long you have been in the air, and your longest time up this session, on your left wrist. Local only.")]
    public static void StartAirTime() => Enable<MovementMeters>("Air Time Meter");
    [MenuDisable("Air Time Meter")]
    public static void StopAirTime() => Disable("Air Time Meter");

    [MenuButton("Hand Tap Counter", ButtonType.Toggle, Category = "Movement", Order = 3038, runOption = RunOption.Once, Description = "How many times your hands have tapped a surface this session, and how many in the last minute, on your right wrist. Local only.")]
    public static void StartTapCounter() => Enable<MovementMeters>("Hand Tap Counter");
    [MenuDisable("Hand Tap Counter")]
    public static void StopTapCounter() => Disable("Hand Tap Counter");

    [MenuButton("G-Force Meter", ButtonType.Toggle, Category = "Movement", Order = 3039, runOption = RunOption.Once, Description = "The g-force you are feeling right now, and the highest this session, on your left wrist. Local only.")]
    public static void StartGForceMeter() => Enable<MovementMeters>("G-Force Meter");
    [MenuDisable("G-Force Meter")]
    public static void StopGForceMeter() => Disable("G-Force Meter");

    [MenuButton("Speed Graph", ButtonType.Toggle, Category = "Movement", Order = 3040, runOption = RunOption.Once, Description = "A small live graph above your right wrist of how fast you have been going over the last ten seconds. Local only.")]
    public static void StartSpeedGraph() => Enable<MovementMeters>("Speed Graph");
    [MenuDisable("Speed Graph")]
    public static void StopSpeedGraph() => Disable("Speed Graph");
}
