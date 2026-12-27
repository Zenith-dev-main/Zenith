// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Core.AGUI.GUIHelpers;
using Zenith.Libraries;
using Zenith.Mods.Settings;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Zenith.Mods.Fun;

internal sealed class ExpansionToys : BetaFeature
{
    private readonly List<Rigidbody> pieces = new();
    private readonly List<GameObject> pads = new();
    private readonly List<int> sequence = new();
    private Rigidbody? held, mainBall;
    private Rigidbody? leftProxy, rightProxy;
    private Vector3 basePoint, rightVelocity, lastRight, goal, bridgeFirst, heading;
    private LineRenderer? rope;
    private TextMesh? scoreLabel;
    private AudioSource? audio;
    private AudioClip? note;
    private bool wasGrip, xInput, aInput, bInput, bridgeStart, scored, demonstrating;
    private int score, target, memoryStep, demonstration, shape, placements, paintedPad = -2, touchedPad = -1;
    private Color paintedTheme;
    private float nextBeat, began, lastThrow, nextScore, bpm = 100f;
    private Rect window = new(60, 90, 340, 300);
    private bool awaitingThrow;
    private readonly DesktopCursor cursor = new();
    private bool HasWindow => Mode is "Metronome" or "Theremin" or "Physics Sandbox";
    private bool UsingPointer => Mode is "Physics Sandbox" or "Domino Builder" or "Marble Run" or "Rope Bridge Builder";

    protected override void Setup()
    {
        if (HasWindow) DesktopPointer.Register("Zenith Practice", 30, point => window.Contains(point));
        heading = Forward;
        basePoint = Floor(2f) + Vector3.up * 0.08f; lastRight = CreativeTools.Right.position;
        string controls = Mode switch
        {
            "Rhythm Drums" or "Reaction Trainer" or "Memory Pads" => "Tap a pad with either hand",
            "Metronome" => "Adjust BPM on desktop",
            "Theremin" => "Left hand: volume | Right hand: pitch",
            "Force Lab" => "LG/Shift: attract | RG/RMB: repel",
            "Laser Maze" => "Avoid the beams",
            _ => "RG/RMB: grab"
        };
        scoreLabel = Label(Mode + "\n" + controls + " | A/Space: reset", basePoint + Vector3.up * 1.5f, 0.025f);
        scoreLabel.color = Color.Lerp(CreativeTools.Theme, Color.white, 0.8f);
        score = placements = 0; scored = false; began = Time.unscaledTime; paintedPad = -2; touchedPad = -1;
        if (Mode is "Rhythm Drums" or "Metronome" or "Theremin")
        {
            audio = gameObject.AddComponent<AudioSource>(); audio.spatialBlend = 0f; audio.playOnAwake = false;
            note = Tone(Mode == "Theremin"); audio.clip = note; audio.loop = Mode == "Theremin"; if (audio.loop) audio.Play();
        }
        if (Mode == "Metronome" || Mode == "Theremin") return;
        if (Mode is not ("Laser Maze" or "Rhythm Drums" or "Memory Pads" or "Reaction Trainer")) MakeHands();
        switch (Mode)
        {
            case "Physics Sandbox":
                Table(); Piece(PrimitiveType.Cube, basePoint + Vector3.up * 0.5f, Vector3.one * 0.25f); break;
            case "Domino Builder":
                Table();
                for (int i = 0; i < 14; i++)
                    Piece(PrimitiveType.Cube, basePoint + heading * ((i - 6.5f) * 0.16f) + Vector3.up * 0.25f, new Vector3(0.18f, 0.5f, 0.045f));
                break;
            case "Marble Run":
                Table(); for (int i = 0; i < 4; i++) { var ramp = Shape("Ramp", PrimitiveType.Cube, basePoint + Vector3.up * (0.25f + i * 0.35f) + Forward * (i * 0.7f - 1f), new Vector3(0.8f, 0.08f, 1f), true); ramp.transform.rotation = Quaternion.LookRotation(Forward) * Quaternion.Euler(18f, 0, 0); }
                mainBall = Piece(PrimitiveType.Sphere, basePoint + Vector3.up * 2f + Forward * 1.1f, Vector3.one * 0.12f); break;
            case "Force Lab":
                Table(); for (int i = 0; i < 10; i++) Piece(PrimitiveType.Sphere, basePoint + new Vector3((i % 5 - 2) * 0.3f, 0.3f, i / 5 * 0.4f), Vector3.one * 0.15f); break;
            case "Rope Bridge Builder":
                scoreLabel!.text = "Rope Bridge: aim and click two anchors (1–10m apart)."; break;
            case "Boomerang":
                mainBall = Piece(PrimitiveType.Cube, CreativeTools.Right.position + Forward * 0.3f, new Vector3(0.35f, 0.04f, 0.08f));
                ReadyThrow(); break;
            case "Paper Planes":
                mainBall = Piece(PrimitiveType.Cube, CreativeTools.Right.position + Forward * 0.3f, new Vector3(0.4f, 0.025f, 0.3f));
                ReadyThrow(); break;
            case "Yo-Yo":
                mainBall = Piece(PrimitiveType.Cylinder, CreativeTools.Right.position - Vector3.up * 0.7f, new Vector3(0.14f, 0.035f, 0.14f)); rope = Line("Yo-Yo string"); break;
            case "Juggling Practice":
                Table(); for (int i = 0; i < 3; i++) Piece(PrimitiveType.Sphere, basePoint + new Vector3((i - 1) * 0.25f, 0.3f, 0), Vector3.one * 0.16f); break;
            case "Mini Bowling":
                Table(2f, 5f); mainBall = Piece(PrimitiveType.Sphere, basePoint - Forward * 1.7f + Vector3.up * 0.2f, Vector3.one * 0.3f);
                for (int row = 0; row < 4; row++) for (int col = 0; col <= row; col++) { var p = basePoint + Forward * (1f + row * 0.25f) + Vector3.Cross(Vector3.up, Forward) * ((col - row * 0.5f) * 0.25f); Piece(PrimitiveType.Capsule, p + Vector3.up * 0.25f, new Vector3(0.12f, 0.25f, 0.12f)); } break;
            case "Ring Toss":
                Table(); goal = basePoint + Forward * 0.8f + Vector3.up * 0.25f; Shape("Peg", PrimitiveType.Cylinder, goal, new Vector3(0.05f, 0.3f, 0.05f), true);
                for (int i = 0; i < 3; i++) Ring(basePoint - Forward * 0.6f + Vector3.up * (0.2f + i * 0.1f)); break;
            case "Cup Stacking":
                Table(); for (int i = 0; i < 6; i++) Piece(PrimitiveType.Cylinder, basePoint + new Vector3((i % 3 - 1) * 0.3f, 0.18f, i / 3 * 0.3f), new Vector3(0.22f, 0.16f, 0.22f)); break;
            case "Air Hockey":
                Table(2f, 4f); Shape("Left Rail", PrimitiveType.Cube, basePoint - Vector3.Cross(Vector3.up, Forward) + Vector3.up * 0.12f, new Vector3(0.05f, 0.25f, 4f), true).transform.rotation = Quaternion.LookRotation(Forward);
                Shape("Right Rail", PrimitiveType.Cube, basePoint + Vector3.Cross(Vector3.up, Forward) + Vector3.up * 0.12f, new Vector3(0.05f, 0.25f, 4f), true).transform.rotation = Quaternion.LookRotation(Forward);
                mainBall = Piece(PrimitiveType.Cylinder, basePoint + Vector3.up * 0.1f, new Vector3(0.18f, 0.04f, 0.18f)); mainBall.constraints = RigidbodyConstraints.FreezeRotation; break;
            case "Pocket Basketball":
                Table(3f, 4f); goal = basePoint + Forward * 1.1f + Vector3.up * 1.25f;
                var hoop = Ring(goal, true); hoop.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative; hoop.isKinematic = true;
                Shape("Backboard", PrimitiveType.Cube, goal + Forward * 0.3f + Vector3.up * 0.15f, new Vector3(0.9f, 0.7f, 0.05f), true).transform.rotation = Quaternion.LookRotation(Forward);
                mainBall = Piece(PrimitiveType.Sphere, basePoint - Forward + Vector3.up * 0.4f, Vector3.one * 0.22f); break;
            case "Rhythm Drums": case "Reaction Trainer": case "Memory Pads":
                for (int i = 0; i < 4; i++) pads.Add(Shape("Touch Pad", PrimitiveType.Cube, CreativeTools.Head.position + Forward * 0.65f + Vector3.Cross(Vector3.up, Forward) * ((i - 1.5f) * 0.25f) - Vector3.up * 0.35f, new Vector3(0.2f, 0.12f, 0.2f)));
                target = Mode == "Memory Pads" ? -1 : UnityEngine.Random.Range(0, 4); nextBeat = Time.unscaledTime + 1f; sequence.Add(UnityEngine.Random.Range(0, 4)); demonstrating = Mode == "Memory Pads"; break;
            case "Laser Maze":
                for (int i = 0; i < 8; i++)
                {
                    var laser = Line("Maze Laser"); Vector3 middle = basePoint + Forward * (i * 0.5f - 1.5f) + Vector3.up * (0.4f + i % 3 * 0.25f), side = Vector3.Cross(Vector3.up, Forward) * 0.8f;
                    laser.SetPosition(0, middle - side); laser.SetPosition(1, middle + side); pads.Add(laser.gameObject);
                }
                goal = basePoint + Forward * 2.5f; break;
        }
    }
    private void Table(float width = 2f, float length = 2.5f)
    {
        var table = Shape("Practice Surface", PrimitiveType.Cube, basePoint - Vector3.up * 0.06f, new Vector3(width, 0.12f, length), true);
        table.transform.rotation = Quaternion.LookRotation(heading);
        CreativeTools.Paint(table.GetComponent<Renderer>(), new Color(0.16f, 0.18f, 0.23f));
    }
    private Rigidbody Piece(PrimitiveType type, Vector3 position, Vector3 size)
    {
        var obj = Shape("Practice Prop", type, position, size, true, true); var body = obj.GetComponent<Rigidbody>();
        if (Mode == "Domino Builder")
        {
            body.rotation = Quaternion.LookRotation(heading);
            Color tint = Color.Lerp(CreativeTools.Theme, Color.white, pieces.Count % 2 == 0 ? 0.25f : 0.85f);
            CreativeTools.Paint(obj.GetComponent<Renderer>(), tint);
        }
        body.mass = ExpansionSettings.PropMass; pieces.Add(body); return body;
    }
    private Rigidbody Ring(Vector3 position, bool wide = false)
    {
        var obj = new GameObject("Zenith Ring"); obj.transform.SetParent(transform); obj.transform.position = position; Objects.Add(obj);
        float radius = wide ? 0.28f : 0.17f;
        for (int i = 0; i < 12; i++)
        {
            float a = i * Mathf.PI / 6f; var segment = Shape("Ring Segment", PrimitiveType.Cube, position + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radius, new Vector3(0.04f, 0.04f, radius * 0.55f), true);
            segment.transform.SetParent(obj.transform, true); segment.transform.rotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0);
        }
        var body = obj.AddComponent<Rigidbody>(); body.mass = ExpansionSettings.PropMass; body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; pieces.Add(body); return body;
    }
    private void MakeHands()
    {
        leftProxy = Hand("Left Practice Hand", CreativeTools.Left.position); rightProxy = Hand("Right Practice Hand", CreativeTools.Right.position);
    }
    private Rigidbody Hand(string name, Vector3 position)
    {
        var obj = Shape(name, PrimitiveType.Sphere, position, Vector3.one * 0.13f, true); obj.GetComponent<Renderer>().enabled = false;
        obj.layer = 2;
        Physics.IgnoreCollision(obj.GetComponent<Collider>(), GorillaLocomotion.GTPlayer.Instance.headCollider);
        Physics.IgnoreCollision(obj.GetComponent<Collider>(), GorillaLocomotion.GTPlayer.Instance.bodyCollider);
        var rb = obj.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false; return rb;
    }

    private void ReadyThrow()
    {
        if (mainBall == null) return;
        mainBall.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        mainBall.isKinematic = true;
        mainBall.GetComponent<Collider>().enabled = false;
        awaitingThrow = true;
    }

    protected override void Tick()
    {
        if (HasWindow) cursor.Set(true);
        bool reset = CreativeTools.Pressed(A, ref aInput);
        bool alternate = CreativeTools.Pressed(X, ref xInput);
        bool cycle = CreativeTools.Pressed(B, ref bInput);
        if (reset && !Zenith.Core.Main.IsMenuOpen) { ResetScene(); return; }
        if (cycle && Mode == "Physics Sandbox") shape = (shape + 1) % 3;
        if (Mode is "Physics Sandbox" or "Domino Builder" or "Marble Run")
        {
            if (Place(out var point, out var normal) && placements < ExpansionSettings.GeometryLimit && pieces.Count < ExpansionSettings.GeometryLimit)
            {
                placements++;
                if (Mode == "Marble Run") { var ramp = Shape("Placed Ramp", PrimitiveType.Cube, point + normal * 0.06f, new Vector3(0.7f, 0.08f, 0.9f), true); ramp.transform.rotation = Quaternion.LookRotation(Forward) * Quaternion.Euler(20, 0, 0); }
                else Piece(Mode == "Domino Builder" || shape == 0 ? PrimitiveType.Cube : shape == 1 ? PrimitiveType.Sphere : PrimitiveType.Capsule, point + normal * 0.25f, Mode == "Domino Builder" ? new Vector3(0.18f, 0.5f, 0.045f) : Vector3.one * 0.25f);
            }
            if (Mode == "Domino Builder" && alternate && pieces.Count > 0) pieces[0].AddForce(heading * 0.35f, ForceMode.Impulse);
            if (Mode == "Physics Sandbox" && alternate && pieces.Count >= 2)
            {
                Rigidbody last = pieces[^1], prior = pieces[^2];
                if (last.GetComponent<FixedJoint>() == null) { var joint = last.gameObject.AddComponent<FixedJoint>(); joint.connectedBody = prior; joint.breakForce = 100f; }
            }
        }
        if (Mode == "Rope Bridge Builder" && pieces.Count == 0 && Place(out var bridgePoint, out _))
        {
            if (!bridgeStart) { bridgeFirst = bridgePoint; bridgeStart = true; CreativeTools.Notice("First bridge anchor set. Select the second anchor."); }
            else if (Vector3.Distance(bridgeFirst, bridgePoint) > 1f) BuildBridge(bridgeFirst, bridgePoint);
        }
        if (Mode == "Rhythm Drums" || Mode == "Reaction Trainer" || Mode == "Memory Pads") Pads();
        if (Mode == "Metronome" && Time.unscaledTime >= nextBeat)
        { nextBeat = Time.unscaledTime + 60f / bpm; if (audio != null && note != null) audio.PlayOneShot(note, ExpansionSettings.AudioVolume); }
        if (Mode == "Theremin" && audio != null)
        { audio.volume = Mathf.Clamp01(Vector3.Distance(CreativeTools.Left.position, CreativeTools.Head.position) - 0.15f) * ExpansionSettings.AudioVolume; audio.pitch = Mathf.Clamp((CreativeTools.Right.position.y - CreativeTools.Position.y + 0.5f) * 1.8f, 0.3f, 3f); }
        if (Mode == "Laser Maze")
        {
            bool touched = pads.Any(p => p != null && DistanceToSegment(CreativeTools.Position, p.GetComponent<LineRenderer>().GetPosition(0), p.GetComponent<LineRenderer>().GetPosition(1)) < 0.22f);
            if (touched && Time.unscaledTime > nextBeat) { nextBeat = Time.unscaledTime + 1f; score++; CreativeTools.Notice("Laser touches: " + score); }
            if (!scored && Vector3.Distance(CreativeTools.Position, goal + Vector3.up * 0.4f) < 0.6f) { scored = true; CreativeTools.Notice("Maze finished: " + score + " touches."); }
        }
        if (scoreLabel != null && View != null) scoreLabel.transform.rotation = Quaternion.LookRotation(scoreLabel.transform.position - View.transform.position);
    }
    protected override void PhysicsTick()
    {
        if (Mode is "Theremin" or "Metronome" or "Laser Maze" or "Memory Pads" or "Reaction Trainer" or "Rhythm Drums") return;
        float dt = Mathf.Max(Time.fixedDeltaTime, 0.001f); Vector3 hand = CreativeTools.Right.position;
        rightVelocity = Vector3.ClampMagnitude((hand - lastRight) / dt, 20f); lastRight = hand;
        if (leftProxy != null) leftProxy.MovePosition(CreativeTools.Left.position);
        if (rightProxy != null) rightProxy.MovePosition(hand);
        if (awaitingThrow && mainBall != null)
        {
            mainBall.MovePosition(hand + CreativeTools.Right.forward * 0.18f);
            mainBall.MoveRotation(CreativeTools.Right.rotation);
            if (RG && !Zenith.Core.Main.IsMenuOpen)
            {
                held = mainBall;
                awaitingThrow = false;
            }
        }
        bool grip = RG && !Zenith.Core.Main.IsMenuOpen && Mode is not ("Rope Bridge Builder" or "Force Lab");
        if (grip && !wasGrip)
        {
            float nearest = 0.35f;
            foreach (var piece in pieces) if (piece != null && !piece.isKinematic && Vector3.Distance(piece.position, hand) < nearest) { nearest = Vector3.Distance(piece.position, hand); held = piece; }
            if (held != null) { held.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative; held.isKinematic = true; foreach (var collider in held.GetComponentsInChildren<Collider>()) collider.enabled = false; }
        }
        if (held != null)
        {
            if (grip) { held.MovePosition(hand); held.MoveRotation(CreativeTools.Right.rotation); }
            else
            {
                held.isKinematic = false; held.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; foreach (var collider in held.GetComponentsInChildren<Collider>()) collider.enabled = true;
                held.linearVelocity = Vector3.ClampMagnitude(rightVelocity, ExpansionSettings.ToyPower); lastThrow = Time.unscaledTime; held = null;
            }
        }
        wasGrip = grip;
        foreach (var piece in pieces) if (piece != null && piece != held && !piece.isKinematic)
        {
            if ((piece.position - basePoint).sqrMagnitude > 900f) { piece.position = basePoint + Vector3.up; piece.linearVelocity = Vector3.zero; piece.angularVelocity = Vector3.zero; }
            if (Mode == "Force Lab" && !Zenith.Core.Main.IsMenuOpen)
            {
                Vector3 delta = (LG ? CreativeTools.Left.position : hand) - piece.position;
                if ((LG || RG) && delta.sqrMagnitude < 25f) piece.AddForce(delta.normalized * (LG ? 1f : -1f) * ExpansionSettings.ToyPower, ForceMode.Acceleration);
            }
        }
        if (mainBall != null && mainBall != held && !mainBall.isKinematic)
        {
            if (Mode == "Boomerang" && lastThrow > 0f && Time.unscaledTime - lastThrow > 0.7f)
            { mainBall.linearVelocity = Vector3.MoveTowards(mainBall.linearVelocity, (hand - mainBall.position) * 4f, dt * 18f); mainBall.angularVelocity = Vector3.up * 20f; }
            if (Mode == "Paper Planes") { mainBall.AddForce(-Physics.gravity * 0.7f - mainBall.linearVelocity * 0.1f, ForceMode.Acceleration); if (mainBall.linearVelocity.sqrMagnitude > 1f) mainBall.MoveRotation(Quaternion.Slerp(mainBall.rotation, Quaternion.LookRotation(mainBall.linearVelocity), dt * 2f)); }
            if (Mode == "Yo-Yo")
            { Vector3 delta = hand - mainBall.position; if (delta.magnitude > 0.8f) mainBall.AddForce(delta.normalized * (delta.magnitude - 0.8f) * 50f - mainBall.linearVelocity * 2f, ForceMode.Acceleration); if (rope != null) { rope.SetPosition(0, hand); rope.SetPosition(1, mainBall.position); } }
            if (Mode == "Air Hockey" && Mathf.Abs(Vector3.Dot(mainBall.position - basePoint, heading)) > 2f)
            { score++; mainBall.position = basePoint + Vector3.up * 0.12f; mainBall.linearVelocity = Vector3.zero; CreativeTools.Notice("Hockey goals: " + score); }
            if (Mode == "Pocket Basketball")
            { Vector3 delta = mainBall.position - goal; bool inHoop = new Vector2(delta.x, delta.z).magnitude < 0.2f && Mathf.Abs(delta.y) < 0.15f && mainBall.linearVelocity.y < -0.1f; if (inHoop && !scored) { score++; scored = true; CreativeTools.Notice("Baskets: " + score); } if (Mathf.Abs(delta.y) > 0.5f) scored = false; }
        }
        if (Time.unscaledTime >= nextScore && scoreLabel != null)
        {
            nextScore = Time.unscaledTime + 0.2f;
            if (Mode == "Mini Bowling") { int down = pieces.Skip(1).Count(p => p != null && Vector3.Dot(p.transform.up, Vector3.up) < 0.5f); scoreLabel.text = "Mini Bowling: " + down + "/10 pins | A resets"; }
            if (Mode == "Ring Toss") scoreLabel.text = "Rings on peg: " + pieces.Count(p => p != null && p.position.y < goal.y + 0.3f && new Vector2(p.position.x - goal.x, p.position.z - goal.z).magnitude < 0.12f);
            if (Mode == "Cup Stacking") scoreLabel.text = "Stack height: " + (pieces.Count > 0 ? pieces.Max(p => p.position.y) - basePoint.y : 0f).ToString("F2") + "m";
        }
    }
    private void Pads()
    {
        if (pads.Count == 0) return;
        int touch = pads.FindIndex(p => Vector3.Distance(p.transform.position, CreativeTools.Right.position) < 0.16f || Vector3.Distance(p.transform.position, CreativeTools.Left.position) < 0.16f);
        bool freshTouch = touch >= 0 && touch != touchedPad;
        touchedPad = touch;
        if (Mode == "Memory Pads" && demonstrating)
        {
            if (Time.unscaledTime >= nextBeat)
            {
                if (demonstration == sequence.Count) { demonstrating = false; target = -1; }
                else { target = sequence[demonstration++]; nextBeat = Time.unscaledTime + 0.8f; }
            }
            PaintPads(Time.unscaledTime < nextBeat - 0.2f ? target : -1); return;
        }
        PaintPads(Mode == "Reaction Trainer" ? target : -1);
        if (Time.unscaledTime < nextBeat) return;
        if (!freshTouch) return;
        nextBeat = Time.unscaledTime + 0.4f;
        if (Mode == "Rhythm Drums" && audio != null && note != null) { audio.pitch = 0.6f + touch * 0.4f; audio.PlayOneShot(note, ExpansionSettings.AudioVolume); }
        if (Mode == "Reaction Trainer" && touch == target) { score++; CreativeTools.Notice("Reaction: " + ((Time.unscaledTime - began) * 1000f).ToString("F0") + "ms | " + score + " hits"); target = (target + UnityEngine.Random.Range(1, 4)) % 4; began = Time.unscaledTime; }
        if (Mode == "Memory Pads")
        {
            if (touch != sequence[memoryStep]) { sequence.Clear(); sequence.Add(UnityEngine.Random.Range(0, 4)); memoryStep = demonstration = score = 0; demonstrating = true; target = -1; nextBeat = Time.unscaledTime + 1f; CreativeTools.Notice("Sequence missed. Starting again."); }
            else if (++memoryStep == sequence.Count) { score++; memoryStep = demonstration = 0; if (sequence.Count < 16) sequence.Add(UnityEngine.Random.Range(0, 4)); demonstrating = true; target = -1; nextBeat = Time.unscaledTime + 1f; CreativeTools.Notice("Memory round " + score + " complete."); }
        }
    }
    private void PaintPads(int active)
    {
        Color color = CreativeTools.Theme;
        if (paintedPad == active && paintedTheme == color) return;
        paintedPad = active; paintedTheme = color;
        for (int i = 0; i < pads.Count; i++) CreativeTools.Paint(pads[i].GetComponent<Renderer>(), i == active ? Color.white : CreativeTools.Theme);
    }
    private void BuildBridge(Vector3 from, Vector3 to)
    {
        if (Vector3.Distance(from, to) > 10f) { CreativeTools.Notice("Bridge anchors must be within 10m."); return; }
        int count = Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(from, to) / 0.3f), 4, 24); Rigidbody? prior = null;
        for (int i = 0; i <= count; i++)
        {
            var body = Piece(PrimitiveType.Cube, Vector3.Lerp(from, to, i / (float)count), new Vector3(0.65f, 0.08f, Vector3.Distance(from, to) / count * 0.95f));
            body.rotation = Quaternion.LookRotation(to - from);
            if (i == 0 || i == count)
            {
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                body.isKinematic = true;
            }
            if (prior != null) { var joint = body.gameObject.AddComponent<HingeJoint>(); joint.connectedBody = prior; joint.axis = Vector3.right; joint.enableCollision = false; joint.useLimits = true; joint.limits = new JointLimits { min = -15f, max = 15f }; }
            prior = body;
        }
        bridgeStart = false;
        GunLib.Hide();
    }
    private static float DistanceToSegment(Vector3 p, Vector3 a, Vector3 b) => ExpansionMath.DistanceToSegment(p, a, b);
    private AudioClip Tone(bool continuous)
    {
        int samples = continuous ? 22050 : 4410; var data = new float[samples];
        for (int i = 0; i < samples; i++) data[i] = Mathf.Sin(i * Mathf.PI * 2f * 440f / 22050f) * (continuous ? 0.18f : Mathf.Exp(-i / 650f) * 0.6f);
        var clip = AudioClip.Create("Zenith Practice Tone", samples, 1, 22050, false); clip.SetData(data, 0); return clip;
    }
    private void ResetScene()
    {
        Cleanup();
        foreach (var obj in Objects)
        {
            if (obj == null) continue;
            obj.SetActive(false);
            Object.Destroy(obj);
        }
        Objects.Clear(); pieces.Clear(); pads.Clear(); sequence.Clear();
        mainBall = held = leftProxy = rightProxy = null; rope = null; bridgeStart = false; memoryStep = demonstration = 0; wasGrip = false;
        audio = null; note = null;
        nextBeat = nextScore = lastThrow = 0f;
        awaitingThrow = false;
        Setup();
    }
    private void OnGUI()
    {
        if (HasWindow && scoreLabel != null) window = MenuHelper.MakeWindow(852000 + Mode.GetHashCode() % 10000, window, Contents, Mode);
    }
    private void Contents(int id)
    {
        if (Mode == "Metronome") { bpm = MenuHelper.Slider(bpm, 40f, 220f); MenuHelper.Label("BPM: " + Mathf.RoundToInt(bpm)); }
        if (Mode == "Theremin") MenuHelper.Label("Right hand height: pitch. Left hand distance: volume.");
        if (Mode == "Physics Sandbox")
        {
            MenuHelper.Label("Aim/click: place. B/R: shape. RG/RMB: grab. X/F: join last two props."); MenuHelper.Label("Shape: " + (shape == 0 ? "Cube" : shape == 1 ? "Sphere" : "Capsule") + " | Props: " + pieces.Count);
            if (held != null)
            {
                MenuHelper.Label("Held prop scale (X/Y/Z)"); Vector3 size = held.transform.localScale;
                size.x = MenuHelper.Slider(size.x, 0.06f, 1.5f); size.y = MenuHelper.Slider(size.y, 0.06f, 1.5f); size.z = MenuHelper.Slider(size.z, 0.06f, 1.5f); held.transform.localScale = size;
            }
        }
        GUI.DragWindow();
    }
    protected override void Cleanup()
    {
        if (HasWindow)
        {
            DesktopPointer.Remove("Zenith Practice");
            cursor.Set(false);
        }
        if (audio != null) { audio.Stop(); Object.Destroy(audio); }
        if (note != null) Object.Destroy(note);
        if (UsingPointer) GunLib.Hide();
    }
}
