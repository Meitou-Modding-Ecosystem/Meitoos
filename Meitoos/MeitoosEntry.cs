using GutenStructure.Localisation;
using GutenStructure.WhatsNew;
using Meitou.Modding;

namespace Meitoos;

/// <summary>
/// The mod's entry, named by "entry" in meitou.json: reads the tattoo files in the mod's <c>items/tattoos</c> and <c>tattoos</c> folders and the player's tattoo folder and adds the character editor's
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
        var settings = new MeitoosSettings();
        WhatsNewWindow.Add(context, context.AddSettings(settings));
        Register(context, Load(context, settings));
    }

    /// <summary>
    /// The tattoos in the mod's folders and the player's tattoo folder; each file that can't be used is logged. The default player's folder is made
    /// when it is missing, so the player finds it.
    /// </summary>
    static Tattoos Load(ModContext context, MeitoosSettings settings)
    {
        var problems = new List<string>();
        var found = new List<(TattooAsset, string)>();
        MakeDefaultFolder(context, settings);

        foreach (string folder in Tattoos.Folders(context.Folder, settings.TattooFolder, problems))
            found.AddRange(TattooAsset.Load(folder, problems).Select(t => (t, Tattoos.TexturePath(folder, t.Image))));

        foreach (string problem in problems) context.LogError($"tattoo skipped: {problem}");
        context.Log($"{found.Count} tattoos, the player's from {settings.TattooFolder}" +
                    (EngineDecals.Available ? "" : " (this Meitou has no look decals: none drawn)"));
        return new Tattoos(found);
    }

    /// <summary>
    /// Makes the default tattoo folder when the setting names it and it is missing; a folder the player chose is left to them.
    /// </summary>
    static void MakeDefaultFolder(ModContext context, MeitoosSettings settings)
    {
        if (settings.TattooFolder != MeitoosSettings.DefaultTattooFolder || Directory.Exists(settings.TattooFolder)) return;

        try
        {
            Directory.CreateDirectory(settings.TattooFolder);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            context.LogError($"could not make the tattoo folder {settings.TattooFolder}: {e.Message}");
        }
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
