// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Zenith.Core.Managers.CustomBoards;

internal static class BoardTextStore
{
    internal static string TextPath => Path.Combine(FileManager.RootFolder, "boards.json");
    private static readonly string[] Fields = { "MOTDHeadingTXT", "MOTDbodyTXT", "COCHeadingTXT", "COCbodyTXT" };
    private static readonly UTF8Encoding Utf8 = new(false, true);

    internal static void EnsureFile()
    {
        if (File.Exists(TextPath)) return;
        Directory.CreateDirectory(FileManager.RootFolder);
        var data = new JObject();
        foreach (string field in Fields) data[field] = "";
        using var file = new FileStream(TextPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        using var writer = new StreamWriter(file, Utf8);
        writer.Write(data.ToString(Formatting.Indented));
    }

    internal static string[] Load()
    {
        EnsureFile();
        if (new FileInfo(TextPath).Length > 65536) throw new InvalidDataException("boards.json exceeds 64 KB.");
        var data = JsonConvert.DeserializeObject<JObject>(File.ReadAllText(TextPath, Utf8),
            new JsonSerializerSettings { DateParseHandling = DateParseHandling.None, MaxDepth = 8 });
        var values = new string[Fields.Length];
        for (int i = 0; i < Fields.Length; i++)
        {
            var value = data?[Fields[i]];
            if (value == null || value.Type != JTokenType.String)
                throw new InvalidDataException(Fields[i] + " must be a string.");
            values[i] = value.Value<string>()!;
        }
        return values;
    }
}
