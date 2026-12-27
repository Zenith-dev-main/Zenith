// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

namespace Zenith.Core.AGUI;

internal sealed class ArrayPages
{
    private int Total;
    internal int Page { get; private set; }
    internal int Size { get; private set; } = 1;
    internal int TotalPages { get; private set; } = 1;
    internal int Start => Page * Size;
    internal int Count => Math.Min(Size, Math.Max(0, Total - Start));

    internal void Configure(int total, int capacity, int requested)
    {
        total = Math.Max(0, total);
        Total = total;
        int start = Start;
        int size = Math.Max(1, requested > 0 ? Math.Min(capacity, requested) : capacity);
        if (size != Size) Page = start / size;
        Size = size;
        TotalPages = Math.Max(1, (total + Size - 1) / Size);
        Page = Math.Min(Page, TotalPages - 1);
    }

    internal void Step(int direction)
    {
        Page = (Page + Math.Sign(direction) + TotalPages) % TotalPages;
    }

    internal void Reset() { Page = Total = 0; Size = TotalPages = 1; }
}
