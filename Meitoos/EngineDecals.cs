using System.Collections;
using System.Reflection;
using Meitou.Data.Characters;

namespace Meitoos;

/// <summary>
/// The engine's look decals (engine docs/modding.md "Look extras": <c>LookExtras.Decals</c>, <c>LookDecal</c>), found by reflection: they are
/// newer than the floor, so the mod builds and loads on any Meitou from it, and draws tattoos once the game has them.
/// </summary>
public static class EngineDecals
{
    /// <summary>
    /// The engine's <c>LookDecal</c> record, or null on a Meitou without it.
    /// </summary>
    static readonly Type? DecalType = typeof(LookExtras).Assembly.GetType("Meitou.Data.Characters.LookDecal");

    /// <summary>
    /// The engine's <c>LookDecalBlend</c> enum, or null.
    /// </summary>
    static readonly Type? BlendType = typeof(LookExtras).Assembly.GetType("Meitou.Data.Characters.LookDecalBlend");

    /// <summary>
    /// <c>LookExtras.Decals</c>, or null.
    /// </summary>
    static readonly PropertyInfo? DecalsProperty = typeof(LookExtras).GetProperty("Decals");

    /// <summary>
    /// Whether this game draws look decals.
    /// </summary>
    public static bool Available => DecalType is not null && BlendType is not null && DecalsProperty is not null && Constructor is not null;

    /// <summary>
    /// The most decals one look takes (<c>ModLooks.MaxDecals</c>), 4 if the game names none.
    /// </summary>
    public static int Max =>
        typeof(ModLooks).GetField("MaxDecals", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) is int max ? max : 4;

    /// <summary>
    /// <c>LookDecal(LookArea, string)</c>.
    /// </summary>
    static ConstructorInfo? Constructor => DecalType?.GetConstructor([typeof(LookArea), typeof(string)]);

    /// <summary>
    /// Look extras laying the tattoos on, each with its texture path; null when there are none or the game has no decals.
    /// </summary>
    public static LookExtras? Extras(IReadOnlyList<(TattooAsset Tattoo, string Texture)> tattoos)
    {
        if (tattoos.Count == 0 || !Available) return null;

        var list = (IList)Array.CreateInstance(DecalType!, tattoos.Count);
        for (int i = 0; i < tattoos.Count; i++) list[i] = Decal(tattoos[i].Tattoo, tattoos[i].Texture);

        var extras = new LookExtras();
        DecalsProperty!.SetValue(extras, list);
        return extras;
    }

    /// <summary>
    /// One engine decal for a tattoo.
    /// </summary>
    static object Decal(TattooAsset tattoo, string texture)
    {
        var area = tattoo.Area == TattooArea.Head ? LookArea.Head : LookArea.Body;
        object decal = Constructor!.Invoke([area, texture]);
        DecalType!.GetProperty("Strength")!.SetValue(decal, tattoo.Strength);
        DecalType.GetProperty("Blend")!.SetValue(decal, Enum.Parse(BlendType!, tattoo.Blend.ToString()));
        return decal;
    }
}
