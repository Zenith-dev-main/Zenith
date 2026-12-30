// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Photon.Pun;
using Photon.Realtime;
using PhotonPlayer = Photon.Realtime.Player;
using PhotonRoom = Photon.Realtime.Room;
using UnityEngine;
using Zenith.Core.AGUI.GUIHelpers;
using Zenith.Libraries;
using Zenith.Mods.Expansion;
using Zenith.Mods.Safety;
using Zenith.Stuff;

namespace Zenith.Mods.OP;

internal sealed class AuthorityExpansion : ExpansionWindowFeature
{
    private static readonly Queue<(PhotonPlayer Player, int Team)> TeamQueue = new();
    private static PhotonRoom? teamRoom;
    private static MonkeBallGame? teamGame;
    private static float nextTeam;
    private readonly List<(GorillaGuardianZoneManager Zone, NetPlayer? Guardian)> guardians = new();
    private PhotonRoom? presetRoom;
    private int nextGuardian;
    private float nextApply;
    private bool applying;

    [MenuButton("Guardian Presets", ButtonType.Toggle, Category = "OP", Order = 350, runOption = RunOption.Once, Description = "Capture and reapply Guardian assignments in the same host-controlled room.")]
    public static void GuardianPresets() => Enable<AuthorityExpansion>("Guardian Presets");
    [MenuDisable("Guardian Presets")]
    public static void StopGuardianPresets() => Disable("Guardian Presets");
    [MenuButton("Team Shuffle", ButtonType.Press, Category = "OP", Order = 351, Description = "Balance and shuffle Monke Ball teams as the room master.")]
    public static void TeamShuffle() => QueueTeams(false);
    [MenuButton("Team Reset", ButtonType.Press, Category = "OP", Order = 352, Description = "Reset Monke Ball teams to unassigned as the room master.")]
    public static void TeamReset() => QueueTeams(true);

    private static bool Allowed()
    {
        if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient || !ExperimentalRoomGuard.Allowed(true))
        { CreativeTools.Notice("Host a private MODDED room to use this control."); return false; }
        return true;
    }

    private static void QueueTeams(bool reset)
    {
        if (!Allowed()) return;
        MonkeBallGame game = MonkeBallGame.Instance;
        if (game == null || !game.isActiveAndEnabled || game.photonView == null || game.team == null || game.team.Count < 2 || !ZoneManagement.IsInZone(GTZone.arena))
        { CreativeTools.Notice("Monke Ball is not active."); return; }
        PhotonPlayer[] players = PhotonNetwork.PlayerList;
        if (players.Length == 0 || players.Length > 20) return;
        if (!reset)
            for (int i = players.Length - 1; i > 0; i--)
            {
                int other = UnityEngine.Random.Range(0, i + 1);
                (players[i], players[other]) = (players[other], players[i]);
            }
        TeamQueue.Clear();
        for (int i = 0; i < players.Length; i++) TeamQueue.Enqueue((players[i], reset ? -1 : i % 2));
        teamRoom = PhotonNetwork.CurrentRoom; teamGame = game; nextTeam = 0f;
        PortTools.Register(ClearTeams, TickTeams);
        CreativeTools.Notice(reset ? "Team reset queued." : "Balanced team shuffle queued.");
    }

    private static void TickTeams()
    {
        if (TeamQueue.Count == 0) { ClearTeams(); return; }
        if (!ReferenceEquals(teamRoom, PhotonNetwork.CurrentRoom) || teamGame == null || !teamGame.isActiveAndEnabled || !PhotonNetwork.IsMasterClient || !ExperimentalRoomGuard.Allowed(true)) { ClearTeams(); return; }
        if (Time.unscaledTime < nextTeam || !NetworkSafety.TryRPC()) return;
        (PhotonPlayer player, int team) = TeamQueue.Dequeue();
        if (PhotonNetwork.CurrentRoom.Players.ContainsKey(player.ActorNumber) && teamGame.photonView != null)
            teamGame.photonView.RPC("SetTeamRPC", RpcTarget.All, team, player);
        nextTeam = Time.unscaledTime + 0.75f;
        if (TeamQueue.Count == 0) ClearTeams();
    }

    private static void ClearTeams()
    {
        TeamQueue.Clear(); teamRoom = null; teamGame = null;
        PortTools.RemoveTick(TickTeams);
    }

    protected override void Setup() => OpenWindow(870120, "Guardian Presets");

    protected override void Window(int id)
    {
        MenuHelper.Label("Private MODDED room master only. Presets last for this room.");
        if (MenuHelper.Button("Capture Current Guardians")) Capture();
        if (MenuHelper.Button("Apply Captured Guardians")) Apply();
        MenuHelper.Label(guardians.Count + " zones captured");
        GUI.DragWindow();
    }

    private void Capture()
    {
        if (!Allowed() || GorillaGameManager.instance is not GorillaGuardianManager) { CreativeTools.Notice("Guardian mode is not active."); return; }
        guardians.Clear();
        foreach (GorillaGuardianZoneManager zone in GorillaGuardianZoneManager.zoneManagers)
            if (zone != null && zone.enabled && zone.IsZoneValid()) guardians.Add((zone, zone.CurrentGuardian));
        presetRoom = PhotonNetwork.CurrentRoom;
        applying = false;
        CreativeTools.Notice(guardians.Count + " Guardian zones captured.");
    }

    private void Apply()
    {
        if (!Allowed() || !ReferenceEquals(presetRoom, PhotonNetwork.CurrentRoom) || guardians.Count == 0 || GorillaGameManager.instance is not GorillaGuardianManager)
        { CreativeTools.Notice("Capture a Guardian preset in this room first."); return; }
        nextGuardian = 0; nextApply = 0f; applying = true;
    }

    protected override void Tick()
    {
        if (!applying || nextGuardian >= guardians.Count || Time.unscaledTime < nextApply || !ReferenceEquals(presetRoom, PhotonNetwork.CurrentRoom)) return;
        if (!Allowed() || !NetworkSafety.TryRPC()) return;
        (GorillaGuardianZoneManager zone, NetPlayer? guardian) = guardians[nextGuardian++];
        if (zone != null && zone.enabled && zone.IsZoneValid() && (guardian == null || PhotonNetwork.CurrentRoom.Players.ContainsKey(guardian.ActorNumber)))
            zone.SetGuardian(guardian!);
        nextApply = Time.unscaledTime + 0.75f;
        if (nextGuardian >= guardians.Count) applying = false;
    }

    protected override void Cleanup()
    {
        base.Cleanup();
        guardians.Clear(); presetRoom = null; applying = false;
    }
}
