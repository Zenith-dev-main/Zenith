// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;

namespace Zenith.Core.Managers;

internal static class EmbeddedSound
{
    internal static bool TryRead(Stream? stream, out float[] samples, out int channels, out int rate)
    {
        samples = Array.Empty<float>();
        channels = rate = 0;
        if (stream == null || !stream.CanRead || !stream.CanSeek || stream.Length < 44 || stream.Length > 2097152) return false;
        stream.Position = 0;
        using var reader = new BinaryReader(stream, Encoding.ASCII, true);
        string Tag() => Encoding.ASCII.GetString(reader.ReadBytes(4));
        if (Tag() != "RIFF") return false;
        long end = reader.ReadUInt32() + 8L;
        if (end < 44 || end > stream.Length || Tag() != "WAVE") return false;

        long data = 0;
        int bytes = 0;
        while (stream.Position < end)
        {
            if (end - stream.Position < 8) return false;
            string tag = Tag();
            uint size = reader.ReadUInt32();
            long next = stream.Position + size + (size & 1);
            if (next > end) return false;
            if (tag == "fmt ")
            {
                if (channels != 0 || size < 16 || reader.ReadUInt16() != 1) return false;
                channels = reader.ReadUInt16();
                rate = reader.ReadInt32();
                if (channels is < 1 or > 2 || rate is < 8000 or > 96000) return false;
                if (reader.ReadInt32() != rate * channels * 2 || reader.ReadUInt16() != channels * 2 || reader.ReadUInt16() != 16) return false;
            }
            else if (tag == "data")
            {
                if (data != 0 || size == 0) return false;
                data = stream.Position;
                bytes = (int)size;
            }
            stream.Position = next;
        }

        if (channels == 0 || data == 0 || bytes % (channels * 2) != 0 || bytes > 5 * rate * channels * 2) return false;
        stream.Position = data;
        byte[] pcm = reader.ReadBytes(bytes);
        if (pcm.Length != bytes) return false;
        samples = new float[bytes / 2];
        for (int i = 0, j = 0; i < samples.Length; i++, j += 2)
            samples[i] = unchecked((short)(pcm[j] | pcm[j + 1] << 8)) / 32768f;
        return true;
    }
}
