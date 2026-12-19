using UnityEngine;
using Zenith.Mods.Settings;
using static Zenith.Core.Main;

namespace Zenith.Core;

internal sealed partial class MenuView
{
    private bool fineColor;
    private MenuSurface? colorPreview;

    private void FlowColors()
    {
        colorPreview ??= Surface("RGB Preview", new Rect(122, 350, 580, 72));
        Color32 value = FlowColorEnd ? ArraySettings.CustomEnd : ArraySettings.CustomStart;
        Color color = value;
        colorPreview.Style(14, color, color, MenuOutlineColor, 2);
        colorPreview.enabled = true;
        Button(new Rect(122, 442, 580, 78), "Editing: " + (FlowColorEnd ? "End Color" : "Start Color"), () => SelectFlowColor(!FlowColorEnd));
        string[] names = { "Red", "Green", "Blue" };
        int[] values = { value.r, value.g, value.b };
        for (int i = 0; i < 3; i++)
        {
            int channel = i;
            var box = new Rect(122, 540 + i * 98, 580, 78);
            Button(MenuLayout.Option(box, -1), "−", () => ArraySettings.ChangeChannel(FlowColorEnd, channel, -1, fineColor));
            Button(MenuLayout.Option(box, 1), "+", () => ArraySettings.ChangeChannel(FlowColorEnd, channel, 1, fineColor));
            Button(MenuLayout.Option(box, 0), names[i] + ": " + values[i], null);
        }
        Button(new Rect(122, 850, 280, 84), "Fine Adjust: " + (fineColor ? "ON" : "OFF"), () => { fineColor = !fineColor; RequestRefresh(); }, active: fineColor);
        Button(new Rect(422, 850, 280, 84), "Back to Flow", BackToFlow);
    }
}
