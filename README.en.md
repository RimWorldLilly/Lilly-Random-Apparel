# Lilly Random Apparel

A random apparel appearance mod for RimWorld 1.7.

## Features

- Borrows only worn texture paths from source apparel Defs. Source stats, materials, and crafting settings are not copied.
- Stores the selected source DefName on each generated random apparel item. The appearance does not reroll during rendering or after loading a save.
- Stores the source pool in this mod's own ModSettings.
- Provides mod-grouped apparel filtering, search, apparel icon and texture tiles, and add/remove all visible actions.
- The body-type dropdown and north/east/south/west direction buttons share one row at the top of the UI. Changing either option refreshes the entire apparel tile list.
- Uses Thin textures as a fallback when the selected body type has no dedicated texture. Falls back to the Def icon when no directional worn texture is available.

## UI integration

The random texture pool manager is added as a tab to the **Apparel Preset Manager** from Lilly-Clothes. It uses Lilly Framework's Custom Settings Tab API and does not modify the Framework itself.

The mod requires Lilly-Clothes and Lilly Framework. The random apparel Def inherits Lilly-Clothes' apparel base so the original dedicated tailoring bench, recipe users, layers, storage categories, and body coverage remain unchanged.

## Existing data compatibility

The existing DefName LillyClothes_RandomTextureApparel is retained to preserve saved item identity. The component Scribe keys lillyRandomTextureSourceDefName and lillyRandomTexturePath are also retained. On first launch, the new mod reads the legacy random pool list from Lilly-Clothes ModSettings and migrates it into this mod's own ModSettings.

If the mod is disabled or removed from a save containing random apparel items, the game cannot resolve their Def. Keep this mod enabled to continue using existing random apparel items.

## Development

- RimWorld 1.7 only.
- .NET SDK 10.
- Build with the root Build.bat or .github/workflows/build.yml.
- References Assembly-CSharp.dll, UnityStubs.dll, Harmony 3.0, and Lilly Framework.
- See AI_WORK_GUIDE.md for implementation and usage constraints.

## License

GPL-3.0-only. The original texture asset was moved from Lilly-Clothes.
