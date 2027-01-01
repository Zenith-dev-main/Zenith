// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

namespace Zenith.Mods.Fun;

internal sealed class BoardPosition
{
    public int[] Cells = new int[64];
    public int Side = 1, Castle = 15, EnPassant = -1, HalfMoves, Forced = -1, Winner;
    public bool Finished;
    public string Game = "Checkers", Message = "White to move";
    public List<string> Positions = new();
    internal BoardPosition Copy() => new() { Cells = (int[])Cells.Clone(), Side = Side, Castle = Castle, EnPassant = EnPassant, HalfMoves = HalfMoves, Forced = Forced, Winner = Winner, Finished = Finished, Game = Game, Message = Message, Positions = new(Positions) };
}
internal static class BoardGameRules
{
    internal static BoardPosition New(string game)
    {
        var p = new BoardPosition { Game = game };
        for (int i = 0; i < 64; i++)
        {
            int row = i / 8;
            if (game == "Checkers") { if ((row + i % 8) % 2 == 1 && (row < 3 || row > 4)) p.Cells[i] = row < 3 ? 1 : -1; }
            else if (row == 1 || row == 6) p.Cells[i] = row == 1 ? 1 : -1;
            else if (row == 0 || row == 7) p.Cells[i] = new[] { 4, 2, 3, 5, 6, 3, 2, 4 }[i % 8] * (row == 0 ? 1 : -1);
        }
        p.Positions.Add(Key(p)); return p;
    }
    internal static bool Valid(BoardPosition p) => p != null && p.Cells is { Length: 64 } && p.Cells.All(v => Math.Abs((long)v) <= (p.Game == "Checkers" ? 2 : 6)) && p.Side is 1 or -1 && p.Game is "Chess" or "Checkers" && p.Castle is >= 0 and <= 15 && p.EnPassant is >= -1 and < 64 && p.Forced is >= -1 and < 64 && p.HalfMoves is >= 0 and <= 10000 && p.Winner is >= -1 and <= 1 && p.Message != null && p.Message.Length <= 120 && p.Positions != null && p.Positions.Count <= 160 && p.Positions.All(s => s != null && s.Length <= 180) && (p.Game != "Chess" || p.Cells.Count(v => v == 6) == 1 && p.Cells.Count(v => v == -6) == 1);
    internal static string Key(BoardPosition p)
    {
        int ep = -1;
        if (p.Game == "Chess" && p.EnPassant >= 0)
            for (int i = 0; i < 64; i++) if (p.Cells[i] == p.Side && Math.Abs(i % 8 - p.EnPassant % 8) == 1 && Legal(p, i, p.EnPassant)) { ep = p.EnPassant; break; }
        return string.Join(",", p.Cells) + ":" + p.Side + ":" + p.Castle + ":" + ep;
    }
    private static bool Path(BoardPosition p, int a, int b)
    {
        int dx = Math.Sign(b % 8 - a % 8), dy = Math.Sign(b / 8 - a / 8), x = a % 8 + dx, y = a / 8 + dy;
        while (x != b % 8 || y != b / 8) { if (x < 0 || x > 7 || y < 0 || y > 7 || p.Cells[y * 8 + x] != 0) return false; x += dx; y += dy; } return true;
    }
    internal static bool Attacked(BoardPosition p, int square, int side)
    {
        for (int a = 0; a < 64; a++)
        {
            if (Math.Sign(p.Cells[a]) != side) continue;
            int dx = square % 8 - a % 8, dy = square / 8 - a / 8, type = Math.Abs(p.Cells[a]);
            if (type == 1 && Math.Abs(dx) == 1 && dy == side || type == 2 && Math.Abs(dx) * Math.Abs(dy) == 2 || type == 6 && Math.Max(Math.Abs(dx), Math.Abs(dy)) == 1) return true;
            if ((type is 3 or 5) && Math.Abs(dx) == Math.Abs(dy) && dx != 0 && Path(p, a, square) || (type is 4 or 5) && (dx == 0 ^ dy == 0) && Path(p, a, square)) return true;
        }
        return false;
    }
    internal static bool Check(BoardPosition p, int side) { int king = Array.IndexOf(p.Cells, side * 6); return king < 0 || Attacked(p, king, -side); }
    private static bool CheckerMove(BoardPosition p, int a, int b, bool capture)
    {
        int piece = p.Cells[a], dx = b % 8 - a % 8, dy = b / 8 - a / 8, length = capture ? 2 : 1;
        return Math.Sign(piece) == p.Side && p.Cells[b] == 0 && Math.Abs(dx) == length && Math.Abs(dy) == length && (Math.Abs(piece) == 2 || Math.Sign(dy) == p.Side) && (!capture || Math.Sign(p.Cells[(a / 8 + b / 8) / 2 * 8 + (a % 8 + b % 8) / 2]) == -p.Side);
    }
    private static bool CanCapture(BoardPosition p)
    { for (int a = 0; a < 64; a++) for (int b = 0; b < 64; b++) if (CheckerMove(p, a, b, true)) return true; return false; }
    internal static bool Legal(BoardPosition p, int a, int b, bool free = false)
    {
        if (a is < 0 or > 63 || b is < 0 or > 63 || a == b || p.Cells[a] == 0 || p.Finished) return false;
        if (free) return p.Cells[b] == 0;
        if (Math.Sign(p.Cells[a]) != p.Side) return false;
        if (p.Game == "Checkers") return (p.Forced < 0 || p.Forced == a) && (CheckerMove(p, a, b, true) || p.Forced < 0 && !CanCapture(p) && CheckerMove(p, a, b, false));
        if (Math.Sign(p.Cells[b]) == p.Side || Math.Abs(p.Cells[b]) == 6) return false;
        int dx = b % 8 - a % 8, dy = b / 8 - a / 8, type = Math.Abs(p.Cells[a]);
        bool valid = type switch
        {
            1 => dx == 0 && p.Cells[b] == 0 && (dy == p.Side || dy == 2 * p.Side && a / 8 == (p.Side == 1 ? 1 : 6) && p.Cells[a + 8 * p.Side] == 0) || Math.Abs(dx) == 1 && dy == p.Side && (p.Cells[b] != 0 || b == p.EnPassant && p.Cells[b - 8 * p.Side] == -p.Side),
            2 => Math.Abs(dx) * Math.Abs(dy) == 2,
            3 => Math.Abs(dx) == Math.Abs(dy) && Path(p, a, b),
            4 => (dx == 0 || dy == 0) && Path(p, a, b),
            5 => (dx == 0 || dy == 0 || Math.Abs(dx) == Math.Abs(dy)) && Path(p, a, b),
            6 => Math.Max(Math.Abs(dx), Math.Abs(dy)) == 1 || Castle(p, a, b), _ => false
        };
        if (!valid) return false;
        var next = p.Copy(); ApplyChess(next, a, b, 5); return !Check(next, p.Side);
    }
    private static bool Castle(BoardPosition p, int a, int b)
    {
        int home = p.Side == 1 ? 4 : 60;
        if (a != home || b / 8 != a / 8 || Math.Abs(b - a) != 2 || Check(p, p.Side)) return false;
        bool right = b > a; int bit = (p.Side == 1 ? 1 : 4) * (right ? 1 : 2), rook = right ? home + 3 : home - 4;
        if ((p.Castle & bit) == 0 || p.Cells[rook] != p.Side * 4 || !Path(p, a, rook)) return false;
        var middle = p.Copy(); middle.Cells[a] = 0; middle.Cells[a + (right ? 1 : -1)] = p.Side * 6;
        return !Check(middle, p.Side);
    }
    private static void ApplyChess(BoardPosition p, int a, int b, int promotion)
    {
        int piece = p.Cells[a], captured = p.Cells[b];
        if (Math.Abs(piece) == 1 && b == p.EnPassant && captured == 0 && a % 8 != b % 8) p.Cells[b - 8 * p.Side] = 0;
        if (Math.Abs(piece) == 6)
        {
            p.Castle &= p.Side == 1 ? ~3 : ~12;
            if (Math.Abs(b - a) == 2) { int rook = b > a ? a + 3 : a - 4, dest = b > a ? a + 1 : a - 1; p.Cells[dest] = p.Cells[rook]; p.Cells[rook] = 0; }
        }
        foreach (int square in new[] { a, b }) p.Castle &= square switch { 0 => ~2, 7 => ~1, 56 => ~8, 63 => ~4, _ => 15 };
        p.Cells[b] = piece; p.Cells[a] = 0;
        if (Math.Abs(piece) == 1 && b / 8 is 0 or 7) p.Cells[b] = p.Side * promotion;
        p.EnPassant = Math.Abs(piece) == 1 && Math.Abs(b - a) == 16 ? (a + b) / 2 : -1;
        p.HalfMoves = captured != 0 || Math.Abs(piece) == 1 ? 0 : p.HalfMoves + 1;
    }
    internal static bool Move(BoardPosition p, int a, int b, int promotion = 5, bool free = false)
    {
        if (promotion is < 2 or > 5 || !Legal(p, a, b, free)) return false;
        if (free) { p.Cells[b] = p.Cells[a]; p.Cells[a] = 0; p.Message = "Free Play"; return true; }
        if (p.Game == "Chess") ApplyChess(p, a, b, promotion);
        else
        {
            bool capture = Math.Abs(a / 8 - b / 8) == 2;
            p.Cells[b] = p.Cells[a]; p.Cells[a] = 0;
            if (capture) p.Cells[(a / 8 + b / 8) / 2 * 8 + (a % 8 + b % 8) / 2] = 0;
            bool crowned = Math.Abs(p.Cells[b]) == 1 && b / 8 == (p.Side == 1 ? 7 : 0);
            if (crowned) p.Cells[b] = 2 * p.Side;
            if (capture && !crowned) for (int dest = 0; dest < 64; dest++) if (CheckerMove(p, b, dest, true)) { p.Forced = b; p.Message = "Continue the capture"; return true; }
            p.Forced = -1;
        }
        p.Side = -p.Side; if (p.HalfMoves == 0 && p.Game == "Chess") p.Positions.Clear(); p.Positions.Add(Key(p)); if (p.Positions.Count > 160) p.Positions.RemoveAt(0);
        bool any = false;
        for (int from = 0; from < 64 && !any; from++) for (int to = 0; to < 64 && !any; to++) any = Legal(p, from, to);
        if (!any) { p.Finished = true; p.Winner = p.Game == "Checkers" || Check(p, p.Side) ? -p.Side : 0; }
        if (!p.Finished && p.Game == "Chess" && (Insufficient(p) || p.HalfMoves >= 150 || p.Positions.Count(s => s == Key(p)) >= 5)) { p.Finished = true; p.Winner = 0; }
        p.Message = p.Finished ? p.Winner == 0 ? "Draw" : (p.Winner == 1 ? "White" : "Black") + " wins" : (p.Side == 1 ? "White" : "Black") + " to move" + (p.Game == "Chess" && Check(p, p.Side) ? " - Check" : ""); return true;
    }
    private static bool Insufficient(BoardPosition p)
    {
        var pieces = Enumerable.Range(0, 64).Where(i => p.Cells[i] != 0 && Math.Abs(p.Cells[i]) != 6).ToArray();
        if (pieces.Length == 0) return true;
        if (pieces.Length == 1 && Math.Abs(p.Cells[pieces[0]]) is 2 or 3) return true;
        return pieces.Length > 0 && pieces.All(i => Math.Abs(p.Cells[i]) == 3) && pieces.Select(i => (i / 8 + i % 8) % 2).Distinct().Count() == 1;
    }
    internal static bool ClaimDraw(BoardPosition p)
    {
        if (p.Game != "Chess" || p.Finished || p.HalfMoves < 100 && p.Positions.Count(s => s == Key(p)) < 3) return false;
        p.Finished = true; p.Winner = 0; p.Message = "Draw claimed"; return true;
    }
}
