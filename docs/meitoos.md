# Meitoos

Tattoos on people. The character editor's **Body** tab gets a **Tattoos** header and four picks, *Tattoo 1* to *Tattoo 4*, each *None* or
one of the tattoos that fit the body shown. The picks are kept on the character's look, so they stay through a save and show wherever the
character is drawn. Generated characters get none.

The tattoos are drawn by the engine's look decals: an ink image laid over the body texture, under worn clothing. A Meitou without them
loads the mod and shows *This version of Meitou can't draw tattoos* on the Body tab. Look decals are in the engine fork (MeitouClientSandbox PR
358) and proposed upstream (VlcekM #4747); they reach players with the Meitou release that has them.

## Tattoo files

Each tattoo is two files side by side, as [Blendshi](https://github.com/Meitou-Modding-Ecosystem/Blendshi)'s **Export for Meitoos** writes them
(its guide, "Tattoos"):

- `<name>.png`: the ink alone over the body texture's layout, clear elsewhere. Any size: it covers the whole texture.
- `<name>.json`:

| Key | Values | Missing |
| --- | --- | --- |
| `image` | the .png's file name, beside the .json | `<name>.png` |
| `area` | `body` or `head` (over the head texture) | `body` |
| `sex` | `male` or `female`: whose texture layout it is drawn on | `male` |
| `blend` | `multiply` (the skin times the ink: its tone and detail show through) or `over` (the colour laid on, for marks lighter than the skin) | `multiply` |
| `strength` | 0 to 1, how much of the ink | 1 |
| `caption` | the name the editor shows | `name` with `_` as spaces, else the file name |
| `races` | RACE string ids or names whose bodies share the tattoo's layout | the game's human bodies |

Without `races` a tattoo is offered on bodies with the game's human layout: a race whose mesh is the game's `human_male` or `human_female`
(Greenlanders, Scorchlanders and the other human races). With `races` it is offered on those races alone. Men's and women's layouts differ, so
a tattoo for both is two tattoos. A file the mod can't use is skipped and named in the game's log (`tattoo skipped: <file>: <why>`).

## Adding yours

1. In Blender, with [Blendshi](https://github.com/Meitou-Modding-Ecosystem/Blendshi): lay the image on the game's man or woman (Build the
   rig's Body), slide it into place and click **Export for Meitoos**.
2. Copy the `.png` and the `.json` into your tattoo folder: `Meitoos tattoos` in your Documents folder (on Windows
   `C:\Users\<you>\Documents\Meitoos tattoos`). The mod makes it the first time the game starts with Meitoos.
3. Start the game: the tattoo is offered on the Body tab.

To use another folder, set **Your tattoo folder** under Meitoos on the Settings screen's Mods page to its full path, then restart the game.
The game reads the tattoo folders as it starts: a tattoo added while it runs shows after a restart.

Tattoos are read from three folders, in order; a tattoo with the same file name as one before it takes its place:

| Folder | What it is |
| --- | --- |
| `items/tattoos` in the mod's folder | Meitoos' own tattoos. Each release replaces it. |
| `tattoos` in the mod's folder | The older place for your own; still read. A Workshop update may clear the mod's folder, so move them to your tattoo folder. |
| Your tattoo folder | Yours. Updates never touch it. |
