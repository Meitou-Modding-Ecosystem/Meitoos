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

1. In Blender, with Blendshi: lay the image on the game's man or woman (Build the rig's Body), slide it into place and click **Export for
   Meitoos**.
2. Copy the `.png` and the `.json` into the `tattoos` folder in Meitoos' mod folder (make it if there is none). A tattoo there with the same
   file name as a shipped one takes its place.
3. Start the game: the tattoo is offered on the Body tab.

Meitoos' own tattoos are in its `items/tattoos` folder, which each release replaces. The `tattoos` folder is yours, but a Workshop update may
clear the mod's folder: keep a copy of your tattoos.
