// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Zenith.Core.Managers;
using Zenith.Mods.Settings;
using Zenith.Stuff;
using static Zenith.Core.Main;
using static Zenith.Core.Managers.MenuButtonCollider;
using static Zenith.Core.MenuWidgets;
using static Zenith.Core.Managers.TranslationManager;
using Data = Zenith.Core.Managers.ButtonManager.ButtonData;

namespace Zenith.Core;

internal sealed partial class MenuView
{
    private readonly Transform root;
    private readonly MenuBody body;
    private readonly MenuSurface panel, divider, rightDivider, keyboard;
    private readonly Text title, info, categoryLabel, empty, keyboardTitle, keyboardQuery;
    private readonly List<MenuButtonCollider> buttons = new();
    private readonly List<MenuButtonCollider> pressed = new(2);
    private int used;
    private MenuButtonCollider? hover;
    internal bool KeyboardVisible { get; private set; }
    internal Text Stats => info;
    internal GameObject Background => panel.gameObject;

    internal MenuView(Transform parent)
    {
        root = parent;
        body = parent.gameObject.AddComponent<MenuBody>();
        body.Initialize(parent.GetComponent<Canvas>());
        panel = Surface("Panel", MenuLayout.Panel);
        divider = Surface("Divider", new Rect(122, 310, 580, 6));
        rightDivider = Surface("Right Divider", Rect.zero);
        keyboard = Surface("Keyboard", Rect.zero);
        keyboardTitle = Caption("Keyboard Title", Rect.zero);
        keyboardQuery = Caption("Keyboard Query", Rect.zero);
        title = Caption("Title", new Rect(116, 140, 592, 106));
        info = Caption("Status", new Rect(116, 236, 592, 57));
        categoryLabel = Caption("Category", new Rect(192, 291, 440, 44));
        empty = Caption("Empty", new Rect(152, 486, 520, 240));
        CreatePlayer();
    }

    private MenuSurface Surface(string name, Rect box)
    {
        var rect = Child(root, name);
        Place(rect, box);
        return rect.gameObject.AddComponent<MenuSurface>();
    }

    private Text Caption(string name, Rect box)
    {
        Text text = Label(root, name);
        Place(text.rectTransform, box);
        return text;
    }

    private void Button(Rect box, string text, Action? click, Style style = Style.Row,
        string icon = "", bool active = false, Data? data = null, string controls = "")
    {
        if (used >= buttons.Count)
        {
            var item = Child(root, "Button").gameObject.AddComponent<MenuButtonCollider>();
            item.Initialize(this);
            buttons.Add(item);
        }
        var button = buttons[used++];
        if (!button.gameObject.activeSelf) button.gameObject.SetActive(true);
        button.Bind(box, data == null && text.Length > 1 ? T(text) : text, click, style, icon, active, data, controls);
    }

    internal void Refresh(bool showKeyboard, int fps)
    {
        used = 0;
        hover = null;
        if (UsageTelemetry.ConsentOpen) { UsageConsent(); return; }
        bool home = CategoryManager.IsHome;
        bool player = SoundboardControlOpen;
        bool warning = CategoryManager.ConfirmingDetected;
        bool pages = !warning && !player && !NamesOpen && (FlowColorsOpen || JarvisControlsOpen || CategoryManager.TotalPages > 1);
        bool search = SearchManager.Active;
        KeyboardVisible = showKeyboard && TextInputActive;
        Color edge = MenuOutlineColor;
        MenuDesignProfile profile = MenuDesigns.Current;
        Place(panel.rectTransform, profile.Panel);
        Color panelTop = profile.Concept ? MenuColor : Color.Lerp(MenuColor, ButtonColor, 0.13f);
        panel.Style(profile.PanelRadius, CodeRot.Tint(panelTop), CodeRot.Tint(MenuColor), edge, Mathf.Clamp(Outlinethick, 2, 16));
        Place(title.rectTransform, profile.Title);
        Place(info.rectTransform, profile.Status);
        keyboard.enabled = KeyboardVisible;
        keyboardTitle.enabled = keyboardQuery.enabled = KeyboardVisible && KeyboardSettings.Panel;

        SetLabel(title, CodeRot.Title(Constantss.MenuName), DesignStore.Active is {} activeTitle ? (int)activeTitle.Number("header.title.size") : 82, true, TextColor);
        title.enabled = DesignStore.Active?.Flag("header.title.visible") ?? true;
        SetLabel(info, "", DesignStore.Active is {} activeStatus ? (int)activeStatus.Number("header.status.size") : 29, false, MutedTextColor, false);
        Status(fps);
        CategoryHeader(player, search, home);
        empty.enabled = false;
        Button(MenuLayout.Discord, "", OpenDiscord, Style.Frame, "discord");
        Button(MenuLayout.Leave, MenuDesigns.Current.LeaveText, LeaveRoom, Style.Frame);
        bool searchBar = MenuDesigns.Current.SearchBar;
        bool customPage = PositionOpen || player || FlowColorsOpen || JarvisControlsOpen || NamesOpen || warning;
        if (!searchBar || !customPage)
            Button(MenuLayout.Search, searchBar ? "Search..." : "", warning ? null : ToggleSearch, Style.Frame, "Search", search);
        Button(MenuLayout.Previous, "", FlowColorsOpen ? () => SelectFlowColor(!FlowColorEnd) : JarvisControlsOpen ? () => ChangeJarvisPage(-1) : PositionOpen ? () => ChangeAxis(-1) : pages ? CategoryManager.PreviousPage : null, Style.Side, "Arrow_Left");
        Button(MenuLayout.Next, "", FlowColorsOpen ? () => SelectFlowColor(!FlowColorEnd) : JarvisControlsOpen ? () => ChangeJarvisPage(1) : PositionOpen ? () => ChangeAxis(1) : pages ? CategoryManager.NextPage : null, Style.Side, "Arrow_Right");
        bool settingsGroup = CategoryManager.IsSettingsGroup;
        bool splitFooter = !profile.Docked && !warning && !PositionOpen && !player && !FlowColorsOpen && !JarvisControlsOpen && !NamesOpen && (settingsGroup || home && CategoryManager.PageNumber == 0);
        if (splitFooter)
        {
            Button(MenuLayout.Settings, settingsGroup ? CategoryManager.CurrentCategory == SettingsGroups.Flow ? "Back to Array List" : "Back to Settings" : "Settings", settingsGroup ? BackToSettings : CategoryManager.OpenSettings, Style.Frame);
            Button(MenuLayout.SmallHome, "Home", GoHome, Style.Home, "Home");
        }
        else if (profile.Concept)
        {
            if (profile.HomeLabel) Button(MenuLayout.Home, "Home", GoHome, Style.Home, "Home");
            else Button(MenuLayout.Home, "", GoHome, Style.Frame, "Home");
        }
        else if (profile.Docked)
        {
            Button(MenuLayout.Home, searchBar ? "Home" : "", GoHome, searchBar ? Style.Home : Style.Frame, "Home");
        }
        else Button(MenuLayout.Home, "Home", GoHome, Style.Home, "Home");

        if (warning) DetectedWarning();
        else if (FlowColorsOpen) FlowColors();
        else if (PositionOpen) PositionControls();
        else if (player) PlayerControls();
        else if (JarvisControlsOpen) JarvisControls();
        else if (NamesOpen) NameControls();
        else if (home || CategoryManager.IsSettingsRoot) Categories();
        else Entries();
        SetPlayerVisible(player);
        SetNamesVisible(NamesOpen);
        if (colorPreview != null) colorPreview.enabled = FlowColorsOpen;
        SetJarvisVisible(JarvisControlsOpen);
        StudioControls();
        if (KeyboardVisible) KeyboardKeys();
        for (int i = used; i < buttons.Count; i++)
            if (buttons[i].gameObject.activeSelf) buttons[i].gameObject.SetActive(false);
        body.Refresh(KeyboardVisible, splitFooter);
        RefreshRot();
    }

    private void CategoryHeader(bool player, bool search, bool home)
    {
        string name = T(CategoryManager.ConfirmingDetected ? "Detected" : FlowColorsOpen ? "Flow / Custom RGB" : PositionOpen ? "Adjust Position" : NamesOpen ? "Name Changer" : player ? "SB Control" : JarvisControlsOpen ? "Jarvis / " + JarvisTabs[jarvisTab] : search ? "Search" : home ? "" : CategoryManager.CategoryLabel);
        if (search && !player && !CategoryManager.ConfirmingDetected && SearchManager.Query.Length > 0)
        {
            string query = SearchManager.Query;
            name = query.Length > 22 ? "..." + query.Substring(query.Length - 22) : query;
        }

        Color edge = MenuOutlineColor;
        Rect line = MenuDesigns.Current.CategoryLine;
        if (MenuDesigns.Current.SearchBar || DesignStore.Active?.Flag("header.showCategory") == false)
        {
            divider.enabled = rightDivider.enabled = categoryLabel.enabled = false;
            return;
        }
        float centerX = line.x + line.width * 0.5f;
        float lineY = line.y + line.height * 0.5f - 3f;
        float labelWidth = Mathf.Min(440f, line.width);
        Place(categoryLabel.rectTransform, new Rect(centerX - labelWidth * 0.5f, line.y, labelWidth, line.height));
        divider.enabled = true;
        divider.Style(3, edge, edge, edge, 0);
        rightDivider.Style(3, edge, edge, edge, 0);
        categoryLabel.enabled = rightDivider.enabled = name.Length > 0;
        if (!categoryLabel.enabled)
        {
            float y = MenuDesigns.Current.Concept ? line.y + 19 : lineY;
            Place(divider.rectTransform, new Rect(line.x, y, line.width, 6));
            return;
        }

        SetLabel(categoryLabel, search ? name : MenuTextStyle.Format(name, name, true), 28, true, TextColor);
        float width = Mathf.Max(0, line.width * 0.5f - 20f - Mathf.Min(labelWidth, categoryLabel.preferredWidth) * 0.5f);
        Place(divider.rectTransform, new Rect(line.x, lineY, width, 6));
        Place(rightDivider.rectTransform, new Rect(line.xMax - width, lineY, width, 6));
    }

    internal void Status(int fps)
    {
        if (UsageTelemetry.ConsentOpen) return;
        if (NamesOpen)
        {
            SetLabel(info, "Name Changer", 29, false, MutedTextColor);
            return;
        }
        if (FlowColorsOpen)
        {
            SetLabel(info, FlowColorEnd ? "End Color" : "Start Color", 29, false, MutedTextColor);
            return;
        }
        if (JarvisControlsOpen)
        {
            SetLabel(info, "Jarvis: " + JarvisManager.State, 29, false, MutedTextColor);
            return;
        }
        if (PositionOpen)
        {
            string hand = T(MenuSettings.RightPalm ? "Right hand" : "Left hand");
            SetLabel(info, $"{hand}   |   {T("Pos Alignment")}   |   {(int)positionAxis + 1} / {PositionNames.Length}", 29, false, MutedTextColor);
            return;
        }
        string page = SoundboardControlOpen ? T("Soundboard") : $"{T("Page")}: {CategoryManager.PageNumber + 1} / {CategoryManager.TotalPages}";
        string left = SearchManager.Active ? $"{SearchManager.Results.Count} {T("results")}" : fps <= 0 ? "FPS: --" : $"FPS: {fps}";
        bool showFps = DesignStore.Active?.Text("header.showFps") switch { "on" => true, "off" => false, _ => MenuSettings.ShowFps };
        bool showPage = DesignStore.Active?.Flag("header.showPage") ?? true;
        info.text = (showFps || SearchManager.Active ? left : "") + (showPage ? (showFps || SearchManager.Active ? "    |    " : "") + page : "");
    }

    private void Categories()
    {
        int start = 0;
        if (CategoryManager.IsSettingsRoot && SettingsGroups.Position is { } position)
        {
            Button(MenuLayout.GetSlot(0, MenuThemes.Layout), position.Name, () => ButtonManager.Press(position));
            start = 1;
        }
        var categories = CategoryManager.GetVisibleCategories();
        for (int i = 0; i < categories.Count; i++)
        {
            string category = categories[i];
            Rect slot = MenuLayout.GetSlot(i + start, MenuThemes.Layout);
            string categoryName = SettingsGroups.Name(category);
            Button(slot, MenuTextStyle.Format(T(categoryName), categoryName, true), () => CategoryManager.Open(category));
        }
    }

    private void DetectedWarning()
    {
        empty.enabled = true;
        Place(empty.rectTransform, MenuDesigns.MapContent(new Rect(130, 382, 564, 288)));
        SetLabel(empty, T("Open the Detected category?") + "\n\n" + T("These are buggy or detected mods. They may stop working or cause an account ban. Continue?"), 34, true, new Color(1f, 0.48f, 0.5f));
        Button(MenuDesigns.MapContent(new Rect(122, 732, 278, 100)), "Yes", () => CategoryManager.ConfirmDetected(true));
        Button(MenuDesigns.MapContent(new Rect(424, 732, 278, 100)), "No", () => CategoryManager.ConfirmDetected(false));
    }

    private void Entries()
    {
        int start = MenuDesigns.BackSlots(CategoryManager.IsSettingsGroup, MenuThemes.Layout);
        if (start > 0)
        {
            Rect back = MenuLayout.GetSlot(0, MenuThemes.Layout);
            back.width = MenuDesigns.Current.Content.width;
            Button(back, CategoryManager.CurrentCategory == SettingsGroups.Flow ? "Back to Array List" : "Back to Settings", BackToSettings);
        }
        var entries = CategoryManager.GetVisibleButtons();
        if (entries.Count == 0)
        {
            string message = CategoryManager.CurrentCategory switch
            {
                _ when SearchManager.Active => SearchManager.Query.Length == 0 ? "Type a name or control" : "No matching buttons",
                CategoryManager.Favorites => MenuSettings.FavoriteHint,
                CategoryManager.EnabledMods => "No enabled mods",
                CategoryManager.RecentlyUsed => "Use a mod to see it here.\nYour last 20 are saved.",
                _ => "No buttons yet"
            };
            empty.enabled = true;
            Place(empty.rectTransform, MenuDesigns.MapContent(new Rect(152, 486, 520, 240)));
            SetLabel(empty, T(message), 31, false, MutedTextColor);
        }
        for (int i = 0; i < entries.Count; i++)
        {
            Data data = entries[i];
            Rect slot = MenuLayout.GetSlot(i + start, MenuThemes.Layout);
            if (data.Type == ButtonType.Option)
            {
                Button(MenuLayout.Option(slot, -1), "-", () => ButtonManager.PressOption(data, -1), data: data);
                Button(MenuLayout.Option(slot, 1), "+", () => ButtonManager.PressOption(data, 1), data: data);
                slot = MenuLayout.Option(slot, 0);
            }
            bool favorite = CategoryManager.IsFavorite(data);
            string name = data.Name switch
            {
                "Play / Stop" => SoundboardManager.IsPlaying || SoundManager.IsPaused || SoundboardManager.IsLoading ? "Stop Sound" : "Play Sound",
                "Next Sound" => SoundboardManager.Sounds.Count > 0 ? T("Next") + ": " + SoundboardManager.NextName : "Next Sound",
                _ => data.Name
            };
            name = data.Category == "Safety" || data.Category == "Detected" ? T(name) : MenuTextStyle.Format(T(name), data.Name);
            string controls = ButtonManager.UpdateLocked(data) ? "Update Locked" : MenuSettings.ShowControls ? data.Attribute.Controls : "";
            string rot = data.Enabled ? CodeRot.Behavior(data.Name) : "";
            if (rot.Length > 0 && MenuSettings.ShowControls) controls = controls.Length == 0 ? rot : controls + " | " + rot;
            if (data.Type == ButtonType.Option)
            {
                string option = data.Name == "Menu Language" ? data.Option : T(data.Option);
                if (controls.Length == 0) controls = option;
                else name += ": " + option;
            }
            if (data.Type == ButtonType.Toggle) name += " [" + T(data.Enabled ? "ON" : "OFF") + "]";
            if (favorite) name = "[F] " + name;
            bool prompt = data.Category == "Detected" && !data.Enabled &&
                (SearchManager.Active || CategoryManager.CurrentCategory != "Detected");
            Button(slot, name, prompt ? () => CategoryManager.Open("Detected") : () => ButtonManager.Press(data), data: data, controls: controls);
        }
    }

    internal MenuButtonCollider? Hit(Vector2 point)
    {
        for (int i = 0; i < used; i++)
            if (buttons[i].Hit(point)) return buttons[i];
        return null;
    }

    internal void Hover(MenuButtonCollider? button)
    {
        if (button == hover) return;
        hover?.Focus(false);
        hover = button;
        hover?.Focus(true);
    }

    internal void TrackPress(MenuButtonCollider button)
    {
        if (!pressed.Contains(button)) pressed.Add(button);
    }

    internal void UpdatePresses(float now)
    {
        for (int i = pressed.Count - 1; i >= 0; i--)
            if (pressed[i].ResetPress(now)) pressed.RemoveAt(i);
    }
}
