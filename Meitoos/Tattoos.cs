using GutenStructure.Localisation;
using Meitou.Data;
using Meitou.Data.Characters;
using Meitou.Data.Fcs;

namespace Meitoos;

/// <summary>
/// The tattoos the mod offers (shipped in <c>items/tattoos</c>, the player's own in <c>tattoos</c>) and the character editor's rows that pick them: a header and up to four picks on the
/// BODY tab, each kept on the look record under the mod's id (engine docs/modding.md "Character editor rows"), and the look extras that lay the
/// picked ones on (<see cref="EngineDecals"/>).
/// </summary>
public sealed class Tattoos
{
    /// <summary>
    /// The folder of the tattoos the mod ships, in its folder: inside <c>items</c>, which the release packs.
    /// </summary>
    public const string ShippedFolder = @"items\tattoos";

    /// <summary>
    /// The folder of the player's own tattoos, in the mod's folder: the release never writes there. A tattoo here takes the place of a shipped one
    /// with its id.
    /// </summary>
    public const string OwnFolder = "tattoos";

    /// <summary>
    /// The pick that lays nothing. Not empty: the engine drops a pick row whose choice has an empty id, and with it every tattoo row. A tattoo
    /// file of this name is not offered.
    /// </summary>
    public const string None = "none";

    /// <summary>
    /// The tattoos by id, each with the path the game reads its image by.
    /// </summary>
    readonly Dictionary<string, (TattooAsset Tattoo, string Texture)> _byId = new(StringComparer.Ordinal);

    /// <summary>
    /// The tattoos, each with the path the game reads its image by (<see cref="TexturePath"/>); a later one with an id takes an earlier one's place.
    /// </summary>
    public Tattoos(IEnumerable<(TattooAsset Tattoo, string Texture)> tattoos)
    {
        foreach (var t in tattoos) _byId[t.Tattoo.Id] = t;
    }

    /// <summary>
    /// The folders tattoos are read from, in order, so a later one's tattoo takes the place of an earlier one's with its id: the mod's shipped
    /// <see cref="ShippedFolder"/>, its <see cref="OwnFolder"/>, then the player's own folder from the settings (left out when empty or the same
    /// folder). A player's folder that isn't a full path (with its drive, or from the root) is left out and named in <paramref name="problems"/>.
    /// </summary>
    public static IReadOnlyList<string> Folders(string modFolder, string playerFolder, ICollection<string> problems)
    {
        var folders = new List<string>
        {
            Path.GetFullPath(Path.Combine([modFolder, .. ShippedFolder.Split('\\')])),
            Path.GetFullPath(Path.Combine(modFolder, OwnFolder)),
        };
        string player = playerFolder.Trim().Trim('"');
        if (player.Length == 0) return folders;

        if (!Path.IsPathFullyQualified(player))
        {
            problems.Add($"tattoo folder \"{player}\" is not a full path (such as C:\\Users\\me\\Documents\\Meitoos tattoos)");
            return folders;
        }

        player = Path.GetFullPath(player);
        if (!folders.Contains(player, PathComparer)) folders.Add(player);
        return folders;
    }

    /// <summary>
    /// Compares folders as the file system does: without case on Windows and macOS.
    /// </summary>
    static StringComparer PathComparer => OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;

    /// <summary>
    /// The path the game reads an image by: its full path, which the engine's asset search takes as it is, wherever the folder is (the mod's
    /// own, a Workshop copy of it, or the player's folder).
    /// </summary>
    public static string TexturePath(string folder, string image) => Path.GetFullPath(Path.Combine(folder, image));

    /// <summary>
    /// How many tattoos there are.
    /// </summary>
    public int Count => _byId.Count;

    /// <summary>
    /// The look record key of pick <paramref name="slot"/> (1 on).
    /// </summary>
    public static string Key(int slot) => $"tattoo{slot}";

    /// <summary>
    /// Whether the race's body of a sex has the game's human texture layout: its mesh is the game's <c>human_male</c> or <c>human_female</c>.
    /// </summary>
    public static bool HumanLayout(GameRecord race, bool female)
    {
        string mesh = Path.GetFileNameWithoutExtension(race.GetPath(female ? "female mesh" : "male mesh").Replace('\\', '/'));
        return string.Equals(mesh, female ? "human_female" : "human_male", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The tattoos offered for a race and sex, by caption: those drawn on that sex's layout, and on a body with the game's human layout unless the
    /// tattoo names its races (by string id or name), then on those alone. A tattoo whose id is <see cref="None"/>'s is never offered.
    /// </summary>
    public IReadOnlyList<TattooAsset> For(GameRecord race, bool female)
    {
        bool human = HumanLayout(race, female);
        return [.. _byId.Values
            .Select(t => t.Tattoo)
            .Where(t => !string.Equals(t.Id, None, StringComparison.OrdinalIgnoreCase))
            .Where(t => t.Female == female && (t.Races.Count == 0 ? human : t.Races.Any(r => Names(race, r))))
            .OrderBy(t => t.Caption, StringComparer.CurrentCultureIgnoreCase)];
    }

    /// <summary>
    /// The editor's rows for a race and sex: the header, then one pick a slot with None and every tattoo offered; a line instead when the game
    /// can't draw tattoos or none is offered.
    /// </summary>
    public IEnumerable<LookRow> Rows(GameRecord race, bool female, bool drawn, int slots)
    {
        yield return LookRow.Header(EditorTab.Body, ModText.Get("Tattoos"));
        if (!drawn)
        {
            yield return LookRow.Text(EditorTab.Body, ModText.Get("This version of Meitou can't draw tattoos. Meitoos needs a newer one."));
            yield break;
        }

        var offered = For(race, female);
        if (offered.Count == 0)
        {
            yield return LookRow.Text(EditorTab.Body, ModText.Get("No tattoos fit this body yet."));
            yield break;
        }

        LookChoice[] choices = [new(None, ModText.Get("None")), .. offered.Select(t => new LookChoice(t.Id, t.Caption))];
        for (int slot = 1; slot <= slots; slot++)
            yield return LookRow.Pick(EditorTab.Body, Key(slot), ModText.Format("Tattoo {1}", slot), choices, None);
    }

    /// <summary>
    /// The picked tattoos of a look in slot order, each with its texture path, leaving out None, repeats and tattoos not offered for its race and sex.
    /// </summary>
    public List<(TattooAsset Tattoo, string Texture)> Picked(FcsRecord look, string mod, GameRecord race, bool female, int slots)
    {
        var offered = For(race, female).Select(t => t.Id).ToHashSet(StringComparer.Ordinal);
        var picked = new List<(TattooAsset, string)>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        for (int slot = 1; slot <= slots; slot++)
        {
            string? id = ModLooks.Id(look, mod, Key(slot));
            if (id is null or None || !offered.Contains(id) || !seen.Add(id)) continue;

            picked.Add(_byId[id]);
        }

        return picked;
    }

    /// <summary>
    /// Whether <paramref name="name"/> is the race's string id or its name.
    /// </summary>
    static bool Names(GameRecord race, string name) =>
        string.Equals(race.StringId, name, StringComparison.Ordinal) || string.Equals(race.Name, name, StringComparison.OrdinalIgnoreCase);
}
