using UnityEngine;
using UnityEngine.UI;
using Zenith.Core.Managers;
using Zenith.Mods.Settings;
using Zenith.Stuff;
using static Zenith.Core.Main;
using static Zenith.Core.MenuWidgets;
using static Zenith.Core.Managers.MenuButtonCollider;
using static Zenith.Core.Managers.TranslationManager;

namespace Zenith.Core;

internal sealed partial class MenuView
{
    private static readonly string[] JarvisTabs = { "Chat", "Input", "Voice", "Info" };
    private static readonly string[][] JarvisOptions =
    {
        Array.Empty<string>(),
        new[] { "Jarvis Speech Input", "Jarvis Activation", "Jarvis Input", "Jarvis Wake Word", "Jarvis Recognition", "Jarvis Listening Time", "Jarvis Silence Time" },
        new[] { "Jarvis Provider", "ChudGPT Model", "Jarvis Voice", "Jarvis Volume", "Jarvis Spoken Replies", "Jarvis Notifications", "Jarvis Dictate Notifications", "Jarvis Menu Controls" },
        Array.Empty<string>()
    };
    private readonly List<Text> jarvisLabels = new();
    private int jarvisUsed, jarvisTab, jarvisReplyPage;
    private float jarvisNextUpdate;
    private string jarvisState = "", jarvisLastInput = "", jarvisLastReply = "", jarvisHeard = "", jarvisDiagnostic = "";
    private const int ReplyPageSize = 280;
    private int ReplyPages => Math.Max(1, (JarvisManager.LastReply.Length + ReplyPageSize - 1) / ReplyPageSize);

    private void JarvisLabel(Rect bounds, string value, int font = 29, bool bold = false)
    {
        if (jarvisUsed == jarvisLabels.Count) jarvisLabels.Add(Caption("Jarvis Text", bounds));
        var label = jarvisLabels[jarvisUsed++];
        label.enabled = true;
        Place(label.rectTransform, bounds);
        label.alignment = TextAnchor.UpperLeft;
        SetLabel(label, value, font, bold, bold ? TextColor : MutedTextColor);
    }

    private void SetJarvisVisible(bool visible)
    {
        for (int i = 0; i < jarvisLabels.Count; i++) jarvisLabels[i].enabled = visible && i < jarvisUsed;
    }

    private void JarvisControls()
    {
        jarvisUsed = 0;
        for (int i = 0; i < JarvisTabs.Length; i++)
        {
            int tab = i;
            Button(new Rect(122 + i * 148, 350, 136, 64), JarvisTabs[i], () => ChangeJarvisTab(tab), active: jarvisTab == i);
        }
        if (jarvisTab == 0) JarvisChat();
        else if (jarvisTab is 1 or 2)
        {
            var options = JarvisOptions[jarvisTab];
            int row = 0;
            foreach (string name in options)
            {
                if (name == "ChudGPT Model" && JarvisSettings.Provider != 1) continue;
                JarvisOption(new Rect(122, 434 + row++ * 62, 580, 54), name);
            }
            if (jarvisTab == 1)
            {
                Button(new Rect(122, 886, 280, 54), "Microphone Settings", JarvisSettings.OpenMicrophone);
                Button(new Rect(422, 886, 280, 54), "Headset Mic Setup", JarvisSettings.HeadsetMic);
            }
        }
        else JarvisDiagnostics();
        SetJarvisVisible(true);
        RememberJarvisState();
    }

    private void JarvisChat()
    {
        Button(new Rect(122, 434, 184, 66), JarvisManager.Active ? "Disable" : "Enable", () => ButtonManager.Press("Jarvis"), active: JarvisManager.Active);
        Button(new Rect(320, 434, 184, 66), "Listen", JarvisManager.Active && !JarvisManager.Busy ? () => JarvisManager.Listen() : null, controls: "F8");
        Button(new Rect(518, 434, 184, 66), "Stop", JarvisManager.Busy ? JarvisManager.Cancel : null);
        string draft = JarvisInput.Text;
        string preview = draft.Length == 0 ? "Type a request" : draft.Length > 68 ? "..." + draft.Substring(draft.Length - 68) : draft;
        Button(new Rect(122, 516, 580, 72), preview, EditJarvisInput, active: JarvisTyping);
        string input = JarvisManager.LastInput;
        JarvisLabel(new Rect(122, 604, 580, 64), "You: " + (input.Length == 0 ? "Say the wake word, wait for the tone, then speak." : input.Length > 110 ? input.Substring(0, 107) + "..." : input), 26);
        string reply = JarvisManager.LastReply;
        jarvisReplyPage = Math.Min(jarvisReplyPage, ReplyPages - 1);
        int start = jarvisReplyPage * ReplyPageSize;
        if (reply.Length > 0) reply = reply.Substring(start, Math.Min(ReplyPageSize, reply.Length - start));
        else reply = "Enable Jarvis to use voice commands or ChudGPT. Your microphone stays off until you enable it.";
        JarvisLabel(new Rect(122, 686, 580, 168), "Jarvis: " + reply, 29, true);
        JarvisLabel(new Rect(122, 860, 580, 30), "Source: " + JarvisManager.ReplySource + "   |   " + (jarvisReplyPage + 1) + " / " + ReplyPages, 23);
        Button(new Rect(122, 900, 280, 54), "Send", JarvisManager.Active && !JarvisManager.Busy && draft.Trim().Length > 0 ? SendJarvisInput : null);
        Button(new Rect(422, 900, 280, 54), "Clear Conversation", JarvisManager.Active && !JarvisManager.Busy ? JarvisManager.ClearConversation : null);
    }

    private void JarvisOption(Rect bounds, string name)
    {
        var data = ButtonManager.GetButton(name);
        if (data == null) return;
        if (data.Type == ButtonType.Option)
        {
            Button(MenuLayout.Option(bounds, -1), "−", () => ChangeJarvisOption(data, -1));
            Button(MenuLayout.Option(bounds, 1), "+", () => ChangeJarvisOption(data, 1));
            bounds = MenuLayout.Option(bounds, 0);
        }
        string label = T(name.StartsWith("Jarvis ", StringComparison.Ordinal) ? name.Substring(7) : name);
        label += ": " + T(data.Type == ButtonType.Toggle ? data.Enabled ? "ON" : "OFF" : data.Option);
        Button(bounds, label, () => { ButtonManager.Press(data); MenuPreferences.Save(); RequestRefresh(); }, active: data.Type == ButtonType.Toggle && data.Enabled, data: data);
    }

    private static void ChangeJarvisOption(ButtonManager.ButtonData button, int direction)
    {
        ButtonManager.PressOption(button, direction);
        MenuPreferences.Save();
        RequestRefresh();
    }

    private void JarvisDiagnostics()
    {
        JarvisLabel(new Rect(122, 434, 580, 48), "Wake word: " + JarvisSettings.WakeWords[JarvisSettings.WakeWord], 29, true);
        JarvisLabel(new Rect(122, 500, 580, 138), "Speech: " + JarvisManager.SpeechDiagnostic, 28);
        JarvisLabel(new Rect(122, 650, 580, 112), "Heard: " + (JarvisManager.LastHeard.Length == 0 ? "Nothing yet" : JarvisManager.LastHeard), 28);
        JarvisLabel(new Rect(122, 778, 580, 58), JarvisSettings.Provider == 1 ? "ChudGPT sends your request to the selected model." : "Voice Assistant handles menu commands locally.", 26);
        Button(new Rect(122, 852, 280, 54), "Microphone", JarvisSettings.OpenMicrophone);
        Button(new Rect(422, 852, 280, 54), "Windows Speech", JarvisSettings.OpenSpeech);
        Button(new Rect(122, 916, 280, 54), "Restart Jarvis", JarvisManager.Restart);
        Button(new Rect(422, 916, 280, 54), "All Jarvis Settings", OpenJarvisSettings);
    }

    private void ChangeJarvisTab(int tab)
    {
        if (tab != 0) BlurTextInput();
        jarvisTab = tab;
        RequestRefresh();
    }

    private void ChangeJarvisPage(int direction)
    {
        if (jarvisTab == 0 && ReplyPages > 1) jarvisReplyPage = (jarvisReplyPage + direction + ReplyPages) % ReplyPages;
        else jarvisTab = (jarvisTab + direction + JarvisTabs.Length) % JarvisTabs.Length;
        if (jarvisTab != 0) BlurTextInput();
        RequestRefresh();
    }

    private void RememberJarvisState()
    {
        jarvisState = JarvisManager.State;
        jarvisLastInput = JarvisManager.LastInput;
        jarvisLastReply = JarvisManager.LastReply;
        jarvisHeard = JarvisManager.LastHeard;
        jarvisDiagnostic = JarvisManager.SpeechDiagnostic;
    }

    internal void UpdateJarvis()
    {
        if (!JarvisControlsOpen || Time.unscaledTime < jarvisNextUpdate) return;
        jarvisNextUpdate = Time.unscaledTime + 0.2f;
        if (jarvisState == JarvisManager.State && jarvisLastInput == JarvisManager.LastInput && jarvisLastReply == JarvisManager.LastReply &&
            jarvisHeard == JarvisManager.LastHeard && jarvisDiagnostic == JarvisManager.SpeechDiagnostic) return;
        if (JarvisManager.LastReply != jarvisLastReply) jarvisReplyPage = 0;
        RequestRefresh();
    }
}
