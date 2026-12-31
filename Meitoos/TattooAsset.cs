using System.Text.Json;

namespace Meitoos;

/// <summary>
/// Where on a person a tattoo lies: over the body texture's layout or the head's.
/// </summary>
public enum TattooArea
{
    /// <summary>
    /// Over the body texture.
    /// </summary>
    Body,

    /// <summary>
    /// Over the head texture.
    /// </summary>
    Head
}

/// <summary>
/// How a tattoo's ink is laid on the skin, as the engine's look decals lay it.
/// </summary>
public enum TattooBlend
{
    /// <summary>
    /// The skin times the ink: the skin's detail and tone show through it.
    /// </summary>
    Multiply,

    /// <summary>
    /// The ink laid over the skin as it is: for marks lighter than the skin.
    /// </summary>
    Over
}

/// <summary>
/// One tattoo: an ink image over a body's texture layout and how it is laid on, as Blendshi's Export for Meitoos writes it (docs/meitoos.md
/// "Tattoo files"): <c>&lt;name&gt;.png</c> and <c>&lt;name&gt;.json</c> side by side in a <c>tattoos</c> folder.
/// </summary>
/// <param name="Id">The tattoo's id: its .json's file name without the extension, unique within the folder.</param>
/// <param name="Caption">The name the character editor shows.</param>
/// <param name="Image">The image's file name, beside the .json.</param>
/// <param name="Area">Body or head.</param>
/// <param name="Female">Whether it is drawn on women's layout (men's otherwise).</param>
/// <param name="Blend">How the ink is laid on.</param>
/// <param name="Strength">How much of the ink, 0 to 1.</param>
/// <param name="Races">The RACE string ids or names it is drawn for (their bodies share its layout); empty for the game's human bodies.</param>
public sealed record TattooAsset(string Id, string Caption, string Image, TattooArea Area, bool Female, TattooBlend Blend, float Strength,
    IReadOnlyList<string> Races)
{
    /// <summary>
    /// The tattoo in a .json's text, or null with <paramref name="problem"/> saying why it can't be used.
    /// </summary>
    public static TattooAsset? Parse(string id, string json, out string? problem)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return Read(id, doc.RootElement, out problem);
        }
        catch (JsonException e)
        {
            problem = $"not JSON: {e.Message}";
            return null;
        }
    }

    /// <summary>
    /// Every tattoo in <paramref name="folder"/> (its .json files), with a line for each file that can't be used; none when the folder is missing.
    /// </summary>
    public static List<TattooAsset> Load(string folder, List<string> problems)
    {
        var found = new List<TattooAsset>();
        if (!Directory.Exists(folder)) return found;

        foreach (var file in Directory.GetFiles(folder, "*.json").OrderBy(f => f, StringComparer.Ordinal))
        {
            string id = Path.GetFileNameWithoutExtension(file);
            var asset = Parse(id, File.ReadAllText(file), out var problem);
            if (asset is not null && !File.Exists(Path.Combine(folder, asset.Image)))
            {
                problem = $"no image {asset.Image}";
                asset = null;
            }

            if (asset is null) problems.Add($"{Path.GetFileName(file)}: {problem}");
            else found.Add(asset);
        }

        return found;
    }

    /// <summary>
    /// The tattoo in a parsed .json, or null with the reason.
    /// </summary>
    static TattooAsset? Read(string id, JsonElement root, out string? problem)
    {
        problem = null;
        if (root.ValueKind != JsonValueKind.Object) return Fail("not an object", out problem);

        string image = Text(root, "image") ?? id + ".png";
        if (image.IndexOfAny(['/', '\\']) >= 0 || !image.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            return Fail($"image must be a .png beside the .json, not {image}", out problem);

        if (Choice<TattooArea>(root, "area", TattooArea.Body) is not { } area) return Fail("area must be body or head", out problem);
        if (Sex(root) is not { } female) return Fail("sex must be male or female", out problem);
        if (Choice<TattooBlend>(root, "blend", TattooBlend.Multiply) is not { } blend) return Fail("blend must be multiply or over", out problem);

        float strength = root.TryGetProperty("strength", out var s) && s.ValueKind == JsonValueKind.Number ? s.GetSingle() : 1;
        if (!float.IsFinite(strength) || strength is < 0 or > 1) return Fail("strength must be from 0 to 1", out problem);

        string caption = Text(root, "caption") ?? (Text(root, "name") ?? id).Replace('_', ' ');
        return new TattooAsset(id, caption, image, area, female, blend, strength, RaceNames(root));
    }

    /// <summary>
    /// A string property, null when missing or blank.
    /// </summary>
    static string? Text(JsonElement root, string key) =>
        root.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String && v.GetString() is { Length: > 0 } s ? s.Trim() : null;

    /// <summary>
    /// An enum property by its name in any case, <paramref name="fallback"/> when missing, null when it names none.
    /// </summary>
    static T? Choice<T>(JsonElement root, string key, T fallback) where T : struct, Enum
    {
        if (Text(root, key) is not { } text) return root.TryGetProperty(key, out _) ? null : fallback;
        return Enum.TryParse<T>(text, true, out var value) && Enum.IsDefined(value) && !char.IsDigit(text[0]) ? value : null;
    }

    /// <summary>
    /// Whether "sex" says female; men's when missing, null when it says neither.
    /// </summary>
    static bool? Sex(JsonElement root) => Text(root, "sex")?.ToLowerInvariant() switch
    {
        null => root.TryGetProperty("sex", out _) ? null : false,
        "male" => false,
        "female" => true,
        _ => null
    };

    /// <summary>
    /// The "races" list's strings.
    /// </summary>
    static List<string> RaceNames(JsonElement root) =>
        root.TryGetProperty("races", out var v) && v.ValueKind == JsonValueKind.Array
            ? [.. v.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString()!.Trim()).Where(s => s.Length > 0)]
            : [];

    /// <summary>
    /// Null with the problem set.
    /// </summary>
    static TattooAsset? Fail(string why, out string? problem)
    {
        problem = why;
        return null;
    }
}
