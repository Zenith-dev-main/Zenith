// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Newtonsoft.Json;
using GorillaNetworking;
using UnityEngine;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Stuff;

namespace Zenith.Mods.Player;

public static class NameChanger
{
    internal static readonly string[] Defaults = { "IKNOWURNAME", "ICANSEEYOU", "BEHINDYOU", "DONTLOOKBACK", "NOTALONE", "YOUCANTHIDE", "ICANHEARYOU", "TURNAROUND", "STILLHERE", "DONTLEAVE", "THEYWATCH", "LOOKUP", "PBBV", "DAISY", "ECHO", "J3VU", "STATUE", "TIPTOE", "SMILER", "NULL", "NOTFOUND", "WHOAMI" };
    private sealed class SavedNames
    {
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> Names = new(Defaults);
        public int Index, Interval;
    }
    private static SavedNames? saved;
    private static readonly CreativeTools.Session Session = new();
    private static readonly float[] Intervals = { 10f, 5f, 20f, 30f };
    private static float nextCycle, nextChange;
    private static string PathName => Path.Combine(FileManager.RootFolder, "scary-names.json");
    private static SavedNames State { get { if (saved == null) Load(); return saved!; } }
    internal static int Count => State.Names.Count;
    internal static int Index => State.Index;
    internal static string Selected => State.Names[State.Index];

    internal static string? Clean(string value)
    {
        value = (value ?? "").Trim().ToUpperInvariant();
        if (value.Length is < 1 or > 12) return null;
        foreach (char c in value) if (!(c >= 'A' && c <= 'Z' || c >= '0' && c <= '9')) return null;
        return value;
    }
    private static void Normalize(SavedNames state)
    {
        state.Names = (state.Names ?? new()).Select(Clean).Where(n => n != null).Select(n => n!).Distinct(StringComparer.Ordinal).Take(64).ToList();
        if (state.Names.Count == 0) state.Names = new(Defaults);
        state.Index = Math.Clamp(state.Index, 0, state.Names.Count - 1);
        state.Interval = Math.Clamp(state.Interval, 0, Intervals.Length - 1);
    }
    private static void Load()
    {
        saved = new();
        try
        {
            if (File.Exists(PathName) && new FileInfo(PathName).Length <= 32768)
                saved = JsonConvert.DeserializeObject<SavedNames>(File.ReadAllText(PathName), new JsonSerializerSettings { MaxDepth = 8, TypeNameHandling = TypeNameHandling.None }) ?? new();
        }
        catch (Exception ex) { Debug.LogWarning("[Zenith] Name list: " + ex.Message); }
        Normalize(saved);
        var button = ButtonManager.GetButton("Name Cycle Interval");
        if (button != null) button.OptionIndex = saved.Interval;
    }
    private static void Save()
    {
        try
        {
            Directory.CreateDirectory(FileManager.RootFolder);
            string temp = PathName + ".tmp";
            File.WriteAllText(temp, JsonConvert.SerializeObject(State, Formatting.Indented));
            if (File.Exists(PathName)) File.Replace(temp, PathName, null); else File.Move(temp, PathName);
        }
        catch (Exception ex) { Debug.LogWarning("[Zenith] Could not save name list: " + ex.Message); }
    }
    [MenuButton("Name Changer", ButtonType.Press, Category = "Player", Order = 920, Notify = false)]
    public static void Open() => Core.Main.OpenNames();
    [MenuButton("Cycle Scary Names", ButtonType.Toggle, Category = "Player", Order = 921, RememberState = false, Description = "Cycle the saved name list using the normal game name check.")]
    public static void Tick()
    {
        if (Session.Changed()) { ButtonManager.SetEnabled("Cycle Scary Names", false); return; }
        if (Core.Main.NameTyping || Time.unscaledTime < nextCycle || NetworkSystem.Instance == null || GorillaComputer.instance == null) return;
        nextCycle = Time.unscaledTime + Intervals[State.Interval];
        Cycle(1);
    }
    [MenuEnable("Cycle Scary Names")]
    public static void StartCycle()
    {
        Session.Changed();
        nextCycle = Time.unscaledTime + Intervals[State.Interval];
        PortTools.Register(StopSession);
    }
    private static void StopSession() => ButtonManager.SetEnabled("Cycle Scary Names", false);
    [MenuDisable("Cycle Scary Names")]
    public static void StopCycle() => nextCycle = 0;
    [MenuButton("Name Cycle Interval", ButtonType.Option, Category = "Settings", Order = 3603, ForMods = new[] { "Name Changer", "Cycle Scary Names" }, Options = new[] { "10s", "5s", "20s", "30s" }, Notify = false)]
    public static void SetInterval()
    {
        int index = ButtonManager.GetButton("Name Cycle Interval")!.OptionIndex;
        State.Interval = Math.Clamp(index, 0, Intervals.Length - 1);
        ButtonManager.GetButton("Name Cycle Interval")!.OptionIndex = State.Interval;
        nextCycle = Time.unscaledTime + Intervals[State.Interval];
        Save();
    }
    internal static void Cycle(int direction)
    {
        State.Index = (State.Index + direction % Count + Count) % Count;
        Save();
        Apply(Selected);
        Core.Main.RequestRefresh();
    }
    internal static bool Add(string value)
    {
        string? name = Clean(value);
        if (name == null) { CreativeTools.Notice("Use 1-12 letters or digits."); return false; }
        int index = State.Names.IndexOf(name);
        if (index >= 0) { State.Index = index; Save(); return true; }
        if (Count >= 64) { CreativeTools.Notice("The saved name list is full (64)."); return false; }
        State.Names.Add(name); State.Index = Count - 1;
        Save();
        return true;
    }
    internal static void Remove()
    {
        if (Count <= 1) { CreativeTools.Notice("Keep at least one saved name."); return; }
        State.Names.RemoveAt(State.Index); State.Index = Math.Min(State.Index, Count - 1);
        Save(); Core.Main.RequestRefresh();
    }
    internal static bool Apply(string value)
    {
        string? name = Clean(value);
        if (name == null) { CreativeTools.Notice("Use 1-12 letters or digits."); return false; }
        var computer = GorillaComputer.instance; var network = NetworkSystem.Instance;
        if (computer == null || network == null) { CreativeTools.Notice("The game's name settings are not ready."); return false; }
        if (Time.unscaledTime < nextChange) { CreativeTools.Notice("Wait a moment before changing names again."); return false; }
        if (!computer.CheckAutoBanListForName(name)) { CreativeTools.Notice("The game does not allow that name."); return false; }
        network.SetMyNickName(name); computer.currentName = computer.savedName = name;
        PlayerPrefs.SetString("playerName", name); PlayerPrefs.Save();
        nextChange = Time.unscaledTime + 2f;
        CreativeTools.Notice("Name changed to " + name + ".");
        return true;
    }
}
