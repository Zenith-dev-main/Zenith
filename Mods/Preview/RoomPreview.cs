// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Zenith.Libraries;
using Newtonsoft.Json;
using Photon.Pun;
using UnityEngine;
using Rooms = Zenith.Mods.Room.Room;
using Board = Zenith.Mods.Preview.RoomBoardState;

namespace Zenith.Mods.Preview;
internal sealed partial class RoomPreview : PreviewFeature
{
    private static Board NewBoard() => new()
    {
        Session = Guid.NewGuid().ToString("N")
    };
    private Board state = NewBoard();
    private string input = "", key = "";
    private int host, revision = -1;
    private float next;
    private bool publish, dirty, wrote;
    private Board? local;
    private bool CodeBoard => Mode is "Room Playlist" or "Party Rejoin Coordinator";
    protected override bool PersistAcrossSession => CodeBoard;
    protected override void SessionChanged()
    {
        StopFollowing();
        publish = false;
        requests.Clear();
        state.Choices.Clear();
        state.Session = Guid.NewGuid().ToString("N");
        Status = "Local board. Sharing is off.";
    }
    private readonly Dictionary<int, string> requests = new();
    protected override void Setup()
    {
        Open();
        key = "zenith.board.v1." + Mode.Replace(" ", "");
        Zenith.Mods.Room.RoomNotebook.Left += SessionChanged;
        Status = "Local board. Share explicitly or select a consenting host.";
    }

    protected override void Tick()
    {
        if (Mode == "Co-op Route Relay" && Editing && state.Points.Count < 32 && PickSurface(out var point, out _))
        {
            state.Points.Add(Values(point));
            dirty = true;
        }

        if (!PhotonNetwork.InRoom || Time.unscaledTime < next)
            return;
        next = Time.unscaledTime + 2;
        if (!Editing)
        {
            var player = PhotonNetwork.CurrentRoom.GetPlayer(host);
            if (player == null || !player.CustomProperties.TryGetValue(key, out var raw) || raw is not string json || json.Length > 4096 || System.Text.Encoding.UTF8.GetByteCount(json) > 4096)
            {
                StopFollowing();
                Status = "Host unavailable";
                return;
            }

            try
            {
                var incoming = JsonConvert.DeserializeObject<Board>(json, new JsonSerializerSettings { MaxDepth = 8, TypeNameHandling = TypeNameHandling.None });
                if (incoming == null || !Valid(incoming))
                {
                    StopFollowing();
                    Status = "Invalid or expired board";
                    return;
                }
                if (incoming.Session == state.Session && incoming.Revision <= revision) return;
                state = incoming;
                revision = state.Revision;
                Status = "Following host " + host + " | Revision " + revision;
            }
            catch (JsonException)
            {
                StopFollowing();
                Status = "Invalid board rejected";
            }
        }
        else if (publish && (dirty || PhotonNetwork.Time > state.Expires - 300))
        {
            state.Revision++;
            state.Expires = PhotonNetwork.Time + 600;
            string json = JsonConvert.SerializeObject(state);
            if (System.Text.Encoding.UTF8.GetByteCount(json) <= 4096 && Valid(state))
            {
                dirty = !Write("", json);
                Status = dirty ? "Sharing failed. Retrying." : "Shared board revision " + state.Revision;
            }
            else
            {
                publish = false;
                RemovePublication();
                Status = "Sharing stopped. Reduce the board size.";
            }
        }

        if (!publish) return;
        if (Mode is "Room Vote Board" or "Synchronized Start Clock" or "Party Rejoin Coordinator")
        {
            foreach (int actor in state.Choices.Keys.Where(a => !PhotonNetwork.CurrentRoom.Players.ContainsKey(a)).ToArray())
            {
                state.Choices.Remove(actor);
                dirty = true;
            }
        }

        if (Mode == "Room Vote Board")
        {
            foreach (var player in PhotonNetwork.CurrentRoom.Players.Values)
                if (!player.IsLocal && player.CustomProperties.TryGetValue(key + ".vote", out var raw) && raw is string vote && vote.Length <= 35 && vote.StartsWith(state.Session + "|", StringComparison.Ordinal) && int.TryParse(vote.Substring(33), out int choice) && choice >= 0 && choice < state.Rows.Count && state.Choices.Count < 64 && (!state.Choices.TryGetValue(player.ActorNumber, out var old) || old != choice))
                {
                    state.Choices[player.ActorNumber] = choice;
                    dirty = true;
                }
        }

        CollectRequests();
    }

    private bool Valid(Board board)
    {
        if (!board.Valid(PhotonNetwork.Time)) return false;
        if (CodeBoard) return board.Rows.All(Rooms.ValidCode);
        if (Mode is "Lobby Turn Queue" or "Co-op Route Relay")
            return board.Actors.Count == board.Rows.Count && board.Turn <= board.Rows.Count;
        if (Mode == "Room Tournament Bracket")
            return board.Choices.All(pair => pair.Value < board.Rows.Count && pair.Value / 2 == pair.Key);
        if (Mode == "Room Vote Board") return board.Choices.Values.All(choice => choice < board.Rows.Count);
        return true;
    }
    private bool Editing => host == 0;

    private void StopFollowing()
    {
        RemovePublication();
        if (local != null) state = local;
        local = null;
        host = 0;
        revision = -1;
        Status = "Local board. Sharing is off.";
    }

    private bool Write(string suffix, string payload)
    {
        if (!PhotonNetwork.InRoom || (Editing ? !publish : revision < 0)) return false;
        bool sent = PhotonNetwork.LocalPlayer.SetCustomProperties(new ExitGames.Client.Photon.Hashtable { { key + suffix, payload } });
        wrote |= sent;
        return sent;
    }

    protected override void Panel()
    {
        Text(Editing ? "Your board" : "Read-only host board");
        if (Editing)
        {
            if (Mode != "Synchronized Start Clock")
            {
                input = GUILayout.TextField(input, CodeBoard ? 12 : 96);
                string entry = CodeBoard ? input.Trim().ToUpperInvariant() : Clean(input);
                if (CodeBoard && entry.Length > 0 && !Rooms.ValidCode(entry)) Text("Codes use 1-12 letters or numbers.");
                else if (Button("Add entry") && state.Rows.Count < 32 && entry.Length > 0)
                {
                    state.Rows.Add(entry);
                    if (Mode is "Lobby Turn Queue" or "Co-op Route Relay") state.Actors.Add(0);
                    input = "";
                    dirty = true;
                }
            }

            if (PhotonNetwork.InRoom) Text(CodeBoard ? "Sharing reveals these codes to everyone in this room." : "Shared boards are visible to everyone in this room.");

            if (PhotonNetwork.InRoom && Button(publish ? "Stop sharing" : "Share this board"))
            {
                publish = !publish;
                dirty = true;
                host = 0;
                if (!publish)
                {
                    RemovePublication();
                    Status = "Local board. Sharing is off.";
                }
            }
        }

        if (PhotonNetwork.InRoom)
        {
            foreach (var player in PhotonNetwork.CurrentRoom.Players.Values)
                if (!player.IsLocal && player.CustomProperties.TryGetValue(key, out var raw) && raw is string && Button("Follow board: " + Clean(player.NickName)))
                {
                    publish = false;
                    RemovePublication();
                    local ??= state;
                    state = NewBoard();
                    host = player.ActorNumber;
                    revision = -1;
                    next = 0;
                }

            if (!Editing && Button("Return to my local board")) StopFollowing();
            if (!Editing && revision < 0) { Text("Loading board..."); return; }
        }

        switch (Mode)
        {
            case "Team Draft Board":
                Text("Select each entry to draft alternately to Team A / B");
                for (int i = 0; i < state.Rows.Count; i++)
                {
                    int index = i;
                    string team = state.Choices.TryGetValue(i, out var t) ? t == 1 ? " A" : " B" : " Unpicked";
                    if (Button(state.Rows[i] + team) && Editing && !state.Choices.ContainsKey(index))
                    {
                        state.Choices[index] = state.Turn++ % 2 + 1;
                        dirty = true;
                    }
                }

                break;
            case "Room Tournament Bracket":
                Text("Click a winner in each pair to advance");
                for (int i = 0; i < state.Rows.Count; i++)
                    if (Button((i / 2 + 1) + ": " + state.Rows[i]) && Editing)
                    {
                        state.Choices[i / 2] = i;
                        dirty = true;
                    }

                if (Editing && state.Round < 32 && state.Rows.Count > 1 && Button("Advance completed round") && state.Choices.Count == (state.Rows.Count + 1) / 2)
                {
                    state.Rows = state.Choices.OrderBy(p => p.Key).Select(p => state.Rows[p.Value]).ToList();
                    state.Choices.Clear();
                    state.Round++;
                    dirty = true;
                }

                break;
            case "Lobby Turn Queue":
                if (PhotonNetwork.InRoom)
                {
                    if (Button("Join turn queue"))
                    {
                        if (!Editing) Request("join");
                        else if (state.Rows.Count < 32 && !state.Actors.Contains(PhotonNetwork.LocalPlayer.ActorNumber))
                        {
                            state.Rows.Add(Clean(PhotonNetwork.LocalPlayer.NickName));
                            state.Actors.Add(PhotonNetwork.LocalPlayer.ActorNumber);
                            dirty = true;
                        }
                    }
                    if (Button("Leave turn queue"))
                    {
                        int at = state.Actors.IndexOf(PhotonNetwork.LocalPlayer.ActorNumber);
                        if (!Editing) Request("leave");
                        else if (at >= 0)
                        {
                            state.Rows.RemoveAt(at);
                            state.Actors.RemoveAt(at);
                            dirty = true;
                        }
                    }
                }

                foreach (var row in state.Rows)
                    Text(row);
                if (Editing && state.Rows.Count > 0 && Button("Advance queue"))
                {
                    state.Rows.RemoveAt(0);
                    if (state.Actors.Count > 0)
                        state.Actors.RemoveAt(0);
                    dirty = true;
                }

                break;
            case "Room Vote Board":
                for (int i = 0; i < state.Rows.Count; i++)
                    if (Button(state.Rows[i] + " | " + state.Choices.Values.Count(v => v == i) + " votes") && PhotonNetwork.InRoom)
                    {
                        if (Editing)
                        {
                            state.Choices[PhotonNetwork.LocalPlayer.ActorNumber] = i;
                            dirty = true;
                        }
                        else Write(".vote", state.Session + "|" + i);
                    }

                break;
            case "Synchronized Start Clock":
                if (Editing && Button("Schedule start in 10 seconds"))
                {
                    state.Start = PhotonNetwork.InRoom ? PhotonNetwork.Time + 10 : Time.unscaledTimeAsDouble + 10;
                    state.Choices.Clear();
                    dirty = true;
                }

                double now = PhotonNetwork.InRoom ? PhotonNetwork.Time : Time.unscaledTimeAsDouble;
                Text(state.Start <= 0 ? "Not scheduled" : state.Start > now ? "Start in " + (state.Start - now).ToString("F1") : "GO");
                if (PhotonNetwork.InRoom && state.Start > 0 && Button("Acknowledge this start"))
                    Acknowledge(state.Start.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
                Text("Acknowledged: " + state.Choices.Count);
                break;
            case "Co-op Route Relay":
                Text("Leg " + (state.Turn + 1) + " | Gates " + state.Points.Count + " | Elapsed " + (state.Start > 0 ? Math.Max(0, (PhotonNetwork.InRoom ? PhotonNetwork.Time : Time.unscaledTimeAsDouble) - state.Start).ToString("F1") : "0") + "s");
                if (Editing && PhotonNetwork.InRoom)
                    foreach (var peer in PhotonNetwork.CurrentRoom.Players.Values)
                        if (state.Rows.Count < 32 && Button("Assign leg: " + Clean(peer.NickName)))
                        {
                            state.Rows.Add(Clean(peer.NickName));
                            state.Actors.Add(peer.ActorNumber);
                            dirty = true;
                        }

                Text("Host: gun places ordered checkpoint gates. Each runner confirms at their checkpoint.");
                if (Editing && state.Rows.Count > 0 && state.Points.Count >= state.Rows.Count && Button("Start relay"))
                {
                    state.Turn = 0;
                    state.Start = PhotonNetwork.InRoom ? PhotonNetwork.Time : Time.unscaledTimeAsDouble;
                    dirty = true;
                }

                foreach (var row in state.Rows)
                    Text(row);
                if (state.Start > 0 && state.Turn == state.Rows.Count) Text("Relay complete");
                if (state.Start > 0 && state.Turn < state.Rows.Count && Button("Confirm checkpoint handoff"))
                {
                    if (!Editing) Request("leg:" + state.Turn);
                    else if (AtGate(PhotonNetwork.InRoom ? PhotonNetwork.LocalPlayer.ActorNumber : 0, state.Turn))
                    {
                        state.Turn++;
                        dirty = true;
                    }
                }

                break;
            case "Shared Challenge Board":
                for (int i = 0; i < state.Rows.Count; i++)
                    if (Button((state.Choices.ContainsKey(i) ? "Done: " : "Todo: ") + state.Rows[i]))
                    {
                        if (!Editing)
                        {
                            Request("done:" + i);
                            continue;
                        }

                        if (state.Choices.ContainsKey(i))
                            state.Choices.Remove(i);
                        else
                            state.Choices[i] = 1;
                        dirty = true;
                    }

                break;
            case "Room Playlist":
                foreach (var code in state.Rows.ToArray())
                    if (Button("Join normally: " + code))
                        Rooms.JoinRoom(code);
                Text("Joining always requires your click and normal game authentication.");
                break;
            case "Opt-In Room Bulletin":
                foreach (var row in state.Rows)
                    Text(row);
                if (Editing && state.Rows.Count > 0 && Button("Remove oldest post"))
                {
                    state.Rows.RemoveAt(0);
                    dirty = true;
                }

                break;
            case "Party Rejoin Coordinator":
                Text("Meeting acknowledgements: " + state.Choices.Count);
                if (PhotonNetwork.InRoom && state.Rows.Count > 0 && Button("Acknowledge meeting room"))
                    Acknowledge("meeting");
                foreach (var code in state.Rows)
                {
                    Text("Meeting room: " + code);
                    if (Button("Approve normal join: " + code))
                        Rooms.JoinRoom(code);
                }

                Text("No authentication or ban changes. You approve each join.");
                break;
        }

        if (Editing && Button("Clear board"))
        {
            state = NewBoard();
            dirty = true;
        }
    }

    private static string Clean(string input) => CompanionProtocol.Text(input, 96).Trim();
    private void Acknowledge(string target)
    {
        if (!Editing) Write(".ack", state.Session + "|" + target);
        else
        {
            state.Choices[PhotonNetwork.LocalPlayer.ActorNumber] = 1;
            dirty = true;
        }
    }

    private void Request(string action)
    {
        if (!Editing) Write(".request", action + "|" + state.Session + "|" + Guid.NewGuid().ToString("N"));
    }

    private bool AtGate(int actor, int leg)
    {
        if (state.Start <= 0 || leg < 0 || leg >= state.Points.Count)
            return false;
        if (leg < state.Actors.Count && state.Actors[leg] > 0 && actor != state.Actors[leg])
            return false;
        if (actor == 0 || PhotonNetwork.LocalPlayer.ActorNumber == actor)
            return Vector3.Distance(CreativeTools.Position, V(state.Points[leg])) < .7f;
        foreach (var rig in VRRigCache.ActiveRigs)
            if (rig != null && rig.Creator?.ActorNumber == actor)
                return Vector3.Distance(rig.transform.position, V(state.Points[leg])) < .9f;
        return false;
    }

    private void CollectRequests()
    {
        foreach (int actor in requests.Keys.Where(a => !PhotonNetwork.CurrentRoom.Players.ContainsKey(a)).ToArray())
            requests.Remove(actor);
        foreach (var peer in PhotonNetwork.CurrentRoom.Players.Values)
        {
            if (peer.IsLocal) continue;
            if (Mode == "Synchronized Start Clock" && peer.CustomProperties.TryGetValue(key + ".ack", out var ack) && ack is string time && state.Start > 0 && time == state.Session + "|" + state.Start.ToString("R", System.Globalization.CultureInfo.InvariantCulture) && state.Choices.Count < 64 && !state.Choices.ContainsKey(peer.ActorNumber))
            {
                state.Choices[peer.ActorNumber] = 1;
                dirty = true;
            }

            if (Mode == "Party Rejoin Coordinator" && peer.CustomProperties.TryGetValue(key + ".ack", out var meeting) && meeting is string code && state.Rows.Count > 0 && code == state.Session + "|meeting" && state.Choices.Count < 64 && !state.Choices.ContainsKey(peer.ActorNumber))
            {
                state.Choices[peer.ActorNumber] = 1;
                dirty = true;
            }

            if (!peer.CustomProperties.TryGetValue(key + ".request", out var raw) || raw is not string request || request.Length > 80 || requests.TryGetValue(peer.ActorNumber, out var old) && old == request || requests.Count >= 64 && !requests.ContainsKey(peer.ActorNumber))
                continue;
            requests[peer.ActorNumber] = request;
            string[] pieces = request.Split('|');
            if (pieces.Length != 3 || pieces[1] != state.Session || pieces[2].Length != 32 || !pieces[2].All(Uri.IsHexDigit))
                continue;
            string action = pieces[0];
            if (Mode == "Lobby Turn Queue")
            {
                int at = state.Actors.IndexOf(peer.ActorNumber);
                if (action == "join" && at < 0 && state.Rows.Count < 32)
                {
                    state.Rows.Add(Clean(peer.NickName));
                    state.Actors.Add(peer.ActorNumber);
                    dirty = true;
                }

                if (action == "leave" && at >= 0)
                {
                    state.Rows.RemoveAt(at);
                    state.Actors.RemoveAt(at);
                    dirty = true;
                }
            }

            if (Mode == "Shared Challenge Board" && action.StartsWith("done:", StringComparison.Ordinal) && int.TryParse(action.Substring(5), out int challenge) && challenge >= 0 && challenge < state.Rows.Count)
            {
                state.Choices[challenge] = 1;
                dirty = true;
            }

            if (Mode == "Co-op Route Relay" && action.StartsWith("leg:", StringComparison.Ordinal) && int.TryParse(action.Substring(4), out int leg) && leg == state.Turn && leg < state.Rows.Count && AtGate(peer.ActorNumber, leg))
            {
                state.Turn++;
                dirty = true;
            }
        }
    }

    private void RemovePublication()
    {
        if (!wrote) return;
        wrote = false;
        var player = PhotonNetwork.LocalPlayer;
        if (player == null) return;
        var update = new ExitGames.Client.Photon.Hashtable { { key, null }, { key + ".vote", null }, { key + ".request", null }, { key + ".ack", null } };
        if (PhotonNetwork.InRoom) player.SetCustomProperties(update);
        foreach (var name in update.Keys) player.CustomProperties.Remove(name);
    }

    protected override void Cleanup()
    {
        Zenith.Mods.Room.RoomNotebook.Left -= SessionChanged;
        RemovePublication();
        base.Cleanup();
    }
}
