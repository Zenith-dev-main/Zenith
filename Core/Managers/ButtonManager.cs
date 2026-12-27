// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using System.Reflection;
using UnityEngine;
using Zenith.Stuff;

namespace Zenith.Core.Managers;

public static class ButtonManager
{
    public sealed class ButtonData
    {
        public MenuButtonAttribute Attribute = null!;
        public Action Run = null!;
        public Action? OnEnable;
        public Action? OnDisable;
        public bool Enabled;
        public int OptionIndex;
        public string Name => Attribute.Name ?? string.Empty;
        public ButtonType Type => Attribute.Type;
        public string Category => Attribute.Category;
        public string Option => Type == ButtonType.Option && Attribute.Options.Length > 0 ? Attribute.Options[OptionIndex] : "";
        public string DisplayName
        {
            get
            {
                string label = Category is "Safety" or "Detected" ? TranslationManager.T(Name) : MenuTextStyle.Format(TranslationManager.T(Name), Name);
                if (!string.IsNullOrWhiteSpace(Attribute.Controls)) label += " " + Attribute.Controls;
                if (Type == ButtonType.Toggle) return $"{label} [{TranslationManager.T(Enabled ? "ON" : "OFF")}]";
                return Type == ButtonType.Option ? $"{label}: {TranslationManager.T(Option)}" : label;
            }
        }
    }

    private static readonly List<ButtonData> All = new();
    private static readonly Dictionary<string, ButtonData> ByName = new(StringComparer.OrdinalIgnoreCase);
    private static ButtonData[] UpdateRuns = Array.Empty<ButtonData>();
    private static ButtonData[] FixedRuns = Array.Empty<ButtonData>();
    private static ButtonData[] LateRuns = Array.Empty<ButtonData>();
    internal static IReadOnlyList<ButtonData> EnabledMods { get; private set; } = Array.Empty<ButtonData>();
    public static IReadOnlyList<ButtonData> Buttons => All;
    internal static bool Restoring;
    public static bool Initialized { get; private set; }
    public static event Action<string>? OnNotification;
    public static event Action? OnButtonsChanged;
    internal static event Action? OnEnabledModsChanged;

    public static void Initialize()
    {
        if (Initialized) return;
        var enables = new Dictionary<string, Action>(StringComparer.OrdinalIgnoreCase);
        var disables = new Dictionary<string, Action>(StringComparer.OrdinalIgnoreCase);
        foreach (Type type in typeof(ButtonManager).Assembly.GetTypes())
        {
            foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                MenuButtonAttribute? attr = method.GetCustomAttribute<MenuButtonAttribute>();
                MenuEnableAttribute? enable = method.GetCustomAttribute<MenuEnableAttribute>();
                MenuDisableAttribute? disable = method.GetCustomAttribute<MenuDisableAttribute>();
                if (attr == null && enable == null && disable == null) continue;
                if (method.ReturnType != typeof(void) || method.GetParameters().Length != 0 || method.ContainsGenericParameters)
                {
                    Debug.LogWarning($"[{Constantss.GUID}] Invalid attributed method: {type.Name}.{method.Name}");
                    continue;
                }
                Action action;
                try { action = (Action)Delegate.CreateDelegate(typeof(Action), method); }
                catch (Exception ex) { Debug.LogWarning($"[{Constantss.GUID}] Invalid button delegate: {ex.Message}"); continue; }
                if (attr != null)
                {
                    if (string.IsNullOrWhiteSpace(attr.Name) || (attr.Name != null && ByName.ContainsKey(attr.Name)) || (attr.Type == ButtonType.Option && (attr.Options == null || attr.Options.Length == 0)))
                    {
                        Debug.LogWarning($"[{Constantss.GUID}] Duplicate/invalid button: {attr.Name}");
                        continue;
                    }
                    if (CategoryManager.IsReserved(attr.Category))
                    {
                        Debug.LogWarning($"[{Constantss.GUID}] Invalid or reserved category '{attr.Category}'. Moved {attr.Name} to Main.");
                        attr.Category = "Main";
                    }
                    ButtonData data = new() { Attribute = attr, Run = action };
                    All.Add(data);
                    ByName.Add(data.Name, data);
                }
                if (enable != null) enables[enable.Name] = action;
                if (disable != null) disables[disable.Name] = action;
            }
        }
        int count;
        do
        {
            count = All.Count;
            var categories = new HashSet<string>(GetCategories(), StringComparer.OrdinalIgnoreCase);
            for (int i = All.Count - 1; i >= 0; i--)
            {
                var attr = All[i].Attribute;
                if ((attr.ForCategory.Length == 0 || categories.Contains(CategoryManager.GroupName(attr.ForCategory))) &&
                    (attr.ForMods.Length == 0 || attr.ForMods.Any(ByName.ContainsKey))) continue;
                ByName.Remove(All[i].Name);
                All.RemoveAt(i);
            }
        } while (count != All.Count);
        All.Sort((a, b) =>
        {
            int c = string.Compare(CategoryManager.GroupName(a.Category), CategoryManager.GroupName(b.Category), StringComparison.OrdinalIgnoreCase);
            if (c != 0) return c;
            c = a.Attribute.Order.CompareTo(b.Attribute.Order);
            return c != 0 ? c : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
        });
        foreach (ButtonData button in All)
        {
            enables.TryGetValue(button.Name, out button.OnEnable);
            disables.TryGetValue(button.Name, out button.OnDisable);
        }
        Initialized = true;
        foreach (ButtonData button in All)
            if (button.Type == ButtonType.Toggle && button.Attribute.DefaultEnabled) SetEnabled(button, true);
        Debug.Log($"[{Constantss.GUID}] Registered {All.Count} menu buttons.");
        OnButtonsChanged?.Invoke();
    }

    internal static void Shutdown()
    {
        if (!Initialized) return;
        Initialized = false;
        UpdateRuns = FixedRuns = LateRuns = Array.Empty<ButtonData>();
        foreach (ButtonData button in All)
        {
            if (!button.Enabled || button.Type != ButtonType.Toggle) continue;
            button.Enabled = false;
            Execute(button.OnDisable, button.Name);
        }
        All.Clear();
        ByName.Clear();
        EnabledMods = Array.Empty<ButtonData>();
        OnEnabledModsChanged?.Invoke();
    }

    public static ButtonData? GetButton(string name) => ByName.TryGetValue(MenuPreferences.CurrentName(name), out var value) ? value : null;
    public static List<ButtonData> GetCategory(string name)
    {
        string category = CategoryManager.GroupName(name);
        return All.Where(b => string.Equals(CategoryManager.GroupName(b.Category), category, StringComparison.OrdinalIgnoreCase)).ToList();
    }
    public static IEnumerable<string> GetCategories() => All.Select(b => CategoryManager.GroupName(b.Category)).Distinct(StringComparer.OrdinalIgnoreCase);
    public static IEnumerable<string> GetEnabledNames() => EnabledMods.Select(b => b.Name);
    internal static bool UpdateLocked(ButtonData? button) => button?.Name is
        "Summon Lucy" or "Despawn Lucy" or "Grab Lucy" or "Move Lucy Gun" or "Freeze Lucy" or "Pet Lucy" or "Lucy Physics" or "Lucy Physics Bounce";

    private static bool CheckUpdateLock(ButtonData button)
    {
        if (!UpdateLocked(button)) return false;
        if (!Restoring) OnNotification?.Invoke("Lucy mods are locked until a future update.");
        return true;
    }

    public static void Press(string name) { ButtonData? button = GetButton(name); if (button != null) Press(button); }
    public static void Press(ButtonData button)
    {
        if (!All.Contains(button) || CheckUpdateLock(button)) return;
        if (button.Type == ButtonType.Press && !Mods.Safety.SessionSafety.Allow(button)) return;
        if (button.Type == ButtonType.Press) Mods.Safety.SafetyJournal.Record("press", button.Name);
        if (button.Type == ButtonType.Toggle)
        {
            bool requested = !button.Enabled;
            SetEnabled(button, requested);
            if (button.Enabled == requested) CategoryManager.RecordUse(button);
        }
        else if (button.Type == ButtonType.Option) PressOption(button, 1);
        else if (Execute(button.Run, button.Name))
        {
            CategoryManager.RecordUse(button);
            Notify(button, button.Attribute.messagePress, $"{TranslationManager.T(button.Name)} {TranslationManager.T("pressed")}");
        }
    }

    public static void SetEnabled(string name, bool state) { ButtonData? button = GetButton(name); if (button != null) SetEnabled(button, state); }
    public static void SetEnabled(ButtonData button, bool state)
    {
        if (!Initialized || !All.Contains(button) || button.Type != ButtonType.Toggle || button.Enabled == state) return;
        if (state && (CheckUpdateLock(button) || !Mods.Safety.SessionSafety.Allow(button))) return;
        button.Enabled = state;
        Mods.Safety.SafetyJournal.Record(state ? "enable" : "disable", button.Name);
        if (state)
        {
            Mods.Safety.CreativeConflicts.OnEnable(button);
            Mods.Safety.ExpansionConflicts.OnEnable(button);
            if (!Execute(button.OnEnable, button.Name) ||
                (button.Enabled && button.Attribute.runOption == RunOption.Once && !Execute(button.Run, button.Name)))
            {
                if (button.Enabled) SetEnabled(button, false);
                return;
            }
        }
        else Execute(button.OnDisable, button.Name);
        if (button.Enabled != state) return;

        RefreshSchedule(button.Attribute.runOption);
        if (!IsSetting(button))
        {
            EnabledMods = All.Where(b => b.Type == ButtonType.Toggle && b.Enabled && !IsSetting(b)).ToArray();
            OnEnabledModsChanged?.Invoke();
        }
        OnButtonsChanged?.Invoke();
        if (state) Notify(button, button.Attribute.messageEnable, $"{TranslationManager.T(button.Name)} {TranslationManager.T("enabled")}");
        else Notify(button, button.Attribute.messageDisable, $"{TranslationManager.T(button.Name)} {TranslationManager.T("disabled")}");
    }

    public static void ChangeOption(ButtonData button, int direction) => ChangeOption(button, direction, false);
    internal static void PressOption(ButtonData button, int direction) => ChangeOption(button, direction, true);

    private static void ChangeOption(ButtonData button, int direction, bool userPressed)
    {
        if (!All.Contains(button) || button.Type != ButtonType.Option) return;
        int count = button.Attribute.Options.Length;
        int next = button.OptionIndex + direction;
        next = button.Attribute.LoopOptions ? (next % count + count) % count : Mathf.Clamp(next, 0, count - 1);
        if (next != button.OptionIndex && SetOption(button, next) && userPressed)
            CategoryManager.RecordUse(button);
    }

    public static bool SetOption(ButtonData button, int next)
    {
        if (!All.Contains(button) || button.Type != ButtonType.Option || next < 0 || next >= button.Attribute.Options.Length) return false;
        if (CheckUpdateLock(button)) return false;
        if (next == button.OptionIndex) return true;
        button.OptionIndex = next;
        bool success = Execute(button.Run, button.Name);
        Notify(button, button.Attribute.messagePress, $"{TranslationManager.T(button.Name)}: {TranslationManager.T(button.Option)}");
        OnButtonsChanged?.Invoke();
        return success;
    }

    private static bool IsSetting(ButtonData button) => string.Equals(button.Category, "Settings", StringComparison.OrdinalIgnoreCase);
    private static void RefreshSchedule(RunOption phase)
    {
        if (phase == RunOption.Once) return;
        var runs = All.Where(b => b.Enabled && b.Type == ButtonType.Toggle && b.Attribute.runOption == phase).ToArray();
        switch (phase)
        {
            case RunOption.Update: UpdateRuns = runs; break;
            case RunOption.FixedUpdate: FixedRuns = runs; break;
            case RunOption.LateUpdate: LateRuns = runs; break;
        }
    }

    public static void Update() { Mods.Safety.SessionSafety.Tick(); RunPhase(UpdateRuns); }
    public static void FixedUpdate() => RunPhase(FixedRuns);
    public static void LateUpdate() => RunPhase(LateRuns);
    private static void RunPhase(ButtonData[] runs)
    {
        foreach (ButtonData button in runs)
            if (button.Enabled && (!Mods.Safety.SessionSafety.Allow(button, false) || !Execute(button.Run, button.Name))) SetEnabled(button, false);
    }

    private static bool Execute(Action? action, string name)
    {
        if (action == null) return true;
        try { action(); return true; }
        catch (Exception ex) { Debug.LogError($"[{Constantss.GUID}] {name}: {ex}"); return false; }
    }

    private static void Notify(ButtonData button, string message, string fallback)
    {
        if (!Restoring && button.Attribute.Notify) OnNotification?.Invoke(string.IsNullOrWhiteSpace(message) ? fallback : message);
    }
}
