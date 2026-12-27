// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;

namespace Zenith.Mods.SoundBoard;

internal static class SoundTags
{
    internal static string Label(string value)
    {
        var text = new StringBuilder();
        foreach (char c in value)
        {
            if (c == '\0' || text.Length >= 128) break;
            if (c == '\uFEFF' || char.IsSurrogate(c)) continue;
            text.Append(char.IsControl(c) ? ' ' : c == '<' ? '‹' : c == '>' ? '›' : c);
        }
        return text.ToString().Trim();
    }

    internal static void Read(string path, ref string title, ref string artist)
    {
        if (!path.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) || !Path.IsPathRooted(path)) return;
        try
        {
            using var file = File.OpenRead(path);
            using var reader = new BinaryReader(file);
            if (file.Length >= 128)
            {
                file.Seek(-128, SeekOrigin.End);
                if (Id(reader, 3) == "TAG")
                {
                    Set(ref title, Encoding.GetEncoding(28591).GetString(reader.ReadBytes(30)));
                    Set(ref artist, Encoding.GetEncoding(28591).GetString(reader.ReadBytes(30)));
                }
            }

            file.Position = 0;
            if (file.Length < 10 || Id(reader, 3) != "ID3") return;
            int version = reader.ReadByte();
            if (version != 3 && version != 4) return;
            reader.ReadByte();
            if ((reader.ReadByte() & 0xC0) != 0) return;
            long end = Math.Min(file.Length, 10L + Size(reader, 7));
            for (int i = 0; i < 256 && file.Position + 10 <= end; i++)
            {
                string frame = Id(reader, 4);
                long size = Size(reader, version == 4 ? 7 : 8);
                reader.ReadByte();
                byte flags = reader.ReadByte();
                if (size < 1 || file.Position + size > end) break;
                if (flags != 0 || size > 4096 || (frame != "TIT2" && frame != "TPE1"))
                {
                    file.Position += size;
                    continue;
                }
                int format = reader.ReadByte();
                byte[] text = reader.ReadBytes((int)size - 1);
                Encoding? encoding = format switch
                {
                    0 => Encoding.GetEncoding(28591),
                    1 => text.Length > 1 && text[0] == 0xFE && text[1] == 0xFF ? Encoding.BigEndianUnicode : Encoding.Unicode,
                    2 => Encoding.BigEndianUnicode,
                    3 => Encoding.UTF8,
                    _ => null
                };
                if (encoding == null) continue;
                if (frame == "TIT2") Set(ref title, encoding.GetString(text));
                else Set(ref artist, encoding.GetString(text));
            }
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException) { }
    }

    private static string Id(BinaryReader reader, int count) => Encoding.ASCII.GetString(reader.ReadBytes(count));
    private static long Size(BinaryReader reader, int bits)
    {
        long size = 0;
        for (int i = 0; i < 4; i++)
        {
            byte part = reader.ReadByte();
            if (bits == 7 && part > 127) return 0;
            size = (size << bits) + part;
        }
        return size;
    }

    private static void Set(ref string field, string value)
    {
        string text = Label(value);
        if (text.Length > 0) field = text;
    }
}
