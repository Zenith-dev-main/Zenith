// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using GorillaLocomotion;
using Photon.Pun;
using UnityEngine;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;
using Object = UnityEngine.Object;

namespace Zenith.Mods.Safety;

internal static class AntiReport
{
    private const string Custom = "Custom Anti-Report", Disconnect = "Anti Report Disconnect", Alert = "Report Proximity Alert";
    private static readonly List<GameObject> zones = new();
    private static Material? material;
    private static Photon.Realtime.Room? room;
    private static GorillaPlayerScoreboardLine? anchor;
    private static Vector3 savedPosition;
    private static bool contact;
    private static float nextScan, nextAction, nextZone;
    private static float Range => ButtonManager.GetButton("Report Alert Range")?.OptionIndex switch { 1 => 0.7f, 2 => 1.5f, _ => 0.35f };

    [MenuButton(Custom, ButtonType.Toggle, Category = "Safety", Order = 15,
        Description = "React to hands near your scoreboard report button. Proximity alone cannot confirm a report.")]
    public static void Check() => Scan(ButtonManager.GetButton("Anti-Report Method")?.OptionIndex ?? 0);

    [MenuEnable(Custom)]
    public static void EnableCustom() => Select(Custom);

    [MenuButton("Anti-Report Method", ButtonType.Option, Category = "Safety", Order = 16,
        Options = new[] { "Alert", "Disconnect", "Teleport Back" }, Description = "Choose how Custom Anti-Report reacts to nearby hands")]
    public static void ChangeMethod() => Reset();

    [MenuButton(Disconnect, ButtonType.Toggle, Category = "Safety", Order = 17,
        Description = "Leave the room when another player's hand approaches your report button")]
    public static void CheckDisconnect() => Scan(1);

    [MenuEnable(Disconnect)]
    public static void EnableDisconnect() => Select(Disconnect);

    [MenuButton(Alert, ButtonType.Toggle, Category = "Safety", Order = 18,
        Description = "Show a local alert when another player's hand approaches your report button")]
    public static void CheckAlert() => Scan(0);

    [MenuEnable(Alert)]
    public static void EnableAlert() => Select(Alert);

    [MenuButton("Report Alert Range", ButtonType.Option, Category = "Safety", Order = 19,
        Options = new[] { "0.35m", "0.7m", "1.5m" }, Description = "Set the distance for report alerts and zones")]
    public static void ChangeRange() => nextZone = 0f;

    [MenuButton("Visualize Report Zone", ButtonType.Toggle, Category = "Safety", Order = 20,
        Description = "Show the detection radius around your scoreboard report buttons")]
    public static void ShowZones()
    {
        if (Time.unscaledTime < nextZone) return;
        nextZone = Time.unscaledTime + 0.25f;
        var lines = GorillaScoreboardTotalUpdater.allScoreboardLines;
        var local = LocalPlayer();
        int count = 0;
        if (local != null && lines != null)
        {
            float radius = Range;
            foreach (var line in lines)
            {
                if (!Mine(line, local)) continue;
                if (count == zones.Count) zones.Add(CreateZone());
                if (zones[count] == null) zones[count] = CreateZone();
                var zone = zones[count++].transform;
                zone.position = line.reportButton.transform.position;
                zone.localScale = Vector3.one * (radius * 2f);
            }
        }
        TrimZones(count);
    }

    [MenuDisable("Visualize Report Zone")]
    public static void ClearZones()
    {
        nextZone = 0f;
        TrimZones(0);
    }

    private static void Select(string button)
    {
        if (button != Custom) ButtonManager.SetEnabled(Custom, false);
        if (button != Disconnect) ButtonManager.SetEnabled(Disconnect, false);
        if (button != Alert) ButtonManager.SetEnabled(Alert, false);
        Reset();
    }

    [MenuDisable(Custom)]
    public static void Reset()
    {
        nextScan = nextAction = 0f;
        contact = false;
        anchor = null;
        room = null;
    }

    [MenuDisable(Disconnect)]
    public static void StopDisconnect() => Reset();

    [MenuDisable(Alert)]
    public static void StopAlert() => Reset();

    private static NetPlayer? LocalPlayer()
    {
        var network = NetworkSystem.Instance;
        return network != null && network.InRoom && PhotonNetwork.InRoom ? network.LocalPlayer : null;
    }

    private static bool Mine(GorillaPlayerScoreboardLine line, NetPlayer local)
    {
        if (line == null || !line.gameObject.activeInHierarchy || line.reportButton == null || line.linePlayer == null) return false;
        return line.linePlayer.IsLocal || ReferenceEquals(line.linePlayer, local) ||
               !string.IsNullOrEmpty(local.UserId) && line.linePlayer.UserId == local.UserId;
    }

    private static void Scan(int method)
    {
        float now = Time.unscaledTime;
        if (now < nextScan) return;
        var current = PhotonNetwork.CurrentRoom;
        if (!ReferenceEquals(room, current))
        {
            Reset();
            room = current;
        }
        nextScan = now + 0.1f;
        var local = LocalPlayer();
        var lines = GorillaScoreboardTotalUpdater.allScoreboardLines;
        if (local == null || current == null || lines == null)
        {
            contact = false;
            anchor = null;
            return;
        }

        var collider = method == 2 && PortTools.Ready ? GTPlayer.Instance.bodyCollider : null;
        Vector3 body = collider != null ? collider.transform.position : default;
        bool away = collider != null && CreativeTools.Finite(body), anchorVisible = false;
        GorillaPlayerScoreboardLine? first = null;
        VRRig? nearby = null;
        float distance = Range;
        foreach (var line in lines)
        {
            if (!Mine(line, local)) continue;
            first ??= line;
            if (line == anchor) anchorVisible = true;
            Vector3 point = line.reportButton.transform.position;
            if (away && (point - body).sqrMagnitude < 16f) away = false;
            if (nearby == null) nearby = Nearby(point, distance * distance);
        }
        if (!anchorVisible) anchor = null;
        if (away && first != null && nearby == null)
        {
            savedPosition = body;
            anchor = first;
        }

        if (nearby == null) { contact = false; return; }
        if (contact || now < nextAction) return;
        contact = true;
        nextAction = now + (method == 0 ? 4f : 3f);
        string name = (nearby.Creator?.NickName ?? "Another player").Replace("<", "").Replace(">", "").Replace("\r", " ").Replace("\n", " ");
        string message = name + " near your report button. Proximity only.";
        if (method == 1)
        {
            NetworkSafety.Leave();
            message += " Leaving room.";
        }
        else if (method == 2)
        {
            if (anchor != null && collider != null)
            {
                PortTools.Teleport(savedPosition);
                message += " Returned to your saved position.";
            }
            else message += " No position saved away from the boards yet.";
        }
        SafetyMods.Warning(message);
    }

    private static VRRig? Nearby(Vector3 point, float range)
    {
        var rigs = VRRigCache.ActiveRigs;
        if (rigs == null) return null;
        for (int i = 0; i < rigs.Count; i++)
        {
            var rig = rigs[i];
            if (rig == null || rig == VRRig.LocalRig || rig.isLocal || rig.isOfflineVRRig || !rig.gameObject.activeInHierarchy) continue;
            if (Near(rig.leftHandTransform, rig.leftHand, point, range) || Near(rig.rightHandTransform, rig.rightHand, point, range)) return rig;
        }
        return null;
    }

    private static bool Near(Transform hand, VRMap map, Vector3 point, float range) =>
        hand != null && ((hand.position - point).sqrMagnitude <= range ||
            map != null && map.syncPos != Vector3.zero && (map.syncPos - point).sqrMagnitude <= range);

    private static GameObject CreateZone()
    {
        if (material == null)
        {
            Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
            if (shader == null) throw new InvalidOperationException("No report zone shader available.");
            material = new Material(shader) { color = new Color(1f, 0.15f, 0.25f, 0.16f) };
        }
        var zone = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        zone.name = "Zenith Report Zone";
        zone.layer = 2;
        var collider = zone.GetComponent<Collider>();
        collider.enabled = false;
        Object.Destroy(collider);
        zone.GetComponent<Renderer>().sharedMaterial = material;
        return zone;
    }

    private static void TrimZones(int count)
    {
        for (int i = zones.Count - 1; i >= count; i--)
        {
            if (zones[i] != null) Object.Destroy(zones[i]);
            zones.RemoveAt(i);
        }
        if (count != 0 || material == null) return;
        Object.Destroy(material);
        material = null;
    }
}
