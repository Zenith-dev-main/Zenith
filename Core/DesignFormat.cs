// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Zenith.Core;

internal static class DesignFormat
{
    internal const int MaxBytes = 32768, MaxDesigns = 32;
    internal static readonly JObject Schema = Resource("Schema");
    internal static JObject Resource(string name)
    {
        using var stream = typeof(DesignFormat).Assembly.GetManifestResourceStream("Zenith.Designs." + name + (name == "Schema" ? "" : ".json")) ?? throw new InvalidDataException("Missing design resource");
        using var reader = new StreamReader(stream);
        return JObject.Parse(reader.ReadToEnd());
    }
    private static readonly Regex JsonValue = new(@"\G(?:true|false|null|-?(?:0|[1-9][0-9]*)(?:\.[0-9]+)?(?:[eE][+-]?[0-9]+)?)",RegexOptions.CultureInvariant);
    private static void StrictJson(string text)
    {
        char previous=' ';
        for(int i=0;i<text.Length;i++)
        {
            char c=text[i];
            if(c is ' ' or '\t' or '\r' or '\n')continue;
            if(c=='"')
            {
                bool closed=false;
                for(i++;i<text.Length;i++)
                {
                    c=text[i];if(c<32)throw new InvalidDataException("Unescaped control character");
                    if(c=='"'){closed=true;break;}
                    if(c=='\\')
                    {
                        if(++i>=text.Length)throw new InvalidDataException("Invalid JSON escape");
                        if(text[i]=='u')
                        {
                            if(i+4>=text.Length || !text.Substring(i+1,4).All(Uri.IsHexDigit))throw new InvalidDataException("Invalid Unicode escape");
                            i+=4;
                        }
                        else if(!"\"\\/bfnrt".Contains(text[i]))throw new InvalidDataException("Invalid JSON escape");
                    }
                }
                if(!closed)throw new InvalidDataException("Unterminated JSON string");
                previous='v';continue;
            }
            if("{}[]:,".Contains(c))
            {
                if((c=='}'||c==']') && previous==',')throw new InvalidDataException("Trailing comma");
                previous=c;continue;
            }
            var match=JsonValue.Match(text,i);
            if(!match.Success)throw new InvalidDataException("Use standard JSON values and double-quoted keys");
            i+=match.Length-1;
            if(i+1<text.Length && !" ,}]:\t\r\n".Contains(text[i+1]))throw new InvalidDataException("Invalid JSON number or value");
            previous='v';
        }
    }
    internal static JObject Parse(string text)
    {
        if (Encoding.UTF8.GetByteCount(text) > MaxBytes) throw new InvalidDataException("Design exceeds 32 KiB");
        StrictJson(text);
        using (var scan = new JsonTextReader(new StringReader(text)) { MaxDepth = 12 })
            while (scan.Read())
            {
                if (scan.TokenType == JsonToken.Comment || scan.TokenType == JsonToken.PropertyName && scan.QuoteChar != '"') throw new InvalidDataException("Use standard JSON with quoted keys and no comments");
            }
        using var reader = new JsonTextReader(new StringReader(text)) { MaxDepth = 12, DateParseHandling = DateParseHandling.None, FloatParseHandling = FloatParseHandling.Double };
        var value = JObject.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error, CommentHandling = CommentHandling.Load });
        if (reader.Read()) throw new InvalidDataException("Unexpected trailing JSON");
        if (value.Descendants().Any(v => v.Type == JTokenType.Comment)) throw new InvalidDataException("Comments are not supported");
        Validate(value);
        return value;
    }
    internal static void Validate(JObject value)
    {
        Check(value, Schema, "design");
        foreach (string path in new[] { "name", "back.text" })
            if (Regex.IsMatch((string)value.SelectToken(path)!, @"[\x00-\x1f\x7f<>]") || path == "name" && string.IsNullOrWhiteSpace((string)value[path]!))
                throw new InvalidDataException(path + ": use plain text");
        var panel = Box(value["panel"]!["rect"]!);
        var rows = Box(value["rows"]!["rect"]!);
        foreach (JArray rect in value.Descendants().OfType<JArray>().Where(a => a.Count == 4 && a.Path != "rows.pages" && a.All(v => v.Type is JTokenType.Integer or JTokenType.Float)))
        {
            var b = Box(rect);
            if (b[2] < 6 || b[3] < 6 || b[0] + b[2] > 824.001 || b[1] + b[3] > 1120.001) throw new InvalidDataException(rect.Path + ": rectangle is outside the canvas or too small");
        }
        if (!Contains(panel, rows)) throw new InvalidDataException("rows.rect must fit inside panel.rect");
        var names = new[] { "discord", "leave", "search", "previous", "next", "home" };
        var controls = names.Select(n => Box(value["navigation"]![n]!)).ToArray();
        for (int i = 0; i < controls.Length; i++)
        {
            if (controls[i][2] < 44 || controls[i][3] < 40 || Overlap(controls[i], rows)) throw new InvalidDataException("navigation." + names[i] + ": control too small or overlaps rows");
            for (int j = i + 1; j < controls.Length; j++) if (Overlap(controls[i], controls[j])) throw new InvalidDataException("Navigation controls overlap");
        }
        var counts = value["rows"]!["pages"]!.Values<int>().ToArray();
        if (counts[3] % 2 != 0) throw new InvalidDataException("Grid requires an even page size");
        double gap = (double)value["rows"]!["gap"]!;
        for (int i = 0; i < counts.Length; i++)
        {
            int columns = i == 3 ? 2 : 1, count = counts[i] / columns;
            if ((rows[3] - gap * (count - 1)) / count < 32 || (rows[2] - gap * (columns - 1)) / columns < 100) throw new InvalidDataException("Rows are too small for the selected page sizes");
        }
        double width = (double)value["physicalSize"]!["widthMetres"]!, height = (double)value["physicalSize"]!["heightMetres"]!;
        if (Math.Abs(width / height - 824d / 1120d) > .0001) throw new InvalidDataException("Physical dimensions must preserve the canvas aspect ratio");
    }
    private static void Check(JToken value, JObject rule, string path)
    {
        string kind = value.Type switch { JTokenType.Object => "object", JTokenType.Array => "array", JTokenType.String => "string", JTokenType.Boolean => "boolean", JTokenType.Integer => "integer", JTokenType.Float => "number", JTokenType.Null => "null", _ => "invalid" };
        if (kind == "number" && !double.IsInfinity((double)value) && !double.IsNaN((double)value) && Math.Truncate((double)value) == (double)value) kind = "integer";
        var types = rule["type"] is JArray a ? a.Values<string>().ToArray() : new[] { (string?)rule["type"] };
        if (!types.Contains(kind) && !(kind == "integer" && types.Contains("number"))) throw new InvalidDataException(path + ": invalid type");
        if (rule["enum"] is JArray allowed && !allowed.Any(v => JToken.DeepEquals(v, value) || kind == "integer" && v.Type == JTokenType.Integer && (double)v == (double)value)) throw new InvalidDataException(path + ": unsupported value");
        if (value is JObject obj)
        {
            var props = (JObject)rule["properties"]!;
            foreach (string key in rule["required"]!.Values<string>().OfType<string>()) if (!obj.ContainsKey(key)) throw new InvalidDataException(path + "." + key + ": required");
            foreach (var prop in obj.Properties())
            {
                if (props[prop.Name] is not JObject child) throw new InvalidDataException(path + "." + prop.Name + ": unknown field");
                Check(prop.Value, child, path + "." + prop.Name);
            }
        }
        else if (value is JArray list)
        {
            if (list.Count < (int)rule["minItems"]! || list.Count > (int)rule["maxItems"]!) throw new InvalidDataException(path + ": invalid array length");
            for (int i = 0; i < list.Count; i++) Check(list[i], (JObject)rule["items"]!, path + "[" + i + "]");
        }
        else if (kind == "string")
        {
            string text = (string)value!;
            if (text.Length < ((int?)rule["minLength"] ?? 0) || text.Length > ((int?)rule["maxLength"] ?? 256) || rule["pattern"] != null && !Regex.IsMatch(text, (string)rule["pattern"]!)) throw new InvalidDataException(path + ": invalid text");
        }
        else if (kind is "number" or "integer")
        {
            double number = (double)value;
            if (double.IsNaN(number) || double.IsInfinity(number) || number < ((double?)rule["minimum"] ?? double.MinValue) || number > ((double?)rule["maximum"] ?? double.MaxValue)) throw new InvalidDataException(path + ": outside allowed range");
        }
    }
    private static double[] Box(JToken value) => value.Values<double>().ToArray();
    private static bool Contains(double[] a, double[] b) => b[0] >= a[0] && b[1] >= a[1] && b[0]+b[2] <= a[0]+a[2]+.001 && b[1]+b[3] <= a[1]+a[3]+.001;
    private static bool Overlap(double[] a, double[] b) => Math.Max(a[0],b[0]) < Math.Min(a[0]+a[2],b[0]+b[2])-.001 && Math.Max(a[1],b[1]) < Math.Min(a[1]+a[3],b[1]+b[3])-.001;
}
