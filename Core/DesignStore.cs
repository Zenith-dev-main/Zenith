// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Zenith.Core.Managers;
using Zenith.Mods.Settings;

namespace Zenith.Core;

internal static class DesignStore
{
    internal static readonly List<DesignDocument> Saved = new();
    internal static readonly List<MenuDesignProfile> CustomProfiles = new();
    internal static DesignDocument? Draft { get; private set; }
    internal static MenuDesignProfile? Preview { get; private set; }
    internal static DesignDocument? Active => Draft ?? (MenuDesigns.Selected >= MenuDesigns.Profiles.Length && MenuDesigns.Selected-MenuDesigns.Profiles.Length < Saved.Count ? Saved[MenuDesigns.Selected-MenuDesigns.Profiles.Length] : null);
    internal static bool Open { get; private set; }
    internal static bool Typing { get; private set; }
    internal static string Input { get; private set; } = "";
    internal static string InputLabel { get; private set; } = "";
    internal static string Message { get; private set; } = "";
    internal static int Revision { get; private set; }
    internal static int Page, Field, ImportIndex;
    internal static bool Fine;
    internal static string[] Imports = Array.Empty<string>();
    private static Action<string>? accept;
    private static JObject? baseline;
    private static string original = "builtin:OG";
    private static bool deleteArmed;
    private static string Folder => Path.Combine(FileManager.RootFolder,"Designs");
    internal static string Selection => MenuDesigns.Selected < MenuDesigns.Profiles.Length ? "builtin:"+MenuDesigns.Profiles[MenuDesigns.Selected].Name : Saved[MenuDesigns.Selected-MenuDesigns.Profiles.Length].Id;
    internal static readonly string[] Sections = { "Library", "Layout", "Buttons", "Navigation", "Header", "Back", "Appearance", "Placement", "Details" };
    internal static void Initialize()
    {
        Saved.Clear(); CustomProfiles.Clear(); Draft=null;Preview=null;Open=Typing=false;baseline=null;
        try
        {
            Directory.CreateDirectory(Folder);
            Directory.CreateDirectory(Path.Combine(Folder,"Imports"));
            Directory.CreateDirectory(Path.Combine(Folder,"Exports"));
            foreach (string path in Directory.EnumerateFiles(Folder,"*.json").Take(256).OrderBy(p=>p,StringComparer.Ordinal).Take(32))
                try
                {
                    if (new FileInfo(path).Length > DesignFormat.MaxBytes) continue;
                    var doc=DesignDocument.Read(File.ReadAllText(path));
                    if (Path.GetFileNameWithoutExtension(path) != doc.Id.Substring(7) || Saved.Any(d=>d.Id==doc.Id)) continue;
                    Saved.Add(doc); CustomProfiles.Add(doc.Profile());
                }
                catch (Exception ex) { Debug.LogWarning("[Zenith] Skipping invalid design: "+Path.GetFileName(path)+" ("+ex.GetType().Name+")"); }
        }
        catch(Exception ex){Message="Design storage is unavailable";Debug.LogWarning("[Zenith] Design storage unavailable: "+ex.GetType().Name);}

    }
    internal static int Index(string? key)
    {
        int builtin=Array.FindIndex(MenuDesigns.Profiles,p=>key==p.Name || key=="builtin:"+p.Name);
        if (builtin>=0) return builtin;
        int custom=Saved.FindIndex(d=>d.Id==key);
        return custom<0?0:custom+MenuDesigns.Profiles.Length;
    }
    internal static void Show()
    {
        if (Open) return;
        Open=true; Page=Field=0; Message="Changes preview live. Save or Cancel."; original=Selection;
        Main.CloseFlowColors(); Main.CloseJarvisControls(); Main.ClosePosition(); Main.CloseSoundboardControl();
        SearchManager.Close(); ReloadImports(); Refresh();
    }
    internal static void Close()
    {
        if (!Open) return;
        Cancel(); Open=false; Typing=false; Main.RequestRefresh();
    }
    internal static DesignDocument CurrentCopy()
    {
        if (Draft!=null) return new DesignDocument(Draft.Data);
        if (Active!=null) return new DesignDocument(Active.Data);
        return DesignDocument.From(MenuDesigns.Current.Name);
    }
    internal static void Begin(bool duplicate)
    {
        original=Selection;
        var data=CurrentCopy().Data;
        if (duplicate || Active==null) { data["id"]="custom:"+Guid.NewGuid().ToString("D"); if(Active!=null)data["name"]=((string)data["name"]!).Substring(0,Math.Min(42,((string)data["name"]!).Length))+" Copy"; }
        Draft=new DesignDocument(data); baseline=DesignFormat.Resource(Draft.Text("baseDesign"));
        Preview=Draft.Profile(); Page=duplicate?1:8; Field=0; Message="Unsaved draft"; Refresh();
    }
    internal static void Select(int direction)
    {
        if (Draft!=null) { Message="Save or cancel this draft first"; Refresh(); return; }
        int count=MenuDesigns.Profiles.Length+Saved.Count;
        MenuDesignSettings.Apply((MenuDesigns.Selected+direction+count)%count);
        MenuDesignSettings.Persist(); original=Selection; deleteArmed=false; Refresh();
    }
    internal static void ChangePage(int direction) { Page=(Page+direction+Sections.Length)%Sections.Length;Field=0;deleteArmed=false;Typing=false;Refresh(); }
    internal static void ChangeField(int direction) { var fields=Fields(); Field=(Field+direction+Math.Max(1,fields.Length))%Math.Max(1,fields.Length);Typing=false;Refresh(); }
    internal static string[] Fields()
    {
        if (Draft==null || Page==0) return Array.Empty<string>();
        var prefixes=Page switch { 1=>new[]{"panel","physicalSize"},2=>new[]{"rows"},3=>new[]{"navigation"},4=>new[]{"header"},5=>new[]{"back","backing"},6=>new[]{"appearance"},7=>new[]{"placement"},_=>new[]{"name","decorations"} };
        return Leaves(Draft.Data,"").Where(p=>prefixes.Any(prefix=>p==prefix || p.StartsWith(prefix+".",StringComparison.Ordinal) || p.StartsWith(prefix+"[",StringComparison.Ordinal))).Where(p=>p!="physicalSize.widthMetres" && p!="appearance.shader").ToArray();
    }
    private static IEnumerable<string> Leaves(JToken token,string path)
    {
        if (token is JObject obj) foreach(var prop in obj.Properties()) foreach(string leaf in Leaves(prop.Value,path.Length==0?prop.Name:path+"."+prop.Name)) yield return leaf;
        else if (token is JArray array) for(int i=0;i<array.Count;i++) foreach(string leaf in Leaves(array[i],path+"["+i+"]")) yield return leaf;
        else yield return path;
    }
    internal static string CurrentField => Fields().ElementAtOrDefault(Field) ?? "name";
    internal static JToken Rule(string path)
    {
        JToken rule=DesignFormat.Schema;
        foreach(string part in path.Replace("[",".").Replace("]","").Split('.'))
            rule=int.TryParse(part,out _)?rule["items"]!:rule["properties"]![part]!;
        return rule;
    }
    internal static void Set(string path,JToken value)
    {
        if (Draft==null) return;
        Try(()=>
        {
            var data=(JObject)Draft.Data.DeepClone(); data.SelectToken(path)!.Replace(value.DeepClone());
            if(path=="physicalSize.heightMetres") data["physicalSize"]!["widthMetres"]=(double)value*824d/1120d;
            Draft=new DesignDocument(data); Preview=Draft.Profile();Message="Unsaved draft"; Refresh();
        });
    }
    internal static void Adjust(int direction)
    {
        if (Draft==null) return;
        string path=CurrentField;JToken value=Draft.Data.SelectToken(path)!;JToken rule=Rule(path);
        if(rule["enum"] is JArray options)
        {
            int index=options.ToList().FindIndex(v=>JToken.DeepEquals(v,value));Set(path,options[(index+direction+options.Count)%options.Count]);
        }
        else if(value.Type==JTokenType.Boolean) Set(path,!(bool)value);
        else if(value.Type is JTokenType.Integer or JTokenType.Float)
        {
            double step=path.Contains("Metres")?Fine?.001:.01:path.Contains("rotationDegrees")?Fine?1:5:path.Contains("pages")?path.EndsWith("[3]")?2:1:Fine?1:8;
            double next=Math.Round((double)value+direction*step,5);
            Set(path,rule["type"]?.ToString()=="integer"?new JValue((int)next):new JValue(next));
        }
        else Edit();
    }
    internal static void Edit()
    {
        if (Draft==null) return;
        string path=CurrentField; InputLabel=path;Input=Draft.Data.SelectToken(path)!.Type==JTokenType.Null?"":Draft.Data.SelectToken(path)!.ToString(); Typing=true;
        accept=text=>
        {
            JToken rule=Rule(path);string type=rule["type"]!.ToString();
            if(type=="integer" || type=="number") Set(path,new JValue(double.Parse(text,System.Globalization.CultureInfo.InvariantCulture)));
            else if(path.StartsWith("appearance.colors.",StringComparison.Ordinal)) Set(path,text.Length==0?JValue.CreateNull():new JValue(text.StartsWith("#")?text:"#"+text));
            else Set(path,text.Length==0 && rule["type"] is JArray ? JValue.CreateNull():new JValue(text));
        };
        Main.RequestRefresh();
    }
    internal static void Key(string key)
    {
        if (!Typing) return;
        if(key=="Done") { string text=Input;Typing=false;Try(()=>accept?.Invoke(text)); }
        else if(key=="Del") {if(Input.Length>0)Input=Input.Substring(0,Input.Length-1);}
        else if(key=="Clear") Input="";
        else if(key=="Space") {if(Input.Length<80)Input+=" ";}
        else if(key.Length==1 && !char.IsControl(key[0]) && Input.Length<80) Input+=key;
        Main.RequestRefresh();
    }
    internal static void Blur() { Typing=false;Main.RequestRefresh(); }
    internal static void Decoration(int direction)
    {
        if(Draft==null)return;
        Try(()=>{var data=(JObject)Draft.Data.DeepClone();var list=(JArray)data["decorations"]!;if(direction>0){if(list.Count>=16)throw new InvalidDataException("Maximum 16 decorations");list.Add(new JArray(20,1000,24,24));}else if(list.Count>0)list.RemoveAt(list.Count-1);Draft=new DesignDocument(data);Preview=Draft.Profile();Field=0;Refresh();});
    }
    internal static void ResetField()
    {
        string path=CurrentField;var value=baseline?.SelectToken(path);if(value!=null)Set(path,value);else if(path.StartsWith("decorations[",StringComparison.Ordinal)){int axis=int.Parse(path.Substring(path.LastIndexOf('[')+1).TrimEnd(']'));Set(path,new JValue(new[]{20,1000,24,24}[axis]));}
    }
    internal static void ResetSection()
    {
        if(Draft==null || baseline==null)return;
        var data=(JObject)Draft.Data.DeepClone();if(Page==8){data["name"]=baseline["name"]!.DeepClone();data["decorations"]=baseline["decorations"]!.DeepClone();}foreach(string path in Fields())if(baseline.SelectToken(path) is {} value)data.SelectToken(path)!.Replace(value.DeepClone());
        Try(()=>{Draft=new DesignDocument(data);Preview=Draft.Profile();Refresh();});
    }
    internal static void ResetAll()
    {
        if(Draft==null || baseline==null)return;
        var data=(JObject)baseline.DeepClone();data["id"]=Draft.Id;data["name"]=Draft.Name;Draft=new DesignDocument(data);Preview=Draft.Profile();Refresh();
    }
    internal static void Save()
    {
        if(Draft==null)return;
        Try(()=>
        {
            int index=Saved.FindIndex(d=>d.Id==Draft.Id);if(index<0 && Saved.Count>=32)throw new InvalidDataException("Maximum 32 designs");
            Write(Path.Combine(Folder,Draft.Id.Substring(7)+".json"),Draft.Data.ToString());
            string id=Draft.Id;if(index<0){Saved.Add(Draft);CustomProfiles.Add(Draft.Profile());}else{Saved[index]=Draft;CustomProfiles[index]=Draft.Profile();}
            Draft=null;Preview=null;baseline=null;MenuDesignSettings.Apply(Index(id));MenuDesignSettings.Persist();original=id;Page=0;Message="Design saved";Refresh();
        });
    }
    internal static void Cancel()
    {
        if(Draft==null){Page=Field=0;Typing=false;return;}
        Draft=null;Preview=null;baseline=null;Typing=false;MenuDesignSettings.Apply(Index(original));Page=Field=0;Message="Draft discarded";Refresh();
    }
    internal static void Delete()
    {
        if(Active==null || Draft!=null){Message="Only saved custom designs can be deleted";Refresh();return;}
        if(!deleteArmed){deleteArmed=true;Message="Press Delete again to confirm";Refresh();return;}
        Try(()=>{int index=MenuDesigns.Selected-MenuDesigns.Profiles.Length;string path=Path.Combine(Folder,Saved[index].Id.Substring(7)+".json");MenuDesignSettings.Apply(0);File.Delete(path);Saved.RemoveAt(index);CustomProfiles.RemoveAt(index);MenuDesignSettings.Persist();original="builtin:OG";Message="Deleted. OG restored.";Refresh();});
    }
    internal static void Export()
    {
        Try(()=>{var doc=CurrentCopy();string file=doc.Id.Substring(7)+".json";Write(Path.Combine(Folder,"Exports",file),doc.Data.ToString());Message="Exported: Designs/Exports/"+file;Refresh();});
    }
    internal static void ReloadImports()
    {
        Try(()=>{Imports=Directory.EnumerateFiles(Path.Combine(Folder,"Imports"),"*.json").Take(128).Where(p=>(File.GetAttributes(p)&FileAttributes.ReparsePoint)==0).OrderBy(p=>p,StringComparer.Ordinal).Take(32).ToArray();ImportIndex=Math.Min(ImportIndex,Math.Max(0,Imports.Length-1));Main.RequestRefresh();});
    }
    internal static void Import()
    {
        if(Draft!=null){Message="Save or cancel this draft first";Refresh();return;}
        Try(()=>
        {
            if(Imports.Length==0)throw new InvalidDataException("Place JSON in Zenith/Designs/Imports, then rescan");
            string path=Imports[ImportIndex];if(new FileInfo(path).Length>DesignFormat.MaxBytes)throw new InvalidDataException("Design exceeds 32 KiB");
            var data=DesignDocument.Read(File.ReadAllText(path)).Data;data["id"]="custom:"+Guid.NewGuid().ToString("D");
            original=Selection;Draft=new DesignDocument(data);baseline=DesignFormat.Resource(Draft.Text("baseDesign"));Preview=Draft.Profile();Page=1;Field=0;Message="Imported draft. Save to keep it.";Refresh();
        });
    }
    internal static void ResetOG(){Draft=null;Preview=null;Typing=false;MenuDesignSettings.Apply(0);MenuDesignSettings.Persist();original="builtin:OG";Page=0;Refresh();}
    private static void Write(string path,string text)
    {
        if(System.Text.Encoding.UTF8.GetByteCount(text)>DesignFormat.MaxBytes)throw new InvalidDataException("Design exceeds 32 KiB");
        string full=Path.GetFullPath(path),root=Path.GetFullPath(Folder)+Path.DirectorySeparatorChar;
        if(!full.StartsWith(root,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Invalid design path");
        File.WriteAllText(full+".tmp",text,new System.Text.UTF8Encoding(false));if(File.Exists(full))File.Replace(full+".tmp",full,null);else File.Move(full+".tmp",full);
    }
    internal static int Option(string path,string[] options,int fallback)=>Active is {} doc && Array.IndexOf(options,doc.Text(path)) is int index && index>=0?index:fallback;
    internal static bool Outlines(bool fallback)=>Active?.Text("rows.outlines") switch{"on"=>true,"off"=>false,_=>fallback};
    internal static MenuThemes.Palette Palette(MenuThemes.Palette fallback)
    {
        if(Active is not {} doc)return fallback;
        var p=MenuThemes.Find(doc.Text("appearance.theme"))??fallback;
        Color Get(string key,Color original)=>ColorUtility.TryParseHtmlString((string?)doc.Data["appearance"]!["colors"]![key],out var value)?value:original;
        return new MenuThemes.Palette(p.Name,Get("panel",p.Panel),Get("button",p.Button),Get("accent",p.Accent),Get("text",p.Text),Get("muted",p.Muted),Get("pressed",p.Pressed));
    }
    private static void Refresh()
    {
        Revision++; Main.ApplyTheme(MenuThemes.Current);if(Draft!=null)Main.ApplyMenuPosition();
        var button=ButtonManager.GetButton("Menu Design");if(button!=null){button.Attribute.Options=MenuDesigns.Names;button.OptionIndex=MenuDesigns.Selected;}
        Main.ButtonPageLimit=MenuLayout.PageSize(MenuThemes.Layout);CategoryManager.SetPageLimit(Main.ButtonPageLimit);Main.RequestRefresh();
    }
    private static void Try(Action action){try{action();}catch(Exception ex){Message=ex is InvalidDataException?ex.Message:"Design operation failed: "+ex.GetType().Name;Main.RequestRefresh();}}
}
