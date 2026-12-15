// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra

using GorillaNetworking;
using Photon.Pun;
using UnityEngine;
using Zenith.Core.AGUI.GUIHelpers;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;

namespace Zenith.Mods.Room;

internal static class Room
{
    internal static bool ValidCode(string? code) => code is { Length: >= 1 and <= 12 } && code.All(c => c is >= 'A' and <= 'Z' or >= '0' and <= '9');

    internal static void JoinRoom(string? text)
    {
        string code = text?.Trim().ToUpperInvariant() ?? "";
        if (!ValidCode(code)) { CreativeTools.Notice("Use a room code with 1-12 letters or numbers."); return; }
        if (PhotonNetwork.CurrentRoom?.Name == code) { CreativeTools.Notice("You're already in that room."); return; }
        var controller = PhotonNetworkController.Instance;
        if (controller == null) { CreativeTools.Notice("The room controller isn't ready."); return; }
        controller.AttemptToJoinSpecificRoom(code, JoinType.Solo);
    }
}

internal sealed class RoomNotebook : MonoBehaviourPunCallbacks
{
    private const string WindowName = "Room Notebook";
    private static readonly string[] Tabs = { "Favorites", "History" };
    private static RoomNotebook? instance;
    internal static event Action? Left;
    private readonly List<string> favorites = new(), history = new();
    private string error = "";
    private bool visible;
    private int tab;
    private Vector2 scroll;
    private Rect window = new(100, 100, 370, 420);
    private static string PathName => Path.Combine(FileManager.RootFolder, "room-favorites.txt");
    private Photon.Realtime.Room? current;
    private float joined, banked;
    internal static float RoomSeconds => instance != null && instance.current != null ? Mathf.Max(0, Time.unscaledTime - instance.joined) : 0;
    internal static float SessionSeconds => instance == null ? 0f : instance.banked + RoomSeconds;

    internal static void Initialize(GameObject host)
    {
        if (instance != null) return;
        instance = host.AddComponent<RoomNotebook>();
        instance.Load();
        instance.RoomChanged(PhotonNetwork.CurrentRoom);
    }

    public override void OnJoinedRoom() => RoomChanged(PhotonNetwork.CurrentRoom);
    public override void OnLeftRoom() => RoomChanged(null);
    public override void OnDisconnected(Photon.Realtime.DisconnectCause cause) => RoomChanged(null);

    private void RoomChanged(Photon.Realtime.Room? room)
    {
        if (ReferenceEquals(room, current)) return;
        if (current != null) Left?.Invoke();
        banked += RoomSeconds;
        current = room;
        joined = Time.unscaledTime;
        if (room == null || !Room.ValidCode(room.Name)) return;
        history.Remove(room.Name);
        history.Insert(0, room.Name);
        if (history.Count > 30) history.RemoveAt(30);
    }

    [MenuButton("Favorite Rooms", ButtonType.Press, Category = "Room", Order = 700, Description = "Save favorite codes on this PC.", Notify = false)]
    public static void Favorites() => Open(0);

    [MenuButton("Room History", ButtonType.Press, Category = "Room", Order = 701, Description = "View up to 30 recent rooms from this session.", Notify = false)]
    public static void History() => Open(1);

    [MenuButton("Join Clipboard Room", ButtonType.Press, Category = "Room", Order = 702, Description = "Join the code on your clipboard.", Notify = false)]
    public static void JoinClipboard() => Room.JoinRoom(GUIUtility.systemCopyBuffer);

    [MenuButton("Copy Room Code", ButtonType.Press, Category = "Room", Order = 703, Notify = false)]
    public static void CopyCode()
    {
        var room = PhotonNetwork.CurrentRoom;
        if (room == null || !Room.ValidCode(room.Name)) { CreativeTools.Notice("No room code available."); return; }
        GUIUtility.systemCopyBuffer = room.Name;
        CreativeTools.Notice("Copied room code.");
    }

    [MenuButton("Join Last Room", ButtonType.Press, Category = "Room", Order = 704, Description = "Join your previous room from this session.", Notify = false)]
    public static void JoinLast()
    {
        string? code = instance?.history.FirstOrDefault(name => name != PhotonNetwork.CurrentRoom?.Name);
        if (code == null) { CreativeTools.Notice("No previous room this session."); return; }
        Room.JoinRoom(code);
    }

    private static void Open(int page)
    {
        if (instance == null) return;
        var notebook = instance;
        notebook.tab = page;
        notebook.scroll = Vector2.zero;
        notebook.visible = true;
        GUIManager.Register(WindowName, notebook.SetVisible, () => notebook != null && notebook.visible, notebook.CreateGUI, () => notebook.window);
    }

    private void SetVisible(bool open)
    {
        visible = open;
        if (!open) GUIManager.Unregister(WindowName);
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(PathName)) return;
            if (new FileInfo(PathName).Length > 4096) { error = "Saved room list is too large."; return; }
            favorites.AddRange(File.ReadLines(PathName).Where(Room.ValidCode).Distinct().Take(30));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { error = "Couldn't read saved rooms."; }
    }

    private void Save()
    {
        try
        {
            Directory.CreateDirectory(FileManager.RootFolder);
            string temporary = PathName + ".tmp";
            File.WriteAllLines(temporary, favorites);
            if (File.Exists(PathName)) File.Replace(temporary, PathName, null);
            else File.Move(temporary, PathName);
            error = "";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { error = "Couldn't save favorites."; }
    }

    private void CreateGUI() => window = MenuHelper.MakeWindow(854100, window, Contents, "Zenith Rooms");

    private void Contents(int id)
    {
        tab = MenuHelper.Toolbar(tab, Tabs);
        string code = PhotonNetwork.CurrentRoom?.Name ?? "";
        if (Room.ValidCode(code) && !favorites.Contains(code) && favorites.Count < 30 && MenuHelper.Button("Favorite Current Room"))
        {
            favorites.Add(code);
            Save();
        }
        var codes = tab == 0 ? favorites : history;
        MenuHelper.Label(tab == 0 ? "Favorites are saved on this PC." : "History lasts until you close the game.");
        scroll = GUILayout.BeginScrollView(scroll);
        string? remove = null;
        foreach (string name in codes)
        {
            GUILayout.BeginHorizontal();
            if (MenuHelper.Button("Join " + name)) Room.JoinRoom(name);
            if (tab == 0 && MenuHelper.Button("Remove", GUILayout.Width(85))) remove = name;
            GUILayout.EndHorizontal();
        }
        GUILayout.EndScrollView();
        if (remove != null) { favorites.Remove(remove); Save(); }
        if (tab == 1 && MenuHelper.Button("Clear History")) history.Clear();
        if (error.Length > 0) MenuHelper.Label(error);
        if (MenuHelper.Button("Close")) SetVisible(false);
        GUI.DragWindow();
    }

    private void OnDestroy()
    {
        if (instance != this) return;
        GUIManager.Unregister(WindowName);
        instance = null;
    }
}
