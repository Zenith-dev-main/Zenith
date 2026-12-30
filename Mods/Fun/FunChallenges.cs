// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using Zenith.Libraries;
using Zenith.Stuff;

namespace Zenith.Mods.Fun;

internal sealed class FunChallenges : BetaFeature
{
    private readonly GameObject[] pieces = new GameObject[32];
    private readonly float[] born = new float[32];
    private readonly int[] pattern = new int[4];
    private TextMesh? label;
    private AudioSource? audio;
    private AudioClip? note;
    private Rigidbody? ball;
    private Vector3 center, lastHand, lastStep;
    private bool grab, touching;
    private int count, score, next, sequence;
    private float heldSince;

    [MenuButton("Hand Tap Sequencer", ButtonType.Toggle, Category = "Fun", Order = 730, runOption = RunOption.Once, Description = "Tap four local pads with either hand in the shown order.")]
    public static void Taps() => Enable<FunChallenges>("Hand Tap Sequencer");
    [MenuDisable("Hand Tap Sequencer")]
    public static void StopTaps() => Disable("Hand Tap Sequencer");
    [MenuButton("Floating Target Toss", ButtonType.Toggle, Category = "Fun", Order = 731, runOption = RunOption.Once, Controls = "(RG/RMB)", Description = "Grab and toss a local ball through a floating target.")]
    public static void Toss() => Enable<FunChallenges>("Floating Target Toss");
    [MenuDisable("Floating Target Toss")]
    public static void StopToss() => Disable("Floating Target Toss");
    [MenuButton("Mirror Pose Challenge", ButtonType.Toggle, Category = "Fun", Order = 732, runOption = RunOption.Once, Description = "Match the two shown hand positions to score.")]
    public static void Mirror() => Enable<FunChallenges>("Mirror Pose Challenge");
    [MenuDisable("Mirror Pose Challenge")]
    public static void StopMirror() => Disable("Mirror Pose Challenge");
    [MenuButton("Firefly Catch", ButtonType.Toggle, Category = "Fun", Order = 733, runOption = RunOption.Once, Description = "Catch local moving fireflies with either hand.")]
    public static void Fireflies() => Enable<FunChallenges>("Firefly Catch");
    [MenuDisable("Firefly Catch")]
    public static void StopFireflies() => Disable("Firefly Catch");
    [MenuButton("Confetti Trail Painter", ButtonType.Toggle, Category = "Fun", Order = 734, runOption = RunOption.Once, Description = "Leave a short bounded local confetti trail while moving.")]
    public static void Trail() => Enable<FunChallenges>("Confetti Trail Painter");
    [MenuDisable("Confetti Trail Painter")]
    public static void StopTrail() => Disable("Confetti Trail Painter");
    [MenuButton("Orbit Target Course", ButtonType.Toggle, Category = "Fun", Order = 735, runOption = RunOption.Once, Description = "Touch four orbiting targets in order with either hand.")]
    public static void Course() => Enable<FunChallenges>("Orbit Target Course");
    [MenuDisable("Orbit Target Course")]
    public static void StopCourse() => Disable("Orbit Target Course");

    protected override void Setup()
    {
        center = CreativeTools.Head.position + Forward * 0.85f;
        lastHand = CreativeTools.Right.position; lastStep = CreativeTools.Position;
        label = Label(Mode + " | Score: 0", center + Vector3.up * 0.65f, 0.025f);
        count = Mode == "Firefly Catch" ? 8 : Mode == "Confetti Trail Painter" ? pieces.Length : Mode == "Floating Target Toss" ? 1 : Mode == "Mirror Pose Challenge" ? 2 : 4;
        for (int i = 0; i < count; i++)
        {
            PrimitiveType type = Mode == "Confetti Trail Painter" ? PrimitiveType.Cube : PrimitiveType.Sphere;
            pieces[i] = Shape(Mode, type, center, Vector3.one * (Mode == "Firefly Catch" ? 0.07f : 0.13f));
            if (Mode == "Confetti Trail Painter") pieces[i].SetActive(false);
            else if (Mode == "Firefly Catch") CreativeTools.Paint(pieces[i].GetComponent<Renderer>(), new Color(0.9f, 1f, 0.25f));
        }
        if (Mode == "Floating Target Toss")
        {
            GameObject obj = Shape("Toss Ball", PrimitiveType.Sphere, CreativeTools.Right.position, Vector3.one * 0.16f, true, true);
            ball = obj.GetComponent<Rigidbody>(); ball.mass = 0.2f;
        }
        if (Mode == "Hand Tap Sequencer")
        {
            for (int i = 0; i < pattern.Length; i++) pattern[i] = UnityEngine.Random.Range(0, 4);
            audio = gameObject.AddComponent<AudioSource>(); audio.playOnAwake = false; audio.spatialBlend = 1f; audio.volume = 0.4f;
            audio.transform.position = center;
            const int samples = 2205;
            var data = new float[samples];
            for (int i = 0; i < samples; i++) data[i] = Mathf.Sin(i * Mathf.PI * 2f * 440f / 22050f) * (1f - i / (float)samples) * 0.3f;
            note = AudioClip.Create("Zenith Tap", samples, 1, 22050, false); note.SetData(data, 0); audio.clip = note;
        }
    }

    protected override void Tick()
    {
        float now = Time.unscaledTime;
        if (Mode == "Confetti Trail Painter") { Confetti(now); return; }
        if (Mode == "Floating Target Toss") { TossBall(now); return; }
        if (Mode == "Mirror Pose Challenge") { MatchPose(now); return; }
        if (Mode == "Firefly Catch") { Catch(now); return; }
        bool pads = Mode is "Hand Tap Sequencer" or "Orbit Target Course";
        if (!pads) return;
        bool anyTouch = false;
        for (int i = 0; i < 4; i++)
        {
            float angle = now * 0.9f + i * Mathf.PI * 0.5f;
            Vector3 position = Mode == "Orbit Target Course"
                ? center + new Vector3(Mathf.Cos(angle) * 0.35f, Mathf.Sin(angle * 1.3f) * 0.15f, Mathf.Sin(angle) * 0.2f)
                : center + new Vector3((i - 1.5f) * 0.24f, 0f, 0f);
            pieces[i].transform.position = position;
            bool active = i == (Mode == "Hand Tap Sequencer" ? pattern[next] : next);
            CreativeTools.Paint(pieces[i].GetComponent<Renderer>(), active ? Color.yellow : CreativeTools.Theme);
            bool near = NearHand(position, 0.14f);
            anyTouch |= near;
            if (!active || touching || now < nextAction || !near) continue;
            nextAction = now + 0.28f;
            touching = true;
            next++;
            audio?.Play();
            if (next >= 4) { next = 0; score++; if (Mode == "Hand Tap Sequencer") for (int j = 0; j < pattern.Length; j++) pattern[j] = UnityEngine.Random.Range(0, 4); }
            UpdateLabel();
            break;
        }
        if (!anyTouch) touching = false;
    }

    private bool NearHand(Vector3 position, float radius) =>
        (CreativeTools.Left.position - position).sqrMagnitude < radius * radius || (CreativeTools.Right.position - position).sqrMagnitude < radius * radius;

    private void TossBall(float now)
    {
        if (ball == null) return;
        Vector3 target = center + Vector3.up * (Mathf.Sin(now) * 0.1f);
        pieces[0].transform.position = target;
        bool grip = RG;
        if (grip && !grab && (ball.position - CreativeTools.Right.position).sqrMagnitude < 0.4f) { grab = true; ball.isKinematic = true; }
        if (grab)
        {
            if (grip) ball.position = CreativeTools.Right.position;
            else
            {
                ball.isKinematic = false;
                ball.linearVelocity = Vector3.ClampMagnitude((CreativeTools.Right.position - lastHand) / Mathf.Max(Time.unscaledDeltaTime, 0.01f), 10f);
                grab = false;
            }
        }
        lastHand = CreativeTools.Right.position;
        if (now >= nextAction && (ball.position - target).sqrMagnitude < 0.12f) { nextAction = now + 0.5f; score++; UpdateLabel(); ball.linearVelocity = Vector3.zero; ball.position = CreativeTools.Right.position + Vector3.up * 0.15f; }
    }

    private void MatchPose(float now)
    {
        Vector3 left = center + new Vector3(-0.3f, Mathf.Sin(score * 2f) * 0.15f, 0f);
        Vector3 right = center + new Vector3(0.3f, Mathf.Cos(score * 2f) * 0.15f, 0f);
        pieces[0].transform.position = left; pieces[1].transform.position = right;
        if ((CreativeTools.Left.position - left).sqrMagnitude < 0.04f && (CreativeTools.Right.position - right).sqrMagnitude < 0.04f)
        {
            if (heldSince == 0f) heldSince = now;
            if (now - heldSince > 0.3f && now >= nextAction) { score++; nextAction = now + 0.6f; heldSince = 0f; UpdateLabel(); }
        }
        else heldSince = 0f;
    }

    private void Catch(float now)
    {
        for (int i = 0; i < count; i++)
        {
            float phase = now * (0.8f + i * 0.04f) + i * 0.9f;
            Vector3 point = center + new Vector3(Mathf.Cos(phase) * 0.55f, Mathf.Sin(phase * 1.3f) * 0.4f, Mathf.Sin(phase) * 0.3f);
            pieces[i].transform.position = point;
            if (now < born[i] || !NearHand(point, 0.13f)) continue;
            born[i] = now + 0.6f; score++; UpdateLabel();
        }
    }

    private void Confetti(float now)
    {
        if (now >= nextAction && (CreativeTools.Position - lastStep).sqrMagnitude > 0.01f)
        {
            nextAction = now + 0.08f; lastStep = CreativeTools.Position;
            int index = sequence++ % pieces.Length;
            GameObject obj = pieces[index];
            obj.transform.position = CreativeTools.Position + Vector3.up * 0.5f + UnityEngine.Random.insideUnitSphere * 0.2f;
            obj.transform.localScale = new Vector3(0.05f, 0.012f, 0.03f);
            CreativeTools.Paint(obj.GetComponent<Renderer>(), Color.HSVToRGB((sequence % 12) / 12f, 0.7f, 1f));
            born[index] = now; obj.SetActive(true);
        }
        for (int i = 0; i < pieces.Length; i++) if (pieces[i].activeSelf && now - born[i] > 2.5f) pieces[i].SetActive(false);
    }

    private void UpdateLabel() { if (label != null) label.text = Mode + " | Score: " + score; }
    protected override void Cleanup() { if (note != null) Destroy(note); }
}
