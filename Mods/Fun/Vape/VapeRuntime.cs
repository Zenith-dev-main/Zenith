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

internal sealed class VapeRuntime : MonoBehaviourPunCallbacks
{
    private const string StateKey = "zenith.vape.state.v1";
    private const int MaxPeers = 64;

    private sealed class Peer
    {
        internal readonly PhotonPlayer Player;
        internal VRRig? Rig;
        internal Transform? Head, Left, Right;
        internal VapeModel? Model;
        internal VapeSmoke? Smoke;
        internal int Sequence = -1, Hand;
        internal bool Equipped, PuffStarted;
        internal float PuffStart = -10f, PuffUntil = -10f;

        internal Peer(PhotonPlayer player) => Player = player;

        internal void ClearVisuals()
        {
            Model?.Dispose();
            Smoke?.Dispose();
            Model = null;
            Smoke = null;
            PuffStarted = false;
        }

        internal void Clear()
        {
            ClearVisuals();
            Rig = null;
            Head = Left = Right = null;
            PuffStart = PuffUntil = -10f;
        }
    }

    private readonly Dictionary<int, Peer> peers = new();
    private readonly List<int> stale = new();
    private readonly CreativeTools.Session session = new();
    private VapeEffects effects = null!;
    private VapeModel? model;
    private VapeSmoke? smoke;
    private PhotonRoom? room;
    private Transform? localHand, localHead;
    private bool primed, wasEquipped, wasSharing, held, dirty, shared, burstStarted;
    private int sequence, sentHand = -1, lastCooldown = -1;
    private float puffUntil, nextScan, nextPublish, nextStatus;

    private void Awake()
    {
        effects = new VapeEffects(transform);
        wasSharing = Vape.Sharing;
        PortTools.Register(PortCleanup);
    }

    private void Update()
    {
        try
        {
            Tick();
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[Zenith] Vape runtime stopped after an error: " + ex);
            ButtonManager.SetEnabled(Vape.Name, false);
            CleanupLocal();
            ClearPeers();
        }
    }

    private void LateUpdate()
    {
        try { effects.LateUpdate(); }
        catch (Exception ex) { Debug.LogWarning("[Zenith] Vape late update: " + ex.Message); }
    }

    private void FixedUpdate()
    {
        try { effects.FixedUpdate(); }
        catch (Exception ex) { Debug.LogWarning("[Zenith] Vape fixed update: " + ex.Message); }
    }

    private void Tick()
    {
        float now = Time.unscaledTime;
        float dt = Mathf.Clamp(Time.deltaTime, 0f, 0.1f);
        bool changed = session.Changed();
        if (primed && changed)
        {
            CleanupLocal();
            VapeCooldown.Reset();
            dirty = true;
            lastCooldown = -1;
        }
        primed = true;

        PhotonRoom? currentRoom = PhotonNetwork.InRoom ? PhotonNetwork.CurrentRoom : null;
        if (!ReferenceEquals(currentRoom, room)) ResetRoom(currentRoom);

        bool equipped = Vape.Equipped;
        bool sharing = Vape.Sharing;
        if (equipped != wasEquipped)
        {
            wasEquipped = equipped;
            dirty = true;
            if (!equipped)
            {
                CleanupLocal();
                puffUntil = 0f;
                lastCooldown = -1;
                Vape.Status(0f, 0f);
            }
        }
        if (sharing != wasSharing)
        {
            wasSharing = sharing;
            dirty = true;
            if (!sharing) ClearPeers();
        }
        if (currentRoom != null)
        {
            bool publishEquipped = equipped && sharing;
            if (shared != publishEquipped || (publishEquipped && sentHand != Vape.Hand)) dirty = true;
            Publish(now, publishEquipped);
            if (sharing && now >= nextScan)
            {
                nextScan = now + 0.5f;
                Scan(now);
            }
            if (sharing) TickPeers(now, dt);
            else if (peers.Count > 0) ClearPeers();
        }
        else if (peers.Count > 0) ClearPeers();

        if (!equipped)
        {
            RefreshStatus(now);
            return;
        }

        effects.Tick(dt, Vape.Experimental);
        if (!VapeUtil.Ready)
        {
            model?.SetVisible(false);
            held = Input();
            RefreshStatus(now);
            return;
        }

        localHand = Vape.Hand == 0 ? CreativeTools.Right : CreativeTools.Left;
        localHead = CreativeTools.Head;
        if (!EnsureLocalVisuals())
        {
            ButtonManager.SetEnabled(Vape.Name, false);
            return;
        }

        bool input = Input();
        if (Core.Main.IsMenuOpen || Core.Main.TextInputActive || !Application.isFocused)
            held = input;
        else if (CreativeTools.Pressed(input, ref held) && !VapeCooldown.Active)
            ActivatePuff(now);

        TickLocalVisuals(now, dt);
        RefreshStatus(now);
    }

    private static bool Input() => InputLib.RightControllerAButton ||
        ModInput.DesktopAllowed && Keyboard.current?.spaceKey.isPressed == true;

    private void ActivatePuff(float now)
    {
        VapeCooldown.Begin(Vape.Cooldown);
        try { effects.ApplyPuff(Vape.Duration, Vape.Strength, Vape.Experimental); }
        catch (Exception ex)
        {
            Debug.LogWarning("[Zenith] Vape effect activation failed: " + ex.Message);
            effects.Cleanup();
        }
        puffUntil = now + VapeSmoke.PuffSeconds;
        burstStarted = true;
        dirty = true;
    }

    private bool EnsureLocalVisuals()
    {
        if (model == null || !model.Valid)
        {
            try { model = new VapeModel(transform, CreativeTools.Theme); }
            catch (Exception ex)
            {
                Debug.LogWarning("[Zenith] Vape model: " + ex.Message);
                return false;
            }
        }
        if (smoke == null)
        {
            try { smoke = new VapeSmoke(transform, "Zenith Vape Vapor"); }
            catch (Exception ex)
            {
                Debug.LogWarning("[Zenith] Vape vapor: " + ex.Message);
                model.Dispose();
                model = null;
                return false;
            }
        }
        model.SetVisible(true);
        return true;
    }

    private void TickLocalVisuals(float now, float dt)
    {
        if (localHand == null || localHead == null || model == null) return;
        float scale = AnchorScale(localHand, localHead);
        bool puffing = now < puffUntil;
        float weight = PuffWeight(now, puffUntil - VapeSmoke.PuffSeconds, puffUntil);
        bool active = puffing || effects.CoreActive;
        bool cooling = VapeCooldown.Active && !active;
        model.SetVisible(true);
        model.UpdatePose(localHand, MouthPoint(localHead, scale), localHead.forward, localHead.up,
            weight, scale, active, cooling);
        smoke?.TickPuff(FacePoint(localHead, scale), localHead.forward, Vector3.up,
            Vape.Intensity, dt, puffing, burstStarted);
        burstStarted = false;
    }

    private static float AnchorScale(Transform hand, Transform head)
    {
        float scale = Mathf.Abs(hand.lossyScale.y);
        if (!VapeUtil.Finite(scale) || scale <= 0.05f) scale = Mathf.Abs(head.lossyScale.y);
        if (!VapeUtil.Finite(scale) || scale <= 0.05f) scale = 1f;
        return Mathf.Clamp(scale, 0.35f, 2.5f);
    }

    private void RefreshStatus(float now)
    {
        if (now < nextStatus && lastCooldown == Mathf.CeilToInt(VapeCooldown.Remaining)) return;
        nextStatus = now + 0.1f;
        int seconds = Mathf.CeilToInt(VapeCooldown.Remaining);
        if (seconds != lastCooldown || Vape.Equipped)
        {
            lastCooldown = seconds;
            Vape.Status(VapeCooldown.Remaining, effects.Remaining);
        }
    }

    private void Publish(float now, bool equipped)
    {
        if (!dirty || now < nextPublish || (!equipped && !shared)) return;
        if (!NetworkSafety.TryRPC())
        {
            nextPublish = now + 0.5f;
            return;
        }
        PhotonPlayer? player = PhotonNetwork.LocalPlayer;
        if (player == null || sequence == int.MaxValue) return;
        int activeMs = equipped ? Mathf.Clamp(Mathf.RoundToInt((puffUntil - now) * 1000f), 0, VapeProtocol.MaxActiveMs) : 0;
        int[] state = VapeProtocol.Encode(sequence + 1, equipped, activeMs > 0, Vape.Hand, activeMs);
        if (!player.SetCustomProperties(new Hashtable { [StateKey] = state }))
        {
            nextPublish = now + 0.5f;
            return;
        }
        sequence++;
        shared = equipped;
        sentHand = Vape.Hand;
        dirty = false;
        nextPublish = now + 0.5f;
    }

    private void Scan(float now)
    {
        if (room == null) return;
        stale.Clear();
        foreach (var pair in peers)
            if (!room.Players.TryGetValue(pair.Key, out var player) ||
                !ReferenceEquals(player, pair.Value.Player) || PreviewLimits.Blocked(pair.Key))
                stale.Add(pair.Key);
        foreach (int actor in stale)
        {
            peers[actor].Clear();
            peers.Remove(actor);
        }

        foreach (var pair in room.Players)
        {
            PhotonPlayer player = pair.Value;
            if (player.IsLocal || PreviewLimits.Blocked(pair.Key)) continue;
            if (!peers.TryGetValue(pair.Key, out var peer))
            {
                if (peers.Count >= MaxPeers || !player.CustomProperties.TryGetValue(StateKey, out var raw) ||
                    !VapeProtocol.TryDecode(raw, out var state)) continue;
                peer = new Peer(player);
                peers.Add(pair.Key, peer);
                Apply(peer, state, now);
            }
            VRRig? rig = null;
            foreach (var candidate in VRRigCache.ActiveRigs)
                if (candidate != null && candidate.Creator?.ActorNumber == pair.Key) { rig = candidate; break; }
            if (peer.Rig != null && !ReferenceEquals(peer.Rig, rig)) peer.ClearVisuals();
            peer.Rig = rig;
            peer.Head = rig?.head?.rigTarget;
            peer.Left = rig?.leftHandTransform;
            peer.Right = rig?.rightHandTransform;
        }
    }

    private static void Apply(Peer peer, VapeProtocol.State state, float now)
    {
        if (state.Sequence <= peer.Sequence) return;
        peer.Sequence = state.Sequence;
        peer.Equipped = state.Equipped;
        peer.Hand = state.Hand;
        if (!state.Equipped)
        {
            peer.PuffStart = peer.PuffUntil = -10f;
            peer.ClearVisuals();
            return;
        }
        if (state.Active && VapeProtocol.FreshPuff(state, PhotonNetwork.ServerTimestamp, out float remaining))
        {
            remaining = Mathf.Clamp(remaining, 0f, VapeSmoke.PuffSeconds);
            peer.PuffStart = now - (VapeSmoke.PuffSeconds - remaining);
            peer.PuffUntil = now + remaining;
            peer.PuffStarted = true;
        }
    }

    private void TickPeers(float now, float dt)
    {
        foreach (var pair in peers)
        {
            Peer peer = pair.Value;
            if (!peer.Equipped || PreviewLimits.Blocked(pair.Key))
            {
                peer.ClearVisuals();
                continue;
            }
            Transform? hand = peer.Hand == 0 ? peer.Right : peer.Left;
            if (peer.Rig == null || peer.Head == null || hand == null || !peer.Rig.gameObject.activeInHierarchy)
            {
                peer.Model?.SetVisible(false);
                continue;
            }
            try
            {
                peer.Model ??= new VapeModel(transform, peer.Rig.playerColor);
                peer.Smoke ??= new VapeSmoke(transform, "Zenith Shared Vape Vapor");
                float scale = Mathf.Clamp(Mathf.Abs(peer.Rig.transform.lossyScale.y), 0.25f, 2.5f);
                bool active = now < peer.PuffUntil;
                float weight = PuffWeight(now, peer.PuffStart, peer.PuffUntil);
                peer.Model.SetVisible(true);
                peer.Model.UpdatePose(hand, MouthPoint(peer.Head, scale), peer.Head.forward, peer.Head.up,
                    weight, scale, active, false);
                peer.Smoke.TickPuff(FacePoint(peer.Head, scale), peer.Head.forward, Vector3.up,
                    Vape.Intensity, dt, active, peer.PuffStarted);
                peer.PuffStarted = false;
            }
            catch (Exception ex)
            {
                peer.ClearVisuals();
                peer.Equipped = false;
                Debug.LogWarning("[Zenith] Shared Vape: " + ex.Message);
            }
        }
    }

    private static Vector3 MouthPoint(Transform head, float scale) =>
        head.position + head.forward * (0.11f * scale) - head.up * (0.06f * scale);

    private static Vector3 FacePoint(Transform head, float scale) =>
        head.position + head.forward * (0.17f * scale) - head.up * (0.04f * scale);

    private static float PuffWeight(float now, float start, float until)
    {
        if (until <= start || now <= start || now >= until) return 0f;
        float fadeIn = Mathf.Clamp01((now - start) / 0.18f);
        float fadeOut = Mathf.Clamp01((until - now) / 0.30f);
        float weight = fadeIn * fadeOut;
        return weight * weight * (3f - 2f * weight);
    }

    private void ResetRoom(PhotonRoom? current)
    {
        ClearPeers();
        model?.SetVisible(false);
        room = current;
        shared = false;
        dirty = true;
        sentHand = -1;
        nextScan = nextPublish = 0f;
        PhotonPlayer? player = PhotonNetwork.LocalPlayer;
        if (player != null && player.CustomProperties.TryGetValue(StateKey, out var raw) &&
            VapeProtocol.TryDecode(raw, out var state))
            sequence = Mathf.Max(sequence, state.Sequence);
    }

    private void CleanupLocal()
    {
        model?.Dispose();
        smoke?.Dispose();
        model = null;
        smoke = null;
        localHand = localHead = null;
        held = false;
        burstStarted = false;
        effects.Cleanup();
        puffUntil = 0f;
    }

    private void ClearPeers()
    {
        foreach (var peer in peers.Values) peer.Clear();
        peers.Clear();
        stale.Clear();
    }

    private void PortCleanup()
    {
        CleanupLocal();
        ClearPeers();
        VapeCooldown.Reset();
        if (shared) dirty = true;
    }

    public override void OnPlayerPropertiesUpdate(PhotonPlayer player, Hashtable properties)
    {
        if (!Vape.Sharing || player.IsLocal || PreviewLimits.Blocked(player.ActorNumber) ||
            !ReferenceEquals(room, PhotonNetwork.CurrentRoom) || room == null ||
            !room.Players.TryGetValue(player.ActorNumber, out var current) || !ReferenceEquals(current, player) ||
            !properties.TryGetValue(StateKey, out var raw) || !VapeProtocol.TryDecode(raw, out var state)) return;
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
        try
        {
            if (shared && PhotonNetwork.InRoom && NetworkSafety.TryRPC())
            {
                PhotonPlayer? player = PhotonNetwork.LocalPlayer;
                if (player != null && sequence != int.MaxValue)
                    player.SetCustomProperties(new Hashtable
                    {
                        [StateKey] = VapeProtocol.Encode(sequence + 1, false, false, 0, 0)
                    });
            }
            CleanupLocal();
            ClearPeers();
            VapeCooldown.Reset();
            VapeMaterials.ReleaseShared();
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[Zenith] Vape cleanup: " + ex.Message);
        }
    }
}
