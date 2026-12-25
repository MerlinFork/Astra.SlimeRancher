# Astra for Slime Rancher

A game integration that makes **Astra** better in Slime Rancher. It runs on the Astra Unity foundation
([astra-bepinex](https://github.com/mihailinl/astra-bepinex)), which already draws her inside the
game, lit by its sun and hidden by its walls. This plugin adds what is specific to Slime Rancher.

Only you see her. Single-player and co-op games without anti-cheat only.

## Install with Astra

Paste this repository's address into Astra's **Games** tab:

```
https://github.com/MerlinFork/Astra.SlimeRancher
```

Astra fetches the latest release's `astra-gi.zip`, installs it into a profile of its own and starts
Slime Rancher with it when you press Play.

## Parameters it sends

Her animation set reads these raw facts (pack authors: this is what you can react to):

| parameter | type | meaning |
|---|---|---|
| `speed`, `airborne` | float, bool | measured by the Astra foundation in every game |
| `first_person` | bool | the player is in first-person view (`vp_FPController.m_IsFirstPerson`) |
| `gadget_mode` | bool | the player is holding a gadget (`PlayerState.InGadgetMode`) |

## Build

```bash
bash tools/fetch.sh       # once: the pinned Astra SDK into nuget-local/, the foundation into foundation/
dotnet build -c Release   # → bin/Release/netstandard2.0/Astra.SlimeRancher.dll and astra-item.json
bash tools/make-astra-gi.sh   # → astra-gi.zip, what a release carries
```

`GameDir` stays empty: the game's own types are reached by name through `Astra.Sdk.GameType`, so
this builds from public packages alone, in CI too. Commit `packages.lock.json`: CI restores exactly
those packages.

## Release

1. Bump the version in three places: `<Version>` in `Astra.SlimeRancher.csproj`, `[integration].version`
   in `astra-gi.toml`, `version` in `astra-item.toml`.
2. Commit, then tag and push: `git tag v0.1.0 && git push origin v0.1.0`.
   `.github/workflows/release.yml` builds `astra-gi.zip`, attests it and attaches it to the tag's
   release.

A tag is final: Astra records each tag's zip by its digest. To fix anything, publish a new tag.

The attestation is GitHub's signed statement that this repository's `release.yml` made this exact
zip from the tagged commit. Astra's Workshop takes a release only with one, signed by that file: do
not rename or move the workflow, and keep its attestation step and its permissions. A zip attached
by hand (`gh release create … astra-gi.zip`) has none and is refused.

Astra's Workshop checks every release's `astra-gi.toml`. Keep its `[integration.loader]` table (it
names `winhttp.dll`, the one file placed beside the game's program that the game loads by itself)
and its `[integration.capabilities]` table (it says this integration receives the avatar bridge's
token), and keep the `id` under a prefix of your own: `astra.` and `minice.` are reserved for
Astra's own integrations. A release without the two tables, or with a reserved id, is refused.

A newer foundation for your players: `tools/fetch.sh` says how to move to it.

## Rules of the road

- Send raw facts (`climbing = true`), never animation names for movement: her animation set decides
  what a fact looks like, and a pack author can change it without touching code.
- Never touch rendering, the socket or the frame ring. The foundation owns them; if you need
  something from them, open an issue on the foundation.
- Never put the game's files, or code decompiled from it, in this repository or its zip.
- Single-player and co-op games without anti-cheat only.

The full guide: [Write a game integration](https://github.com/mihailinl/astra-bepinex/blob/main/docs/WRITE-AN-INTEGRATION.md).
