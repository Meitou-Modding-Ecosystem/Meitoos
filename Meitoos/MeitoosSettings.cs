using Meitou.Modding;

namespace Meitoos;

/// <summary>
/// The mod's settings, shown under its row on the Settings screen's Mods page. Add the player's settings here; keep the hidden
/// <see cref="SeenVersion"/> of the What's new window (GutenStructure docs/whats-new.md).
/// </summary>
public sealed class MeitoosSettings
{
    /// <summary>
    /// The player's tattoo folder until they choose another: <c>Meitoos tattoos</c> in their Documents folder.
    /// </summary>
    public static readonly string DefaultTattooFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Meitoos tattoos");

    /// <summary>
    /// The folder the player puts their own tattoo files in (Blendshi's Export for Meitoos .png and .json); read as the game starts, after the
    /// mod's own, so a tattoo here takes the place of one with its file name.
    /// </summary>
    [Setting("Your tattoo folder", Hint = "Put the .png and .json files Blendshi exports here. Restart the game after changing it.")]
    public string TattooFolder { get; set; } = DefaultTattooFolder;

    /// <summary>
    /// The mod version whose What's new window the player closed ("" for none). Never shown in the menu.
    /// </summary>
    [Setting("What's new seen at", VisibleWhen = nameof(HideSeenVersion))]
    public string SeenVersion { get; set; } = "";

    /// <summary>
    /// Always false: hides <see cref="SeenVersion"/> from the settings page.
    /// </summary>
    public bool HideSeenVersion => false;
}
