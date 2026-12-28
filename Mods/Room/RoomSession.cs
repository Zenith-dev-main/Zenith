// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections;
using Zenith.Libraries.Notifications;
using Zenith.Core.Managers;
using Zenith.Stuff;
using GorillaNetworking;
using Photon.Pun;
using UnityEngine;
using System.Security.Cryptography;

namespace Zenith.Mods.Room;

public sealed class RoomSession : MonoBehaviourPunCallbacks
{
    private static RoomSession? instance;
    private static string lastRoom = "";
    private Coroutine? queued;
    private static bool currentMap = true;

    private void Awake()
    {
        instance = this;
        RememberRoom();
    }

    public override void OnJoinedRoom() => RememberRoom();

    private static void RememberRoom()
    {
        if (PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null)
            lastRoom = PhotonNetwork.CurrentRoom.Name;
    }

    internal static void Reconnect()
    {
        RememberRoom();
        Queue(lastRoom, true);
    }

    internal static void JoinLastRoom() => Queue(lastRoom);
    internal static void JoinRoom(string code) => Queue(code);

    internal static void Create(bool isPublic)
    {
        if (instance == null || PhotonNetworkController.Instance == null || NetworkSystem.Instance == null)
        {
            NotifyLib.SendNotificationALL("The room network is not ready.", 3500);
            return;
        }
        var trigger = PhotonNetworkController.Instance.currentJoinTrigger;
        if (trigger == null || !trigger.isActiveAndEnabled || trigger.isSubsOnly || ZoneManagement.instance == null || !ZoneManagement.instance.IsZoneActive(trigger.zone))
        {
            NotifyLib.SendNotificationALL("Select an available map before creating a room.", 3500);
            return;
        }
        const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        var bytes = new byte[8];
        using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
        var chars = new char[8];
        for (int i = 0; i < chars.Length; i++) chars[i] = alphabet[bytes[i] % alphabet.Length];
        string code = new(chars);
        Cancel();
        instance.queued = instance.StartCoroutine(instance.CreateRoom(code, trigger, isPublic));
    }

    private IEnumerator CreateRoom(string code, GorillaNetworkJoinTrigger trigger, bool isPublic)
    {
        yield return null;
        var network = NetworkSystem.Instance;
        if (network == null) { queued = null; yield break; }
        float deadline = Time.unscaledTime + 20f;
        if (PhotonNetwork.IsConnected) PhotonNetwork.Disconnect();
        while ((PhotonNetwork.IsConnected || network.netState != NetSystemState.Idle) && Time.unscaledTime < deadline) yield return null;
        queued = null;
        if (PhotonNetwork.IsConnected || network.netState != NetSystemState.Idle || ZoneManagement.instance == null || !ZoneManagement.instance.IsZoneActive(trigger.zone))
        {
            NotifyLib.SendNotificationALL("Could not create the room. Try again.", 3500);
            yield break;
        }
        var config = new RoomConfig
        {
            isPublic = isPublic,
            isJoinable = true,
            createIfMissing = true,
            MaxPlayers = 10,
            CustomProps = new ExitGames.Client.Photon.Hashtable { { "gameMode", trigger.GetFullDesiredGameModeString() } }
        };
        if (!isPublic) GUIUtility.systemCopyBuffer = code;
        NotifyLib.SendNotificationALL((isPublic ? "Creating public room " : "Creating private room ") + code + (isPublic ? "" : " (code copied)"), 4000);
        network.ConnectToRoom(code, config);
    }

    [MenuButton("Join Random: Current Map", ButtonType.Toggle, Category = "Settings", Order = 245, DefaultEnabled = true, runOption = RunOption.Once, Notify = false)]
    public static void CurrentMapOn() => currentMap = true;
    [MenuDisable("Join Random: Current Map")]
    public static void CurrentMapOff() => currentMap = false;

    internal static void JoinRandom()
    {
        var controller = PhotonNetworkController.Instance;
        if (instance == null || controller == null) return;
        GorillaNetworkJoinTrigger? trigger = null;
        if (!currentMap) trigger = GorillaComputer.instance?.GetJoinTriggerForZone("forest");
        else
        {
            var candidate = controller.currentJoinTrigger;
            if (candidate != null && candidate.isActiveAndEnabled && !candidate.isSubsOnly && ZoneManagement.instance != null && ZoneManagement.instance.IsZoneActive(candidate.zone)) trigger = candidate;
            if (trigger == null)
                foreach (var item in UnityEngine.Object.FindObjectsByType<GorillaNetworkJoinTrigger>(FindObjectsSortMode.None))
                    if (item != null && item.isActiveAndEnabled && ZoneManagement.instance != null && ZoneManagement.instance.IsZoneActive(item.zone) && !item.isSubsOnly) { trigger = item; break; }
        }
        if (trigger == null)
        {
            NotifyLib.SendNotificationALL("No public room join is available for this map.", 4000);
            return;
        }
        Cancel();
        instance.queued = instance.StartCoroutine(instance.Join("", trigger, currentMap));
    }

    private static void Queue(string code, bool reconnect = false)
    {
        if (instance == null || string.IsNullOrWhiteSpace(code))
        {
            NotifyLib.SendNotificationALL("No previous room is available this session.", 3500);
            return;
        }
        Cancel();
        if (!reconnect && PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom?.Name == code)
        {
            NotifyLib.SendNotificationALL("You are already in that room.", 3000);
            return;
        }
        instance.queued = instance.StartCoroutine(instance.Join(code));
    }

    private IEnumerator Join(string code, GorillaNetworkJoinTrigger? publicTrigger = null, bool requireActiveZone = false)
    {
        yield return null;
        var network = NetworkSystem.Instance;
        if (network == null)
        {
            NotifyLib.SendNotificationALL("The room network is not ready.", 3500);
            queued = null;
            yield break;
        }

        float deadline = Time.unscaledTime + 20f;
        if (PhotonNetwork.IsConnected) PhotonNetwork.Disconnect();

        while ((PhotonNetwork.IsConnected || network.netState != NetSystemState.Idle) && Time.unscaledTime < deadline) yield return null;
        if (PhotonNetwork.IsConnected || network.netState != NetSystemState.Idle || PhotonNetworkController.Instance == null)
        {
            NotifyLib.SendNotificationALL("Reconnect timed out waiting for the network.", 4000);
            queued = null;
            yield break;
        }

        float readyAt = Time.unscaledTime + 0.5f;
        while (Time.unscaledTime < readyAt) yield return null;
        queued = null;
        if (PhotonNetworkController.Instance == null) { NotifyLib.SendNotificationALL("The room network is no longer available.", 3500); yield break; }
        if (requireActiveZone && (publicTrigger == null || ZoneManagement.instance == null || !ZoneManagement.instance.IsZoneActive(publicTrigger.zone)))
        {
            NotifyLib.SendNotificationALL("The selected map is no longer available.", 3500);
            yield break;
        }
        if (code.Length > 0) PhotonNetworkController.Instance.AttemptToAutoJoinSpecificRoom(code, JoinType.Solo);
        else if (publicTrigger != null) PhotonNetworkController.Instance.AttemptToJoinPublicRoom(publicTrigger, JoinType.Solo);
        else NotifyLib.SendNotificationALL("The selected map is no longer available.", 3500);
    }

    internal static void Cancel()
    {
        if (instance == null || instance.queued == null) return;
        instance.StopCoroutine(instance.queued);
        instance.queued = null;
    }

    private void OnDestroy()
    {
        Cancel();
        if (instance == this) instance = null;
    }
}
