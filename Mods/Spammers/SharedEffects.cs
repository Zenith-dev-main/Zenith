// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Photon.Pun;
using UnityEngine;
using Zenith.Libraries;
using Zenith.Mods.Preview;
using Zenith.Mods.Safety;
using Zenith.Core.Managers;
using Hashtable = ExitGames.Client.Photon.Hashtable;
using Object = UnityEngine.Object;

namespace Zenith.Mods.Spammers;

internal sealed class SharedEffects : BetaFeature
{
    private const string MaskKey = "zenith.sharedfx.mask.v1", ReceiveKey = "zenith.sharedfx.receive.v1";
    private static readonly string[] Names = { "Shared Celebration", "Shared Fireflies", "Shared Aura", "Shared Trails", "Shared Emotes", "Shared Snowfall", "Shared Drawing", "Shared Props", "Shared Waypoints", "Shared Rhythm" };
    private static int mask, sentMask = -1;
    private static bool receiving = true, sentReceive;
    private readonly Dictionary<int, GameObject> visuals = new();
    private readonly Dictionary<int, LineRenderer> lines = new();
    private readonly Dictionary<int, Vector3[]> paths = new();
    private readonly Dictionary<int, TextMesh> emotes = new();
    private readonly List<int> stale = new();
    private GameObject? localPreview;
    private int index;
    private float nextScan, nextPublish;

    internal static bool Receiving => receiving;
    internal static void SetReceiving(bool value)
    {
        receiving = value;
        sentMask = -1;
    }

    protected override void Setup()
    {
        index = Array.IndexOf(Names, Mode);
        if (index >= 0) mask |= 1 << index;
        sentMask = -1;
        localPreview = Shape(Mode + " Preview", index is 7 or 8 ? PrimitiveType.Cube : PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.1f);
        localPreview.SetActive(false);
    }

    protected override void Tick()
    {
        float now = Time.unscaledTime;
        Publish(now);
        if (now < nextScan) return;
        nextScan = now + 0.1f;
        if (!PhotonNetwork.InRoom)
        {
            Clear();
            if (localPreview != null)
            {
                localPreview.SetActive(true);
                localPreview.transform.position = CreativeTools.Head.position + Vector3.up * (0.3f + Mathf.Sin(now * 3f) * 0.1f);
                CreativeTools.Paint(localPreview.GetComponent<Renderer>(), index is 1 or 5 ? Color.white : CreativeTools.Theme);
            }
            return;
        }
        if (localPreview != null) localPreview.SetActive(false);
        if (!receiving || VRRigCache.ActiveRigs == null)
        {
            Clear();
            return;
        }
        stale.Clear();
        foreach (int actor in visuals.Keys) stale.Add(actor);
        int count = 0;
        foreach (VRRig rig in VRRigCache.ActiveRigs)
        {
            if (rig == null || !rig.gameObject.activeInHierarchy || rig.Creator == null || count >= 32) continue;
            int actor = rig.Creator.ActorNumber;
            if (PreviewLimits.Blocked(actor) || rig.head?.rigTarget == null || PhotonNetwork.CurrentRoom == null || !PhotonNetwork.CurrentRoom.Players.TryGetValue(actor, out var player)) continue;
            if (!player.CustomProperties.TryGetValue(MaskKey, out var state) || state is not int bits || bits < 0 || bits > 1023 || (bits & (1 << index)) == 0) continue;
            Vector3 head = rig.head.rigTarget.position;
            if (!CreativeTools.Finite(head) || (head - CreativeTools.Head.position).sqrMagnitude > 400f) continue;
            count++;
            stale.Remove(actor);
            if (!visuals.TryGetValue(actor, out GameObject? obj))
            {
                PrimitiveType type = index is 7 or 8 ? PrimitiveType.Cube : PrimitiveType.Sphere;
                obj = Shape(Mode, type, head, Vector3.one * 0.08f);
                visuals.Add(actor, obj);
                if (index == 4)
                {
                    TextMesh emote = Label("♥", head + Vector3.up * 0.5f, 0.06f);
                    emotes.Add(actor, emote);
                    obj.SetActive(false);
                }
                if (index is 3 or 6)
                {
                    LineRenderer line = Line(Mode, 12);
                    line.startColor = line.endColor = CreativeTools.Theme;
                    line.startWidth = line.endWidth = 0.016f;
                    lines.Add(actor, line);
                    var path = new Vector3[12];
                    for (int i = 0; i < path.Length; i++) path[i] = head;
                    paths.Add(actor, path);
                }
            }
            float wave = Mathf.Sin(now * (index == 9 ? 6f : 2f) + actor);
            Vector3 position = head + Vector3.up * 0.32f;
            Color color = CreativeTools.Theme;
            float size = 0.09f;
            switch (index)
            {
                case 0: position += new Vector3(Mathf.Cos(now * 3f), wave * 0.2f, Mathf.Sin(now * 3f)) * 0.35f; color = Color.HSVToRGB((now * 0.15f) % 1f, 0.8f, 1f); break;
                case 1: position += new Vector3(Mathf.Sin(now * 2f + actor), wave * 0.4f, Mathf.Cos(now * 1.8f)) * 0.45f; color = Color.yellow; size = 0.045f; break;
                case 2: position += new Vector3(Mathf.Cos(now * 2f), 0f, Mathf.Sin(now * 2f)) * 0.4f; size = 0.12f; break;
                case 3: position = rig.transform.position - rig.transform.forward * 0.5f + Vector3.up * 0.3f; color = Color.cyan; break;
                case 4: position += Vector3.up * 0.13f; color = Color.magenta; size = 0.16f; break;
                case 5: position += new Vector3(Mathf.Sin(now + actor) * 0.55f, 0.25f - (now * 0.5f) % 0.8f, 0f); color = Color.white; break;
                case 6: position = rig.rightHand.rigTarget != null ? rig.rightHand.rigTarget.position - rig.rightHand.rigTarget.forward * 0.2f : position; color = Color.green; break;
                case 7: position += new Vector3(0.25f, wave * 0.08f, 0f); size = 0.15f; break;
                case 8: position = rig.transform.position + rig.transform.forward * 1.3f + Vector3.up * 0.2f; color = Color.yellow; size = 0.13f; break;
                case 9: size = 0.07f + (wave + 1f) * 0.05f; color = Color.HSVToRGB((now * 0.25f) % 1f, 0.6f, 1f); break;
            }
            if (emotes.TryGetValue(actor, out TextMesh? emoteText))
            {
                emoteText.transform.position = position;
                emoteText.transform.rotation = Quaternion.LookRotation(emoteText.transform.position - CreativeTools.Head.position);
            }
            else
            {
                obj.transform.position = position;
                obj.transform.localScale = Vector3.one * size;
                obj.transform.Rotate(0f, 12f, 0f, Space.Self);
                CreativeTools.Paint(obj.GetComponent<Renderer>(), color);
            }
            if (lines.TryGetValue(actor, out LineRenderer? trail) && paths.TryGetValue(actor, out Vector3[]? points))
            {
                for (int i = points.Length - 1; i > 0; i--) points[i] = points[i - 1];
                points[0] = index == 6 && rig.rightHand.rigTarget != null ? rig.rightHand.rigTarget.position : rig.transform.position;
                for (int i = 0; i < points.Length; i++) trail.SetPosition(i, points[i]);
            }
        }
        foreach (int actor in stale)
        {
            GameObject obj = visuals[actor];
            Objects.Remove(obj);
            Object.Destroy(obj);
            visuals.Remove(actor);
            if (lines.Remove(actor, out LineRenderer? line)) { Objects.Remove(line.gameObject); Object.Destroy(line.gameObject); }
            paths.Remove(actor);
            if (emotes.Remove(actor, out TextMesh? emote)) { Objects.Remove(emote.gameObject); Object.Destroy(emote.gameObject); }
        }
    }

    private void Publish(float now)
    {
        if (!PhotonNetwork.InRoom || PhotonNetwork.LocalPlayer == null || now < nextPublish || sentMask == mask && sentReceive == receiving) return;
        nextPublish = now + 0.5f;
        if (!NetworkSafety.TryRPC()) return;
        if (PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { [MaskKey] = mask, [ReceiveKey] = receiving }))
        {
            sentMask = mask;
            sentReceive = receiving;
        }
    }

    private void Clear()
    {
        foreach (GameObject obj in visuals.Values) { Objects.Remove(obj); Object.Destroy(obj); }
        foreach (LineRenderer line in lines.Values) { Objects.Remove(line.gameObject); Object.Destroy(line.gameObject); }
        foreach (TextMesh emote in emotes.Values) { Objects.Remove(emote.gameObject); Object.Destroy(emote.gameObject); }
        visuals.Clear();
        lines.Clear();
        paths.Clear();
        emotes.Clear();
    }

    protected override void Cleanup()
    {
        Clear();
        if (index >= 0) mask &= ~(1 << index);
        sentMask = -1;
        if (PhotonNetwork.InRoom && PhotonNetwork.LocalPlayer != null && NetworkSafety.TryRPC())
            PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { [MaskKey] = mask, [ReceiveKey] = receiving });
    }
}
