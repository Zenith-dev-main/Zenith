// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using Zenith.Libraries;
using Zenith.Mods.Expansion;
using Zenith.Mods.Fun;
using Zenith.Mods.Preview;
using Zenith.Mods.Safety;
using Hashtable = ExitGames.Client.Photon.Hashtable;

namespace Zenith.Core.Managers;

internal sealed class HeadPatRuntime : MonoBehaviourPunCallbacks
{
    private const string EnabledKey = "zenith.headpats.enabled.v1", ReceiveKey = "zenith.headpats.receive.v1", StateKey = "zenith.headpats.state.v1";
    private readonly Dictionary<int, Peer> peers = new(16);
    private readonly List<int> stale = new(16);
    private readonly Vector3[] hands = new Vector3[2];
    private Room? room;
    private AudioClip? clip;
    private bool clipTried, advertised, receiving, sampled, receiveState;
    private float nextScan, nextPublish, nextSend, windowStart;
    private int sequence, windowCount;

    private sealed class Peer(Player player)
    {
        internal readonly Player Player = player;
        internal VRRig? Rig;
        internal Transform? Head, Left, Right;
        internal AudioSource? Audio;
        internal readonly bool[] Touching = new bool[2];
        internal readonly Vector3[] Previous = new Vector3[2], MotionStart = new Vector3[2], Motion = new Vector3[2];
        internal readonly float[] Moved = { -10f, -10f }, MotionDelta = new float[2];
        internal bool Sampled;
        internal int Seen, PendingTarget, PendingHand;
        internal float NextEvent, NextPat, NextEffect, PendingUntil;
    }

    private static bool Flag(Player player, string key) => player.CustomProperties.TryGetValue(key, out var value) && value is true;
    private static bool Participates(Peer peer) => Flag(peer.Player, EnabledKey) && !PreviewLimits.Blocked(peer.Player.ActorNumber);
    private static float Scale(Peer peer) => peer.Rig == null ? 1f : Mathf.Clamp(Mathf.Abs(peer.Rig.transform.lossyScale.y), 0.2f, 3f);
    private static Vector3 Top(Peer peer) => peer.Head!.position + peer.Head.up * (0.14f * Scale(peer));

    private void LateUpdate()
    {
        var current = PhotonNetwork.InRoom ? PhotonNetwork.CurrentRoom : null;
        if (!ReferenceEquals(room, current)) ResetRoom(current);
        if (current == null || PhotonNetwork.LocalPlayer == null) return;
        float now = Time.unscaledTime;
        Publish(now);
        if (!HeadPats.Active || !CreativeTools.Ready)
        {
            if (peers.Count > 0) ClearPeers();
            sampled = false;
            return;
        }
        if (now >= nextScan) { nextScan = now + 0.5f; Scan(); }
        bool receive = HeadPats.Receiving;
        if (receiveState != receive)
        {
            receiveState = receive;
            if (!receive)
                foreach (var pair in peers)
                {
                    pair.Value.PendingTarget = 0;
                    if (pair.Value.Audio != null) pair.Value.Audio.Stop();
                }
        }
        float delta = Time.unscaledDeltaTime;
        foreach (var pair in peers)
        {
            Peer peer = pair.Value;
            if (peer.Head == null || peer.Rig == null || !peer.Rig.gameObject.activeInHierarchy) continue;
            if (peer.Audio != null) peer.Audio.transform.position = peer.Head.position;
            Sample(peer, delta, now);
        }
        if (HeadPats.Receiving)
            foreach (var pair in peers) Pending(pair.Value, now);
        Vector3 left = CreativeTools.Left.position, right = CreativeTools.Right.position;
        foreach (var pair in peers)
        {
            Peer target = pair.Value;
            if (target.Player.IsLocal || !Participates(target) || !Flag(target.Player, ReceiveKey) || target.Head == null || target.Rig == null || !target.Rig.gameObject.activeInHierarchy) continue;
            for (int hand = 0; hand < 2; hand++)
            {
                Vector3 position = hand == 0 ? left : right;
                bool contact = HeadPatRules.Contact(ref target.Touching[hand], sampled ? hands[hand] : position, position, target.Head.position, target.Head.up, Scale(target), delta);
                if (!sampled || !contact || sequence == int.MaxValue || !Flag(PhotonNetwork.LocalPlayer, EnabledKey) || now < nextSend || now < target.NextPat || now < target.NextEffect) continue;
                if (!HeadPatRules.Finite(position) || !NetworkSafety.TryRPC()) continue;
                int next = sequence + 1;
                var state = new int[] { 1, next, pair.Key, hand, PhotonNetwork.ServerTimestamp };
                if (!PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { [StateKey] = state })) continue;
                sequence = next; nextSend = target.NextPat = now + HeadPatRules.Cooldown;
                Play(target, now);
            }
        }
        hands[0] = left; hands[1] = right; sampled = true;
    }

    private void Publish(float now)
    {
        bool enabled = HeadPats.Active, receive = enabled && HeadPats.Receiving;
        var player = PhotonNetwork.LocalPlayer;
        if (now < nextPublish || player == null) return;
        if (advertised == enabled && receiving == receive && Flag(player, EnabledKey) == enabled && Flag(player, ReceiveKey) == receive) return;
        nextPublish = now + 0.5f;
        if (!NetworkSafety.TryRPC()) return;
        var properties = new Hashtable { [EnabledKey] = enabled, [ReceiveKey] = receive };
        if (!enabled) properties[StateKey] = null;
        if (player.SetCustomProperties(properties)) { advertised = enabled; receiving = receive; }
    }

    private void Scan()
    {
        if (room == null) return;
        stale.Clear();
        foreach (var pair in peers)
            if (!room.Players.TryGetValue(pair.Key, out var player) || !ReferenceEquals(player, pair.Value.Player) || PreviewLimits.Blocked(pair.Key)) stale.Add(pair.Key);
        foreach (int actor in stale) { Remove(peers[actor]); peers.Remove(actor); }
        foreach (var pair in room.Players)
        {
            if (PreviewLimits.Blocked(pair.Key)) continue;
            if (!peers.TryGetValue(pair.Key, out var peer))
            {
                if (peers.Count >= 64) continue;
                peer = new Peer(pair.Value);
                if (pair.Value.CustomProperties.TryGetValue(StateKey, out var value) && HeadPatRules.Packet(value, PhotonNetwork.ServerTimestamp, out int seen, out _, out _)) peer.Seen = seen;
                peers.Add(pair.Key, peer);
            }
            VRRig? rig = pair.Value.IsLocal ? VRRig.LocalRig : null;
            if (rig == null)
                foreach (var candidate in VRRigCache.ActiveRigs)
                    if (candidate != null && candidate.Creator?.ActorNumber == pair.Key) { rig = candidate; break; }
            if (peer.Rig != rig) { peer.Sampled = false; peer.Touching[0] = peer.Touching[1] = false; }
            peer.Rig = rig;
            peer.Head = rig?.head?.rigTarget;
            peer.Left = rig?.leftHandTransform; peer.Right = rig?.rightHandTransform;
        }
    }

    private static void Sample(Peer peer, float delta, float now)
    {
        for (int hand = 0; hand < 2; hand++)
        {
            Transform? source = hand == 0 ? peer.Left : peer.Right;
            if (source == null) continue;
            Vector3 position = source.position, movement = position - peer.Previous[hand];
            float scale = Scale(peer);
            if (peer.Sampled && delta > 0 && delta <= 0.1f && HeadPatRules.Finite(position) &&
                movement.sqrMagnitude >= 0.12f * 0.12f * scale * scale * delta * delta && movement.sqrMagnitude <= 15f * 15f * scale * scale * delta * delta)
            { peer.MotionStart[hand] = peer.Previous[hand]; peer.Motion[hand] = movement; peer.Moved[hand] = now; peer.MotionDelta[hand] = delta; }
            peer.Previous[hand] = position;
        }
        peer.Sampled = true;
    }

    public override void OnPlayerPropertiesUpdate(Player player, Hashtable properties)
    {
        if (!HeadPats.Active || !HeadPats.Receiving || player.IsLocal || !properties.TryGetValue(StateKey, out var data) ||
            !peers.TryGetValue(player.ActorNumber, out var sender) || !Participates(sender) ||
            !HeadPatRules.Packet(data, PhotonNetwork.ServerTimestamp, out int incoming, out int target, out int hand) || incoming <= sender.Seen) return;
        float now = Time.unscaledTime;
        if (!HeadPatRules.Receive(incoming, player.ActorNumber, target, now, ref sender.Seen, ref sender.NextEvent)) return;
        if (!peers.TryGetValue(target, out var receiver) || !Participates(receiver) || !Flag(receiver.Player, ReceiveKey)) return;
        sender.PendingTarget = target; sender.PendingHand = hand; sender.PendingUntil = now + 0.3f;
    }

    private void Pending(Peer sender, float now)
    {
        int actor = sender.PendingTarget;
        if (actor == 0) return;
        if (now > sender.PendingUntil || !Participates(sender) || !peers.TryGetValue(actor, out var target) || !Participates(target) || !Flag(target.Player, ReceiveKey))
        { sender.PendingTarget = 0; return; }
        if (target.Head == null || sender.Head == null || sender.Rig == null || target.Rig == null) return;
        int hand = sender.PendingHand;
        Transform? source = hand == 0 ? sender.Left : sender.Right;
        float scale = Scale(target);
        if (source == null || now - sender.Moved[hand] > 0.35f || !HeadPatRules.Finite(source.position)) return;
        Vector3 top = Top(target);
        if ((source.position - top).sqrMagnitude > 0.26f * 0.26f * scale * scale) return;
        bool touching = false;
        if (!HeadPatRules.Contact(ref touching, sender.MotionStart[hand], sender.MotionStart[hand] + sender.Motion[hand],
            target.Head.position, target.Head.up, scale, sender.MotionDelta[hand])) return;
        sender.PendingTarget = 0;
        if (now >= target.NextEffect) Play(target, now);
    }

    private void Play(Peer target, float now)
    {
        if (target.Head == null || !HeadPatRules.Finite(target.Head.position) || !HeadPatRules.Finite(target.Head.up)) return;
        if ((CreativeTools.Head.position - target.Head.position).sqrMagnitude > 20f * 20f) return;
        if (!HeadPatRules.Effect(now, ref windowStart, ref windowCount)) return;
        target.NextEffect = now + HeadPatRules.Cooldown;
        if (!LoadClip()) return;
        if (target.Audio == null)
        {
            var obj = new GameObject("Zenith Head Pat Audio");
            obj.transform.SetParent(transform, false);
            target.Audio = obj.AddComponent<AudioSource>();
            target.Audio.playOnAwake = false; target.Audio.loop = false; target.Audio.spatialBlend = 1f;
            target.Audio.rolloffMode = AudioRolloffMode.Linear; target.Audio.minDistance = 0.5f; target.Audio.maxDistance = 20f;
            target.Audio.dopplerLevel = 0f; target.Audio.volume = 0.5f; target.Audio.clip = clip;
        }
        target.Audio.transform.position = target.Head.position;
        target.Audio.Stop(); target.Audio.Play();
        Beta4ActivityTools.Burst(Top(target) + target.Head.up * (0.1f * Scale(target)), 8, 0.3f, true);
    }

    private bool LoadClip()
    {
        if (clipTried) return clip != null;
        clipTried = true;
        try
        {
            using var stream = typeof(HeadPatRuntime).Assembly.GetManifestResourceStream("Zenith.Sounds.HeadPat.wav");
            if (!EmbeddedSound.TryRead(stream, out var samples, out int channels, out int rate)) throw new InvalidDataException("Invalid HeadPat.wav.");
            clip = AudioClip.Create("Zenith Head Pat", samples.Length / channels, channels, rate, false);
            if (clip == null || !clip.SetData(samples, 0)) throw new InvalidDataException("Could not load HeadPat.wav.");
        }
        catch (Exception ex) { if (clip != null) Destroy(clip); clip = null; Debug.LogWarning("[Zenith] Head Pats: " + ex.Message); }
        return clip != null;
    }

    private static void Remove(Peer peer)
    {
        if (peer.Audio != null) Destroy(peer.Audio.gameObject);
        peer.Audio = null; peer.Rig = null; peer.Head = peer.Left = peer.Right = null;
    }

    private void ClearPeers()
    {
        foreach (var pair in peers) Remove(pair.Value);
        peers.Clear(); stale.Clear();
    }

    private void ResetRoom(Room? current)
    {
        ClearPeers(); room = current;
        nextScan = nextPublish = nextSend = windowStart = 0; windowCount = 0;
        var player = PhotonNetwork.LocalPlayer;
        if (player != null && player.CustomProperties.TryGetValue(StateKey, out var value) && value is int[] state && state.Length == 5 && state[0] == 1 && state[1] > sequence)
            sequence = state[1];
        advertised = receiving = sampled = receiveState = false;
    }

    public override void OnPlayerLeftRoom(Player player)
    {
        if (peers.TryGetValue(player.ActorNumber, out var peer)) { Remove(peer); peers.Remove(player.ActorNumber); }
    }
    public override void OnJoinedRoom() => ResetRoom(PhotonNetwork.CurrentRoom);
    public override void OnLeftRoom() => ResetRoom(null);
    public override void OnDisconnected(DisconnectCause cause) => ResetRoom(null);
    private void OnDestroy()
    {
        ClearPeers();
        if (clip != null) Destroy(clip);
        clip = null;
    }
}
