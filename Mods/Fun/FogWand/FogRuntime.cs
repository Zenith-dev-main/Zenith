// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Mods.Preview;
using Zenith.Mods.Safety;
using Hashtable = ExitGames.Client.Photon.Hashtable;
using PhotonPlayer = Photon.Realtime.Player;
using PhotonRoom = Photon.Realtime.Room;

namespace Zenith.Mods.Fun;

internal sealed class FogRuntime : MonoBehaviourPunCallbacks
{
    private const string StateKey = "zenith.fog-wand.v1";
    private sealed class Peer
    {
        internal readonly PhotonPlayer Player;
        internal VRRig? Rig;
        internal Transform? Hand;
        internal FogModel? Model;
        internal FogMist? Mist;
        internal int Sequence = -1, HandIndex;
        internal bool Equipped, BurstStarted;
        internal float Until, NextBurst;
        internal Peer(PhotonPlayer player) => Player = player;
        internal void Clear()
        {
            Model?.Dispose();
            Mist?.Dispose();
            Model = null;
            Mist = null;
            Rig = null;
            Hand = null;
            Until = 0;
            BurstStarted = false;
        }
    }

    private readonly Dictionary<int, Peer> peers = new();
    private readonly List<int> stale = new();
    private readonly CreativeTools.Session session = new();
    private FogModel? model;
    private FogMist? mist;
    private PhotonRoom? room;
    private bool held, wasEquipped, shared, dirty, burstStarted, primed;
    private int sequence, sentHand = -1, lastSeconds = -1;
    private float until, cooldownUntil, nextScan, nextPublish;

    private void Awake() => PortTools.Register(Cleanup);

    private void Update()
    {
        float now = Time.unscaledTime;
        bool changed = session.Changed();
        if (primed && changed)
        {
            ClearLocal();
            until = 0;
            dirty = true;
        }
        primed = true;
        PhotonRoom? current = PhotonNetwork.InRoom ? PhotonNetwork.CurrentRoom : null;
        if (!ReferenceEquals(current, room)) ResetRoom(current);
        bool equipped = FogWand.Equipped;
        bool sharing = FogWand.Networked;
        if (equipped != wasEquipped)
        {
            wasEquipped = equipped;
            dirty = true;
            if (!equipped) { ClearLocal(); until = 0; lastSeconds = -1; FogWand.Status(-1); }
        }
        if (!sharing && peers.Count > 0) ClearPeers();
        if (shared != (equipped && sharing) || sentHand != FogWand.Hand) dirty = true;
        if (room != null)
        {
            Publish(now, equipped && sharing);
            if (sharing && now >= nextScan) { nextScan = now + 0.5f; Scan(now); }
            if (sharing) TickPeers(now);
        }
        if (!equipped) return;
        if (!CreativeTools.Ready)
        {
            model?.Show(false);
            held = Input();
            return;
        }
        Transform hand = FogWand.Hand == 0 ? CreativeTools.Right : CreativeTools.Left;
        if (model == null || !model.Valid)
        {
            try
            {
                model = new FogModel(transform, CreativeTools.Theme);
                mist = new FogMist(transform, "Zenith Fog Wand Mist");
            }
            catch (Exception ex)
            {
                ClearLocal();
                Debug.LogWarning("[Zenith] Fog Wand: " + ex.Message);
                ButtonManager.SetEnabled(FogWand.Name, false);
                return;
            }
        }
        bool input = Input();
        if (Core.Main.IsMenuOpen || Core.Main.TextInputActive || !Application.isFocused) held = input;
        else if (CreativeTools.Pressed(input, ref held) && now >= cooldownUntil)
        {
            until = now + FogWand.Duration;
            cooldownUntil = now + Mathf.Max(FogWand.Cooldown, FogWand.Duration);
            burstStarted = true;
            dirty = true;
        }
        bool active = now < until;
        model.Pose(hand, Mathf.Abs(hand.lossyScale.y), active);
        mist?.TickBurst(model.Tip, model.Direction, Vector3.up, FogWand.Intensity,
            Mathf.Clamp(Time.deltaTime, 0, 0.1f), active, burstStarted);
        burstStarted = false;
        int seconds = Mathf.CeilToInt(Mathf.Max(0, cooldownUntil - now));
        if (seconds != lastSeconds) { lastSeconds = seconds; FogWand.Status(seconds); }
    }

    private static bool Input() => InputLib.RightControllerAButton ||
        ModInput.DesktopAllowed && Keyboard.current?.spaceKey.isPressed == true;

    private void Publish(float now, bool equipped)
    {
        if (!dirty || now < nextPublish || (!equipped && !shared)) return;
        if (!NetworkSafety.TryRPC()) { nextPublish = now + 0.5f; return; }
        var player = PhotonNetwork.LocalPlayer;
        if (player == null || sequence == int.MaxValue) return;
        int duration = equipped ? Mathf.Clamp(Mathf.RoundToInt((until - now) * 1000f), 0, FogProtocol.MaxActiveMs) : 0;
        int[] state = FogProtocol.Encode(sequence + 1, equipped, duration > 0, FogWand.Hand, duration);
        if (!player.SetCustomProperties(new Hashtable { [StateKey] = state })) { nextPublish = now + 0.5f; return; }
        sequence++;
        shared = equipped;
        sentHand = FogWand.Hand;
        dirty = false;
        nextPublish = now + 0.5f;
    }

    private void Scan(float now)
    {
        if (room == null) return;
        stale.Clear();
        foreach (var pair in peers)
            if (!room.Players.TryGetValue(pair.Key, out var player) || !ReferenceEquals(player, pair.Value.Player) || PreviewLimits.Blocked(pair.Key))
                stale.Add(pair.Key);
        foreach (int actor in stale) { peers[actor].Clear(); peers.Remove(actor); }
        foreach (var pair in room.Players)
        {
            PhotonPlayer player = pair.Value;
            if (player.IsLocal || PreviewLimits.Blocked(pair.Key)) continue;
            if (!peers.TryGetValue(pair.Key, out var peer))
            {
                if (peers.Count >= 32 || !player.CustomProperties.TryGetValue(StateKey, out var raw) || !FogProtocol.TryDecode(raw, out var state)) continue;
                peer = new Peer(player);
                peers.Add(pair.Key, peer);
                Apply(peer, state, now);
            }
            VRRig? rig = null;
            foreach (var candidate in VRRigCache.ActiveRigs)
                if (candidate != null && candidate.Creator?.ActorNumber == pair.Key) { rig = candidate; break; }
            if (peer.Rig != null && !ReferenceEquals(peer.Rig, rig)) peer.Clear();
            peer.Rig = rig;
            peer.Hand = peer.HandIndex == 0 ? rig?.rightHandTransform : rig?.leftHandTransform;
        }
    }

    private static void Apply(Peer peer, FogProtocol.State state, float now)
    {
        if (state.Sequence <= peer.Sequence) return;
        peer.Sequence = state.Sequence;
        peer.Equipped = state.Equipped;
        peer.HandIndex = state.Hand;
        peer.Hand = state.Hand == 0 ? peer.Rig?.rightHandTransform : peer.Rig?.leftHandTransform;
        if (!state.Equipped) { peer.Clear(); return; }
        if (now >= peer.NextBurst && FogProtocol.FreshBurst(state, PhotonNetwork.ServerTimestamp, out float remaining))
        {
            peer.Until = now + remaining;
            peer.NextBurst = now + 6f;
            peer.BurstStarted = true;
        }
    }

    private void TickPeers(float now)
    {
        foreach (var pair in peers)
        {
            Peer peer = pair.Value;
            if (!peer.Equipped || PreviewLimits.Blocked(pair.Key)) { peer.Clear(); continue; }
            if (peer.Rig == null || peer.Hand == null || !peer.Rig.gameObject.activeInHierarchy)
            { peer.Model?.Show(false); continue; }
            try
            {
                peer.Model ??= new FogModel(transform, peer.Rig.playerColor);
                peer.Mist ??= new FogMist(transform, "Zenith Shared Fog Wand Mist");
                bool active = now < peer.Until;
                peer.Model.Pose(peer.Hand, Mathf.Abs(peer.Rig.transform.lossyScale.y), active);
                peer.Mist.TickBurst(peer.Model.Tip, peer.Model.Direction, Vector3.up, 1f,
                    Mathf.Clamp(Time.deltaTime, 0, 0.1f), active, peer.BurstStarted);
                peer.BurstStarted = false;
            }
            catch (Exception ex)
            {
                peer.Clear();
                peer.Equipped = false;
                Debug.LogWarning("[Zenith] Shared Fog Wand: " + ex.Message);
            }
        }
    }

    private void ResetRoom(PhotonRoom? current)
    {
        ClearPeers();
        ClearLocal();
        until = 0;
        room = current;
        shared = false;
        dirty = true;
        sentHand = -1;
        nextScan = nextPublish = 0;
        var player = PhotonNetwork.LocalPlayer;
        if (player != null && player.CustomProperties.TryGetValue(StateKey, out var raw) && FogProtocol.TryDecode(raw, out var state))
        {
            sequence = Mathf.Max(sequence, state.Sequence);
            shared = state.Equipped;
        }
    }

    private void ClearLocal()
    {
        model?.Dispose();
        mist?.Dispose();
        model = null;
        mist = null;
        held = false;
        burstStarted = false;
    }

    private void ClearPeers()
    {
        foreach (var peer in peers.Values) peer.Clear();
        peers.Clear();
        stale.Clear();
    }

    private void Cleanup()
    {
        ClearLocal();
        ClearPeers();
        until = 0;
    }

    public override void OnPlayerPropertiesUpdate(PhotonPlayer player, Hashtable properties)
    {
        if (!FogWand.Networked || player.IsLocal || PreviewLimits.Blocked(player.ActorNumber) ||
            !ReferenceEquals(room, PhotonNetwork.CurrentRoom) || room == null ||
            !room.Players.TryGetValue(player.ActorNumber, out var current) || !ReferenceEquals(current, player) ||
            !properties.TryGetValue(StateKey, out var raw) || !FogProtocol.TryDecode(raw, out var state)) return;
        if (peers.TryGetValue(player.ActorNumber, out var peer)) Apply(peer, state, Time.unscaledTime);
    }

    public override void OnPlayerLeftRoom(PhotonPlayer player)
    {
        if (!peers.TryGetValue(player.ActorNumber, out var peer)) return;
        peer.Clear();
        peers.Remove(player.ActorNumber);
    }

    public override void OnJoinedRoom() => ResetRoom(PhotonNetwork.CurrentRoom);
    public override void OnLeftRoom() => ResetRoom(null);
    public override void OnDisconnected(DisconnectCause cause) => ResetRoom(null);
    private void OnDestroy()
    {
        dirty = true;
        nextPublish = 0;
        Publish(Time.unscaledTime, false);
        Cleanup();
    }
}
