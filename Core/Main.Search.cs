// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using UnityEngine.InputSystem;
using Zenith.Core.Managers;
using Zenith.Mods.Settings;
using static Zenith.Core.MenuWidgets;
using static Zenith.Core.Main;

namespace Zenith.Core;

public partial class Main
{
    private Keyboard? SearchKeyboard;

    private void BindSearchKeyboard(Keyboard? keyboard)
    {
        if (SearchKeyboard == keyboard) return;
        if (SearchKeyboard != null) SearchKeyboard.onTextInput -= SearchTextInput;
        SearchKeyboard = keyboard;
        if (SearchKeyboard != null) SearchKeyboard.onTextInput += SearchTextInput;
    }

    private void SearchTextInput(char value)
    {
        if (!IsMenuOpen || !TextInputActive || !Application.isFocused || char.IsControl(value) || char.IsSurrogate(value)) return;
        InputKey(value.ToString());
    }

    private void UpdateSearchInput(Keyboard? keyboard)
    {
        BindSearchKeyboard(keyboard);
        if (!TextInputActive || keyboard == null || !Application.isFocused) return;
        if (keyboard.escapeKey.wasPressedThisFrame) BlurTextInput();
        else if (keyboard.enterKey.wasPressedThisFrame)
        {
            if (DesignStore.Typing) DesignStore.Key("Done");
            else if (JarvisTyping) SendJarvisInput();
            else if (NameTyping) SubmitName();
            else SearchManager.Blur();
        }
        else if (keyboard.backspaceKey.wasPressedThisFrame) InputKey("Del");
    }

    internal static void ToggleSearch()
    {
        CloseNames();
        CloseFlowColors();
        CloseJarvisControls();
        PositionOpen = false;
        SoundboardControlOpen = false;
        SearchManager.Toggle();
        if (SearchManager.Typing) MenuFeedback.OpenUI();
        else MenuFeedback.Back();
    }
}

internal sealed partial class MenuView
{
    private static readonly string[][] KeyboardRows =
    {
        new[] { "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" },
        new[] { "QWERTYUIOP", "ASDFGHJKLÇ", "ZXCVBNM", "ÁÀÂÃÉÊÍÓÔÕÚÜ" },
        new[] { "QWERTYUIOP", "ASDFGHJKLÑ", "ZXCVBNM", "ÁÉÍÓÚÜ¡¿" },
        new[] { "AZERTYUIOP", "QSDFGHJKLM", "WXCVBN", "ÀÂÇÉÈÊËÎÏ", "ÔŒÙÛÜŸÆ" },
        new[] { "QWERTZUIOPÜ", "ASDFGHJKLÖÄ", "YXCVBNMß" },
        new[] { "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM", "ÀÈÉÌÒÙ" },
        new[] { "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM", "ĄĆĘŁŃÓŚŹŻ" }
    };

    private void KeyboardKeys()
    {
        string[] rows = KeyboardRows[KeyboardSettings.Language];
        float size = KeyboardSettings.Size;
        float pitch = (KeyboardSettings.Style switch { 2 => 62f, 3 => 86f, _ => 74f }) * size;
        float step = (KeyboardSettings.Style == 2 ? 73 : 88) * size;
        float gap = (KeyboardSettings.Spacing switch { 1 => 5, 2 => 16, _ => 10 }) * size;
        float padding = 22 * size;
        float header = KeyboardSettings.Panel ? 108 * size : 0;
        int digits = KeyboardSettings.ShowNumbers ? 1 : 0;
        int count = rows.Length + digits;
        int columns = 10;
        foreach (string row in rows) columns = Mathf.Max(columns, row.Length);

        float width = columns * pitch - gap;
        float height = (count + 1) * step - gap;
        Rect box = MenuLayout.PlaceKeyboard(width + 2 * padding, height + 2 * padding + header, DesignStore.Typing ? 2 : KeyboardSettings.Placement);
        Place(keyboard.rectTransform, box);
        keyboard.Style(36 * size, Main.MenuColor, Main.MenuColor, Main.MenuOutlineColor, 5);
        float left = box.x + padding;
        float top = box.y + padding;
        if (KeyboardSettings.Panel)
        {
            Place(keyboardTitle.rectTransform, new Rect(left, top, width, 50 * size));
            Place(keyboardQuery.rectTransform, new Rect(left, top + 52 * size, width, 40 * size));
            SetLabel(keyboardTitle, TranslationManager.T(DesignStore.Typing ? DesignStore.InputLabel : JarvisTyping ? "Jarvis" : NameTyping ? "Name Changer" : "Search"), Mathf.RoundToInt(36 * size), true, Main.TextColor);
            SetLabel(keyboardQuery, InputText.Length == 0 ? TranslationManager.T(JarvisTyping ? "Type a request" : NameTyping ? "Type a name" : "Search") + "..." : InputText,
                Mathf.RoundToInt(28 * size), false, Main.MutedTextColor);
            top += header;
        }
        for (int row = 0; row < count; row++)
        {
            string keys = row < digits ? "1234567890" : rows[row - digits];
            float start = box.center.x - (keys.Length * pitch - gap) / 2;
            for (int i = 0; i < keys.Length; i++)
                Key(keys[i].ToString(), new Rect(start + i * pitch, top + row * step, pitch - gap, step - gap));
        }
        float bottom = top + count * step;
        float unit = (width + gap) / 10;
        Key("Space", new Rect(left, bottom, unit * 3.5f - gap, step - gap));
        Key("Del", new Rect(left + unit * 3.5f, bottom, unit * 2 - gap, step - gap));
        Key("Clear", new Rect(left + unit * 5.5f, bottom, unit * 2.25f - gap, step - gap));
        Key("Done", new Rect(left + unit * 7.75f, bottom, unit * 2.25f - gap, step - gap));
    }

    private void Key(string key, Rect bounds) => Button(bounds, key, () => InputKey(key), MenuButtonCollider.Style.Key);
}
