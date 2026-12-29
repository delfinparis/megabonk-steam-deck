using System;
using System.Collections.Generic;

namespace BonkQoLController;

/// <summary>One button or slider in the menu, as drawn in the last frame.</summary>
public struct Item
{
    public int Window, Scroll;       // Scroll is -1 outside a scrolling list
    public bool TitleOrFooter;
    public float X, Y, W, H;         // place inside its own list, which doesn't change when it scrolls
    public float SX, SY;             // place on the screen
    public float Slider;             // 0 to 1 along a slider, or -1 for a button
    public bool Visible;             // false when scrolled out of sight or covered by another window
    public float ViewHeight;         // height of the scrolling list's visible part

    public float Mid => SY + H / 2;

    /// <summary>Where to click: the middle of a button, or a slider's handle.</summary>
    public float ClickX => Slider < 0 ? SX + W / 2 : SX + Math.Min(6, W / 2) + Slider * Math.Max(0, W - 12);
}

/// <summary>Decides which option is next in a direction.</summary>
public static class NavMap
{
    /// <summary>Where to start in a window: its nth option, or its first if there are fewer, or a title button. -1 if it has none.</summary>
    public static int Start(IReadOnlyList<Item> items, int window, int nth)
    {
        int seen = 0, first = -1, title = -1;
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].Window != window) continue;
            if (items[i].TitleOrFooter) { if (title < 0) title = i; continue; }
            if (first < 0) first = i;
            if (seen++ == nth) return i;
        }
        return first >= 0 ? first : title;
    }

    /// <summary>Finds an option again after the menu has been redrawn, or the nearest one if it's gone.</summary>
    public static int Find(IReadOnlyList<Item> items, Item old)
    {
        int best = -1;
        float bestScore = float.MaxValue;
        for (int i = 0; i < items.Count; i++)
        {
            Item c = items[i];
            float score = Math.Abs(c.X - old.X) + 3 * Math.Abs(c.Y - old.Y)
                + (c.Window != old.Window ? 1e6f : 0) + (c.Scroll != old.Scroll || c.TitleOrFooter != old.TitleOrFooter ? 1e5f : 0);
            if (score < bestScore) { bestScore = score; best = i; }
        }
        return best;
    }

    /// <summary>The next option from <paramref name="from"/>, or -1 at the end. Down is dy = 1.</summary>
    /// <param name="column">The x to stay near while moving up and down. NaN picks it from the current option.</param>
    public static int Next(IReadOnlyList<Item> items, int from, int dx, int dy, ref float column)
    {
        Item cur = items[from];
        if (dy == 0) { column = float.NaN; return Sideways(items, from, dx); }
        if (float.IsNaN(column)) column = cur.SX + cur.W / 2;

        // Go to the end of a scrolling list before leaving it.
        int next = cur.Scroll >= 0 ? UpDown(items, from, dy, column, true) : -1;
        return next >= 0 ? next : UpDown(items, from, dy, column, false);
    }

    static bool SameList(Item a, Item b) => a.Scroll >= 0 && a.Scroll == b.Scroll && a.Window == b.Window;

    static int Sideways(IReadOnlyList<Item> items, int from, int dx)
    {
        Item cur = items[from];
        int best = -1;
        float bestGap = float.MaxValue;
        for (int i = 0; i < items.Count; i++)
        {
            Item c = items[i];
            if (i == from || !(c.Visible || SameList(c, cur))) continue;
            if (c.SY >= cur.SY + cur.H || c.SY + c.H <= cur.SY) continue; // not on this row
            float gap = ((c.SX + c.W / 2) - (cur.SX + cur.W / 2)) * dx;
            if (gap > 1 && gap < bestGap) { bestGap = gap; best = i; }
        }
        return best;
    }

    static int UpDown(IReadOnlyList<Item> items, int from, int dy, float column, bool sameList)
    {
        Item cur = items[from];
        bool Candidate(int i)
        {
            Item c = items[i];
            if (i == from || (sameList ? !SameList(c, cur) : !c.Visible || SameList(c, cur))) return false;
            return dy > 0 ? c.SY > cur.Mid : c.SY + c.H < cur.Mid;
        }

        // The nearest row first, then the option on that row closest to the column.
        int row = -1;
        for (int i = 0; i < items.Count; i++)
            if (Candidate(i) && (row < 0 || (items[i].Mid - items[row].Mid) * dy < 0)) row = i;
        if (row < 0) return -1;
        int best = row;
        (float, float) bestScore = (float.MaxValue, 0);
        for (int i = 0; i < items.Count; i++)
        {
            Item c = items[i];
            if (!Candidate(i) || c.SY > items[row].Mid || c.SY + c.H < items[row].Mid) continue;
            var score = (Math.Max(0, Math.Max(c.SX - column, column - c.SX - c.W)), Math.Abs(c.SX + c.W / 2 - column));
            if (score.CompareTo(bestScore) < 0) { bestScore = score; best = i; }
        }
        return best;
    }

    /// <summary>The scroll position that brings an option into view, moving as little as possible.</summary>
    public static float ScrollTo(Item item, float scroll)
    {
        const float margin = 6;
        if (item.Y + item.H + margin > scroll + item.ViewHeight) scroll = item.Y + item.H + margin - item.ViewHeight;
        if (item.Y - margin < scroll) scroll = item.Y - margin;
        return Math.Max(0, scroll);
    }
}
