// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using Zenith.Mods.Settings;
using static Zenith.Core.Managers.TranslationManager;

namespace Zenith.Core.AGUI.GUIHelpers;

public static class MenuHelper
{
    public static Rect MakeWindow(int id, Rect window, GUI.WindowFunction createGUI, string title, params GUILayoutOption[] options)
    {
        GlobalStyles.INIT();
        return GUILayout.Window(id, window, createGUI, UI(title), GlobalStyles.WindowStyle, options);
    }

    public static void Label(string text) => GUILayout.Label(UI(text), GlobalStyles.LabelStyle);
    public static bool Button(string text) => Button(text, Array.Empty<GUILayoutOption>());
    public static bool Button(string text, params GUILayoutOption[] options)
    {
        bool pressed = GUILayout.Button(UI(text), GlobalStyles.Buttonss, options);
        if (pressed) MenuSettings.Feedback(null);
        return pressed;
    }

    public static int Toolbar(int selected, string[] tabs)
    {
        int value = GUILayout.Toolbar(selected, Array.ConvertAll(tabs, T), GlobalStyles.Buttonss);
        if (value != selected) MenuSettings.Feedback(null);
        return value;
    }

    public static void Space(float space = 6f) => GUILayout.Space(space);
    public static bool Toggle(string text, bool state)
    {
        bool value = GUILayout.Toggle(state, UI(text), GlobalStyles.ToggleStyle);
        if (value != state) MenuSettings.Feedback(null, value);
        return value;
    }

    public static float Slider(float current, float min, float max)
    {
        float value = GUILayout.HorizontalSlider(current, min, max, GlobalStyles.SliderStyle, GlobalStyles.SliderThumbStyle);
        if (value != current) MenuSettings.Feedback(null);
        return value;
    }
}
