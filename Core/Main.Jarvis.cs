using Zenith.Core.Managers;

namespace Zenith.Core;

public partial class Main
{
    internal static bool JarvisControlsOpen { get; private set; }
    internal static bool JarvisTyping => JarvisControlsOpen && JarvisInput.Editing;
    internal static bool TextInputActive => JarvisTyping || SearchManager.Typing;
    internal static string InputText
    {
        get
        {
            string text = JarvisTyping ? JarvisInput.Text : SearchManager.Query;
            return text.Length > 90 ? "..." + text.Substring(text.Length - 90) : text;
        }
    }

    internal static void OpenJarvisControls()
    {
        CloseFlowColors();
        if (SearchManager.Active) { SearchManager.Close(); CategoryManager.SearchChanged(); }
        SoundboardControlOpen = PositionOpen = false;
        JarvisControlsOpen = true;
        JarvisInput.Blur();
        MenuFeedback.OpenUI();
        RequestRefresh();
    }

    internal static void CloseJarvisControls()
    {
        if (!JarvisControlsOpen) return;
        JarvisControlsOpen = false;
        JarvisInput.Blur();
        RequestRefresh();
    }

    internal static void EditJarvisInput()
    {
        JarvisInput.Focus();
        MenuFeedback.OpenUI();
        RequestRefresh();
    }

    internal static void SendJarvisInput()
    {
        string text = JarvisInput.Text.Trim();
        if (text.Length == 0 || !JarvisManager.Active || JarvisManager.Busy) return;
        JarvisInput.Blur();
        JarvisInput.Clear();
        JarvisManager.Submit(text);
        RequestRefresh();
    }

    internal static void BlurTextInput()
    {
        if (JarvisTyping) JarvisInput.Blur();
        else SearchManager.Blur();
        RequestRefresh();
    }

    internal static void InputKey(string key)
    {
        if (JarvisTyping) JarvisInput.Key(key);
        else SearchManager.Key(key);
        RequestRefresh();
    }

    internal static void OpenJarvisSettings()
    {
        CloseJarvisControls();
        CategoryManager.Open("Settings/Jarvis");
    }
}
