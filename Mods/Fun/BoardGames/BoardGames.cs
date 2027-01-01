// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using GorillaLocomotion;
using Newtonsoft.Json;
using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;
using Hashtable = ExitGames.Client.Photon.Hashtable;

namespace Zenith.Mods.Fun;

internal sealed class BoardGameState
{
    public int Version = 1, Revision, White, Black, Held = -1, Holder, Hand = -1, OfferActor;
    public string Session = Guid.NewGuid().ToString("N"), Offer = "";
    public float X, Y, Z, Yaw, Size = 0.8f;
    public bool Free, Started;
    public double Expires, Lease;
    public BoardPosition Position = BoardGameRules.New("Checkers");
    internal bool Valid(double now) => Version == 1 && Revision >= 0 && Session != null && Session.Length == 32 && Session.All(Uri.IsHexDigit) && White >= 0 && Black >= 0 && (White == 0 || White != Black) && Held is >= -1 and < 64 && Holder >= 0 && Hand is >= -1 and <= 2 && (Held < 0 ? Holder == 0 && Hand == -1 : Holder > 0 && Hand >= 0 && (Holder == White || Holder == Black)) && OfferActor >= 0 && Offer is "" or "undo" or "reset" && CreativeTools.Finite(X) && CreativeTools.Finite(Y) && CreativeTools.Finite(Z) && Math.Abs(X) < 10000 && Math.Abs(Y) < 10000 && Math.Abs(Z) < 10000 && CreativeTools.Finite(Yaw) && Size is >= 0.4f and <= 1.6f && !double.IsNaN(Expires) && Expires > now && Expires <= now + 40 && !double.IsNaN(Lease) && !double.IsInfinity(Lease) && Lease <= now + 10 && BoardGameRules.Valid(Position) && (Held < 0 || Position.Cells[Held] != 0);
}

internal sealed class BoardGames : BetaFeature
{
    private const string Key = "zenith.boardgame.v1", RequestKey = "zenith.boardgame.request.v1";
    private static readonly JsonSerializerSettings Json = new() { MaxDepth = 12, TypeNameHandling = TypeNameHandling.None, MissingMemberHandling = MissingMemberHandling.Error };
    private static BoardGames? instance;
    private static string game = "Checkers";
    private static bool receive = true, highlights = true, free;
    private static float size = 0.8f, height, yaw;
    private static int promotion = 5;
    private BoardGameState state = new();
    private readonly Stack<BoardPosition> history = new();
    private readonly Dictionary<int, string> requests = new();
    private readonly Dictionary<int, float> budgets = new();
    private readonly Transform?[] pieces = new Transform?[64];
    private readonly Renderer?[] tiles = new Renderer?[64];
    private readonly int[] rendered = new int[64];
    private readonly bool[] legal = new bool[64];
    private readonly bool[] previous = new bool[2];
    private Transform? board;
    private TextMesh? status;
    private int host, shownHeld = -2;
    private bool sharing, placing, dirty, paused;
    private float nextPoll, nextPublish, nextRequest, nextRenew;
    private string wire = "", statusText = "";
    private int wireActor, textRevision = -1;
    private bool textPaused;
    private Camera? desktopCamera;
    private float nextCamera;
    private readonly Color[] tileColors = new Color[64];
    private int Actor => PhotonNetwork.InRoom ? PhotonNetwork.LocalPlayer.ActorNumber : 0;
    private bool Hosting => host == 0 || host == Actor;
    private bool Seated(int actor) => actor == state.White || actor == state.Black;
    private double Now => PhotonNetwork.InRoom ? PhotonNetwork.Time : Time.realtimeSinceStartupAsDouble;

    [MenuButton("Board Games", ButtonType.Toggle, Category = "Fun", Order = 900, runOption = RunOption.Once, Description = "Physical checkers and chess. Grip pieces with either hand; PC uses LMB. Use Board Games settings to host or join.")]
    public static void EnableGames() => Enable<BoardGames>("Board Games");
    [MenuButton("Board Games Controls", ButtonType.Press, Category = "Fun", Order = 901, Description = "Open the native Board Games settings page.")]
    public static void OpenControls() => CategoryManager.Open("Settings/Board Games");
    [MenuDisable("Board Games")]
    public static void DisableGames() => Disable("Board Games");
    [MenuButton("Board Game", ButtonType.Option, Category = "Settings", ForMods = new[] { "Board Games" }, Order = 910, Options = new[] { "Checkers", "Chess" })]
    public static void SetGame() { game = ButtonManager.GetButton("Board Game")!.OptionIndex == 0 ? "Checkers" : "Chess"; CreativeTools.Notice("Selected " + game + ". Create Board starts a new board."); }
    [MenuButton("Create Board", ButtonType.Press, Category = "Settings", ForMods = new[] { "Board Games" }, Order = 911)]
    public static void CreateBoard() => instance?.Create();
    [MenuButton("Join Board", ButtonType.Press, Category = "Settings", ForMods = new[] { "Board Games" }, Order = 912, Description = "Follow the next nearby advertised Zenith board as a spectator.")]
    public static void JoinBoard() => instance?.Join();
    [MenuButton("Take White Seat", ButtonType.Press, Category = "Settings", ForMods = new[] { "Board Games" }, Order = 913)]
    public static void WhiteSeat() => instance?.Send("white");
    [MenuButton("Take Black Seat", ButtonType.Press, Category = "Settings", ForMods = new[] { "Board Games" }, Order = 914)]
    public static void BlackSeat() => instance?.Send("black");
    [MenuButton("Leave Board", ButtonType.Press, Category = "Settings", ForMods = new[] { "Board Games" }, Order = 915)]
    public static void LeaveBoard() { if (instance == null) return; instance.Send("leave"); instance.Unshare(); instance.host = 0; instance.paused = true; }
    [MenuButton("Continue Board Locally", ButtonType.Press, Category = "Settings", ForMods = new[] { "Board Games" }, Order = 916)]
    public static void ContinueLocal() { if (instance == null) return; instance.Unshare(); instance.host = 0; instance.state.White = instance.state.Black = 0; instance.Release(); instance.paused = false; }
    [MenuButton("Place Board", ButtonType.Press, Category = "Settings", ForMods = new[] { "Board Games" }, Order = 917)]
    public static void PlaceBoard() { if (instance != null && instance.Hosting && !instance.state.Started) instance.placing = true; else CreativeTools.Notice("Placement is locked once play starts."); }
    [MenuButton("Board Size", ButtonType.Option, Category = "Settings", ForMods = new[] { "Board Games" }, Order = 918, Options = new[] { "0.8m", "0.4m", "1.2m", "1.6m" })]
    public static void Size() { size = new[] { .8f, .4f, 1.2f, 1.6f }[ButtonManager.GetButton("Board Size")!.OptionIndex]; instance?.Adjust(); }
    [MenuButton("Board Height", ButtonType.Option, Category = "Settings", ForMods = new[] { "Board Games" }, Order = 919, Options = new[] { "0", "+0.2m", "+0.4m", "-0.2m" })]
    public static void Height() { float old = height; height = new[] { 0f, .2f, .4f, -.2f }[ButtonManager.GetButton("Board Height")!.OptionIndex]; if (instance != null && instance.Hosting && !instance.state.Started) { instance.state.Y += height - old; instance.dirty = true; instance.textRevision = -1; } }
    [MenuButton("Board Rotation", ButtonType.Option, Category = "Settings", ForMods = new[] { "Board Games" }, Order = 920, Options = new[] { "0", "90", "180", "270" })]
    public static void Rotation() { yaw = ButtonManager.GetButton("Board Rotation")!.OptionIndex * 90f; instance?.Adjust(); }
    [MenuButton("Board Free Play", ButtonType.Toggle, Category = "Settings", ForMods = new[] { "Board Games" }, Order = 921, runOption = RunOption.Once, Description = "Applies when creating a board; lets seated players arrange pieces without turn enforcement.")]
    public static void FreeOn() => free = true;
    [MenuDisable("Board Free Play")] public static void FreeOff() => free = false;
    [MenuButton("Board Move Highlights", ButtonType.Toggle, Category = "Settings", ForMods = new[] { "Board Games" }, Order = 922, DefaultEnabled = true, runOption = RunOption.Once)]
    public static void HighlightsOn() { highlights = true; if (instance != null) instance.shownHeld = -2; }
    [MenuDisable("Board Move Highlights")] public static void HighlightsOff() { highlights = false; if (instance != null) instance.shownHeld = -2; }
    [MenuButton("Receive Shared Boards", ButtonType.Toggle, Category = "Settings", ForMods = new[] { "Board Games" }, Order = 923, DefaultEnabled = true, runOption = RunOption.Once)]
    public static void ReceiveOn() => receive = true;
    [MenuDisable("Receive Shared Boards")] public static void ReceiveOff() { receive = false; if (instance != null && !instance.Hosting) LeaveBoard(); }
    [MenuButton("Reset Board Match", ButtonType.Press, Category = "Settings", ForMods = new[] { "Board Games" }, Order = 924)]
    public static void ResetMatch() => instance?.Send("reset");
    [MenuButton("Undo Board Move", ButtonType.Press, Category = "Settings", ForMods = new[] { "Board Games" }, Order = 925)]
    public static void Undo() => instance?.Send("undo");
    [MenuButton("Accept Board Request", ButtonType.Press, Category = "Settings", ForMods = new[] { "Board Games" }, Order = 926)]
    public static void Accept() => instance?.Send("accept");
    [MenuButton("Decline Board Request", ButtonType.Press, Category = "Settings", ForMods = new[] { "Board Games" }, Order = 927)]
    public static void Decline() => instance?.Send("decline");
    [MenuButton("Claim Chess Draw", ButtonType.Press, Category = "Settings", ForMods = new[] { "Board Games" }, Order = 928)]
    public static void Draw() => instance?.Send("draw");
    [MenuButton("Chess Promotion", ButtonType.Option, Category = "Settings", ForMods = new[] { "Board Games" }, Order = 929, Options = new[] { "Queen", "Rook", "Bishop", "Knight" })]
    public static void Promotion() => promotion = new[] { 5, 4, 3, 2 }[ButtonManager.GetButton("Chess Promotion")!.OptionIndex];

    protected override void Setup()
    {
        instance = this;
        board = new GameObject("Zenith Board Games").transform; board.SetParent(transform, false);
        for (int i = 0; i < 64; i++)
        {
            var square = Shape("Square " + i, PrimitiveType.Cube, Vector3.zero, Vector3.one);
            square.transform.SetParent(board, false); square.transform.localPosition = new Vector3((i % 8 - 3.5f) / 8f, -.012f, (i / 8 - 3.5f) / 8f); square.transform.localScale = new Vector3(.124f, .02f, .124f);
            tiles[i] = square.GetComponent<Renderer>(); rendered[i] = int.MinValue;
        }
        status = Label("", Vector3.zero, .015f); status.richText = false; status.transform.SetParent(board, false);
        status.transform.localPosition = new Vector3(0f, .03f, -.61f); status.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        for (int i = 0; i < 4; i++)
        {
            var button = Shape("Board control", PrimitiveType.Cube, Vector3.zero, Vector3.one);
            button.transform.SetParent(board, false); button.transform.localPosition = new Vector3(-.375f + i * .25f, 0f, -.84f); button.transform.localScale = new Vector3(.23f, .015f, .1f);
            CreativeTools.Paint(button.GetComponent<Renderer>(), CreativeTools.Theme);
            var caption = Label(new[] { "White", "Black", "Undo / Yes", "Reset / No" }[i], Vector3.zero, .016f);
            caption.richText = false; caption.transform.SetParent(board, false); caption.transform.localPosition = new Vector3(-.375f + i * .25f, .015f, -.84f); caption.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }
        Create(false);
    }
    private void Create(bool share = true)
    {
        Unshare(); host = share ? Actor : 0; sharing = share && PhotonNetwork.InRoom; paused = false; placing = share;
        state = new BoardGameState { Position = BoardGameRules.New(game), Size = size, Free = free, White = sharing ? Actor : 0, Yaw = CreativeTools.Head.eulerAngles.y + yaw };
        Vector3 point = CreativeTools.Position + CreativeTools.Head.forward * .7f + Vector3.up * height;
        state.X = point.x; state.Y = point.y; state.Z = point.z; history.Clear(); requests.Clear(); budgets.Clear(); dirty = true; textRevision = -1; shownHeld = -2; for (int i = 0; i < 64; i++) rendered[i] = int.MinValue;
    }
    private void Adjust() { if (!Hosting || state.Started) return; state.Size = size; state.Yaw = CreativeTools.Head.eulerAngles.y + yaw; dirty = true; textRevision = -1; }
    private void Join()
    {
        if (!receive || !PhotonNetwork.InRoom) { CreativeTools.Notice("Join a room and enable Receive Shared Boards first."); return; }
        int chosen = int.MaxValue, fallback = int.MaxValue;
        foreach (var peer in PhotonNetwork.CurrentRoom.Players.Values)
        {
            if (peer.IsLocal || !Read(peer.ActorNumber, out var candidate)) continue;
            if ((new Vector3(candidate.X, candidate.Y, candidate.Z) - CreativeTools.Position).sqrMagnitude > 225f) continue;
            if (peer.ActorNumber < fallback) fallback = peer.ActorNumber;
            if (peer.ActorNumber > host && peer.ActorNumber < chosen) chosen = peer.ActorNumber;
        }
        if (chosen == int.MaxValue) chosen = fallback;
        if (chosen == int.MaxValue) { CreativeTools.Notice("No nearby shared boards found."); return; }
        Unshare(); host = chosen; paused = false; wire = ""; nextPoll = 0f;
    }
    private bool Read(int actor, out BoardGameState value)
    {
        value = null!;
        if (!PhotonNetwork.CurrentRoom.Players.TryGetValue(actor, out var peer) || !peer.CustomProperties.TryGetValue(Key, out var raw) || raw is not string json || json.Length > 30000 || System.Text.Encoding.UTF8.GetByteCount(json) > 30000) return false;
        if (actor == wireActor && json == wire) { value = state; return state.Valid(Now); }
        try { var parsed = JsonConvert.DeserializeObject<BoardGameState>(json, Json); if (parsed == null || !parsed.Valid(Now)) return false; value = parsed; wireActor = actor; wire = json; return true; }
        catch (JsonException) { return false; }
    }
    protected override void Tick()
    {
        if (board == null) return;
        if (PhotonNetwork.InRoom && Time.unscaledTime >= nextPoll)
        {
            nextPoll = Time.unscaledTime + .2f;
            if (Hosting)
            {
                foreach (var peer in PhotonNetwork.CurrentRoom.Players.Values)
                {
                    if (!peer.CustomProperties.TryGetValue(RequestKey, out var raw) || raw is not string request || request.Length > 200 || requests.TryGetValue(peer.ActorNumber, out var old) && old == request) continue;
                    requests[peer.ActorNumber] = request;
                    if (budgets.TryGetValue(peer.ActorNumber, out float last) && Time.unscaledTime - last < .18f) continue;
                    budgets[peer.ActorNumber] = Time.unscaledTime;
                    string[] parts = request.Split('|');
                    if (parts.Length != 8 || parts[0] != state.Session || !int.TryParse(parts[1], out int revision) || revision != state.Revision || !int.TryParse(parts[3], out int a) || !int.TryParse(parts[4], out int b) || !int.TryParse(parts[5], out int hand) || !int.TryParse(parts[6], out int promote) || !Guid.TryParseExact(parts[7], "N", out _)) continue;
                    Act(peer.ActorNumber, parts[2], a, b, hand, promote);
                }
                if (state.Holder > 0 && (Now > state.Lease || !PhotonNetwork.CurrentRoom.Players.ContainsKey(state.Holder))) Release();
                if (state.Black > 0 && !PhotonNetwork.CurrentRoom.Players.ContainsKey(state.Black)) { state.Black = 0; paused = true; dirty = true; textRevision = -1; }
                if (state.White > 0 && !PhotonNetwork.CurrentRoom.Players.ContainsKey(state.White)) { state.White = 0; paused = true; dirty = true; textRevision = -1; }
                foreach (int actor in requests.Keys.Where(a => !PhotonNetwork.CurrentRoom.Players.ContainsKey(a)).ToArray()) { requests.Remove(actor); budgets.Remove(actor); }
                if (sharing && !placing && (dirty || Time.unscaledTime >= nextPublish)) Publish();
            }
            else if (!receive || !Read(host, out var incoming)) { paused = true; }
            else if (incoming.Session != state.Session || incoming.Revision >= state.Revision)
            {
                if (incoming.Session != state.Session) { history.Clear(); shownHeld = -2; for (int i = 0; i < 64; i++) rendered[i] = int.MinValue; }
                state = incoming; paused = (new Vector3(state.X, state.Y, state.Z) - CreativeTools.Position).sqrMagnitude > 900f;
            }
        }
        board.SetPositionAndRotation(new Vector3(state.X, state.Y, state.Z), Quaternion.Euler(0, state.Yaw, 0)); board.localScale = Vector3.one * state.Size;
        if (state.Started) placing = false;
        if (placing && !Core.Main.IsMenuOpen)
        {
            if (GunLib.UpdateGun(GunLib.AimHand, GunLib.AimPressed, GunLib.SelectPressed, out var point)) { state.X = point.x; state.Y = point.y + height; state.Z = point.z; placing = false; GunLib.Hide(); dirty = true; textRevision = -1; }
        }
        if (!paused && !placing && !Core.Main.IsMenuOpen && !Core.Main.TextInputActive) Input();
        Render();
    }
    private void Publish()
    {
        state.Revision++; state.Expires = Now + 30;
        string json = JsonConvert.SerializeObject(state);
        if (System.Text.Encoding.UTF8.GetByteCount(json) <= 30000 && state.Valid(Now)) PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { Key, json } });
        dirty = false; nextPublish = Time.unscaledTime + 3f;
    }
    private void Send(string action, int a = -1, int b = -1, int hand = -1)
    {
        if (Hosting) { Act(Actor, action, a, b, hand, promotion); return; }
        if (!PhotonNetwork.InRoom || Time.unscaledTime < nextRequest) return;
        nextRequest = Time.unscaledTime + .25f;
        PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { RequestKey, state.Session + "|" + state.Revision + "|" + action + "|" + a + "|" + b + "|" + hand + "|" + promotion + "|" + Guid.NewGuid().ToString("N") } });
    }
    private void Act(int actor, string action, int a, int b, int hand, int promote)
    {
        bool local = !sharing && host == 0;
        if (action is "white" or "black")
        {
            if (actor <= 0) return;
            int oldWhite = state.White, oldBlack = state.Black;
            if (state.Holder == actor) Release();
            if (action == "white" && (state.White == 0 || state.White == actor)) { if (state.Black == actor) state.Black = 0; state.White = actor; }
            if (action == "black" && (state.Black == 0 || state.Black == actor)) { if (state.White == actor) state.White = 0; state.Black = actor; }
            if (state.White != oldWhite || state.Black != oldBlack) { paused = false; dirty = true; textRevision = -1; }
            return;
        }
        if (!local && !Seated(actor)) return;
        if (action == "leave") { if (state.White == actor) state.White = 0; if (state.Black == actor) state.Black = 0; if (state.Holder == actor) Release(); dirty = true; textRevision = -1; return; }
        if (action is "reset" or "undo")
        {
            if (local || state.White == 0 || state.Black == 0) ApplyOffer(action);
            else { state.Offer = action; state.OfferActor = actor; dirty = true; textRevision = -1; }
            return;
        }
        if (action is "accept" or "decline")
        {
            if (state.Offer.Length == 0 || state.OfferActor == actor) return;
            if (action == "accept") ApplyOffer(state.Offer);
            state.Offer = ""; state.OfferActor = 0; dirty = true; textRevision = -1; return;
        }
        if (paused || !local && (state.White == 0 || state.Black == 0)) return;
        int side = local ? state.Position.Side : actor == state.White ? 1 : -1;
        if (!state.Free && side != state.Position.Side) return;
        if (action == "draw") { if (BoardGameRules.ClaimDraw(state.Position)) { Release(); dirty = true; textRevision = -1; } return; }
        if (action == "grab" && Near(actor, hand, a) && state.Held < 0 && a is >= 0 and < 64 && hand is >= 0 and <= 2 && state.Position.Cells[a] != 0 && (state.Free || Math.Sign(state.Position.Cells[a]) == side))
        {
            state.Offer = ""; state.OfferActor = 0; state.Held = a; state.Holder = actor == 0 ? int.MaxValue : actor; state.Hand = hand; state.Lease = Now + 8; shownHeld = -2; dirty = true; textRevision = -1; return;
        }
        if (state.Holder != (actor == 0 ? int.MaxValue : actor)) return;
        if (action == "renew") { state.Lease = Now + 8; dirty = true; textRevision = -1; return; }
        if (action == "drop")
        {
            var before = state.Position.Copy();
            if (BoardGameRules.Move(state.Position, state.Held, b, promote, state.Free)) { history.Push(before); while (history.Count > 128) { var keep = history.Take(128).Reverse().ToArray(); history.Clear(); foreach (var item in keep) history.Push(item); } state.Started = true; }
            Release();
        }
    }
    private bool Near(int actor, int hand, int square)
    {
        if (square is < 0 or > 63 || hand is < 0 or > 2) return false;
        Vector3 target = board!.TransformPoint(Square(square));
        if (actor == Actor || actor == 0) return hand == 2 ? (CreativeTools.Position - target).sqrMagnitude < 100f : (HandPosition(actor, hand) - target).sqrMagnitude < state.Size * state.Size * .15f;
        if (VRRigCache.ActiveRigs == null) return false;
        foreach (var rig in VRRigCache.ActiveRigs)
        {
            if (rig == null || rig.Creator?.ActorNumber != actor) continue;
            if (hand == 2) return (rig.transform.position - target).sqrMagnitude < 100f;
            var t = hand == 0 ? rig.leftHandTransform : rig.rightHandTransform;
            return t != null && (t.position - target).sqrMagnitude < state.Size * state.Size * .15f;
        }
        return false;
    }
    private void ApplyOffer(string action)
    {
        if (action == "reset") { state.Position = BoardGameRules.New(state.Position.Game); history.Clear(); state.Started = false; }
        else if (history.Count > 0) state.Position = history.Pop();
        state.Offer = ""; state.OfferActor = 0; Release(); dirty = true; textRevision = -1;
    }
    private void Release() { textRevision = -1; state.Held = -1; state.Holder = 0; state.Hand = -1; state.Lease = 0; shownHeld = -2; dirty = true; textRevision = -1; }
    private Vector3 Square(int i) => new((i % 8 - 3.5f) / 8f, .025f, (i / 8 - 3.5f) / 8f);
    private int At(Vector3 point)
    {
        Vector3 p = board!.InverseTransformPoint(point);
        int x = Mathf.FloorToInt((p.x + .5f) * 8), y = Mathf.FloorToInt((p.z + .5f) * 8);
        return x is >= 0 and < 8 && y is >= 0 and < 8 && p.y is > -.15f and < .25f ? y * 8 + x : -1;
    }
    private Vector3 HandPosition(int actor, int hand)
    {
        if (actor == Actor || actor == int.MaxValue) return hand == 0 ? CreativeTools.Left.position : hand == 1 ? CreativeTools.Right.position : DesktopPoint();
        if (VRRigCache.ActiveRigs == null) return board!.TransformPoint(Square(Mathf.Max(0, state.Held)));
        foreach (var rig in VRRigCache.ActiveRigs)
            if (rig != null && rig.Creator?.ActorNumber == actor) return hand == 0 ? rig.leftHandTransform.position : rig.rightHandTransform.position;
        return board!.TransformPoint(Square(Mathf.Max(0, state.Held)));
    }
    private Vector3 DesktopPoint()
    {
        if (desktopCamera == null || !desktopCamera.isActiveAndEnabled || Time.unscaledTime >= nextCamera)
        {
            desktopCamera = Camera.main; nextCamera = Time.unscaledTime + 1f;
            foreach (var candidate in Camera.allCameras)
                if (candidate.isActiveAndEnabled && candidate.targetTexture == null && !candidate.stereoEnabled && (desktopCamera == null || candidate.depth > desktopCamera.depth)) desktopCamera = candidate;
        }
        var camera = desktopCamera;
        if (camera == null || Mouse.current == null) return board!.position;
        Ray ray = camera.ScreenPointToRay(Mouse.current.position.ReadValue());
        return new Plane(board!.up, board.position).Raycast(ray, out float distance) && distance < 10f ? ray.GetPoint(distance) : board.position;
    }
    private void Input()
    {
        bool desktop = !XRSettings.isDeviceActive;
        if (desktop && Mouse.current != null)
        {
            Vector2 mouse = Mouse.current.position.ReadValue();
            if (DesktopPointer.Blocked(-1, new Vector2(mouse.x, Screen.height - mouse.y))) { previous[0] = true; return; }
        }
        for (int hand = 0; hand < (desktop ? 1 : 2); hand++)
        {
            int index = desktop ? 2 : hand;
            bool pressed = desktop ? Application.isFocused && Mouse.current?.leftButton.isPressed == true : hand == 0 ? InputLib.LeftGrab : InputLib.RightGrab;
            Vector3 point = desktop ? DesktopPoint() : hand == 0 ? CreativeTools.Left.position : CreativeTools.Right.position;
            if (state.Holder == (Actor == 0 ? int.MaxValue : Actor) && state.Hand == index)
            {
                if (!pressed) Send("drop", b: At(point));
                else if (Time.unscaledTime >= nextRenew) { nextRenew = Time.unscaledTime + 2; Send("renew"); }
            }
            else if (pressed && !previous[hand])
            {
                int square = At(point); if (square >= 0) Send("grab", square, hand: index);
                else Controls(point);
            }
            previous[hand] = pressed;
        }
    }
    private void Controls(Vector3 point)
    {
        Vector3 p = board!.InverseTransformPoint(point);
        if (Math.Abs(p.y) > .18f || p.z > -.78f || p.z < -.92f || Math.Abs(p.x) > .5f) return;
        int column = Mathf.Clamp((int)((p.x + .5f) * 4), 0, 3);
        Send(column switch { 0 => "white", 1 => "black", 2 => state.Offer.Length > 0 ? "accept" : "undo", _ => state.Offer.Length > 0 ? "decline" : "reset" });
    }
    private string PlayerName(int actor)
    {
        if (actor == 0) return sharing ? "Open" : "Local";
        return PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom.Players.TryGetValue(actor, out var peer) ? CompanionProtocol.Text(peer.NickName, 24) : "Disconnected";
    }
    private void Render()
    {
        if (shownHeld != state.Held)
        {
            shownHeld = state.Held;
            for (int i = 0; i < 64; i++) legal[i] = highlights && state.Held >= 0 && BoardGameRules.Legal(state.Position, state.Held, i, state.Free);
        }
        for (int i = 0; i < 64; i++)
        {
            Color color = legal[i] ? Color.green : i == state.Held ? Color.yellow : (i % 8 + i / 8) % 2 == 0 ? new Color(.75f, .7f, .6f) : new Color(.15f, .12f, .2f);
            if (tileColors[i] != color) { CreativeTools.Paint(tiles[i]!, color); tileColors[i] = color; }
            int piece = state.Position.Cells[i];
            if (rendered[i] != piece)
            {
                if (pieces[i] != null) { UnityEngine.Object.Destroy(pieces[i]!.gameObject); pieces[i] = null; }
                rendered[i] = piece;
                if (piece != 0) BuildPiece(i, piece);
            }
            if (pieces[i] != null)
            {
                pieces[i]!.localPosition = i == state.Held ? board!.InverseTransformPoint(HandPosition(state.Holder, state.Hand)) : Square(i);
            }
        }
        if (textRevision == state.Revision && textPaused == paused) return;
        textRevision = state.Revision; textPaused = paused;
        string text = (paused ? "Paused - host unavailable. Continue Locally or Join Board." : state.Position.Game + " | " + state.Position.Message) + "\nWhite: " + PlayerName(state.White) + "   Black: " + PlayerName(state.Black) + (state.Free ? " | Free Play" : "") + "\n" + (state.Offer.Length > 0 ? "Request: " + state.Offer + " | opponent: Accept / Decline" : "Grip a piece. Settings: host, join, placement, promotion") + "\n[White]       [Black]       [" + (state.Offer.Length > 0 ? "Accept" : "Undo") + "]       [" + (state.Offer.Length > 0 ? "Decline" : "Reset") + "]";
        if (text != statusText) { statusText = text; status!.text = text; }
    }
    private void BuildPiece(int square, int value)
    {
        var root = new GameObject("Zenith Board Piece").transform; root.SetParent(board, false); pieces[square] = root;
        int type = Math.Abs(value); bool chess = state.Position.Game == "Chess";
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder); obj.name = "Piece base"; obj.layer = 2;
        var collider = obj.GetComponent<Collider>(); collider.enabled = false; UnityEngine.Object.Destroy(collider);
        obj.transform.SetParent(root, false); obj.transform.localScale = new Vector3(.085f, chess ? .016f : .012f, .085f);
        var renderer = obj.GetComponent<Renderer>(); renderer.sharedMaterial = CreativeTools.Material; CreativeTools.Paint(renderer, value > 0 ? Color.white : new Color(.22f, .15f, .35f));
        var label = new GameObject("Piece label"); label.transform.SetParent(root, false); label.transform.localPosition = new Vector3(0, .035f, 0); label.transform.localRotation = Quaternion.Euler(90, 0, 0);
        var text = label.AddComponent<TextMesh>(); text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.richText = false; text.fontSize = 40; text.characterSize = .018f; text.anchor = TextAnchor.MiddleCenter; text.color = value > 0 ? Color.black : Color.white; text.text = chess ? new[] { "", "P", "N", "B", "R", "Q", "K" }[type] : type == 2 ? "K" : ""; label.GetComponent<Renderer>().sharedMaterial = text.font.material;
        if (chess)
        {
            var top = GameObject.CreatePrimitive(type == 2 ? PrimitiveType.Cube : type is 3 or 5 ? PrimitiveType.Capsule : PrimitiveType.Sphere); top.layer = 2; var c = top.GetComponent<Collider>(); c.enabled = false; UnityEngine.Object.Destroy(c); top.transform.SetParent(root, false); top.transform.localPosition = new Vector3(0, .07f, 0); top.transform.localScale = new Vector3(.04f, .035f + type * .006f, .04f); top.GetComponent<Renderer>().sharedMaterial = CreativeTools.Material; CreativeTools.Paint(top.GetComponent<Renderer>(), value > 0 ? Color.white : new Color(.22f, .15f, .35f));
        }
    }
    private void Unshare()
    {
        if (sharing && PhotonNetwork.InRoom) PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { Key, null } });
        sharing = false;
    }
    protected override void Cleanup()
    {
        if (!Hosting) Send("leave"); Unshare();
        if (PhotonNetwork.InRoom) PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { RequestKey, null } });
        instance = null; history.Clear(); requests.Clear(); budgets.Clear(); GunLib.Hide();
    }
}
