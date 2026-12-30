// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using Zenith.Libraries;
using Object = UnityEngine.Object;

namespace Zenith.Mods.Spammers;

internal static class LocalProjectileFallback
{
    private const int Limit = 16;
    private static readonly GameObject[] Shots = new GameObject[Limit];
    private static readonly Vector3[] Velocities = new Vector3[Limit];
    private static readonly float[] Expires = new float[Limit];
    private static readonly bool[] Water = new bool[Limit];
    private static readonly CreativeTools.Session Session = new();
    private static GameObject? root;
    private static int next;

    internal static void Spawn(bool water, Vector3 position, Vector3 velocity)
    {
        if (!CreativeTools.Ready || !CreativeTools.Finite(position) || !CreativeTools.Finite(velocity)) return;
        Prepare();
        int index = next++ % Limit;
        GameObject shot = Shots[index];
        shot.transform.position = position;
        shot.transform.localScale = Vector3.one * (water ? .085f : .07f);
        CreativeTools.Paint(shot.GetComponent<Renderer>(), water ? new Color(.25f, .75f, 1f) : Color.white);
        Velocities[index] = Vector3.ClampMagnitude(velocity, 20f);
        Expires[index] = Time.unscaledTime + 2f;
        Water[index] = water;
        shot.SetActive(true);
    }

    private static void Prepare()
    {
        if (root != null) return;
        root = new GameObject("Zenith Local Projectiles");
        Object.DontDestroyOnLoad(root);
        for (int i = 0; i < Limit; i++)
        {
            Shots[i] = CreativeTools.Marker("Local Projectile", .07f).gameObject;
            Shots[i].transform.SetParent(root.transform, true);
            Shots[i].SetActive(false);
        }
        Session.Changed();
        PortTools.Register(Clear, Tick);
    }

    private static void Tick()
    {
        if (Session.Changed())
        {
            foreach (GameObject shot in Shots) if (shot != null) shot.SetActive(false);
            return;
        }
        float dt = Mathf.Min(Time.deltaTime, .05f);
        for (int i = 0; i < Limit; i++)
        {
            GameObject shot = Shots[i];
            if (shot == null || !shot.activeSelf) continue;
            if (Time.unscaledTime >= Expires[i]) { shot.SetActive(false); continue; }
            Vector3 start = shot.transform.position;
            Vector3 end = start + Velocities[i] * dt;
            if (Physics.Linecast(start, end, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (Water[i]) WaterEffects.Splash(hit.point, Quaternion.FromToRotation(Vector3.up, hit.normal), .5f, Local: true);
                shot.SetActive(false);
                continue;
            }
            shot.transform.position = end;
            Velocities[i] += Physics.gravity * dt;
        }
    }

    private static void Clear()
    {
        if (root != null) Object.Destroy(root);
        root = null;
        Array.Clear(Shots, 0, Limit);
    }
}
