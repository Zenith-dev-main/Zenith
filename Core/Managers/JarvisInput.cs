// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

namespace Zenith.Core.Managers;

internal static class JarvisInput
{
    internal const int Limit = 1000;
    internal static string Text { get; private set; } = "";
    internal static bool Editing { get; private set; }

    internal static void Focus() => Editing = true;
    internal static void Blur() => Editing = false;
    internal static void Clear() => Text = "";

    internal static void Key(string key)
    {
        switch (key)
        {
            case "Done": Blur(); return;
            case "Clear": Clear(); return;
            case "Del":
                if (Text.Length > 0)
                {
                    int length = Text.Length;
                    Text = Text.Substring(0, length - (length > 1 && char.IsSurrogatePair(Text, length - 2) ? 2 : 1));
                }
                return;
            case "Space": key = " "; break;
        }
        int remaining = Limit - Text.Length;
        if (key.Length > remaining) key = key.Substring(0, remaining);
        if (key.Length > 0 && char.IsHighSurrogate(key[key.Length - 1])) key = key.Substring(0, key.Length - 1);
        Text += key;
    }
}
