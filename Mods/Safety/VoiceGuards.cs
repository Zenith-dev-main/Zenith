// SPDX-License-Identifier: GPL-3.0-or-later
// Adapted from ii's Stupid Menu VoiceFrameHeader and VoiceOpusDecodeGuard.
// Copyright (C) 2026 Goldentrophy Software; Zenith adaptations (C) 2026 Astra.
// https://tianjo.cc/goldentrophy/iis.Stupid.Menu/src/commit/2d21f8bbe922735e9b439e8df11bc05eabc34dbe/Patches/Safety/AntiCrash

using ExitGames.Client.Photon;
using HarmonyLib;
using Photon.Voice;
using POpusCodec;

namespace Zenith.Mods.Safety;

[HarmonyPatch(typeof(LoadBalancingTransport2), "onVoiceFrameEvent")]
internal static class VoiceFrameGuard
{
    private static DateTime nextNotice;
    internal static bool Valid(byte[]? buffer, int offset, int count) => buffer != null && offset >= 0 && count >= 4 &&
        count <= 65535 && offset <= buffer.Length - count && buffer[offset] == 4 &&
        (count > 4 || (buffer[offset + 3] & (byte)FrameFlags.EndOfStream) != 0);
    private static bool Prefix(object content0)
    {
        if (!SessionSafety.On("Malformed Voice Protection")) return true;
        bool valid = content0 is ByteArraySlice slice ? Valid(slice.Buffer, slice.Offset, slice.Count) :
            content0 is byte[] bytes && Valid(bytes, 0, bytes.Length);
        if (!valid)
        {
            if (content0 is ByteArraySlice rejected) rejected.Release();
            if (DateTime.UtcNow >= nextNotice)
            {
                nextNotice = DateTime.UtcNow.AddSeconds(5);
                SafetyJournal.Record("voice-rejected", "invalid frame bounds or header");
            }
        }
        return valid;
    }
}

[HarmonyPatch(typeof(OpusDecoder<float>), "DecodePacket")]
internal static class VoiceDecodeGuard
{
    private static DateTime nextNotice;
    private static Exception? Finalizer(Exception? __exception, ref float[] __result)
    {
        if (__exception == null || !SessionSafety.On("Malformed Voice Protection")) return __exception;
        __result = Array.Empty<float>();
        if (DateTime.UtcNow >= nextNotice)
        {
            nextNotice = DateTime.UtcNow.AddSeconds(5);
            SafetyJournal.Record("voice-decode-error", __exception.GetType().Name);
        }
        return null;
    }
}
