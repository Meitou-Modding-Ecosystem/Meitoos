using Meitou.Data;
using Meitou.Data.Characters;
using Meitou.Data.Fcs;

namespace Meitoos.Tests;

/// <summary>
/// The tattoo files as Blendshi's Export for Meitoos writes them, the editor's picks for each race and sex, and the decals laid on.
/// </summary>
public sealed class TattooTests
{
    #region Tattoo files

    /// <summary>
    /// A .json exactly as Blendshi writes it (blendshi/tattoo.py export_meitoos).
    /// </summary>
    const string Blendshi = """
        {
          "name": "koi_sleeve",
          "image": "koi_sleeve.png",
          "area": "body",
          "sex": "female",
          "blend": "over",
          "strength": 0.75,
          "size": [2048, 2048]
        }
        """;

    [Fact]
    public void Reads_what_Blendshi_writes()
    {
        var t = TattooAsset.Parse("koi_sleeve", Blendshi, out var problem);

        Assert.Null(problem);
        Assert.Equal(new TattooAsset("koi_sleeve", "koi sleeve", "koi_sleeve.png", TattooArea.Body, true, TattooBlend.Over, 0.75f, []) with { Races = t!.Races }, t);
        Assert.Empty(t.Races);
    }

    [Fact]
    public void Missing_fields_take_the_defaults_and_caption_and_races_are_read()
    {
        var t = TattooAsset.Parse("rose", """{ "caption": "Desert rose", "races": ["Shek", " 12-kenshiraces ", 3] }""", out _)!;

        Assert.Equal(("Desert rose", "rose.png", TattooArea.Body, false, TattooBlend.Multiply, 1f), (t.Caption, t.Image, t.Area, t.Female, t.Blend, t.Strength));
        Assert.Equal(["Shek", "12-kenshiraces"], t.Races);
    }

    [Theory]
    [InlineData("""{ "area": "arm" }""", "area")]
    [InlineData("""{ "sex": "both" }""", "sex")]
    [InlineData("""{ "blend": "screen" }""", "blend")]
    [InlineData("""{ "blend": "1" }""", "blend")]
    [InlineData("""{ "strength": 1.5 }""", "strength")]
    [InlineData("""{ "strength": -0.1 }""", "strength")]
    [InlineData("""{ "image": "..\\..\\x.png" }""", "image")]
    [InlineData("""{ "image": "rose.dds" }""", "image")]
    [InlineData("""[1, 2]""", "object")]
    [InlineData("""{ nope""", "JSON")]
    public void A_file_it_cannot_use_says_why(string json, string word)
    {
        Assert.Null(TattooAsset.Parse("x", json, out var problem));
        Assert.Contains(word, problem);
    }

    [Fact]
    public void Loads_a_folder_and_names_each_file_it_skips()
    {
        string folder = Directory.CreateTempSubdirectory("meitoos").FullName;
        File.WriteAllText(Path.Combine(folder, "koi_sleeve.json"), Blendshi);
        File.WriteAllBytes(Path.Combine(folder, "koi_sleeve.png"), [0]);
        File.WriteAllText(Path.Combine(folder, "lost.json"), "{}");
        File.WriteAllText(Path.Combine(folder, "bad.json"), """{ "area": "tail" }""");
        var problems = new List<string>();

        var found = TattooAsset.Load(folder, problems);

        Assert.Equal(["koi_sleeve"], found.Select(t => t.Id));
        Assert.Equal(2, problems.Count);
        Assert.Contains(problems, p => p.StartsWith("lost.json") && p.Contains("lost.png"));
        Assert.Contains(problems, p => p.StartsWith("bad.json"));
        Assert.Empty(TattooAsset.Load(Path.Combine(folder, "none"), problems));
    }

    [Fact]
    public void Reads_the_mods_folders_then_the_players_own()
    {
        string mod = Directory.CreateTempSubdirectory("meitoos-mod").FullName;
        string player = Directory.CreateTempSubdirectory("meitoos-player").FullName;
        var problems = new List<string>();

        var folders = Tattoos.Folders(mod, $" \"{player}\" ", problems);

        Assert.Equal([Path.Combine(mod, "items", "tattoos"), Path.Combine(mod, "tattoos"), player], folders);
        Assert.Empty(problems);
        Assert.Equal(2, Tattoos.Folders(mod, "", problems).Count);
        Assert.Equal(2, Tattoos.Folders(mod, Path.Combine(mod, "tattoos"), problems).Count);
        Assert.Empty(problems);
    }

    [Fact]
    public void A_tattoo_folder_that_is_not_a_full_path_is_named_and_left_out()
    {
        var problems = new List<string>();

        var folders = Tattoos.Folders(Path.GetTempPath(), Path.Combine("Documents", "tattoos"), problems);

        Assert.Equal(2, folders.Count);
        Assert.Contains("not a full path", Assert.Single(problems));
    }

    [Fact]
    public void A_tattoo_in_the_players_folder_is_drawn_from_there_by_its_full_path()
    {
        string mod = Directory.CreateTempSubdirectory("meitoos-mod").FullName;
        string player = Directory.CreateTempSubdirectory("meitoos-player").FullName;
        Directory.CreateDirectory(Path.Combine(mod, "items", "tattoos"));
        foreach (string folder in new[] { Path.Combine(mod, "items", "tattoos"), player })
        {
            File.WriteAllText(Path.Combine(folder, "koi_sleeve.json"), Blendshi);
            File.WriteAllBytes(Path.Combine(folder, "koi_sleeve.png"), [0]);
        }
        var problems = new List<string>();

        var tattoos = new Tattoos(Tattoos.Folders(mod, player, problems)
            .SelectMany(f => TattooAsset.Load(f, problems).Select(t => (t, Tattoos.TexturePath(f, t.Image)))));

        Assert.Equal(1, tattoos.Count);
        string texture = Assert.Single(tattoos.Picked(Look(("tattoo1", "koi_sleeve")), MeitoosEntry.Id, Greenlander, true, 4)).Texture;
        Assert.Equal(Path.Combine(player, "koi_sleeve.png"), texture);
        Assert.True(Path.IsPathFullyQualified(texture));
    }

    [Fact]
    public void The_default_tattoo_folder_is_in_the_players_documents()
    {
        var settings = new MeitoosSettings();

        Assert.Equal(MeitoosSettings.DefaultTattooFolder, settings.TattooFolder);
        Assert.Equal("Meitoos tattoos", Path.GetFileName(settings.TattooFolder));
        Assert.True(Path.IsPathFullyQualified(settings.TattooFolder) || Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) == "");
    }

    #endregion

    #region Picks

    /// <summary>
    /// Greenlanders (the game's human bodies), Shek (their own) and a race with the human layout under another mesh name.
    /// </summary>
    static readonly GameDatabase Db = Load(
        Race("17-gamedata.quack", "Greenlander", @"data\character\meshes\human\human_male.mesh", @"data/character/meshes/human/HUMAN_FEMALE.mesh"),
        Race("31-gamedata.quack", "Shek", @"data\character\meshes\shek\shek_male.mesh", @"data\character\meshes\shek\shek_female.mesh"),
        Race("12-kenshiraces", "Leoma", @".\mods\KenshiRacesLeoma\items\races\leoma_m.mesh", @".\mods\KenshiRacesLeoma\items\races\leoma_f.mesh"));

    static GameRecord Greenlander => Db.Find("17-gamedata.quack")!;
    static GameRecord Shek => Db.Find("31-gamedata.quack")!;
    static GameRecord Leoma => Db.Find("12-kenshiraces")!;

    static TattooAsset Tattoo(string id, bool female = false, params string[] races) =>
        new(id, id.Replace('_', ' '), id + ".png", TattooArea.Body, female, TattooBlend.Multiply, 1, races);

    static Tattoos Catalogue(params TattooAsset[] tattoos) =>
        new(tattoos.Select(t => (t, Tattoos.TexturePath(Path.Combine("mods", "Meitoos", "items", "tattoos"), t.Image))));

    [Fact]
    public void Human_bodies_have_the_human_layout_and_others_do_not()
    {
        Assert.True(Tattoos.HumanLayout(Greenlander, false));
        Assert.True(Tattoos.HumanLayout(Greenlander, true));
        Assert.False(Tattoos.HumanLayout(Shek, false));
        Assert.False(Tattoos.HumanLayout(Leoma, true));
    }

    [Fact]
    public void Offers_each_body_only_the_tattoos_drawn_on_its_layout()
    {
        var tattoos = Catalogue(Tattoo("rose"), Tattoo("koi", true), Tattoo("anchor"), Tattoo("mane", false, "Leoma"), Tattoo("horn", false, "31-gamedata.quack"));

        Assert.Equal(["anchor", "rose"], tattoos.For(Greenlander, false).Select(t => t.Id));
        Assert.Equal(["koi"], tattoos.For(Greenlander, true).Select(t => t.Id));
        Assert.Equal(["horn"], tattoos.For(Shek, false).Select(t => t.Id));
        Assert.Equal(["mane"], tattoos.For(Leoma, false).Select(t => t.Id));
        Assert.Empty(tattoos.For(Leoma, true));
    }

    [Fact]
    public void A_players_tattoo_takes_the_place_of_a_shipped_one_with_its_id()
    {
        var shipped = Tattoo("rose"); var own = shipped with { Caption = "My rose" };
        var tattoos = new Tattoos([(shipped, "a"), (own, Tattoos.TexturePath(Path.Combine("mods", "Meitoos", "tattoos"), "rose.png"))]);

        Assert.Equal(1, tattoos.Count);
        Assert.Equal("My rose", tattoos.For(Greenlander, false).Single().Caption);
    }

    [Fact]
    public void Rows_are_a_header_and_a_pick_a_slot_with_none_first()
    {
        var rows = Catalogue(Tattoo("rose"), Tattoo("anchor")).Rows(Greenlander, false, drawn: true, slots: 4).ToList();

        Assert.Equal(LookRowKind.Header, rows[0].Kind);
        Assert.All(rows.Skip(1), r => Assert.Equal((LookRowKind.Pick, EditorTab.Body, Tattoos.None), (r.Kind, r.Tab, r.DefaultId)));
        Assert.Equal(["tattoo1", "tattoo2", "tattoo3", "tattoo4"], rows.Skip(1).Select(r => r.Key));
        Assert.Equal([Tattoos.None, "anchor", "rose"], rows[1].Picks.Select(p => p.Id));
    }

    [Fact]
    public void Every_pick_has_an_id_and_a_caption_as_the_engine_requires()
    {
        var rows = Catalogue(Tattoo("rose"), Tattoo("anchor")).Rows(Greenlander, false, drawn: true, slots: 4).Skip(1).ToList();

        // The engine drops a pick row with an empty id or caption (ModLooks "a choice without an id or caption"), and every tattoo row with it.
        Assert.All(rows, r => Assert.All(r.Picks!, c => Assert.False(string.IsNullOrEmpty(c.Id) || string.IsNullOrEmpty(c.Caption))));
        Assert.All(rows, r => Assert.Equal(r.Picks!.Count, r.Picks.Select(c => c.Id).Distinct().Count()));
    }

    [Fact]
    public void A_tattoo_named_as_none_is_not_offered()
    {
        var tattoos = Catalogue(Tattoo("rose"), Tattoo(Tattoos.None));

        Assert.Equal(["rose"], tattoos.For(Greenlander, false).Select(t => t.Id));
    }

    [Fact]
    public void Without_decals_or_tattoos_the_rows_say_so_and_pick_nothing()
    {
        var tattoos = Catalogue(Tattoo("rose"));

        Assert.Equal([LookRowKind.Header, LookRowKind.Text], tattoos.Rows(Greenlander, false, drawn: false, slots: 4).Select(r => r.Kind));
        Assert.Equal([LookRowKind.Header, LookRowKind.Text], tattoos.Rows(Shek, false, drawn: true, slots: 4).Select(r => r.Kind));
    }

    [Fact]
    public void Picked_keeps_slot_order_and_leaves_out_none_repeats_and_tattoos_not_offered()
    {
        var tattoos = Catalogue(Tattoo("rose"), Tattoo("anchor"), Tattoo("koi", true));
        var look = Look(("tattoo1", "anchor"), ("tattoo2", Tattoos.None), ("tattoo3", "anchor"), ("tattoo4", "koi"), ("tattoo5", "rose"));

        var picked = tattoos.Picked(look, MeitoosEntry.Id, Greenlander, false, 4);

        Assert.Equal(["anchor"], picked.Select(p => p.Tattoo.Id));
        Assert.Equal(Path.GetFullPath(Path.Combine("mods", "Meitoos", "items", "tattoos", "anchor.png")), picked[0].Texture);
        Assert.Equal(["anchor", "rose"], tattoos.Picked(look, MeitoosEntry.Id, Greenlander, false, 5).Select(p => p.Tattoo.Id));
        Assert.Empty(tattoos.Picked(look, MeitoosEntry.Id, Shek, false, 5));
    }

    #endregion

    #region Decals

    [Fact]
    public void Decals_carry_each_tattoo_when_the_game_has_them_and_nothing_otherwise()
    {
        var rose = Tattoo("rose") with { Blend = TattooBlend.Over, Strength = 0.5f, Area = TattooArea.Head };
        var extras = EngineDecals.Extras([(rose, "rose path"), (Tattoo("anchor"), "anchor path")]);

        Assert.Null(EngineDecals.Extras([]));
        if (!EngineDecals.Available)
        {
            Assert.Null(extras);
            return;
        }

        var decals = ((System.Collections.IEnumerable)typeof(LookExtras).GetProperty("Decals")!.GetValue(extras)!).Cast<object>().ToList();
        Assert.Equal(2, decals.Count);
        Assert.Equal(["Head", "rose path", "0.5", "Over"], Fields(decals[0]));
        Assert.Equal(["Body", "anchor path", "1", "Multiply"], Fields(decals[1]));
        Assert.Equal(4, EngineDecals.Max);
    }

    static string[] Fields(object decal) =>
        [.. new[] { "Area", "Texture", "Strength", "Blend" }.Select(p => Convert.ToString(decal.GetType().GetProperty(p)!.GetValue(decal), System.Globalization.CultureInfo.InvariantCulture)!)];

    #endregion

    #region Helpers

    static FcsRecord Race(string id, string name, string maleMesh, string femaleMesh)
    {
        var race = new FcsRecord { StringId = id, RecordType = FcsRecordType.Race, Name = name };
        race.Filenames["male mesh"] = maleMesh;
        race.Filenames["female mesh"] = femaleMesh;
        return race;
    }

    static GameDatabase Load(params FcsRecord[] records)
    {
        string path = Path.Combine(Directory.CreateTempSubdirectory("meitoos").FullName, "test.mod");
        var file = new FcsFile();
        file.Records.AddRange(records);
        FcsWriter.WriteFile(file, path);
        var order = new LoadOrder();
        order.Entries.Add(new LoadOrderEntry("test.mod", path));
        return GameDatabase.Load(order);
    }

    static FcsRecord Look(params (string Key, string Id)[] picks)
    {
        var look = new FcsRecord();
        foreach (var (key, id) in picks) look.Strings[ModLooks.KeyOf(MeitoosEntry.Id, key)] = id;
        return look;
    }

    #endregion
}
