using UnityEngine;

namespace Zenith.Core;

internal static class MenuLayout
{
    internal const float Width = 824, Height = 1120;
    internal static readonly Rect Panel = new(86, 116, 652, 874);
    internal static readonly Rect Discord = new(86, 0, 94, 86);
    internal static readonly Rect Leave = new(214, 0, 396, 86);
    internal static readonly Rect Search = new(644, 0, 94, 86);
    internal static readonly Rect Previous = new(0, 366, 72, 374);
    internal static readonly Rect Next = new(752, 366, 72, 374);
    internal static readonly Rect Home = new(202, 1028, 420, 92);
    internal static readonly Rect Settings = new(122, 1028, 280, 92);
    internal static readonly Rect SmallHome = new(422, 1028, 280, 92);
    internal static Rect Keyboard { get; private set; }

    internal static Rect PlaceKeyboard(float width, float height, int placement)
    {
        float x = placement == 1 ? -width - 32 : Width + 32;
        Keyboard = placement == 2
            ? new Rect((Width - width) / 2, Height + 32, width, height)
            : new Rect(x, (Height - height) / 2, width, height);
        return Keyboard;
    }

    internal static Rect DesktopBounds(bool keyboard)
    {
        if (!keyboard) return new Rect(0, 0, Width, Height);
        return Rect.MinMaxRect(Mathf.Min(0, Keyboard.xMin), Mathf.Min(0, Keyboard.yMin),
            Mathf.Max(Width, Keyboard.xMax), Mathf.Max(Height, Keyboard.yMax));
    }

    internal static int PageSize(int layout) => layout switch { 1 => 7, 2 => 3, 3 => 8, _ => 5 };

    internal static Rect GetSlot(int index, int layout)
    {
        int columns = layout == 3 ? 2 : 1;
        int rows = PageSize(layout) / columns;
        float gap = layout == 1 ? 14 : 20;
        float width = (580 - gap * (columns - 1)) / columns;
        float height = (590 - gap * (rows - 1)) / rows;
        return new Rect(122 + index % columns * (width + gap), 350 + index / columns * (height + gap), width, height);
    }

    internal static Rect Option(Rect slot, int direction)
    {
        float width = Mathf.Min(slot.width * 0.18f, slot.height, 80);
        if (direction < 0) return new Rect(slot.x, slot.y, width, slot.height);
        if (direction > 0) return new Rect(slot.xMax - width, slot.y, width, slot.height);
        float inset = width + (slot.width < 300 ? 6 : 10);
        return new Rect(slot.x + inset, slot.y, slot.width - inset * 2, slot.height);
    }

    internal static bool Contains(Rect box, float radius, Vector2 point)
    {
        if (!box.Contains(point)) return false;
        float dx = Mathf.Max(0, Mathf.Abs(point.x - box.center.x) - box.width / 2 + radius);
        float dy = Mathf.Max(0, Mathf.Abs(point.y - box.center.y) - box.height / 2 + radius);
        return dx * dx + dy * dy <= radius * radius;
    }
}
