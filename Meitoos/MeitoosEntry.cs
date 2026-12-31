using GutenStructure.Localisation;
using GutenStructure.WhatsNew;
using Meitou.Modding;

namespace Meitoos;

/// <summary>
/// The mod's entry, named by "entry" in meitou.json: reads the tattoo files in the mod's <c>items/tattoos</c> and <c>tattoos</c> folders and adds the character editor's
/// tattoo picks and the look extras that draw them (docs/meitoos.md).
/// </summary>
public sealed class MeitoosEntry : IMod
{
    /// <summary>
    /// The mod's manifest id.
    /// </summary>
    public const string Id = "meitoos";

    /// <summary>
    /// Gives the engine the mod's translations, registers the settings with the What's new window, then the tattoos.
    /// </summary>
    public void Initialize(ModContext context)
    {
        ModText.Register(context);
        WhatsNewWindow.Add(context, context.AddSettings(new MeitoosSettings()));
        Register(context, Load(context));
    }

    /// <summary>
    /// The tattoos in the mod's folder; each file that can't be used is logged.
    /// </summary>
    static Tattoos Load(ModContext context)
    {
        string name = Path.GetFileName(Path.TrimEndingDirectorySeparator(context.Folder));
        var problems = new List<string>();
        var found = new List<(TattooAsset, string)>();

        foreach (string folder in new[] { Tattoos.ShippedFolder, Tattoos.OwnFolder })
        {
            string path = Path.Combine([context.Folder, .. folder.Split('\\')]);
            found.AddRange(TattooAsset.Load(path, problems).Select(t => (t, Tattoos.TexturePath(name, folder, t.Image))));
        }

        foreach (string problem in problems) context.LogError($"tattoo skipped: {problem}");
        context.Log($"{found.Count} tattoos" + (EngineDecals.Available ? "" : " (this Meitou has no look decals: none drawn)"));
        return new Tattoos(found);
    }

    /// <summary>
    /// The editor rows and the look extras.
    /// </summary>
    static void Register(ModContext context, Tattoos tattoos)
    {
        string mod = context.Id;
        bool drawn = EngineDecals.Available;
        int slots = EngineDecals.Max;

        context.AddEditorRows(c => tattoos.Rows(c.Race, c.Female, drawn, slots));
        if (drawn) context.AddLookExtras(c => EngineDecals.Extras(tattoos.Picked(c.Look, mod, c.Race, c.Female, slots)));
    }
}
