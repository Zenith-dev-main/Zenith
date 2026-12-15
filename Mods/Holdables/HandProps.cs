// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra

using System.IO;
using System.Globalization;
using Zenith.Libraries;
using Zenith.Core.Managers;
using UnityEngine;
using Zenith.Mods.Preview;
using Zenith.Mods.Settings;

namespace Zenith.Mods.Holdables;

internal sealed partial class HandProps : PreviewFeature
{
    private Transform? handle;
    private int handIndex = -1;
    private Transform body = null!;
    private TextMesh? label;
    private LineRenderer? beam;
    private readonly List<Transform> parts = new();
    private readonly List<Vector3> starts = new();
    private readonly List<Quaternion> rotations = new();
    private Texture2D? canvas;
    private Color32[] pixels = Array.Empty<Color32>();
    private string expression = "", result = "", signal = "SOS";
    private int beads, fold, face, column;
    private Transform? display;
    private Material? displayMaterial;
    private string decode = "";
    private float signalStart;
    private Quaternion orientation;
    private string encoded = "", lastSignal = "";
    private float lastRotation = -1f;
    private Mesh? prismMesh;
    private LineRenderer? redRay, blueRay;
    private Transform Hand => ExpansionPreferences.LeftHand ? CreativeTools.Left : CreativeTools.Right;
    private Transform OtherHand => ExpansionPreferences.LeftHand ? CreativeTools.Right : CreativeTools.Left;

    protected override void Setup()
    {
        Open();
        handle = new GameObject("Zenith " + Mode + " Grip").transform;
        handle.SetParent(transform, false);
        handle.position = Hand.position;
        body = Shape("Prop Handle", PrimitiveType.Cube, handle.position, new Vector3(.04f, .1f, .03f)).transform;
        body.SetParent(handle, true);
        if (Mode == "Puzzle Cube") body.gameObject.SetActive(false);
        label = Label(Mode, CreativeTools.Right.position, .008f);
        beam = Line("Prop Guide", 6);
        beam.enabled = Mode == "Optical Prism";
        orientation = Hand.rotation;
        if (Mode == "Optical Prism")
        {
            prismMesh = new Mesh
            {
                name = "Zenith Prism"
            };
            prismMesh.vertices = new[]
            {
                new Vector3(-.07f, -.05f, -.035f),
                new Vector3(.07f, -.05f, -.035f),
                new Vector3(0, .07f, -.035f),
                new Vector3(-.07f, -.05f, .035f),
                new Vector3(.07f, -.05f, .035f),
                new Vector3(0, .07f, .035f)
            };
            prismMesh.triangles = new[]
            {
                0, 2, 1, 3, 4, 5,
                0, 1, 4, 0, 4, 3,
                1, 2, 5, 1, 5, 4,
                2, 0, 3, 2, 3, 5
            };
            prismMesh.RecalculateNormals();
            body.GetComponent<MeshFilter>().sharedMesh = prismMesh;
            body.localScale = Vector3.one;
            redRay = Line("Prism Red Ray");
            blueRay = Line("Prism Blue Ray");
            redRay.startColor = redRay.endColor = Color.red;
            blueRay.startColor = blueRay.endColor = Color.blue;
            redRay.startWidth = redRay.endWidth = blueRay.startWidth = blueRay.endWidth = .003f;
        }

        if (Mode == "Drawing Tablet" || Mode == "Kaleidoscope")
        {
            pixels = new Color32[4096];
            canvas = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            ClearCanvas();
        }

        if (canvas != null)
        {
            display = Shape("Handheld Display", PrimitiveType.Quad, handle.position, new Vector3(.25f, .25f, .01f)).transform;
            display.SetParent(handle, false);
            display.localPosition = new Vector3(0, .12f, .02f);
            displayMaterial = new Material(Shader.Find("Unlit/Texture") ?? CreativeTools.Material.shader);
            displayMaterial.mainTexture = canvas;
            var displayRenderer = display.GetComponent<Renderer>();
            displayRenderer.sharedMaterial = displayMaterial;
            displayRenderer.SetPropertyBlock(null);
        }

        int count = Mode == "Puzzle Cube" ? 27 : Mode == "Pocket Abacus" ? 20 : Mode == "Pocket Gyroscope" ? 3 : Mode == "Origami Workbench" ? 4 : 0;
        for (int i = 0; i < count; i++)
        {
            Vector3 offset = Mode == "Puzzle Cube" ? new Vector3(i % 3 - 1, i / 3 % 3 - 1, i / 9 - 1) * .035f : Mode == "Pocket Abacus" ? new Vector3(i / 5 * .025f, i % 5 * .018f, 0) : new Vector3((i - (count - 1) * .5f) * .04f, .07f, 0);
            var part = Shape("Prop Part", Mode == "Pocket Abacus" ? PrimitiveType.Sphere : PrimitiveType.Cube, handle.position + offset, Vector3.one * (Mode == "Puzzle Cube" ? .032f : .02f)).transform;
            part.SetParent(handle, true);
            parts.Add(part);
            starts.Add(part.localPosition);
            rotations.Add(part.localRotation);
            CreativeTools.Paint(part.GetComponent<Renderer>(), Color.HSVToRGB(i / (float)Mathf.Max(1, count), .8f, 1));
            if (Mode == "Pocket Gyroscope")
            {
                part.GetComponent<Renderer>().enabled = false;
                part.localPosition = Vector3.up * .08f;
                var ring = Line("Gyroscope Gimbal", 32, true);
                ring.transform.SetParent(part, false);
                ring.useWorldSpace = false;
                CreativeTools.Circle(ring, Vector3.zero, i == 0 ? Vector3.up : i == 1 ? Vector3.right : Vector3.forward, .035f + i * .025f);
            }
        }

        Status = Mode is "Pocket Abacus" or "Pocket Gyroscope" or "Origami Workbench" or "Puzzle Cube" ? "A / Space to interact" : Mode;
    }

    protected override void Tick()
    {
        if (handle == null || label == null || beam == null)
            return;
        handle.SetPositionAndRotation(Hand.TransformPoint(ExpansionPreferences.HoldableOffset), Hand.rotation * Quaternion.Euler(ExpansionPreferences.HoldableRotation));
        handle.localScale = Vector3.one * ExpansionPreferences.HoldableSize;
        HandTools.UpdateHand(this, Mode, ref handIndex);
        label.transform.SetPositionAndRotation(handle.position + handle.up * .15f, CreativeTools.Head.rotation);
        if (Mode == "Drawing Tablet" && display != null && (ExpansionPreferences.LeftHand ? RG : LG) && HoldableFeedback.AllowInput)
        {
            var point = display.InverseTransformPoint(OtherHand.position);
            if (Mathf.Abs(point.z) < 4f && Mathf.Abs(point.x) < .5f && Mathf.Abs(point.y) < .5f)
            {
                int x = Mathf.Clamp((int)((point.x + .5f) * 64), 0, 63), y = Mathf.Clamp((int)((point.y + .5f) * 64), 0, 63);
                PaintPixel(x, y, false);
            }
        }

        if (Edge(A) && HoldableFeedback.AllowInput)
            Interact();
        switch (Mode)
        {
            case "Pocket Gyroscope":
                for (int i = 0; i < parts.Count; i++)
                {
                    parts[i].rotation = Quaternion.Slerp(orientation, handle.rotation, i * .3f);
                    parts[i].localScale = Vector3.one;
                }

                break;
            case "Optical Prism":
                beam.enabled = false;
                redRay!.enabled = blueRay!.enabled = false;
                Vector3 direction = OtherHand.forward, normal = handle.forward;
                float dot = Vector3.Dot(direction, normal);
                float distance = Mathf.Abs(dot) > .0001f ? Vector3.Dot(handle.position - OtherHand.position, normal) / dot : -1;
                if (distance < 0 || distance > 2)
                {
                    result = "Aim your other hand through the prism";
                    break;
                }

                Vector3 entry = OtherHand.position + direction * distance;
                if (Vector3.Distance(entry, handle.position) > .12f)
                {
                    result = "Aim through the prism center";
                    break;
                }

                float index = 1.2f + Amount * .6f;
                Vector3 inside = Refract(direction, normal, 1 / index), exit = entry + inside * .06f, exitNormal = Quaternion.AngleAxis(50, handle.up) * -normal;
                Vector3 outgoing = Refract(inside, exitNormal, index);
                beam.enabled = true;
                beam.SetPosition(0, OtherHand.position);
                beam.SetPosition(1, entry);
                beam.SetPosition(2, exit);
                for (int i = 3; i < 6; i++)
                    beam.SetPosition(i, exit + outgoing * .6f);
                redRay.enabled = blueRay.enabled = true;
                redRay.SetPosition(0, exit);
                redRay.SetPosition(1, exit + Refract(inside, exitNormal, index - .012f) * .6f);
                blueRay.SetPosition(0, exit);
                blueRay.SetPosition(1, exit + Refract(inside, exitNormal, index + .012f) * .6f);
                if (Time.unscaledTime >= nextAction) { result = "Prism n=" + index.ToString("F2"); nextAction = Time.unscaledTime + .1f; }
                break;
            case "Signal Lantern":
                if (signal != lastSignal)
                {
                    signalStart = Time.unscaledTime;
                    lastSignal = signal;
                    encoded = Encode(signal);
                }

                if (encoded.Length > 0)
                {
                    int unit = (int)((Time.unscaledTime - signalStart) * (PreviewLimits.FlashGuard ? 1 : 2)) % encoded.Length;
                    CreativeTools.Paint(body.GetComponent<Renderer>(), encoded[unit] == '1' ? (PreviewLimits.FlashGuard ? Color.gray : Color.yellow) : Color.black);
                }

                break;
        }

        string text = result.Length > 0 ? result : Mode;
        if (label.text != text) label.text = text;
    }

    private void Interact()
    {
        if (Mode == "Pocket Abacus")
        {
            beads = (beads + (int)Math.Pow(10, column)) % 10000;
            result = beads.ToString("D4");
            for (int i = 0; i < parts.Count; i++)
            {
                int digit = beads / (int)Math.Pow(10, i / 5) % 10;
                bool active = i % 5 == 4 ? digit >= 5 : i % 5 < digit % 5;
                parts[i].localPosition = starts[i] + Vector3.forward * (active ? .025f : 0);
            }
        }

        if (Mode == "Pocket Gyroscope")
            orientation = handle!.rotation;
        if (Mode == "Origami Workbench")
        {
            fold = (fold + 1) % 5;
            result = "Fold " + fold + " / 4";
            for (int i = 0; i < parts.Count; i++)
            {
                parts[i].localScale = new Vector3(.07f, .003f, .07f);
                parts[i].localRotation = Quaternion.Euler(fold > i ? 45 : 0, 0, fold > i ? 45 : 0);
            }
        }

        if (Mode == "Puzzle Cube")
            Twist();
    }

    private static Vector3 Refract(Vector3 direction, Vector3 normal, float eta)
    {
        if (Vector3.Dot(direction, normal) > 0)
            normal = -normal;
        float cosine = -Vector3.Dot(direction, normal), k = 1 - eta * eta * (1 - cosine * cosine);
        return k < 0 ? Vector3.Reflect(direction, normal) : (eta * direction + (eta * cosine - Mathf.Sqrt(k)) * normal).normalized;
    }

    private void Twist()
    {
        int axis = face / 2;
        float sign = face % 2 == 0 ? 1 : -1;
        var q = Quaternion.AngleAxis(90, axis == 0 ? Vector3.right : axis == 1 ? Vector3.up : Vector3.forward);
        foreach (var part in parts)
        {
            float value = axis == 0 ? part.localPosition.x : axis == 1 ? part.localPosition.y : part.localPosition.z;
            if (value * sign > .02f)
            {
                part.localPosition = q * part.localPosition;
                part.localRotation = q * part.localRotation;
            }
        }

        result = parts.Select((p, i) => (p.localPosition - starts[i]).sqrMagnitude < .00001f && Quaternion.Angle(p.localRotation, rotations[i]) < 1).All(v => v) ? "Solved" : "Scrambled";
    }

    private void PaintPixel(int x, int y, bool clear)
    {
        int i = y * 64 + x;
        if ((pixels[i].r == 15) == clear) return;
        pixels[i] = clear ? new Color32(15, 20, 15, 255) : new Color32(190, 255, 20, 255);
        canvas!.SetPixel(x, y, pixels[i]);
        canvas.Apply(false);
    }

    private void ClearCanvas()
    {
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = new Color32(15, 20, 15, 255);
        canvas!.SetPixels32(pixels);
        canvas.Apply(false);
    }

    private const string Letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
    private static readonly string[] Codes =
    {
        ".-", "-...", "-.-.", "-..", ".", "..-.", "--.", "....", "..", ".---", "-.-", ".-..", "--",
        "-.", "---", ".--.", "--.-", ".-.", "...", "-", "..-", "...-", ".--", "-..-", "-.--", "--..",
        "-----", ".----", "..---", "...--", "....-", ".....", "-....", "--...", "---..", "----."
    };
    private static readonly string[] Keys =
    {
        "7", "8", "9", "+",
        "4", "5", "6", "-",
        "1", "2", "3", "*",
        "0", ".", "(", ")"
    };

    private static string Encode(string input)
    {
        var output = new System.Text.StringBuilder();
        foreach (char c in input.ToUpperInvariant().Take(32))
        {
            int i = Letters.IndexOf(c);
            if (i < 0)
            {
                output.Append("0000000");
                continue;
            }

            foreach (char part in Codes[i])
                output.Append(part == '.' ? "10" : "1110");
            output.Append("00");
        }

        return output.ToString();
    }

    protected override void Panel()
    {
        Text("Drawings, audio and readouts stay local.");
        if (Mode == "Optical Prism")
            Amount = Slider("Refraction", Amount, 0, 1);
        if (Mode == "Pocket Calculator")
        {
            expression = GUILayout.TextField(expression, 128);
            for (int row = 0; row < 4; row++)
            {
                GUILayout.BeginHorizontal();
                for (int col = 0; col < 4; col++)
                {
                    string key = Keys[row * 4 + col];
                    if (Button(key) && expression.Length < 128)
                        expression += key;
                }

                GUILayout.EndHorizontal();
            }

            if (Button("Clear expression")) expression = result = "";
            if (Button("Calculate"))
            {
                try
                {
                    result = Arithmetic.Evaluate(expression).ToString("G8", CultureInfo.InvariantCulture);
                }
                catch (Exception ex) when (ex is FormatException or OverflowException)
                {
                    result = "Invalid arithmetic expression";
                }
            }

            if (Button("Divide") && expression.Length < 128) expression += "/";
            Text(result);
        }

        if (Mode == "Signal Lantern")
        {
            signal = GUILayout.TextField(signal, 32);
            Text("Morse pulses: " + signal);
            if (Button("Restart signal"))
                signalStart = Time.unscaledTime;
            decode = GUILayout.TextField(decode, 128);
            if (Button("Decode dots and dashes"))
                result = Decode(decode);
            Text(result);
        }

        if (Mode == "Pocket Abacus")
        {
            column = Mathf.RoundToInt(Slider("Decimal column", column, 0, 3));
            if (Button("Advance selected column"))
                Interact();
        }

        if (Mode == "Puzzle Cube")
        {
            face = Mathf.RoundToInt(Slider("Face", face, 0, 5));
            if (Button("Twist face"))
                Twist();
            if (Button("Scramble"))
                for (int i = 0; i < 20; i++)
                {
                    face = UnityEngine.Random.Range(0, 6);
                    Twist();
                }
        }

        if (Mode == "Origami Workbench" && Button("Next fold"))
            Interact();
        if (Mode == "Drawing Tablet" && canvas != null)
        {
            var rect = GUILayoutUtility.GetRect(256, 256);
            GUI.DrawTexture(rect, canvas, ScaleMode.StretchToFill);
            var e = Event.current;
            if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && rect.Contains(e.mousePosition))
            {
                int x = Mathf.Clamp((int)((e.mousePosition.x - rect.x) / rect.width * 64), 0, 63), y = 63 - Mathf.Clamp((int)((e.mousePosition.y - rect.y) / rect.height * 64), 0, 63);
                PaintPixel(x, y, e.button == 1);
                e.Use();
            }

            if (Button("Clear canvas"))
                ClearCanvas();
            if (Button("Export PNG"))
            {
                try
                {
                    Directory.CreateDirectory(FileManager.RootFolder);
                    File.WriteAllBytes(Path.Combine(FileManager.RootFolder, "Tablet-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + ".png"), canvas.EncodeToPNG());
                    Status = "Saved tablet image";
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Status = "Image could not be saved"; }
            }
        }

        if (Mode == "Kaleidoscope" && canvas != null)
        {
            Amount = Slider("Rotation", Amount, 0, 6.28f);
            if (lastRotation != Amount)
            {
                lastRotation = Amount;
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        float dx = x - 31.5f, dy = y - 31.5f, r = Mathf.Sqrt(dx * dx + dy * dy), a = Mathf.Abs(Mathf.Repeat(Mathf.Atan2(dy, dx) + Amount, Mathf.PI / 3) - Mathf.PI / 6);
                        pixels[y * 64 + x] = Color.HSVToRGB(Mathf.Repeat(a * 2 + r * .02f, 1), .8f, .9f);
                    }

                canvas.SetPixels32(pixels);
                canvas.Apply(false);
            }

            GUILayout.Label(canvas, GUILayout.Width(256), GUILayout.Height(256));
        }
    }

    private static string Decode(string code)
    {
        var result = new System.Text.StringBuilder();
        foreach (string part in code.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Take(32))
        {
            if (part == "/")
            {
                result.Append(' ');
                continue;
            }

            int match = Array.IndexOf(Codes, part);
            result.Append(match >= 0 ? Letters[match] : '?');
        }

        return result.ToString();
    }

    protected override void Cleanup()
    {
        SharedHoldables.RemoveOwner(this);
        if (canvas != null)
            Destroy(canvas);
        if (displayMaterial != null)
            Destroy(displayMaterial);
        if (prismMesh != null)
            Destroy(prismMesh);
        base.Cleanup();
    }
}
