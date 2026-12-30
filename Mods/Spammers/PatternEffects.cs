// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Libraries;
using UnityEngine;

namespace Zenith.Mods.Spammers;

internal sealed class PatternEffects : BetaFeature
{
    private static Mesh? star, heart, flower;
    private sealed class Piece
    {
        internal GameObject Object = null!;
        internal Renderer Renderer = null!;
        internal Vector3 Velocity;
        internal float Born, Life, Phase;
    }

    private readonly Piece[] pieces = new Piece[32];
    private int nextPiece, sequence;
    private Vector3 lastPosition;

    protected override void Setup()
    {
        PrimitiveType type = Mode is "Pixel Burst" or "Leaf Storm" or "Meteor Shower FX" or "Flower Emitter" ? PrimitiveType.Cube : PrimitiveType.Sphere;
        for (int i = 0; i < pieces.Length; i++)
        {
            GameObject obj = Shape(Mode, type, Vector3.zero, Vector3.one * 0.05f);
            Mesh? mesh = Mode switch
            {
                "Star Emitter" => star ??= RadialMesh(5, 0.45f),
                "Heart Fountain" => heart ??= HeartMesh(),
                "Flower Emitter" => flower ??= RadialMesh(6, 0.55f),
                _ => null
            };
            if (mesh != null) obj.GetComponent<MeshFilter>().sharedMesh = mesh;
            obj.SetActive(false);
            pieces[i] = new Piece { Object = obj, Renderer = obj.GetComponent<Renderer>() };
        }
        lastPosition = CreativeTools.Position;
    }

    private static Mesh RadialMesh(int points, float inner)
    {
        Vector3[] vertices = new Vector3[points * 2 + 1];
        int[] triangles = new int[points * 12];
        for (int i = 0; i < points * 2; i++)
        {
            float angle = i * Mathf.PI / points;
            float radius = i % 2 == 0 ? 1f : inner;
            vertices[i + 1] = new Vector3(Mathf.Sin(angle) * radius, Mathf.Cos(angle) * radius, 0f);
            int a = i * 6;
            triangles[a] = 0; triangles[a + 1] = i + 1; triangles[a + 2] = (i + 1) % (points * 2) + 1;
            triangles[a + 3] = 0; triangles[a + 4] = triangles[a + 2]; triangles[a + 5] = i + 1;
        }
        var mesh = new Mesh { vertices = vertices, triangles = triangles };
        mesh.RecalculateNormals();
        return mesh;
    }

    private static Mesh HeartMesh()
    {
        const int points = 20;
        Vector3[] vertices = new Vector3[points + 1];
        int[] triangles = new int[points * 6];
        for (int i = 0; i < points; i++)
        {
            float angle = i * Mathf.PI * 2f / points;
            float x = 16f * Mathf.Pow(Mathf.Sin(angle), 3f) / 17f;
            float y = (13f * Mathf.Cos(angle) - 5f * Mathf.Cos(2f * angle) - 2f * Mathf.Cos(3f * angle) - Mathf.Cos(4f * angle)) / 17f;
            vertices[i + 1] = new Vector3(x, y, 0f);
            int a = i * 6;
            triangles[a] = 0; triangles[a + 1] = i + 1; triangles[a + 2] = (i + 1) % points + 1;
            triangles[a + 3] = 0; triangles[a + 4] = triangles[a + 2]; triangles[a + 5] = i + 1;
        }
        var mesh = new Mesh { vertices = vertices, triangles = triangles };
        mesh.RecalculateNormals();
        return mesh;
    }

    protected override void Tick()
    {
        float now = Time.unscaledTime;
        float step = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        Vector3 origin = CreativeTools.Position;
        bool moving = (origin - lastPosition).sqrMagnitude > 0.0025f;
        if (now >= nextAction && (Mode != "Snowball Trail" || moving))
        {
            nextAction = now + (Mode is "Bubble Storm" or "Rainbow Emitter" or "Particle Vortex" ? 0.09f : 0.15f);
            Emit(now, origin);
            lastPosition = origin;
        }
        for (int i = 0; i < pieces.Length; i++)
        {
            Piece piece = pieces[i];
            if (!piece.Object.activeSelf) continue;
            float age = now - piece.Born;
            if (age >= piece.Life) { piece.Object.SetActive(false); continue; }
            Transform transform = piece.Object.transform;
            if (Mode == "Particle Vortex")
            {
                float angle = piece.Phase + age * 5f;
                transform.position = origin + new Vector3(Mathf.Cos(angle), age * 0.55f, Mathf.Sin(angle)) * 0.6f;
            }
            else
            {
                piece.Velocity += Mode is "Snowfall Emitter" or "Snowball Trail" or "Meteor Shower FX" or "Leaf Storm" ? Vector3.down * (step * 0.75f) : Vector3.zero;
                transform.position += piece.Velocity * step;
            }
            transform.Rotate(0f, step * 95f, Mode is "Leaf Storm" or "Flower Emitter" ? step * 125f : 0f);
            float size = Mathf.Max(0.025f, (1f - age / piece.Life) * (Mode == "Balloon Fountain" ? 0.14f : 0.08f));
            if (Mode == "Bubble Storm") size *= 1f + age;
            transform.localScale = Mode is "Leaf Storm" or "Flower Emitter" ? new Vector3(size, size * 0.12f, size * 0.6f) : Vector3.one * size;
        }
    }

    private void Emit(float now, Vector3 origin)
    {
        int count = Mode is "Pixel Burst" or "Meteor Shower FX" or "Star Emitter" ? 3 : 1;
        for (int i = 0; i < count; i++)
        {
            Piece piece = pieces[nextPiece++ % pieces.Length];
            Transform transform = piece.Object.transform;
            float phase = (sequence++ % 32) * (Mathf.PI * 2f / 32f);
            Vector3 random = UnityEngine.Random.insideUnitSphere;
            Vector3 place = origin + Vector3.up * 1.6f;
            Vector3 velocity = Vector3.up + random * 0.5f;
            Color color = CreativeTools.Theme;
            float life = 2f;
            switch (Mode)
            {
                case "Snow Fountain": place = origin + Vector3.up * 0.4f; velocity = Vector3.up * 2.6f + random; color = Color.white; break;
                case "Snowfall Emitter": place += new Vector3(random.x * 1.5f, 0.8f, random.z * 1.5f); velocity = Vector3.down * 0.5f; color = Color.white; life = 3f; break;
                case "Snowball Trail": place = origin + Vector3.up * 0.3f - CreativeTools.Head.forward * 0.35f; velocity = Vector3.down * 0.15f; color = Color.white; break;
                case "Balloon Fountain": place = origin + Vector3.up * 0.4f; velocity = Vector3.up * 0.6f + random * 0.2f; color = Color.HSVToRGB((sequence % 12) / 12f, 0.8f, 1f); life = 4f; break;
                case "Bubble Storm": place += random * 0.5f; velocity = Vector3.up * 0.35f + random * 0.18f; color = new Color(0.45f, 0.85f, 1f); life = 3f; break;
                case "Rainbow Emitter": place += new Vector3(Mathf.Cos(phase), 0f, Mathf.Sin(phase)) * 0.35f; velocity = new Vector3(Mathf.Cos(phase), 0.5f, Mathf.Sin(phase)); color = Color.HSVToRGB((sequence % 32) / 32f, 0.8f, 1f); break;
                case "Meteor Shower FX": place += new Vector3(random.x * 1.4f, 1.1f, random.z * 1.4f); velocity = new Vector3(-1f, -2.3f, 0.5f); color = new Color(1f, 0.35f, 0.05f); life = 1.2f; break;
                case "Star Emitter": place += random * 0.4f; velocity = random * 0.6f; color = new Color(1f, 0.9f, 0.25f); break;
                case "Leaf Storm": place += new Vector3(random.x, 0.6f, random.z); velocity = new Vector3(0.2f, -0.5f, 0.1f); color = new Color(0.35f, 0.8f, 0.2f); life = 3f; break;
                case "Firefly Emitter": place += random * 0.8f; velocity = random * 0.2f; color = new Color(0.9f, 1f, 0.25f); life = 3f; break;
                case "Pixel Burst": place += random * 0.15f; velocity = random * 1.8f; color = Color.HSVToRGB((sequence % 16) / 16f, 0.6f, 1f); life = 0.8f; break;
                case "Heart Fountain": place = origin + Vector3.up * 0.5f; velocity = Vector3.up * 0.9f + random * 0.3f; color = new Color(1f, 0.2f, 0.5f); break;
                case "Flower Emitter": place += random * 0.4f; velocity = Vector3.up * 0.4f + random * 0.2f; color = new Color(1f, 0.5f, 0.7f); break;
                case "Smoke Emitter": place = origin + Vector3.up * 0.4f; velocity = Vector3.up * 0.55f + random * 0.25f; color = new Color(0.45f, 0.45f, 0.5f); life = 2.5f; break;
                case "Particle Vortex": place += new Vector3(Mathf.Cos(phase), 0f, Mathf.Sin(phase)) * 0.6f; velocity = Vector3.zero; color = Color.HSVToRGB((sequence % 32) / 32f, 0.8f, 1f); break;
            }
            piece.Born = now; piece.Life = life; piece.Velocity = velocity; piece.Phase = phase;
            transform.position = place;
            CreativeTools.Paint(piece.Renderer, color);
            piece.Object.SetActive(true);
        }
    }
}
