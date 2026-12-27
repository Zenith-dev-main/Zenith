// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Zenith.Core;

internal sealed class DesignDocument
{
    internal readonly JObject Data;
    internal readonly Vector3 Offset, Angles;
    internal readonly float PhysicalScale, BackingDepth;
    internal readonly bool UseSavedAlignment;
    internal string Id => (string)Data["id"]!;
    internal string Name => (string)Data["name"]!;
    internal DesignDocument(JObject data) { DesignFormat.Validate(data); Data = (JObject)data.DeepClone(); Offset=Vector("placement.offsetMetres");Angles=Vector("placement.rotationDegrees");PhysicalScale=Number("physicalSize.heightMetres")/.4928f;BackingDepth=8+Number("backing.thicknessMetres")*1120/Number("physicalSize.heightMetres");UseSavedAlignment=Flag("placement.useSavedAlignment"); }
    internal static DesignDocument Read(string json) => new(DesignFormat.Parse(json));
    internal static DesignDocument From(string name)
    {
        var value = DesignFormat.Resource(name);
        value["id"] = "custom:" + Guid.NewGuid().ToString("D");
        return new DesignDocument(value);
    }
    internal float Number(string path) => (float)Data.SelectToken(path)!;
    internal bool Flag(string path) => (bool)Data.SelectToken(path)!;
    internal string Text(string path) => (string)Data.SelectToken(path)!;
    internal Rect Rect(string path) { var v = Data.SelectToken(path)!.Values<float>().ToArray(); return new Rect(v[0],v[1],v[2],v[3]); }
    internal Vector3 Vector(string path) { var v = Data.SelectToken(path)!.Values<float>().ToArray(); return new Vector3(v[0],v[1],v[2]); }
    internal MenuDesignProfile Profile() => new(Name)
    {
        Docked = true, Concept = true, HomeLabel = Flag("navigation.homeLabel"), SearchBar = Flag("navigation.searchBar"), LeaveText = Text("navigation.leaveText"),
        Panel = Rect("panel.rect"), Content = Rect("rows.rect"), PanelRadius = Number("panel.radius"),
        RowRadius = Text("rows.shape") switch { "rectangle" => 0, "capsule" => 1000, _ => Number("rows.radius") }, Gap = Number("rows.gap"),
        Pages = Data["rows"]!["pages"]!.Values<int>().ToArray(), Title = Rect("header.title.rect"), Status = Rect("header.status.rect"), CategoryLine = Rect("header.categoryRect"),
        Discord = Rect("navigation.discord"), Leave = Rect("navigation.leave"), Search = Rect("navigation.search"), Previous = Rect("navigation.previous"), Next = Rect("navigation.next"), Home = Rect("navigation.home"),
        Decorations = Data["decorations"]!.Select(v => { var a = v.Values<float>().ToArray(); return new Rect(a[0],a[1],a[2],a[3]); }).ToArray()
    };
}
