// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using Zenith.Core.Managers;
using Zenith.Mods.Player;

namespace Zenith.Core;

public partial class Main
{
    internal static bool NamesOpen { get; private set; }
    internal static bool NameTyping { get; private set; }
    internal static string NameDraft { get; private set; } = "";
    internal static bool AddingName { get; private set; }
    internal static void OpenNames()
    {
        if (!IsMenuOpen) OpenPC();
        CloseFlowColors(); CloseJarvisControls();
        if (SearchManager.Active) { SearchManager.Close(); CategoryManager.SearchChanged(); }
        SoundboardControlOpen = PositionOpen = false;
        CategoryManager.Open("Player");
        NamesOpen = true; NameTyping = false;
        MenuFeedback.OpenUI(); RequestRefresh();
    }
    internal static void CloseNames() { NamesOpen = NameTyping = false; }
    internal static void EditName(bool add)
    {
        AddingName = add; NameDraft = ""; NameTyping = true;
        MenuFeedback.OpenUI(); RequestRefresh();
    }
    internal static void SubmitName()
    {
        if (!NameTyping) return;
        bool success = AddingName ? NameChanger.Add(NameDraft) : NameChanger.Apply(NameDraft);
        if (success) NameTyping = false;
        RequestRefresh();
    }
    internal static void NameKey(string key)
    {
        switch (key)
        {
            case "Done": SubmitName(); return;
            case "Del": if (NameDraft.Length > 0) NameDraft = NameDraft[..^1]; break;
            case "Clear": NameDraft = ""; break;
            case "Space": break;
            default:
                if (key.Length == 1 && NameDraft.Length < 12 && char.IsLetterOrDigit(key[0])) NameDraft += key.ToUpperInvariant();
                break;
        }
        RequestRefresh();
    }
    internal static void PasteName()
    {
        string? value = NameChanger.Clean(GUIUtility.systemCopyBuffer);
        if (value == null) { Notify("Paste a name with 1-12 letters or digits."); return; }
        NameDraft = value; RequestRefresh();
    }
}
