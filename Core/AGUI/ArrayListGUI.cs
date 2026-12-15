using UnityEngine;
using Zenith.Core.Managers;
using Zenith.Stuff;

namespace Zenith.Core.AGUI;

public static class ArrayListGUI
{
    private static GUIStyle? Style;
    private static GUIContent[] Labels = Array.Empty<GUIContent>();
    private static readonly GUIContent Header = new();

    static ArrayListGUI()
    {
        ButtonManager.OnEnabledModsChanged += Refresh;
        TranslationManager.Changed += Refresh;
        Refresh();
    }

    private static void Refresh()
    {
        Labels = ButtonManager.GetEnabledNames().Select(name => new GUIContent(TranslationManager.T(name))).ToArray();
        Header.text = $"{Constantss.ArrayListName} | {Labels.Length} {TranslationManager.T("ACTIVE")}";
    }

    public static void CreateArray()
    {
        if (!GUIManager.ArrayListEnabled || Labels.Length == 0 || Event.current.type != EventType.Repaint) return;
        Style ??= new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
        Style.normal.textColor = Color.Lerp(Main.MenuOutlineColor, Color.white, 0.3f);
        int x = Screen.width - 300;
        GUI.Label(new Rect(x, 12, 280, 25), Header, Style);
        int height = Screen.height;
        for (int i = 0, y = 41; i < Labels.Length && y + 22 <= height; i++, y += 21)
            GUI.Label(new Rect(x, y, 280, 22), Labels[i], Style);
    }
}
