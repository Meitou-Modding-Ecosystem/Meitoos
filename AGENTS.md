# Agent instructions

A [MeitouClient](https://github.com/Meitou-Modding-Ecosystem/MeitouClient) code mod repo in the Meitou-Modding-Ecosystem org. GPL-3.0-or-later.
`CLAUDE.md` is canonical; keep `AGENTS.md` identical. Everything above `## This repo

- Meitoos (`Meitoos/`, mod id `meitoos`, slug `meitoos`; docs `docs/meitoos.md`): tattoos picked on the character editor's Body tab. Pure
  code, no records. No frameworks: `engine` follows the newest upstream tag (`engine-update.yml`).
- Tattoos are drawn by the engine's look decals (`LookExtras.Decals`, `LookDecal`: MeitouClientSandbox PR 358, upstream VlcekM #4747, not yet
  released), found by reflection in `Meitoos/EngineDecals.cs`, so the mod builds and loads from its 0.56.0 floor; without them the Body tab
  says Meitou can't draw tattoos yet.
- Tattoo files are Blendshi's Export for Meitoos (`blendshi/tattoo.py`): `<name>.png` + `<name>.json`. A change to the format changes both.
  Tattoo art is our own: never ship another mod's textures (the Workshop's Body Variants has no licence).
