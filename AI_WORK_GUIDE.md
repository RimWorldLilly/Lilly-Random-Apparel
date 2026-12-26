# AI Work Guide — Lilly Random Apparel

## Scope

- Target RimWorld 1.7 only.
- This repository owns the random apparel ThingDef, source appearance pool, per-item appearance selection, worn graphic patch, and texture-pool UI provider.
- Do not move unrelated apparel stats, crafting presets, color settings, or Lilly-Clothes apparel-management features into this repository.
- Lilly-Clothes is a required dependency because the random apparel ThingDef intentionally inherits LillyClothes_ClothingBase. This preserves the original tailoring bench, recipe settings, body coverage, and apparel layer.
- Do not modify Lilly Framework for this consumer-specific tab. Use its public Custom Settings Tab API.

## Identity and save compatibility

- PackageId: Lilly.RandomApparel.
- The random apparel ThingDef retains the legacy DefName LillyClothes_RandomTextureApparel so existing saved Thing references remain resolvable.
- Keep Scribe keys lillyRandomTextureSourceDefName and lillyRandomTexturePath stable.
- The component stores the chosen source DefName once. Do not reroll from rendering code, graphic requests, or PostLoadInit when a valid source DefName is already stored.
- An unavailable selected source Def must not cause an existing item to reroll silently.
- The new mod migrates RandomTextureSourceDefNames from the legacy Lilly.Clothes ModSettings when the old initialization marker is true. An intentionally empty pool is valid and must remain empty.

## Source apparel compatibility

- A source must have an ApparelProperties object, a worn graphic path or graphic texture path, and GraphicData.
- Exclude the random apparel Def itself.
- Exclude the vanilla Overhead last layer. Overhead headwear uses a different body-type suffix convention.
- Only copy the source worn graphic path, draw size, and the per-item apparel draw color. Never copy source stats, recipe, cost, Stuff requirements, tags, body coverage, layers, or Def properties.

## Texture preview UI

- The pool manager is exposed as an EquipmentSettingsTab using RandomApparelSettingsTabProvider and IEquipmentSettingsHost.GetCustomTabs() from the Lilly-Clothes host.
- The top preview row contains the body-type dropdown and four direction buttons on one line.
- Body type and direction are preview-only state. They must not mutate ModSettings or an item's saved source selection.
- Changing body type or direction refreshes the complete visible apparel tile grid.
- Keep the left mod filter and right apparel tile grid.
- Apparel tiles are click surfaces with a clear selected-state highlight. Do not add redundant checkboxes to the tile grid.
- Keep virtualization: only draw rows near the current scroll viewport. Avoid constructing individual button widgets for every Def.
- The body-type texture lookup tries the selected body type first, then Thin, then the unsuffixed base texture.
- When no usable texture can be loaded, show the source Def icon.

## ModSettings and migration

- The source DefName pool belongs to this mod's ModSettings, not Lilly-Clothes.
- The legacy fields in Lilly-Clothes exist only to allow the new mod to migrate old data. Do not use them as the active source of truth after migration.
- Preserve an empty initialized list. Do not repopulate it from defaults.
- Default sample entries are seeded only when neither an initialized legacy list nor an initialized new list exists and those sample Defs are present.

## Build and logging

- Use .NET SDK 10 and the actual project file Source/LillyRandomApparel.csproj.
- RimWorld 1.7 references: Assembly-CSharp.dll and UnityStubs.dll from the game root, Harmony 3.0, and Lilly Framework.
- Build paths must be relative to the mod root; do not hardcode a drive letter.
- Use RimWorld logging. General per-item logging should not be added to the render path.
- Distinguish compilation, generated DLL commit, and in-game runtime verification in status reports.
