using System.Collections;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;

// Exercise the built DLL's managed code without launching Unity, enabling mods,
// loading user preferences, or patching the running game.
if (args.Length != 2) throw new ArgumentException("Pass the Zenith DLL and Gorilla Tag installation directory.");
string dll = Path.GetFullPath(args[0]), game = Path.GetFullPath(args[1]);
string[] roots = { Path.GetDirectoryName(dll)!, Path.Combine(game, "Gorilla Tag_Data", "Managed"), Path.Combine(game, "BepInEx", "core") };
AssemblyLoadContext.Default.Resolving += (_, name) =>
{
    foreach (string root in roots)
    {
        string file = Path.Combine(root, name.Name + ".dll");
        if (File.Exists(file)) return AssemblyLoadContext.Default.LoadFromAssemblyPath(file);
    }
    return null;
};
var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(dll);
const BindingFlags AllStatic = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
int checks = 0;
void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); checks++; }
Type Type(string suffix) => assembly.GetType("Zenith." + suffix, true)!;
object? Call(Type type, string method, params object?[] values) => type.GetMethod(method, AllStatic)!.Invoke(null, values);
object? Property(Type type, string name) => type.GetProperty(name, AllStatic)!.GetValue(null);
object[] Items(object? value) => ((IEnumerable)value!).Cast<object>().ToArray();
string Name(object button) => (string)button.GetType().GetProperty("Name")!.GetValue(button)!;
string Category(object button) => (string)button.GetType().GetProperty("Category")!.GetValue(button)!;

var buttons = Type("Core.Managers.ButtonManager");
var language = Type("Core.Managers.TranslationManager");
var categories = Type("Core.Managers.CategoryManager");
var groups = Type("Core.Managers.SettingsGroups");
var search = Type("Core.Managers.SearchManager");
var preferences = Type("Core.Managers.MenuPreferences");
var main = Type("Core.Main");
var dataType = buttons.GetNestedType("ButtonData")!;
var registry = (IList)buttons.GetField("All", AllStatic)!.GetValue(null)!;
var byName = (IDictionary)buttons.GetField("ByName", AllStatic)!.GetValue(null)!;
foreach (var type in assembly.GetTypes())
foreach (var method in type.GetMethods(AllStatic | BindingFlags.DeclaredOnly))
{
    var attribute = method.GetCustomAttributes().SingleOrDefault(a => a.GetType().Name == "MenuButtonAttribute");
    if (attribute == null) continue;
    Check(method.ReturnType == typeof(void) && method.GetParameters().Length == 0, "Invalid button method: " + method);
    var button = Activator.CreateInstance(dataType)!;
    dataType.GetField("Attribute")!.SetValue(button, attribute);
    dataType.GetField("Run")!.SetValue(button, method.CreateDelegate<Action>());
    Check(!byName.Contains(Name(button)), "Duplicate button: " + Name(button));
    registry.Add(button);
    byName.Add(Name(button), button);
}
// Suppress notifications and disk writes while selecting options.
buttons.GetField("Restoring", AllStatic)!.SetValue(null, true);
var paths = Assembly.Load("BepInEx").GetType("BepInEx.Paths", true)!;
string temporaryGame = Path.Combine(Path.GetTempPath(), "zenith-regression-" + Guid.NewGuid().ToString("N"));
paths.GetProperty("GameRootPath", AllStatic)!.SetValue(null, temporaryGame);
Call(categories, "Initialize");
Check(!Directory.Exists(temporaryGame), "Tests wrote to the game directory.");

var settings = registry.Cast<object>().Where(b => Category(b) == "Settings").ToArray();
var groupPaths = Items(Property(groups, "Names")).Cast<string>().ToArray();
var grouped = groupPaths.SelectMany(path => Items(Call(groups, "Buttons", path))).ToArray();
Check(grouped.Length == settings.Length && grouped.Distinct().Count() == settings.Length, "A setting is missing or duplicated in groups.");
Check(settings.All(grouped.Contains), "Not every setting can be reached.");
Check((string)Call(groups, "Group", byName["Menu Language"])! == "Boards & Language", "Language settings are in the wrong group.");
Check((string)Call(groups, "Group", byName["Adjust Position"])! == "Menu Controls", "Adjust Position is in the wrong group.");
object ButtonAttribute(string label, string property)
{
    var attr = dataType.GetField("Attribute")!.GetValue(byName[label])!;
    return attr.GetType().GetProperty(property)!.GetValue(attr)!;
}
var alignments = (string[])ButtonAttribute("Menu Alignment", "Options");
Check(alignments.SequenceEqual(new[] { "Default", "Align to Palm", "Pos Alignment", "Face Head" }), "Missing menu alignment mode.");
Check((string)Call(preferences, "CurrentName", "Menu Position")! == "Menu Alignment", "Legacy alignment key lost.");
Check((string)Call(preferences, "CurrentValue", "Menu Position", "Face Head")! == "Face Head", "Face Head choice lost.");
foreach (var label in new[] { "Menu Alignment", "Save Palm Pos" })
    Check((string)Call(groups, "Group", byName[label])! == "Menu Controls", label + " is in the wrong group.");
foreach (var label in new[] { "Modded Tag Guard", "Tag Method" })
    Check((string)Call(groups, "Group", byName[label])! == "Network & Privacy", label + " is in the wrong group.");
Check(!(bool)ButtonAttribute("Modded Tag Guard", "DefaultEnabled"), "Incorrect tag guard default.");
Check(((string[])ButtonAttribute("Tag Method", "Options")).SequenceEqual(new[] { "Normal Reach", "Extended Reach" }), "Incorrect Tag Method order.");
var networkSafety = Type("Mods.Safety.NetworkSafety");
var tagMethod = byName["Tag Method"]!;
bool ExtendedSelected() => (bool)Property(networkSafety, "ExtendedTags")!;
Check(!ExtendedSelected() && (string)dataType.GetProperty("Option")!.GetValue(tagMethod)! == "Normal Reach", "Fresh installs must start on Normal Reach.");
Check((bool)Call(buttons, "SetOption", tagMethod, 1)! && ExtendedSelected(), "Extended Reach selection was ignored.");
Call(buttons, "ChangeOption", tagMethod, 1);
Check(!ExtendedSelected(), "Tag Method did not cycle back to Normal Reach.");
Check((bool)Call(buttons, "SetOption", tagMethod, 1)! && ExtendedSelected(), "Saved Extended Reach option did not restore.");
dataType.GetField("OptionIndex")!.SetValue(tagMethod, 0);
Check(!ExtendedSelected(), "Extended Reach survived a reset to Normal Reach.");
bool InReach(bool extended, float max, float leftSquared, float rightSquared) =>
    (bool)Call(networkSafety, "WithinTagReach", extended, max, leftSquared, rightSquared)!;
Check(InReach(true, 2f, 25f, 36f), "Extended Reach still uses hand distance.");
Check(!InReach(false, 2f, 25f, 36f), "Normal Reach accepts distant players.");
Check(InReach(false, 2f, 4f, 9f) && InReach(false, 2f, 9f, 4f), "Normal Reach must accept either hand at the boundary.");
Check(!InReach(false, 4f, 5f, 6f) && !InReach(false, 1f, 2f, 3f), "Normal Reach lost its distance limit.");
Check(!InReach(true, 2f, float.NaN, 1f) && !InReach(true, 2f, 1f, float.PositiveInfinity), "Invalid tracking was accepted.");
var poseType = Type("Core.PalmPose");
var palmType = Type("Core.PalmSettings");
var leftPreset = Call(palmType, "Preset", false)!;
var rightPreset = Call(palmType, "Preset", true)!;
Check(!ReferenceEquals(leftPreset, rightPreset), "Wrist presets must be independent.");
foreach (var preset in new[] { leftPreset, rightPreset })
{
    Check(!ReferenceEquals(preset, Property(preferences, "LeftPalm")) && !ReferenceEquals(preset, Property(preferences, "RightPalm")), "Manual edits can change the default placement.");
    var basis = (float[]?)palmType.GetField("BaseRotation")!.GetValue(preset);
    Check((bool)Call(poseType, "ValidRotation", basis)!, "Invalid built-in wrist rotation.");
    Check((float)palmType.GetField("Size")!.GetValue(preset)! == 1f, "Unexpected default wrist scale.");
}
Check((bool)Call(poseType, "ValidRotation", new float[] { 0, 0, 0, 1 })!, "Valid wrist rotation rejected.");
foreach (var rotation in new[] { new float[4], new float[3], new float[] { float.NaN, 0, 0, 1 }, new float[] { 0, float.PositiveInfinity, 0, 0 } })
    Check(!(bool)Call(poseType, "ValidRotation", rotation)!, "Invalid wrist rotation accepted.");
var files = Type("Core.Managers.FileManager");
Check(Path.GetFileName((string)Property(files, "PositionPath")!) == "position.json", "Manual export path changed.");
Check(Path.GetFileName((string)Property(files, "PalmPositionPath")!) == "palm-position.json", "Palm export path changed.");
Check((string)Call(groups, "Group", byName["Holdable Hand"])! == "Holdables", "Holdable settings are in the wrong group.");
Check((string)Call(groups, "Group", byName["Menu Font"])! == "Themes & Fonts", "Fonts are in the wrong group.");
Console.WriteLine("Settings groups: " + string.Join(", ", groupPaths.Select(path => Call(groups, "Name", path))));
foreach (int limit in new[] { 3, 5, 7, 8 })
{
    Call(categories, "SetPageLimit", limit);
    Call(categories, "Open", "Settings", 0);
    Check((bool)Property(categories, "IsSettingsRoot")!, "Settings root did not open.");
    int pages = (int)Property(categories, "TotalPages")!;
    var reached = new List<string>();
    for (int page = 0; page < pages; page++)
    {
        Call(categories, "Open", "Settings", page);
        reached.AddRange(Items(Call(categories, "GetVisibleCategories")).Cast<string>());
    }
    Check(reached.SequenceEqual(groupPaths), "Settings pagination hid or repeated a group.");
    foreach (string path in groupPaths)
    {
        int parentPage = Array.IndexOf(groupPaths, path) / Math.Max(1, limit - (Property(groups, "Position") != null ? 1 : 0));
        Call(categories, "Open", "Settings", parentPage);
        Check(Items(Call(categories, "GetVisibleCategories")).Contains(path), "A settings group is missing from its parent page.");
        Call(categories, "Open", path, 0);
        Check((bool)Property(categories, "IsSettingsGroup")!, "Settings subgroup did not open: " + path);
        Check((string)Property(categories, "CategoryLabel")! == (string)Call(groups, "Name", path)!, "Settings path leaked into its heading.");
        Call(categories, "OpenSettings");
        Check((bool)Property(categories, "IsSettingsRoot")! && (int)Property(categories, "PageNumber")! == parentPage, "Back to Settings lost the parent page.");
    }
}

// Use the same refresh handler as Main.Awake, without creating Unity objects.
var refresh = main.GetMethod("RefreshLanguage", AllStatic)!.CreateDelegate<Action>();
language.GetEvent("Changed")!.AddEventHandler(null, refresh);
var languageButton = byName["Menu Language"]!;
string T(string value) => (string)Call(language, "T", value)!;
string UI(string value) => (string)Call(language, "UI", value)!;
string[] codes = { "en", "es", "fr", "de", "pt", "it" };
foreach (int index in new[] { 1, 2, 3, 4, 5, 0, 5, 4, 3, 2, 1, 0 })
{
    Check((bool)Call(buttons, "SetOption", languageButton, index)!, "Language selection failed.");
    Check((string)Property(language, "Language")! == codes[index], "Wrong language after selection.");
    Check((bool)main.GetField("NeedsRefresh", AllStatic)!.GetValue(null)!, "Menu was not invalidated after a language change.");
    main.GetField("NeedsRefresh", AllStatic)!.SetValue(null, false);
    Check(index == 0 ? T("Settings") == "Settings" : T("Settings") != "Settings", "Menu text did not switch.");
    Check(UI("Selected: Home") == T("Selected") + ": Home", "A selected filename was translated.");
    Check(UI("[Playing] My Song.mp3") == "[" + T("Playing") + "] My Song.mp3", "Dynamic playback text did not translate.");
    Check(UI("") == "", "Empty labels changed.");
    var boards = byName["Auto Translate Boards"]!;
    dataType.GetField("Enabled")!.SetValue(boards, false);
    Check((string)Call(language, "Board", "Home\nSettings")! == "Home\nSettings", "Disabled board translation changed text.");
    dataType.GetField("Enabled")!.SetValue(boards, true);
    Check((string)Call(language, "Board", "Home\nSettings")! == T("Home") + "\n" + T("Settings"), "Board text did not follow the language.");
    Call(search, "Close");
    Call(search, "Toggle");
    foreach (char value in T("Menu Language")) Call(search, "Key", value.ToString());
    Check(Items(Property(search, "Results")).Contains(languageButton), "Translated search cannot find the language option.");
    Call(search, "Close");
    Console.WriteLine("Language passed: " + codes[index]);
}
language.GetEvent("Changed")!.RemoveEventHandler(null, refresh);
foreach (string code in codes.Skip(1))
{
    using var stream = assembly.GetManifestResourceStream("Zenith.Languages." + code + ".json");
    Check(stream != null, "Missing embedded language: " + code);
    var dictionary = JsonSerializer.Deserialize<Dictionary<string, string>>(stream!)!;
    foreach (var button in registry.Cast<object>()) Check(dictionary.ContainsKey(Name(button)), code + " missing label: " + Name(button));
    foreach (string path in groupPaths) Check(dictionary.ContainsKey((string)Call(groups, "Name", path)!), code + " missing settings group: " + path);
}

preferences.GetProperty("LanguageSaved", AllStatic)!.SetValue(null, true);
Check((bool)Call(preferences, "PreferLocalOption", "Menu Language", true)!, "An older menu snapshot can replace a newer language choice.");
Check(!(bool)Call(preferences, "PreferLocalOption", "Menu Language", false)!, "A newer menu snapshot cannot restore its language.");
Check(!(bool)Call(preferences, "PreferLocalOption", "PC Rig Mode", true)!, "Language priority changed another mod's saved option.");
preferences.GetProperty("LanguageSaved", AllStatic)!.SetValue(null, false);
Check(!(bool)Call(preferences, "PreferLocalOption", "Menu Language", true)!, "Missing/invalid preferences suppress the saved language.");
preferences.GetProperty("PlacementSaved", AllStatic)!.SetValue(null, true);
Check((bool)Call(preferences, "PreferLocalOption", "Menu Hand", true)!, "Placement priority regressed.");
Check((bool)Call(preferences, "PreferLocalOption", "Menu Alignment", true)!, "New palm selection can be overwritten by stale settings.");
Check((string)Call(preferences, "CurrentValue", "Menu Position", "Align to Palm")! == "Pos Alignment", "Existing manual placements should follow the manual editor.");

string[] imported = { "Cosmetic Inspector", "Player Audio Panel", "Outline ESP", "Voice Radar", "Nearby Player Alert", "FOV Cone Viewer", "Voice Level Bars", "Evolving Cosmetic", "Max Quest Score", "Hug Gun", "Follow Player Gun", "Orbit Player Gun", "Copy Movement Gun", "Ghost Animations", "Ghost Monke", "Invis Monke", "Look At Gun", "PC Rig", "Rig Tweaks", "Rig Tweaks V2", "Shadow Clone Gun", "Rig Gun", "Fixed LongArms", "Fake Lag", "Jumpscare Gun", "PC Rig Mode" };
foreach (string name in imported) Check(byName.Contains(name), "Missing imported control: " + name);
var pointers = ((string[])Type("Libraries.PortTools").GetField("PointerButtons", AllStatic)!.GetValue(null)!);
foreach (string name in imported.Where(name => name.EndsWith(" Gun") || name == "Cosmetic Inspector")) Check(pointers.Contains(name), "Missing pointer exclusion: " + name);
Check(!Directory.Exists(temporaryGame), "Regression checks changed user settings.");
Console.WriteLine($"PASS: {checks} checks; {registry.Count} controls, {settings.Length} settings in {groupPaths.Length} groups, six languages, {imported.Length} imported controls. No Unity gameplay or rendering was exercised.");
